using System.ComponentModel.DataAnnotations;
using SistemaGranja.Web.Identidade;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SistemaGranja.Domain;
using SistemaGranja.Services;
using SistemaGranja.Web.Cobranca;

// Meu plano: plano atual, uso, assinatura (Pix, boleto ou cartão pelo Asaas) e cancelamento
[Authorize]
public class PlanoController : Controller
{
    private readonly IPlanoService _planos;
    private readonly ServicoDeAssinatura _assinatura;
    private readonly ILogger<PlanoController> _logger;

    public PlanoController(IPlanoService planos, ServicoDeAssinatura assinatura, ILogger<PlanoController> logger)
    {
        _planos = planos;
        _assinatura = assinatura;
        _logger = logger;
    }

    public class DadosDaAssinatura
    {
        public TipoPlano Plano { get; set; } = TipoPlano.Produtor;

        [Required(ErrorMessage = "Informe o nome ou a razão social.")]
        [StringLength(100, ErrorMessage = "Use no máximo {1} caracteres.")]
        [Display(Name = "Nome completo ou razão social")]
        public string Nome { get; set; } = string.Empty;

        [Required(ErrorMessage = "Informe o CPF ou o CNPJ.")]
        [Display(Name = "CPF ou CNPJ")]
        public string CpfCnpj { get; set; } = string.Empty;

        [Required(ErrorMessage = "Informe o e-mail.")]
        [EmailAddress(ErrorMessage = "E-mail inválido.")]
        [Display(Name = "E-mail para receber as faturas")]
        public string Email { get; set; } = string.Empty;
    }

    public async Task<IActionResult> Index()
    {
        var situacao = await _planos.ObterSituacaoAsync();
        ViewData["CobrancaAtiva"] = _assinatura.Ativa;
        ViewData["CobrancaTeste"] = _assinatura.EhTeste;
        if (User.EhDono() && _assinatura.Ativa && situacao.TemAssinatura && FazendaId() is int id)
        {
            try { ViewData["Fatura"] = await _assinatura.ObterFaturaEmAbertoAsync(id); }
            catch (ErroDeCobranca) { ViewData["FaturaIndisponivel"] = true; }
        }
        if (FazendaId() is int fazendaId) ViewData["Pagamentos"] = await _assinatura.ObterPagamentosAsync(fazendaId);
        return View(situacao);
    }

    [Authorize(Policy = Politicas.Dono)]
    public async Task<IActionResult> Assinar(TipoPlano plano = TipoPlano.Produtor)
    {
        if (!await PodeAssinarAsync(plano)) return RedirectToAction(nameof(Index));
        return View(new DadosDaAssinatura { Plano = plano, Email = User.Identity?.Name ?? string.Empty });
    }

    [Authorize(Policy = Politicas.Dono)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Assinar(DadosDaAssinatura dados)
    {
        if (!await PodeAssinarAsync(dados.Plano)) return RedirectToAction(nameof(Index));
        if (!string.IsNullOrWhiteSpace(dados.CpfCnpj) && !Cnpj.CpfOuCnpjValido(dados.CpfCnpj))
            ModelState.AddModelError(nameof(dados.CpfCnpj), "CPF ou CNPJ inválido.");
        if (!ModelState.IsValid) return View(dados);

        try
        {
            var link = await _assinatura.AssinarAsync(FazendaId()!.Value, dados.Plano, dados.Nome, dados.CpfCnpj, dados.Email);
            if (!string.IsNullOrEmpty(link)) return Redirect(link);
            TempData["Sucesso"] = $"Plano {CatalogoDePlanos.Obter(dados.Plano).Nome} atualizado.";
            return RedirectToAction(nameof(Index));
        }
        catch (ErroDeCobranca ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(dados);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao criar a assinatura.");
            ModelState.AddModelError(string.Empty, "Não foi possível falar com a plataforma de pagamento agora. Tente de novo em alguns minutos.");
            return View(dados);
        }
    }

    // Abre a página de pagamento da fatura em aberto
    [Authorize(Policy = Politicas.Dono)]
    public async Task<IActionResult> Pagar()
    {
        try
        {
            var fatura = FazendaId() is int id ? await _assinatura.ObterFaturaEmAbertoAsync(id) : null;
            if (fatura != null) return Redirect(fatura.Link);
            TempData["Sucesso"] = "Não há fatura em aberto. Tudo pago!";
        }
        catch (ErroDeCobranca ex)
        {
            TempData["Erro"] = ex.Message;
        }
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Policy = Politicas.Dono)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancelar()
    {
        try
        {
            await _assinatura.CancelarAsync(FazendaId()!.Value);
            var situacao = await _planos.ObterSituacaoAsync();
            TempData["Sucesso"] = situacao.Atual.Tipo != TipoPlano.Gratis && situacao.ValidoAte.HasValue && !situacao.EmTeste
                ? $"Assinatura cancelada. Seu plano continua até {situacao.ValidoAte:dd/MM/yyyy} e depois passa para o Grátis, sem perder dados."
                : "Assinatura cancelada. A fazenda segue no plano Grátis, sem perder dados.";
        }
        catch (ErroDeCobranca ex)
        {
            TempData["Erro"] = ex.Message;
        }
        return RedirectToAction(nameof(Index));
    }

    private int? FazendaId() =>
        int.TryParse(User.FindFirst(FazendaDoUsuarioLogado.ClaimFazendaId)?.Value, out var id) ? id : null;

    private async Task<bool> PodeAssinarAsync(TipoPlano plano)
    {
        if (!_assinatura.Ativa) { TempData["Erro"] = "O pagamento online ainda não está disponível."; return false; }
        if (plano == TipoPlano.Gratis) return false;
        var situacao = await _planos.ObterSituacaoAsync();
        if (situacao.Demonstracao) { TempData["Erro"] = "Na demonstração não é possível assinar. Crie sua conta grátis."; return false; }
        return true;
    }
}
