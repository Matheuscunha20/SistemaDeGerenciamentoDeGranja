using System;

namespace SistemaGranja.Domain
{
    // Aviso recebido da plataforma de pagamento (webhook). Guardado para não processar o mesmo aviso
    // duas vezes e para o histórico de pagamentos da fazenda.
    public class EventoDeCobranca
    {
        public long Id { get; set; }
        public string EventoId { get; set; } = string.Empty;    // id do evento no Asaas (único)
        public string Tipo { get; set; } = string.Empty;        // PAYMENT_RECEIVED, PAYMENT_CONFIRMED...
        public int? FazendaId { get; set; }
        public string PagamentoId { get; set; } = string.Empty;
        public string AssinaturaId { get; set; } = string.Empty;
        public decimal Valor { get; set; }
        public DateTime? Vencimento { get; set; }
        public string FormaDePagamento { get; set; } = string.Empty;
        public DateTime RecebidoEm { get; set; } = DateTime.UtcNow;
    }
}
