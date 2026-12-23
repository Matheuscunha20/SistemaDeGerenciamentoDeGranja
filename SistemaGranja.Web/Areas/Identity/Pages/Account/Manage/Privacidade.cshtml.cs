using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SistemaGranja.Data;
using SistemaGranja.Domain;
using SistemaGranja.Web.Legal;

namespace SistemaGranja.Web.Areas.Identity.Pages.Account.Manage
{
    // Privacidade e dados (LGPD): documentos aceitos, baixar meus dados e excluir minha conta
    public class PrivacidadeModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _usuarios;
        private readonly SignInManager<ApplicationUser> _login;
        private readonly AppDbContext _db;
        private readonly ILogger<PrivacidadeModel> _logger;

        public PrivacidadeModel(UserManager<ApplicationUser> usuarios, SignInManager<ApplicationUser> login, AppDbContext db, ILogger<PrivacidadeModel> logger)
        {
            _usuarios = usuarios;
            _login = login;
            _db = db;
            _logger = logger;
        }

        public ApplicationUser Usuario { get; private set; } = null!;
        public string NomeFazenda { get; private set; } = string.Empty;
        public int OutrasPessoas { get; private set; }
        public bool EhDono => Usuario.Perfil == PerfilUsuario.Dono;

        [BindProperty] public string Senha { get; set; } = string.Empty;
        [BindProperty] public string Confirmacao { get; set; } = string.Empty;

        private async Task<bool> CarregarAsync()
        {
            var usuario = await _usuarios.GetUserAsync(User);
            if (usuario == null) return false;
            Usuario = usuario;
            if (usuario.FazendaId is int fazendaId)
            {
                NomeFazenda = (await _db.Fazendas.AsNoTracking().FirstOrDefaultAsync(f => f.Id == fazendaId))?.Nome ?? string.Empty;
                OutrasPessoas = await _db.Users.CountAsync(u => u.FazendaId == fazendaId && u.Id != usuario.Id);
            }
            return true;
        }

        public async Task<IActionResult> OnGetAsync()
        {
            if (!await CarregarAsync()) return Challenge();
            ViewData["PaginaAtiva"] = "Privacidade";
            return Page();
        }

        // Baixar meus dados: os dados pessoais da conta em JSON (portabilidade, art. 18 V)
        public async Task<IActionResult> OnPostBaixarAsync()
        {
            if (!await CarregarAsync()) return Challenge();
            var historico = await _db.RegistrosAlteracao.AsNoTracking()
                .Where(r => r.Usuario == Usuario.Email)
                .OrderByDescending(r => r.Data).Take(5000)
                .Select(r => new { r.Data, Acao = r.AcaoTexto, r.Entidade, r.Registro, r.Detalhes })
                .ToListAsync();

            var dados = new
            {
                geradoEm = DateTime.Now,
                conta = new
                {
                    email = Usuario.Email,
                    emailConfirmado = Usuario.EmailConfirmed,
                    telefone = Usuario.PhoneNumber,
                    perfil = Usuario.Perfil.NomeExibicao(),
                    fazenda = NomeFazenda,
                    termosAceitosEm = Usuario.AceiteTermosEm,
                    versaoDosTermos = Usuario.VersaoTermosAceita
                },
                alteracoesFeitasPorVoce = historico,
                observacao = "Os dados da fazenda (animais, financeiro etc.) pertencem à fazenda. O dono pode baixar tudo em Relatórios > Exportar todos os dados."
            };
            var json = JsonSerializer.Serialize(dados, new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
            return File(Encoding.UTF8.GetBytes(json), "application/json", $"agroarca-meus-dados-{DateTime.Today:yyyy-MM-dd}.json");
        }

        // Excluir minha conta: o dono apaga a fazenda inteira; as outras pessoas apagam só o próprio acesso
        public async Task<IActionResult> OnPostExcluirAsync()
        {
            if (!await CarregarAsync()) return Challenge();
            ViewData["PaginaAtiva"] = "Privacidade";

            if (string.IsNullOrEmpty(Senha) || !await _usuarios.CheckPasswordAsync(Usuario, Senha))
                ModelState.AddModelError(nameof(Senha), "Senha incorreta.");
            var esperado = EhDono ? NomeFazenda : "EXCLUIR";
            if (!string.Equals((Confirmacao ?? string.Empty).Trim(), esperado.Trim(), StringComparison.OrdinalIgnoreCase))
                ModelState.AddModelError(nameof(Confirmacao), EhDono ? "Digite o nome da fazenda exatamente como aparece." : "Digite EXCLUIR para confirmar.");
            if (!ModelState.IsValid) return Page();

            if (EhDono && Usuario.FazendaId is int fazendaId)
            {
                await ExclusaoDeFazenda.ApagarTudoAsync(_db, fazendaId);
                _logger.LogInformation("Fazenda {FazendaId} excluída pelo dono (LGPD).", fazendaId);
                TempData["Sucesso"] = "Sua conta, a fazenda e todos os dados dela foram excluídos. Obrigado por ter usado o AgroArca.";
            }
            else
            {
                var resultado = await _usuarios.DeleteAsync(Usuario);
                if (!resultado.Succeeded)
                {
                    ModelState.AddModelError(string.Empty, "Não foi possível excluir a conta agora. Tente de novo.");
                    return Page();
                }
                _logger.LogInformation("Usuário excluiu a própria conta (LGPD).");
                TempData["Sucesso"] = "Sua conta foi excluída. Os registros que você fez continuam com a fazenda, que é dona desses dados.";
            }

            await _login.SignOutAsync();
            return Redirect("/");
        }
    }
}
