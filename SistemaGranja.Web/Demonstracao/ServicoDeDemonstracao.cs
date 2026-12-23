using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SistemaGranja.Data;
using SistemaGranja.Domain;

namespace SistemaGranja.Web.Demonstracao
{
    // Fazenda de demonstração: cada visitante ganha uma fazenda própria com dados de exemplo,
    // que pode mexer à vontade. Ela é apagada automaticamente depois de 24 horas.
    public class ServicoDeDemonstracao
    {
        public const string DominioDoEmail = "demonstracao.agroarca.local";
        public static readonly TimeSpan Duracao = TimeSpan.FromHours(24);
        public const int MaximoAoMesmoTempo = 200; // protege o banco grátis

        private readonly AppDbContext _db;
        private readonly UserManager<ApplicationUser> _usuarios;
        private readonly ILogger<ServicoDeDemonstracao> _logger;

        public ServicoDeDemonstracao(AppDbContext db, UserManager<ApplicationUser> usuarios, ILogger<ServicoDeDemonstracao> logger)
        {
            _db = db;
            _usuarios = usuarios;
            _logger = logger;
        }

        public static bool EhDemonstracao(ClaimsPrincipal usuario) =>
            usuario.Identity?.IsAuthenticated == true
            && (usuario.Identity.Name ?? string.Empty).EndsWith("@" + DominioDoEmail, StringComparison.OrdinalIgnoreCase);

        // Cria a fazenda e o usuário de demonstração. Null: limite de demonstrações atingido.
        public async Task<ApplicationUser?> CriarAsync()
        {
            if (await _db.Fazendas.CountAsync(f => f.Demonstracao) >= MaximoAoMesmoTempo)
                return null;

            await using var transacao = await _db.Database.BeginTransactionAsync();

            var fazenda = new Fazenda { Nome = "Fazenda Demonstração", Demonstracao = true, ResumoDiarioAtivo = false };
            _db.Fazendas.Add(fazenda);
            await _db.SaveChangesAsync();

            var email = $"visitante-{Guid.NewGuid():N}@{DominioDoEmail}";
            var usuario = new ApplicationUser
            {
                UserName = email, Email = email, EmailConfirmed = true, FazendaId = fazenda.Id, Perfil = PerfilUsuario.Dono,
                AceiteTermosEm = DateTime.UtcNow, VersaoTermosAceita = Legal.DocumentosLegais.VersaoAtual
            };
            var senha = Convert.ToBase64String(RandomNumberGenerator.GetBytes(24)) + "aA1!";
            var resultado = await _usuarios.CreateAsync(usuario, senha);
            if (!resultado.Succeeded)
                throw new InvalidOperationException("Não foi possível criar o usuário da demonstração: " + string.Join("; ", resultado.Errors.Select(e => e.Description)));

            _db.DefinirFazenda(fazenda.Id);
            await SemeadorDeDados.SemearFazendaNovaAsync(_db);
            await DadosDeDemonstracao.PreencherAsync(_db, DateTime.Today);

            await transacao.CommitAsync();
            _logger.LogInformation("Fazenda de demonstração {Id} criada.", fazenda.Id);
            return usuario;
        }
    }

    // Apaga, de hora em hora, as fazendas de demonstração com mais de 24 horas
    public class LimpezaDeDemonstracoes : BackgroundService
    {
        private readonly IServiceScopeFactory _escopos;
        private readonly ILogger<LimpezaDeDemonstracoes> _logger;

        public LimpezaDeDemonstracoes(IServiceScopeFactory escopos, ILogger<LimpezaDeDemonstracoes> logger)
        {
            _escopos = escopos;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken parar)
        {
            try { await Task.Delay(TimeSpan.FromMinutes(3), parar); } catch (TaskCanceledException) { return; }
            while (!parar.IsCancellationRequested)
            {
                try { await LimparAsync(DateTime.UtcNow - ServicoDeDemonstracao.Duracao); }
                catch (Exception ex) { _logger.LogError(ex, "Erro ao apagar fazendas de demonstração antigas."); }
                try { await Task.Delay(TimeSpan.FromHours(1), parar); } catch (TaskCanceledException) { return; }
            }
        }

        public async Task<int> LimparAsync(DateTime criadasAntesDeUtc)
        {
            List<int> antigas;
            using (var escopo = _escopos.CreateScope())
            {
                var db = escopo.ServiceProvider.GetRequiredService<AppDbContext>();
                antigas = await db.Fazendas.Where(f => f.Demonstracao && f.DataCriacao < criadasAntesDeUtc).Select(f => f.Id).ToListAsync();
            }
            foreach (var id in antigas)
            {
                using var escopo = _escopos.CreateScope();
                await ExclusaoDeFazenda.ApagarTudoAsync(escopo.ServiceProvider.GetRequiredService<AppDbContext>(), id);
            }
            if (antigas.Count > 0) _logger.LogInformation("{Quantidade} fazenda(s) de demonstração apagada(s).", antigas.Count);
            return antigas.Count;
        }
    }
}
