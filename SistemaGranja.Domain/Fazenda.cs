using System;
using System.ComponentModel.DataAnnotations;

namespace SistemaGranja.Domain
{
    // Cada cliente do AgroArca é uma fazenda. Todos os dados pertencem a uma fazenda.
    public class Fazenda
    {
        public int Id { get; set; }

        [Display(Name = "Nome da fazenda")]
        [Required(ErrorMessage = "Informe o nome da fazenda.")]
        [MaxLength(150, ErrorMessage = "Use no máximo {1} caracteres.")]
        public string Nome { get; set; }

        public DateTime DataCriacao { get; set; }

        // Resumo diário por e-mail (agenda do dia, atrasos) para o dono e os gerentes
        public bool ResumoDiarioAtivo { get; set; } = true;
        public DateTime? UltimoResumoEm { get; set; }

        // Fazenda de demonstração (botão "Ver demonstração"): apagada automaticamente depois de 24 horas
        public bool Demonstracao { get; set; }

        // Plano contratado e até quando está pago (a cobrança é ligada na próxima etapa)
        public TipoPlano Plano { get; set; } = TipoPlano.Gratis;
        public DateTime? PlanoValidoAte { get; set; }

        // Teste grátis: enquanto valer, a fazenda usa tudo do plano Produtor
        public DateTime? TesteGratisAte { get; set; }

        // Cobrança recorrente (Asaas): cliente, assinatura e o plano que ela paga
        public string? CobrancaClienteId { get; set; }
        public string? CobrancaAssinaturaId { get; set; }
        public TipoPlano? CobrancaPlano { get; set; }

        public Fazenda()
        {
            Nome = string.Empty;
            DataCriacao = DateTime.UtcNow;
        }
    }
}
