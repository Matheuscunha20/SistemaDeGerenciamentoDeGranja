using SistemaGranja.Web.Identidade;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SistemaGranja.Services;

// Meu plano: plano atual, teste grátis, uso dos limites e comparação dos planos
[Authorize]
public class PlanoController : Controller
{
    private readonly IPlanoService _planos;

    public PlanoController(IPlanoService planos)
    {
        _planos = planos;
    }

    public async Task<IActionResult> Index() => View(await _planos.ObterSituacaoAsync());
}
