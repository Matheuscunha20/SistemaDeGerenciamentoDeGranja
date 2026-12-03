using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SistemaGranja.Data;
using SistemaGranja.Domain;
using SistemaGranja.Services;

// Modo campo: registrar pesagens e vacinas no curral, mesmo sem internet.
// Os registros ficam no celular e são enviados quando a conexão volta.
[Authorize]
public class CampoController : Controller
{
    private readonly AppDbContext _db;
    private readonly IPesagemService _pesagens;
    private readonly IVacinacaoService _vacinacao;
    private readonly ILogger<CampoController> _logger;

    public CampoController(AppDbContext db, IPesagemService pesagens, IVacinacaoService vacinacao, ILogger<CampoController> logger)
    {
        _db = db;
        _pesagens = pesagens;
        _vacinacao = vacinacao;
        _logger = logger;
    }

    public IActionResult Index() => View();

    // Lista de animais e vacinas que fica guardada no celular para usar sem internet
    [HttpGet]
    public async Task<IActionResult> Dados()
    {
        var animais = await _db.Animais.AsNoTracking()
            .Where(a => a.Ativo)
            .OrderBy(a => a.TagIdentificacao)
            .Select(a => new { id = a.Id, tag = a.TagIdentificacao, nome = a.Nome, lote = a.Lote != null ? a.Lote.CodigoLote : null, peso = a.PesoAtual })
            .ToListAsync();
        var vacinas = await _db.TiposVacina.AsNoTracking()
            .OrderBy(v => v.NomeVacina)
            .Select(v => new { id = v.Id, nome = v.NomeVacina, dose = v.DosagemPadraoRecomendada })
            .ToListAsync();
        Response.Headers.CacheControl = "no-cache";
        return Json(new { geradoEm = DateTime.Now, animais, vacinas });
    }

    public class RegistroDeCampo
    {
        public string IdLocal { get; set; } = string.Empty;
        public string Tipo { get; set; } = string.Empty;  // "pesagem" ou "vacina"
        public int AnimalId { get; set; }
        public DateTime Data { get; set; }
        public double? PesoKg { get; set; }
        public int? TipoVacinaId { get; set; }
        public string? Dose { get; set; }
        public string? Observacoes { get; set; }
    }

    // TentarDeNovo: falha passageira (o celular tenta de novo depois); sem ela, o registro tem dado errado
    public record ResultadoDoRegistro(string IdLocal, bool Ok, string? Erro, bool TentarDeNovo);

    // Recebe os registros feitos no celular. Cada um volta com "ok" ou o motivo do erro.
    // Reenviar o mesmo registro não duplica (mesmo animal, data e valor).
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sincronizar([FromBody] List<RegistroDeCampo>? registros)
    {
        var resultados = new List<ResultadoDoRegistro>();
        foreach (var r in (registros ?? new()).Take(500))
        {
            try
            {
                var erro = await ProcessarAsync(r);
                resultados.Add(new ResultadoDoRegistro(r.IdLocal, erro == null, erro, false));
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Registro do modo campo recusado.");
                _db.ChangeTracker.Clear();
                resultados.Add(new ResultadoDoRegistro(r.IdLocal, false, "Não foi possível salvar agora.", true));
            }
        }
        return Json(resultados);
    }

    // Retorna null se salvou (ou já existia), ou a mensagem do problema
    private async Task<string?> ProcessarAsync(RegistroDeCampo r)
    {
        var data = r.Data.Date;
        if (data > DateTime.Today.AddDays(1) || data < DateTime.Today.AddYears(-1)) return "Data inválida.";
        var animal = await _db.Animais.AsNoTracking().FirstOrDefaultAsync(a => a.Id == r.AnimalId);
        if (animal == null || !animal.Ativo) return "Animal não encontrado no rebanho.";
        if (data > DateTime.Today) data = DateTime.Today;

        switch (r.Tipo)
        {
            case "pesagem":
                if (r.PesoKg is not (> 0 and <= 5000)) return "Peso inválido.";
                var peso = Math.Round(r.PesoKg.Value, 3);
                if (await _db.Pesagens.AnyAsync(p => p.AnimalId == animal.Id && p.Data == data && Math.Abs(p.PesoKg - peso) < 0.001))
                    return null; // já recebido antes
                await _pesagens.RegistrarAsync(new Pesagem
                {
                    AnimalId = animal.Id, Data = data, PesoKg = peso,
                    Observacoes = string.IsNullOrWhiteSpace(r.Observacoes) ? "Modo campo" : Cortar(r.Observacoes.Trim(), 300)
                });
                return null;

            case "vacina":
                if (r.TipoVacinaId is not int vacinaId || !await _db.TiposVacina.AnyAsync(v => v.Id == vacinaId)) return "Vacina não encontrada.";
                if (await _db.RegistrosVacinacao.AnyAsync(v => v.AnimalId == animal.Id && v.TipoVacinaId == vacinaId && v.DataVacinacao == data))
                    return null; // já recebido antes
                await _vacinacao.AdicionarAsync(new RegistroVacinacao
                {
                    AnimalId = animal.Id, TipoVacinaId = vacinaId, DataVacinacao = data,
                    DoseAplicada = Cortar(r.Dose?.Trim() ?? string.Empty, 100),
                    Observacoes = string.IsNullOrWhiteSpace(r.Observacoes) ? "Modo campo" : Cortar(r.Observacoes.Trim(), 300),
                    DataProximaDoseRecomendada = await _vacinacao.CalcularProximaDoseAsync(vacinaId, data)
                });
                return null;

            default:
                return "Tipo de registro desconhecido.";
        }
    }

    private static string Cortar(string texto, int maximo) => texto.Length <= maximo ? texto : texto[..maximo];
}
