using SistemaGranja.Web.Identidade;
using SistemaGranja.Web.Relatorios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

// Relatórios para imprimir/salvar em PDF e baixar em Excel
[Authorize(Policy = Politicas.Gestao)]
public class RelatoriosController : Controller
{
    private const string TipoExcel = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    private readonly GeradorDeRelatorios _gerador;

    public RelatoriosController(GeradorDeRelatorios gerador)
    {
        _gerador = gerador;
    }

    // Período padrão: mês atual
    private static (DateTime De, DateTime Ate) Periodo(DateTime? de, DateTime? ate)
    {
        var inicio = de?.Date ?? new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        var fim = ate?.Date ?? inicio.AddMonths(1).AddDays(-1);
        if (fim < inicio) (inicio, fim) = (fim, inicio);
        return (inicio, fim);
    }

    [RequerRecurso(SistemaGranja.Domain.Recurso.Relatorios)]
    public IActionResult Index(DateTime? de, DateTime? ate)
    {
        var (inicio, fim) = Periodo(de, ate);
        ViewData["De"] = inicio.ToString("yyyy-MM-dd");
        ViewData["Ate"] = fim.ToString("yyyy-MM-dd");
        return View();
    }

    // GET: Relatorios/Ver/financeiro?de=...&ate=... — página pronta para imprimir ou salvar em PDF
    [RequerRecurso(SistemaGranja.Domain.Recurso.Relatorios)]
    public async Task<IActionResult> Ver(string id, DateTime? de, DateTime? ate)
    {
        var (inicio, fim) = Periodo(de, ate);
        var relatorio = await _gerador.GerarAsync(id, inicio, fim);
        if (relatorio == null) return NotFound();
        ViewData["De"] = inicio.ToString("yyyy-MM-dd");
        ViewData["Ate"] = fim.ToString("yyyy-MM-dd");
        return View(relatorio);
    }

    // GET: Relatorios/Excel/financeiro?de=...&ate=...
    [RequerRecurso(SistemaGranja.Domain.Recurso.Relatorios)]
    public async Task<IActionResult> Excel(string id, DateTime? de, DateTime? ate)
    {
        var (inicio, fim) = Periodo(de, ate);
        var relatorio = await _gerador.GerarAsync(id, inicio, fim);
        if (relatorio == null) return NotFound();
        var nome = relatorio.Periodo.Contains(" a ")
            ? $"agroarca-{id}-{inicio:yyyy-MM-dd}-a-{fim:yyyy-MM-dd}.xlsx"
            : $"agroarca-{id}-{DateTime.Today:yyyy-MM-dd}.xlsx";
        return File(Relatorio.Excel(relatorio), TipoExcel, nome);
    }

    // GET: Relatorios/ExportarTudo — todos os dados da fazenda (só o dono)
    [Authorize(Policy = Politicas.Dono)]
    public async Task<IActionResult> ExportarTudo()
    {
        return File(await _gerador.ExportarTudoAsync(), TipoExcel, $"agroarca-todos-os-dados-{DateTime.Today:yyyy-MM-dd}.xlsx");
    }
}
