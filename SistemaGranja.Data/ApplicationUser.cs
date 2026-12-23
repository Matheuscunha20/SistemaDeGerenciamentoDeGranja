using Microsoft.AspNetCore.Identity;
using SistemaGranja.Domain;

namespace SistemaGranja.Data
{
    public class ApplicationUser : IdentityUser
    {
        // Fazenda à qual o usuário pertence
        public int? FazendaId { get; set; }

        // O que o usuário pode fazer dentro da fazenda
        public PerfilUsuario Perfil { get; set; } = PerfilUsuario.Dono;

        // LGPD: quando a pessoa aceitou os Termos de Uso e a Política de Privacidade, e qual versão
        public DateTime? AceiteTermosEm { get; set; }

        [System.ComponentModel.DataAnnotations.MaxLength(20)]
        public string? VersaoTermosAceita { get; set; }
    }
}
