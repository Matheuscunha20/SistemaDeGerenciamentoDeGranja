using System.Security.Claims;

namespace SistemaGranja.Web.Legal
{
    // Termos de Uso e Política de Privacidade (LGPD).
    // Ao mudar o texto de algum deles de forma importante, mude a VersaoAtual:
    // todo mundo precisa aceitar de novo no próximo acesso.
    public static class DocumentosLegais
    {
        public const string VersaoAtual = "2026-12-23";
        public static readonly DateTime VigenteDesde = new(2026, 12, 23);

        // Guardado no login para não consultar o banco a cada página
        public const string ClaimVersaoAceita = "agroarca:termos";

        public static bool AceitouAVersaoAtual(ClaimsPrincipal usuario) =>
            usuario.FindFirst(ClaimVersaoAceita)?.Value == VersaoAtual;
    }

    // Quem é o responsável pelo AgroArca (aparece nos documentos). Configure em:
    // Empresa__Nome, Empresa__Documento (CPF ou CNPJ), Empresa__Cidade e Contato__Email
    public class DadosDaEmpresa
    {
        public string Nome { get; init; } = "AgroArca";
        public string Documento { get; init; } = string.Empty;
        public string Cidade { get; init; } = string.Empty;
        public string Email { get; init; } = string.Empty;

        public static DadosDaEmpresa De(IConfiguration c) => new()
        {
            Nome = string.IsNullOrWhiteSpace(c["Empresa:Nome"]) ? "AgroArca" : c["Empresa:Nome"]!,
            Documento = c["Empresa:Documento"] ?? string.Empty,
            Cidade = c["Empresa:Cidade"] ?? string.Empty,
            Email = c["Contato:Email"] ?? string.Empty
        };

        public string Identificacao => string.IsNullOrWhiteSpace(Documento) ? Nome : $"{Nome} (inscrição {Documento})";
        public string ContatoTexto => string.IsNullOrWhiteSpace(Email) ? "pelos canais de atendimento do AgroArca" : Email;
    }
}
