using System;
using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace SistemaGranja.Domain
{
    // Os números ficam gravados no banco: não altere os existentes.
    public enum TipoCobertura
    {
        [Display(Name = "Monta natural")] MontaNatural = 1,
        [Display(Name = "Inseminação artificial")] Inseminacao = 2
    }

    public enum ResultadoPrenhez
    {
        [Display(Name = "Aguardando diagnóstico")] Pendente = 0,
        [Display(Name = "Prenhe")] Prenhe = 1,
        [Display(Name = "Vazia")] Vazia = 2
    }

    public enum SituacaoReprodutiva
    {
        AguardandoDiagnostico,
        Prenhe,
        Vazia,
        Parida
    }

    public static class ReproducaoExtensions
    {
        public static string NomeExibicao<T>(this T valor) where T : struct, Enum
        {
            var campo = typeof(T).GetField(valor.ToString());
            return campo?.GetCustomAttribute<DisplayAttribute>()?.GetName() ?? valor.ToString();
        }

        public static string NomeExibicao(this SituacaoReprodutiva s) => s switch
        {
            SituacaoReprodutiva.AguardandoDiagnostico => "Aguardando diagnóstico",
            SituacaoReprodutiva.Prenhe => "Prenhe",
            SituacaoReprodutiva.Vazia => "Vazia",
            _ => "Parida"
        };

        public static string CorExibicao(this SituacaoReprodutiva s) => s switch
        {
            SituacaoReprodutiva.AguardandoDiagnostico => "bg-warning text-dark",
            SituacaoReprodutiva.Prenhe => "bg-success",
            SituacaoReprodutiva.Vazia => "bg-secondary",
            _ => "bg-primary"
        };
    }

    // Cobertura ou inseminação de uma fêmea, com diagnóstico de prenhez e parto
    public class Cobertura : ISincronizavel
    {
        public int Id { get; set; }

        // Fazenda dona do registro. Preenchida automaticamente ao salvar.
        public int FazendaId { get; set; }

        // Sincronização com o app offline (preenchidos sozinhos ao salvar)
        public Guid Uid { get; set; }
        public DateTime AtualizadoEm { get; set; }

        [Display(Name = "Fêmea")]
        [Range(1, int.MaxValue, ErrorMessage = "Selecione a fêmea.")]
        public int FemeaId { get; set; }
        public virtual Animal? Femea { get; set; }

        [Display(Name = "Reprodutor (macho)")]
        public int? MachoId { get; set; }
        public virtual Animal? Macho { get; set; }

        [Display(Name = "Tipo")]
        public TipoCobertura Tipo { get; set; } = TipoCobertura.MontaNatural;

        [Display(Name = "Data da cobertura")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:dd/MM/yyyy}", ApplyFormatInEditMode = false)]
        public DateTime Data { get; set; } = DateTime.Today;

        // Touro de fora / sêmen usado na inseminação
        [Display(Name = "Sêmen ou reprodutor de fora")]
        [MaxLength(120, ErrorMessage = "Use no máximo {1} caracteres.")]
        [DisplayFormat(ConvertEmptyStringToNull = false)]
        public string ReprodutorExterno { get; set; } = string.Empty;

        [Display(Name = "Diagnóstico")]
        public ResultadoPrenhez Diagnostico { get; set; } = ResultadoPrenhez.Pendente;

        [Display(Name = "Data do diagnóstico")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:dd/MM/yyyy}")]
        public DateTime? DataDiagnostico { get; set; }

        // Calculado pela gestação da espécie da fêmea
        [Display(Name = "Parto previsto")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:dd/MM/yyyy}")]
        public DateTime? PartoPrevisto { get; set; }

        [Display(Name = "Data do parto")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:dd/MM/yyyy}")]
        public DateTime? DataParto { get; set; }

        [Display(Name = "Nascidos vivos")]
        [Range(0, 50, ErrorMessage = "Informe um número entre {1} e {2}.")]
        public int? NascidosVivos { get; set; }

        [Display(Name = "Nascidos mortos")]
        [Range(0, 50, ErrorMessage = "Informe um número entre {1} e {2}.")]
        public int? NascidosMortos { get; set; }

        [Display(Name = "Observações")]
        [MaxLength(500, ErrorMessage = "Use no máximo {1} caracteres.")]
        [DisplayFormat(ConvertEmptyStringToNull = false)]
        public string Observacoes { get; set; } = string.Empty;

        public DateTime CriadoEm { get; set; } = DateTime.Now;

        public SituacaoReprodutiva Situacao =>
            DataParto.HasValue ? SituacaoReprodutiva.Parida :
            Diagnostico == ResultadoPrenhez.Prenhe ? SituacaoReprodutiva.Prenhe :
            Diagnostico == ResultadoPrenhez.Vazia ? SituacaoReprodutiva.Vazia :
            SituacaoReprodutiva.AguardandoDiagnostico;

        // Em andamento: ainda pode virar parto
        public bool EmAndamento => Situacao is SituacaoReprodutiva.AguardandoDiagnostico or SituacaoReprodutiva.Prenhe;
    }
}
