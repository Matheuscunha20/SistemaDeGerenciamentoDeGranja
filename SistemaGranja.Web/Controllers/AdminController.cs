using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SistemaGranja.Data;
using SistemaGranja.Domain;
using SistemaGranja.Services;
using SistemaGranja.Web.Identidade;

// Área do administrador do AgroArca: lista os clientes e ativa planos (venda por Pix/atendimento)
[Authorize]
public class AdminController : Controller
{
    private readonly AppDbContext _db;
    private readonly IPlanoService _planos;
    private readonly IConfiguration _configuracao;

    public AdminController(AppDbContext db, IPlanoService planos, IConfiguration configuracao)
    {
        _db = db;
        _planos = planos;
        _configuracao = configuracao;
    }

    public class LinhaCliente
    {
        public Fazenda Fazenda { get; init; } = null!;
        public string? EmailDoDono { get; init; }
        public SituacaoDoPlano Situacao { get; init; } = null!;
    }

    public async Task<IActionResult> Index(bool demonstracoes = false)
    {
        if (!AdministradorDoSistema.Eh(User, _configuracao)) return NotFound();

        var fazendas = await _db.Fazendas.AsNoTracking()
            .Where(f => demonstracoes || !f.Demonstracao)
            .OrderByDescending(f => f.DataCriacao)
            .Take(300)
            .ToListAsync();
        var ids = fazendas.Select(f => f.Id).ToList();
        var donos = await _db.Users.AsNoTracking()
            .Where(u => u.FazendaId != null && ids.Contains(u.FazendaId.Value) && u.Perfil == PerfilUsuario.Dono)
            .Select(u => new { u.FazendaId, u.Email })
            .ToListAsync();

        var linhas = new List<LinhaCliente>();
        foreach (var f in fazendas)
            linhas.Add(new LinhaCliente
            {
                Fazenda = f,
                EmailDoDono = donos.FirstOrDefault(d => d.FazendaId == f.Id)?.Email,
                Situacao = await _planos.ObterSituacaoAsync(f.Id)
            });

        ViewData["Demonstracoes"] = demonstracoes;
        return View(linhas);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DefinirPlano(int fazendaId, TipoPlano plano, DateTime? validoAte, int? estenderTesteDias)
    {
        if (!AdministradorDoSistema.Eh(User, _configuracao)) return NotFound();
        if (!await _db.Fazendas.AnyAsync(f => f.Id == fazendaId)) return NotFound();

        if (estenderTesteDias is > 0 and <= 90)
        {
            var fazenda = await _db.Fazendas.FirstAsync(f => f.Id == fazendaId);
            fazenda.TesteGratisAte = DateTime.Today.AddDays(estenderTesteDias.Value);
            await _db.SaveChangesAsync();
            TempData["Sucesso"] = $"Teste grátis de {fazenda.Nome} estendido até {fazenda.TesteGratisAte:dd/MM/yyyy}.";
        }
        else
        {
            if (plano != TipoPlano.Gratis && validoAte == null)
            {
                TempData["Erro"] = "Informe até quando o plano está pago.";
                return RedirectToAction(nameof(Index));
            }
            await _planos.DefinirPlanoAsync(fazendaId, plano, plano == TipoPlano.Gratis ? null : validoAte);
            TempData["Sucesso"] = $"Plano {CatalogoDePlanos.Obter(plano).Nome} definido" + (validoAte.HasValue && plano != TipoPlano.Gratis ? $" até {validoAte:dd/MM/yyyy}." : ".");
        }
        return RedirectToAction(nameof(Index));
    }
}
