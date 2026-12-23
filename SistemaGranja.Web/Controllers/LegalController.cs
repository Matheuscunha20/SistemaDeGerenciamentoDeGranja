using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SistemaGranja.Data;
using SistemaGranja.Web.Legal;

// Termos de Uso, Política de Privacidade e o aceite deles (LGPD)
public class LegalController : Controller
{
    private readonly IConfiguration _configuracao;

    public LegalController(IConfiguration configuracao)
    {
        _configuracao = configuracao;
    }

    [AllowAnonymous]
    [Route("termos")]
    public IActionResult Termos() => View(DadosDaEmpresa.De(_configuracao));

    [AllowAnonymous]
    [Route("privacidade")]
    public IActionResult Privacidade() => View(DadosDaEmpresa.De(_configuracao));

    // Quem entrou antes dos termos (ou de uma versão nova) aceita aqui para continuar
    [Authorize]
    [HttpGet]
    public IActionResult Aceitar(string? returnUrl) => View(model: Url.IsLocalUrl(returnUrl) ? returnUrl : "/");

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Aceitar(string? returnUrl, bool aceito,
        [FromServices] UserManager<ApplicationUser> usuarios, [FromServices] SignInManager<ApplicationUser> login)
    {
        var destino = Url.IsLocalUrl(returnUrl) ? returnUrl! : "/";
        if (!aceito)
        {
            ModelState.AddModelError(string.Empty, "Para continuar usando o AgroArca, marque que leu e aceita os documentos.");
            return View(model: destino);
        }

        var usuario = await usuarios.GetUserAsync(User);
        if (usuario == null) return Redirect("/");
        usuario.AceiteTermosEm = DateTime.UtcNow;
        usuario.VersaoTermosAceita = DocumentosLegais.VersaoAtual;
        await usuarios.UpdateAsync(usuario);
        await login.RefreshSignInAsync(usuario);  // atualiza o cookie com a versão aceita
        return LocalRedirect(destino);
    }
}
