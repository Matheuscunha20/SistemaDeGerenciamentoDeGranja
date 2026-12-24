using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace SistemaGranja.Domain
{
    // Espécie animal: Bovino, Suíno, Ave, Ovino, Caprino, Equino...
    public class Especie : ISincronizavel
    {
        public int Id { get; set; }

        // Fazenda dona do registro. Preenchida automaticamente ao salvar.
        public int FazendaId { get; set; }

        // Sincronização com o app offline (preenchidos sozinhos ao salvar)
        public Guid Uid { get; set; }
        public DateTime AtualizadoEm { get; set; }

        [Display(Name = "Espécie")]
        [Required(ErrorMessage = "Informe o nome da espécie.")]
        [MaxLength(100, ErrorMessage = "Use no máximo {1} caracteres.")]
        public string Nome { get; set; }

        // Usado para prever a data do parto (ex.: bovino 283, suíno 114, ovino e caprino 150)
        [Display(Name = "Dias de gestação")]
        [Range(1, 500, ErrorMessage = "Informe entre {1} e {2} dias.")]
        public int? DiasGestacao { get; set; }

        public virtual ICollection<Raca> Racas { get; set; }

        public Especie()
        {
            Nome = string.Empty;
            Racas = new HashSet<Raca>();
        }
    }
}
