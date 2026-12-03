using SistemaGranja.Web.Identidade;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SistemaGranja.Services;

// Agenda única: vacinas, partos, diagnósticos, estoque, vendas e contas num lugar só
[Authorize]
public class AgendaController : Controller
{
    private readonly IAgendaService _agenda;

    public AgendaController(IAgendaService agenda)
    {
        _agenda = agenda;
    }

    // GET: Agenda?dias=30&tipo=Vacina
    public async Task<IActionResult> Index(int dias = 30, TipoCompromisso? tipo = null)
    {
        dias = dias is 7 or 30 or 90 ? dias : 30;
        var itens = await _agenda.ObterAsync(DateTime.Today, dias, User.PodeGerenciar());
        ViewData["Contagem"] = itens.GroupBy(i => i.Tipo).ToDictionary(g => g.Key, g => g.Count());
        if (tipo.HasValue) itens = itens.Where(i => i.Tipo == tipo).ToList();
        ViewData["Dias"] = dias;
        ViewData["Tipo"] = tipo;
        return View(itens);
    }
}
