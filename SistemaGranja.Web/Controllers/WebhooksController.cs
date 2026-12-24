using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using SistemaGranja.Web.Cobranca;

// Avisos da plataforma de pagamento (Asaas): pagamento recebido, estorno, assinatura cancelada...
[AllowAnonymous]
[ApiController]
public class WebhooksController : ControllerBase
{
    private readonly ProcessadorDeCobranca _processador;
    private readonly ConfiguracaoCobranca _config;
    private readonly ILogger<WebhooksController> _logger;

    public WebhooksController(ProcessadorDeCobranca processador, IOptions<ConfiguracaoCobranca> config, ILogger<WebhooksController> logger)
    {
        _processador = processador;
        _config = config.Value;
        _logger = logger;
    }

    [HttpPost("webhooks/asaas")]
    public async Task<IActionResult> Asaas([FromBody] EventoAsaas evento)
    {
        // Só aceita avisos com a senha combinada (configurada no webhook do Asaas)
        var recebido = Request.Headers["asaas-access-token"].ToString();
        if (string.IsNullOrEmpty(_config.TokenWebhook) || !Iguais(recebido, _config.TokenWebhook))
        {
            _logger.LogWarning("Webhook do Asaas recusado: token inválido.");
            return Unauthorized();
        }

        var resultado = await _processador.ProcessarAsync(evento, DateTime.Today);
        // Sempre 200 para avisos válidos: senão o Asaas pausa a fila de avisos
        return Ok(new { resultado });
    }

    private static bool Iguais(string a, string b) =>
        CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(a), Encoding.UTF8.GetBytes(b));
}
