using System;
using System.ComponentModel.DataAnnotations;

namespace SistemaGranja.Domain
{
    public enum AcaoAlteracao
    {
        Criou = 1,
        Alterou = 2,
        Excluiu = 3
    }

    // Histórico de alterações: quem mudou o quê e quando (gravado automaticamente ao salvar)
    public class RegistroAlteracao : IPertenceAFazenda
    {
        public long Id { get; set; }

        public int FazendaId { get; set; }

        public DateTime Data { get; set; } = DateTime.Now;

        [MaxLength(256)]
        public string Usuario { get; set; } = string.Empty;

        public AcaoAlteracao Acao { get; set; }

        // Nome amigável do tipo de registro (ex.: "Animal", "Lançamento financeiro")
        [MaxLength(60)]
        public string Entidade { get; set; } = string.Empty;

        [MaxLength(40)]
        public string EntidadeId { get; set; } = string.Empty;

        // Ex.: "B-01" ou "Lote ENGORDA"
        [MaxLength(150)]
        public string Registro { get; set; } = string.Empty;

        // Campos alterados: "Peso atual: 300 → 330; Galpão: 1 → 2"
        [MaxLength(1000)]
        public string Detalhes { get; set; } = string.Empty;

        public string AcaoTexto => Acao switch
        {
            AcaoAlteracao.Criou => "Cadastrou",
            AcaoAlteracao.Alterou => "Alterou",
            _ => "Excluiu"
        };
    }
}
