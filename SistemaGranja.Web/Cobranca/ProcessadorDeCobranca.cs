using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using SistemaGranja.Data;
using SistemaGranja.Domain;

namespace SistemaGranja.Web.Cobranca
{
    // Formato do aviso (webhook) do Asaas
    public class EventoAsaas
    {
        public string? Id { get; set; }
        public string? Event { get; set; }
        public PagamentoAsaas? Payment { get; set; }
        public AssinaturaAsaas? Subscription { get; set; }
    }

    public class PagamentoAsaas
    {
        public string? Id { get; set; }
        public string? Subscription { get; set; }
        public decimal Value { get; set; }
        public string? DueDate { get; set; }
        public string? Status { get; set; }
        public string? BillingType { get; set; }
    }

    public class AssinaturaAsaas
    {
        public string? Id { get; set; }
    }

    // Aplica os avisos de pagamento: pagou -> plano ativo por mais um mês; estornou -> plano encerrado
    public class ProcessadorDeCobranca
    {
        // Dias de folga depois do vencimento, para dar tempo de pagar a próxima fatura (boleto compensa em até 3 dias)
        public const int DiasDeTolerancia = 5;

        private readonly AppDbContext _db;
        private readonly ILogger<ProcessadorDeCobranca> _logger;

        public ProcessadorDeCobranca(AppDbContext db, ILogger<ProcessadorDeCobranca> logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task<string> ProcessarAsync(EventoAsaas evento, DateTime hoje)
        {
            if (string.IsNullOrWhiteSpace(evento.Id) || string.IsNullOrWhiteSpace(evento.Event)) return "ignorado";
            if (await _db.EventosDeCobranca.AnyAsync(e => e.EventoId == evento.Id)) return "repetido";

            var assinaturaId = evento.Payment?.Subscription ?? evento.Subscription?.Id;
            var fazenda = string.IsNullOrEmpty(assinaturaId) ? null
                : await _db.Fazendas.FirstOrDefaultAsync(f => f.CobrancaAssinaturaId == assinaturaId);

            DateTime? vencimento = DateTime.TryParse(evento.Payment?.DueDate, out var v) ? v.Date : null;
            var resultado = "registrado";

            if (fazenda != null)
            {
                switch (evento.Event)
                {
                    case "PAYMENT_RECEIVED":
                    case "PAYMENT_CONFIRMED":
                        // A fatura do dia D paga o período de D até D + 1 mês
                        var base_ = vencimento ?? hoje.Date;
                        var novoFim = base_.AddMonths(1).AddDays(DiasDeTolerancia);
                        fazenda.Plano = fazenda.CobrancaPlano ?? TipoPlano.Produtor;
                        if (fazenda.PlanoValidoAte == null || fazenda.PlanoValidoAte < novoFim)
                            fazenda.PlanoValidoAte = novoFim;
                        resultado = "plano ativo";
                        break;

                    case "PAYMENT_REFUNDED":
                    case "PAYMENT_CHARGEBACK_REQUESTED":
                    case "PAYMENT_CHARGEBACK_DISPUTE":
                        fazenda.PlanoValidoAte = hoje.Date.AddDays(-1);
                        resultado = "plano encerrado";
                        break;

                    case "SUBSCRIPTION_DELETED":
                    case "SUBSCRIPTION_INACTIVATED":
                        // O plano já pago continua até o fim do período
                        fazenda.CobrancaAssinaturaId = null;
                        resultado = "assinatura encerrada";
                        break;
                }
            }

            _db.EventosDeCobranca.Add(new EventoDeCobranca
            {
                EventoId = evento.Id!,
                Tipo = evento.Event!,
                FazendaId = fazenda?.Id,
                PagamentoId = evento.Payment?.Id ?? string.Empty,
                AssinaturaId = assinaturaId ?? string.Empty,
                Valor = evento.Payment?.Value ?? 0,
                Vencimento = vencimento,
                FormaDePagamento = evento.Payment?.BillingType ?? string.Empty,
                RecebidoEm = DateTime.UtcNow
            });

            try
            {
                await _db.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                // Dois avisos iguais ao mesmo tempo: o outro já gravou
                return "repetido";
            }

            _logger.LogInformation("Cobrança: {Evento} da fazenda {Fazenda} -> {Resultado}", evento.Event, fazenda?.Id, resultado);
            return resultado;
        }
    }
}
