using System;
using System.ComponentModel.DataAnnotations;

namespace SistemaGranja.Domain
{
    // Uma pesagem do animal. O histórico mostra a evolução do peso e o ganho médio diário (GMD).
    public class Pesagem : ISincronizavel
    {
        public int Id { get; set; }

        // Fazenda dona do registro. Preenchida automaticamente ao salvar.
        public int FazendaId { get; set; }

        // Sincronização com o app offline (preenchidos sozinhos ao salvar)
        public Guid Uid { get; set; }
        public DateTime AtualizadoEm { get; set; }

        [Display(Name = "Animal")]
        [Range(1, int.MaxValue, ErrorMessage = "Selecione o animal.")]
        public int AnimalId { get; set; }

        public virtual Animal? Animal { get; set; }

        [Display(Name = "Data da pesagem")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:dd/MM/yyyy}", ApplyFormatInEditMode = false)]
        public DateTime Data { get; set; } = DateTime.Today;

        [Display(Name = "Peso (kg)")]
        [Range(0.01, 5000, ErrorMessage = "O peso deve estar entre {1} e {2} kg.")]
        public double PesoKg { get; set; }

        [Display(Name = "Observações")]
        [MaxLength(300, ErrorMessage = "Use no máximo {1} caracteres.")]
        [DisplayFormat(ConvertEmptyStringToNull = false)]
        public string Observacoes { get; set; } = string.Empty;

        public DateTime CriadoEm { get; set; } = DateTime.Now;
    }
}
