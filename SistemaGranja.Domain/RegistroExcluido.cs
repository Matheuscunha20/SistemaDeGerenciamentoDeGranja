using System;

namespace SistemaGranja.Domain
{
    // Aviso de exclusão para o app offline: quando um registro é apagado no servidor,
    // o app fica sabendo na próxima sincronização e apaga a cópia dele também.
    public class RegistroExcluido
    {
        public long Id { get; set; }
        public int FazendaId { get; set; }
        public string Entidade { get; set; } = string.Empty;   // ex.: "Animal"
        public Guid Uid { get; set; }
        public DateTime ExcluidoEm { get; set; } = DateTime.UtcNow;
    }
}
