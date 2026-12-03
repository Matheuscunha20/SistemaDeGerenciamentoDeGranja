using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using SistemaGranja.Data;
using SistemaGranja.Domain;

namespace SistemaGranja.Services
{
    // Filhote cadastrado junto com o parto
    public class FilhoteNovo
    {
        public string Tag { get; set; } = string.Empty;
        public string Sexo { get; set; } = string.Empty;
        public double? PesoKg { get; set; }
    }

    public class ResultadoParto
    {
        public bool Sucesso => Erros.Count == 0;
        public List<string> Erros { get; } = new();
        public int FilhotesCadastrados { get; set; }
    }

    public class IndicadoresReprodutivos
    {
        public int Coberturas { get; init; }
        public int Diagnosticadas { get; init; }
        public int Prenhes { get; init; }      // diagnóstico positivo (paridas incluídas)
        public decimal? TaxaDePrenhez => Diagnosticadas > 0 ? (decimal)Prenhes / Diagnosticadas : null;
        public int Partos { get; init; }
        public int NascidosVivos { get; init; }
        public int NascidosMortos { get; init; }
        public decimal? NatimortalidadeTaxa => NascidosVivos + NascidosMortos > 0 ? (decimal)NascidosMortos / (NascidosVivos + NascidosMortos) : null;
        public int AguardandoDiagnostico { get; init; }
        public int PrenhesAgora { get; init; }
        public int PartosProximos30Dias { get; init; }
    }

    public interface IReproducaoService
    {
        Task<List<Cobertura>> ObterAsync(bool emAndamento);
        Task<List<Cobertura>> ObterDaFemeaAsync(int femeaId);
        Task<Cobertura?> ObterPorIdAsync(int id);
        Task<List<Cobertura>> ObterPartosPrevistosAsync(DateTime ate);
        Task<IndicadoresReprodutivos> ObterIndicadoresAsync(DateTime de, DateTime hoje);
        Task<int?> DiasDeGestacaoDaFemeaAsync(int femeaId);
        Task<List<string>> ValidarAsync(Cobertura cobertura);
        Task SalvarAsync(Cobertura cobertura);
        Task RegistrarDiagnosticoAsync(int id, ResultadoPrenhez resultado, DateTime data);
        Task<ResultadoParto> RegistrarPartoAsync(int id, DateTime data, int vivos, int mortos, IEnumerable<FilhoteNovo> filhotes, string? observacoes);
        Task<bool> RemoverAsync(int id);
        Task<List<Animal>> ObterFilhosAsync(int animalId);
    }

    public class ReproducaoService : IReproducaoService
    {
        private readonly AppDbContext _context;

        public ReproducaoService(AppDbContext context)
        {
            _context = context;
        }

        private IQueryable<Cobertura> Consulta() => _context.Coberturas
            .Include(c => c.Femea).ThenInclude(f => f!.Raca)
            .Include(c => c.Macho);

        public async Task<List<Cobertura>> ObterAsync(bool emAndamento)
        {
            var consulta = Consulta();
            consulta = emAndamento
                ? consulta.Where(c => c.DataParto == null && c.Diagnostico != ResultadoPrenhez.Vazia)
                : consulta.Where(c => c.DataParto != null || c.Diagnostico == ResultadoPrenhez.Vazia);
            var lista = await consulta.AsNoTracking().ToListAsync();
            return emAndamento
                ? lista.OrderBy(c => c.PartoPrevisto ?? DateTime.MaxValue).ThenBy(c => c.Data).ToList()
                : lista.OrderByDescending(c => c.DataParto ?? c.DataDiagnostico ?? c.Data).ToList();
        }

        public Task<List<Cobertura>> ObterDaFemeaAsync(int femeaId) =>
            Consulta().AsNoTracking().Where(c => c.FemeaId == femeaId).OrderByDescending(c => c.Data).ToListAsync();

        public Task<Cobertura?> ObterPorIdAsync(int id) => Consulta().FirstOrDefaultAsync(c => c.Id == id);

        public Task<List<Cobertura>> ObterPartosPrevistosAsync(DateTime ate) =>
            Consulta().AsNoTracking()
                .Where(c => c.DataParto == null && c.Diagnostico != ResultadoPrenhez.Vazia
                         && c.PartoPrevisto != null && c.PartoPrevisto <= ate
                         && c.Femea!.Ativo)
                .OrderBy(c => c.PartoPrevisto)
                .ToListAsync();

        public async Task<IndicadoresReprodutivos> ObterIndicadoresAsync(DateTime de, DateTime hoje)
        {
            var todas = await _context.Coberturas.AsNoTracking()
                .Select(c => new { c.Data, c.Diagnostico, c.DataParto, c.NascidosVivos, c.NascidosMortos, c.PartoPrevisto })
                .ToListAsync();
            var periodo = todas.Where(c => c.Data >= de).ToList();
            var partos = todas.Where(c => c.DataParto >= de).ToList();
            return new IndicadoresReprodutivos
            {
                Coberturas = periodo.Count,
                Diagnosticadas = periodo.Count(c => c.Diagnostico != ResultadoPrenhez.Pendente || c.DataParto != null),
                Prenhes = periodo.Count(c => c.Diagnostico == ResultadoPrenhez.Prenhe || c.DataParto != null),
                Partos = partos.Count,
                NascidosVivos = partos.Sum(c => c.NascidosVivos ?? 0),
                NascidosMortos = partos.Sum(c => c.NascidosMortos ?? 0),
                AguardandoDiagnostico = todas.Count(c => c.DataParto == null && c.Diagnostico == ResultadoPrenhez.Pendente),
                PrenhesAgora = todas.Count(c => c.DataParto == null && c.Diagnostico == ResultadoPrenhez.Prenhe),
                PartosProximos30Dias = todas.Count(c => c.DataParto == null && c.Diagnostico != ResultadoPrenhez.Vazia
                                                    && c.PartoPrevisto >= hoje.Date && c.PartoPrevisto <= hoje.Date.AddDays(30))
            };
        }

        public async Task<int?> DiasDeGestacaoDaFemeaAsync(int femeaId) =>
            await _context.Animais.AsNoTracking()
                .Where(a => a.Id == femeaId)
                .Select(a => a.Raca != null ? a.Raca.Especie!.DiasGestacao : null)
                .FirstOrDefaultAsync();

        public async Task<List<string>> ValidarAsync(Cobertura c)
        {
            var erros = new List<string>();
            var femea = await _context.Animais.AsNoTracking().FirstOrDefaultAsync(a => a.Id == c.FemeaId);
            if (femea == null) erros.Add("Selecione a fêmea.");
            else if (!EhFemea(femea.Sexo)) erros.Add($"{femea.TagIdentificacao} não está cadastrado como fêmea.");

            if (c.MachoId.HasValue)
            {
                var macho = await _context.Animais.AsNoTracking().FirstOrDefaultAsync(a => a.Id == c.MachoId);
                if (macho == null) erros.Add("Reprodutor não encontrado.");
                else if (EhFemea(macho.Sexo)) erros.Add($"{macho.TagIdentificacao} não está cadastrado como macho.");
            }
            if (c.Data.Date > DateTime.Today) erros.Add("A data da cobertura não pode ser no futuro.");
            if (c.DataParto.HasValue && c.DataParto < c.Data) erros.Add("O parto não pode ser antes da cobertura.");
            return erros;
        }

        public static bool EhFemea(string? sexo) =>
            (sexo ?? string.Empty).Trim().StartsWith("F", StringComparison.OrdinalIgnoreCase);

        public async Task SalvarAsync(Cobertura c)
        {
            c.Data = c.Data.Date;
            c.ReprodutorExterno = c.ReprodutorExterno?.Trim() ?? string.Empty;
            c.Observacoes = c.Observacoes?.Trim() ?? string.Empty;
            if (c.Diagnostico == ResultadoPrenhez.Pendente) c.DataDiagnostico = null;
            else c.DataDiagnostico ??= DateTime.Today;

            var dias = await DiasDeGestacaoDaFemeaAsync(c.FemeaId);
            c.PartoPrevisto = dias.HasValue ? c.Data.AddDays(dias.Value) : null;

            if (c.Id == 0)
            {
                c.CriadoEm = DateTime.Now;
                _context.Coberturas.Add(c);
            }
            else
            {
                var gravada = await _context.Coberturas.AsNoTracking().FirstOrDefaultAsync(x => x.Id == c.Id)
                    ?? throw new InvalidOperationException("Cobertura não encontrada.");
                // O parto é registrado em tela própria: a edição não mexe nele
                c.DataParto = gravada.DataParto;
                c.NascidosVivos = gravada.NascidosVivos;
                c.NascidosMortos = gravada.NascidosMortos;
                c.CriadoEm = gravada.CriadoEm;
                _context.Coberturas.Update(c);
            }
            await _context.SaveChangesAsync();
        }

        public async Task RegistrarDiagnosticoAsync(int id, ResultadoPrenhez resultado, DateTime data)
        {
            var c = await _context.Coberturas.FirstOrDefaultAsync(x => x.Id == id)
                ?? throw new InvalidOperationException("Cobertura não encontrada.");
            c.Diagnostico = resultado;
            c.DataDiagnostico = resultado == ResultadoPrenhez.Pendente ? null : data.Date;
            await _context.SaveChangesAsync();
        }

        public async Task<ResultadoParto> RegistrarPartoAsync(int id, DateTime data, int vivos, int mortos, IEnumerable<FilhoteNovo> filhotes, string? observacoes)
        {
            var resultado = new ResultadoParto();
            var c = await _context.Coberturas.Include(x => x.Femea).FirstOrDefaultAsync(x => x.Id == id);
            if (c == null) { resultado.Erros.Add("Cobertura não encontrada."); return resultado; }
            if (data.Date > DateTime.Today) resultado.Erros.Add("A data do parto não pode ser no futuro.");
            if (data.Date < c.Data) resultado.Erros.Add("O parto não pode ser antes da cobertura.");
            if (vivos < 0 || mortos < 0 || vivos + mortos == 0) resultado.Erros.Add("Informe quantos nasceram.");

            var novos = filhotes.Where(f => !string.IsNullOrWhiteSpace(f.Tag)).ToList();
            if (novos.Count > vivos) resultado.Erros.Add("Há mais filhotes para cadastrar do que nascidos vivos.");
            var tags = novos.Select(f => f.Tag.Trim()).ToList();
            if (tags.Distinct(StringComparer.OrdinalIgnoreCase).Count() != tags.Count)
                resultado.Erros.Add("Há brincos repetidos entre os filhotes.");
            foreach (var tag in tags)
                if (await _context.Animais.AnyAsync(a => a.Ativo && a.TagIdentificacao == tag))
                    resultado.Erros.Add($"Já existe um animal no rebanho com o brinco {tag}.");
            if (novos.Any(f => string.IsNullOrWhiteSpace(f.Sexo)))
                resultado.Erros.Add("Informe o sexo de cada filhote.");
            if (!resultado.Sucesso) return resultado;

            c.DataParto = data.Date;
            c.NascidosVivos = vivos;
            c.NascidosMortos = mortos;
            c.Diagnostico = ResultadoPrenhez.Prenhe;
            c.DataDiagnostico ??= data.Date;
            if (!string.IsNullOrWhiteSpace(observacoes))
                c.Observacoes = string.IsNullOrEmpty(c.Observacoes) ? observacoes.Trim() : c.Observacoes + " · " + observacoes.Trim();

            var mae = c.Femea!;
            foreach (var f in novos)
            {
                var filhote = new Animal
                {
                    TagIdentificacao = f.Tag.Trim(),
                    Sexo = f.Sexo,
                    DataNascimento = data.Date,
                    RacaId = mae.RacaId,
                    GalpaoId = mae.GalpaoId,
                    MaeId = mae.Id,
                    PaiId = c.MachoId,
                    PesoAtual = f.PesoKg ?? 0,
                    StatusSaude = "Saudável"
                };
                _context.Animais.Add(filhote);
                if (f.PesoKg is > 0)
                    _context.Pesagens.Add(new Pesagem { Animal = filhote, Data = data.Date, PesoKg = f.PesoKg.Value, Observacoes = "Peso ao nascer", CriadoEm = DateTime.Now });
            }
            await _context.SaveChangesAsync();
            resultado.FilhotesCadastrados = novos.Count;
            return resultado;
        }

        public async Task<bool> RemoverAsync(int id)
        {
            var c = await _context.Coberturas.FirstOrDefaultAsync(x => x.Id == id);
            if (c == null) return false;
            _context.Coberturas.Remove(c);
            await _context.SaveChangesAsync();
            return true;
        }

        public Task<List<Animal>> ObterFilhosAsync(int animalId) =>
            _context.Animais.AsNoTracking()
                .Where(a => a.MaeId == animalId || a.PaiId == animalId)
                .OrderByDescending(a => a.DataNascimento)
                .ToListAsync();
    }
}
