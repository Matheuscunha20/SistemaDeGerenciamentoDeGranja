using SistemaGranja.Web.Identidade;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SistemaGranja.Data;
using SistemaGranja.Domain;

// Histórico de alterações: quem cadastrou, alterou ou excluiu o quê, e quando (só o dono vê)
[Authorize(Policy = Politicas.Dono)]
[RequerRecurso(Recurso.HistoricoDeAlteracoes)]
public class HistoricoController : Controller
{
    private const int PorPagina = 50;
    private readonly AppDbContext _db;

    public HistoricoController(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(string? entidade, string? usuario, DateTime? de, DateTime? ate, string? busca, int pagina = 1)
    {
        var consulta = _db.RegistrosAlteracao.AsNoTracking().AsQueryable();
        if (!string.IsNullOrEmpty(entidade)) consulta = consulta.Where(r => r.Entidade == entidade);
        if (!string.IsNullOrEmpty(usuario)) consulta = consulta.Where(r => r.Usuario == usuario);
        if (de.HasValue) consulta = consulta.Where(r => r.Data >= de.Value.Date);
        if (ate.HasValue) consulta = consulta.Where(r => r.Data < ate.Value.Date.AddDays(1));
        if (!string.IsNullOrWhiteSpace(busca))
        {
            var termo = busca.Trim();
            consulta = consulta.Where(r => r.Registro.Contains(termo) || r.Detalhes.Contains(termo));
        }

        pagina = Math.Max(1, pagina);
        var total = await consulta.CountAsync();
        var itens = await consulta.OrderByDescending(r => r.Data).ThenByDescending(r => r.Id)
            .Skip((pagina - 1) * PorPagina).Take(PorPagina).ToListAsync();

        ViewData["Entidades"] = await _db.RegistrosAlteracao.Select(r => r.Entidade).Distinct().OrderBy(e => e).ToListAsync();
        ViewData["Usuarios"] = await _db.RegistrosAlteracao.Select(r => r.Usuario).Distinct().OrderBy(u => u).ToListAsync();
        ViewData["Entidade"] = entidade;
        ViewData["Usuario"] = usuario;
        ViewData["De"] = de?.ToString("yyyy-MM-dd");
        ViewData["Ate"] = ate?.ToString("yyyy-MM-dd");
        ViewData["Busca"] = busca;
        ViewData["Pagina"] = pagina;
        ViewData["Paginas"] = Math.Max(1, (int)Math.Ceiling(total / (double)PorPagina));
        ViewData["Total"] = total;
        return View(itens);
    }
}
