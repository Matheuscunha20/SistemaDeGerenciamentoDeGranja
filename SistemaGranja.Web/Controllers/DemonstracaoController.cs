using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SistemaGranja.Data;
using SistemaGranja.Web.Demonstracao;

// Botão "Ver demonstração": entra numa fazenda de exemplo, sem cadastro
[AllowAnonymous]
public class DemonstracaoController : Controller
{
    private readonly ServicoDeDemonstracao _demonstracao;
    private readonly SignInManager<ApplicationUser> _login;

    public DemonstracaoController(ServicoDeDemonstracao demonstracao, SignInManager<ApplicationUser> login)
    {
        _demonstracao = demonstracao;
        _login = login;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Entrar()
    {
        if (User.Identity?.IsAuthenticated == true) return Redirect("/");

        var usuario = await _demonstracao.CriarAsync();
        if (usuario == null)
        {
            TempData["Erro"] = "Muitas demonstrações abertas agora. Tente de novo mais tarde ou crie sua conta grátis.";
            return Redirect("/");
        }

        await _login.SignInAsync(usuario, isPersistent: false);
        TempData["Sucesso"] = "Bem-vindo à demonstração! Explore e altere à vontade: os dados são de exemplo e somem em 24 horas.";
        return Redirect("/");
    }

    // Sair da demonstração e ir criar a conta de verdade
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CriarConta()
    {
        await _login.SignOutAsync();
        return Redirect("/Identity/Account/Register");
    }
}
