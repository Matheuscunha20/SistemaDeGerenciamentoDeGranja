using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;

namespace SistemaGranja.Web.Cobranca
{
    // Configuração da cobrança (Asaas). No Render:
    //   Cobranca__ChaveApi      = chave de API do Asaas (sandbox ou produção)
    //   Cobranca__TokenWebhook  = senha que você inventa e coloca também no webhook do Asaas
    //   Cobranca__Url           = https://api-sandbox.asaas.com/v3 (testes) ou https://api.asaas.com/v3 (valendo)
    public class ConfiguracaoCobranca
    {
        public string Url { get; set; } = "https://api-sandbox.asaas.com/v3";
        public string ChaveApi { get; set; } = string.Empty;
        public string TokenWebhook { get; set; } = string.Empty;

        public bool Ativa => !string.IsNullOrWhiteSpace(ChaveApi);
        public bool EhTeste => Url.Contains("sandbox", StringComparison.OrdinalIgnoreCase);
    }

    public class ErroDeCobranca : Exception
    {
        public ErroDeCobranca(string mensagem) : base(mensagem) { }
    }

    public record FaturaEmAberto(string Id, decimal Valor, DateTime Vencimento, string Link, bool Vencida);

    // Conversa com a API do Asaas (clientes e assinaturas)
    public class ClienteAsaas
    {
        private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
        {
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        private readonly HttpClient _http;
        private readonly ILogger<ClienteAsaas> _logger;

        public ClienteAsaas(HttpClient http, IOptions<ConfiguracaoCobranca> config, ILogger<ClienteAsaas> logger)
        {
            _http = http;
            _logger = logger;
            var c = config.Value;
            _http.BaseAddress = new Uri(c.Url.TrimEnd('/') + "/");
            _http.DefaultRequestHeaders.Remove("access_token");
            if (c.Ativa) _http.DefaultRequestHeaders.Add("access_token", c.ChaveApi);
            _http.DefaultRequestHeaders.UserAgent.ParseAdd("AgroArca/1.0");
            _http.Timeout = TimeSpan.FromSeconds(30);
        }

        private record Resposta(string? Id);
        private record ListaDePagamentos(List<Pagamento>? Data);
        private record Pagamento(string Id, decimal Value, string? DueDate, string? Status, string? InvoiceUrl);
        private record Erros(List<ErroItem>? Errors);
        private record ErroItem(string? Code, string? Description);

        private async Task<T> EnviarAsync<T>(HttpMethod metodo, string caminho, object? corpo = null)
        {
            using var pedido = new HttpRequestMessage(metodo, caminho);
            if (corpo != null) pedido.Content = JsonContent.Create(corpo, options: Json);
            HttpResponseMessage resposta;
            try
            {
                resposta = await _http.SendAsync(pedido);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                _logger.LogWarning(ex, "Sem resposta do Asaas em {Caminho}.", caminho);
                throw new ErroDeCobranca("Não foi possível falar com a plataforma de pagamento agora. Tente de novo em alguns minutos.");
            }
            using var _ = resposta;
            var texto = await resposta.Content.ReadAsStringAsync();
            if (!resposta.IsSuccessStatusCode)
            {
                string mensagem;
                try { mensagem = string.Join(" ", JsonSerializer.Deserialize<Erros>(texto, Json)?.Errors?.Select(e => e.Description) ?? Array.Empty<string?>()); }
                catch { mensagem = string.Empty; }
                _logger.LogWarning("Asaas respondeu {Status} em {Caminho}: {Mensagem}", (int)resposta.StatusCode, caminho, mensagem);
                throw new ErroDeCobranca(string.IsNullOrWhiteSpace(mensagem)
                    ? "A plataforma de pagamento não respondeu como esperado. Tente de novo em alguns minutos."
                    : mensagem);
            }
            return JsonSerializer.Deserialize<T>(texto, Json)!;
        }

        // Cria o cliente no Asaas (ou atualiza, se já existe) e devolve o id
        public async Task<string> SalvarClienteAsync(string? clienteId, string nome, string cpfCnpj, string email, string referencia)
        {
            var corpo = new { name = nome, cpfCnpj, email, externalReference = referencia, notificationDisabled = false };
            var r = clienteId == null
                ? await EnviarAsync<Resposta>(HttpMethod.Post, "customers", corpo)
                : await EnviarAsync<Resposta>(HttpMethod.Post, $"customers/{clienteId}", corpo);
            return r.Id ?? clienteId ?? throw new ErroDeCobranca("O Asaas não devolveu o cliente.");
        }

        // Assinatura mensal; a pessoa escolhe Pix, boleto ou cartão na página de pagamento
        public async Task<string> CriarAssinaturaAsync(string clienteId, decimal valor, string descricao, string referencia, DateTime primeiroVencimento)
        {
            var r = await EnviarAsync<Resposta>(HttpMethod.Post, "subscriptions", new
            {
                customer = clienteId,
                billingType = "UNDEFINED",
                value = valor,
                nextDueDate = primeiroVencimento.ToString("yyyy-MM-dd"),
                cycle = "MONTHLY",
                description = descricao,
                externalReference = referencia
            });
            return r.Id ?? throw new ErroDeCobranca("O Asaas não devolveu a assinatura.");
        }

        // Troca de plano: muda o valor da assinatura (e das faturas ainda não pagas)
        public Task AtualizarAssinaturaAsync(string assinaturaId, decimal valor, string descricao) =>
            EnviarAsync<Resposta>(HttpMethod.Post, $"subscriptions/{assinaturaId}", new
            {
                value = valor,
                description = descricao,
                updatePendingPayments = true
            });

        public Task CancelarAssinaturaAsync(string assinaturaId) =>
            EnviarAsync<Resposta>(HttpMethod.Delete, $"subscriptions/{assinaturaId}");

        // Fatura ainda não paga da assinatura (com o link da página de pagamento)
        public async Task<FaturaEmAberto?> ObterFaturaEmAbertoAsync(string assinaturaId)
        {
            var lista = await EnviarAsync<ListaDePagamentos>(HttpMethod.Get, $"subscriptions/{assinaturaId}/payments?limit=20");
            var aberta = (lista.Data ?? new())
                .Where(p => p.Status is "PENDING" or "OVERDUE" && !string.IsNullOrEmpty(p.InvoiceUrl))
                .OrderBy(p => p.DueDate)
                .FirstOrDefault();
            if (aberta == null) return null;
            DateTime.TryParse(aberta.DueDate, out var vencimento);
            return new FaturaEmAberto(aberta.Id, aberta.Value, vencimento, aberta.InvoiceUrl!, aberta.Status == "OVERDUE");
        }
    }
}
