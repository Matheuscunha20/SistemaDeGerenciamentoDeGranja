using System.Security.Claims;

namespace SistemaGranja.Web.Identidade
{
    // Administrador do AgroArca (você, o dono do sistema): e-mails em Administracao:Emails,
    // separados por vírgula. No Render: variável Administracao__Emails.
    public static class AdministradorDoSistema
    {
        public static bool Eh(ClaimsPrincipal usuario, IConfiguration configuracao)
        {
            if (usuario.Identity?.IsAuthenticated != true) return false;
            var emails = (configuracao["Administracao:Emails"] ?? string.Empty)
                .Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries);
            return emails.Contains(usuario.Identity.Name ?? string.Empty, StringComparer.OrdinalIgnoreCase);
        }
    }
}
