using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SistemaGranja.Data;
using SistemaGranja.Domain;
using SistemaGranja.Services;

namespace SistemaGranja.Web.Emails
{
    // Envia, uma vez por dia (a partir das 6h), o resumo da agenda para o dono e os gerentes de cada fazenda.
    // Roda dentro do próprio sistema: no Render grátis, o "despertador" do GitHub mantém o sistema acordado.
    public class ResumoDiario : BackgroundService
    {
        private readonly IServiceScopeFactory _escopos;
        private readonly ILogger<ResumoDiario> _logger;
        private readonly ConfiguracaoEmail _config;

        public ResumoDiario(IServiceScopeFactory escopos, ILogger<ResumoDiario> logger, IOptions<ConfiguracaoEmail> config)
        {
            _escopos = escopos;
            _logger = logger;
            _config = config.Value;
        }

        protected override async Task ExecuteAsync(CancellationToken parar)
        {
            if (!_config.ResumoDiario) return;
            try { await Task.Delay(TimeSpan.FromMinutes(2), parar); } catch (TaskCanceledException) { return; }

            while (!parar.IsCancellationRequested)
            {
                var agora = DateTime.Now;
                if (agora.Hour is >= 6 and < 21)
                {
                    try { await EnviarPendentesAsync(agora.Date, parar); }
                    catch (Exception ex) { _logger.LogError(ex, "Erro ao enviar o resumo diário."); }
                }
                try { await Task.Delay(TimeSpan.FromMinutes(20), parar); } catch (TaskCanceledException) { return; }
            }
        }

        public async Task<int> EnviarPendentesAsync(DateTime hoje, CancellationToken parar = default)
        {
            List<int> fazendas;
            using (var escopo = _escopos.CreateScope())
            {
                var db = escopo.ServiceProvider.GetRequiredService<AppDbContext>();
                fazendas = await db.Fazendas
                    .Where(f => f.ResumoDiarioAtivo && !f.Demonstracao && (f.UltimoResumoEm == null || f.UltimoResumoEm < hoje))
                    .Select(f => f.Id)
                    .ToListAsync(parar);
            }

            var enviados = 0;
            foreach (var fazendaId in fazendas)
            {
                if (parar.IsCancellationRequested) break;
                using var escopo = _escopos.CreateScope();
                var db = escopo.ServiceProvider.GetRequiredService<AppDbContext>();
                db.DefinirFazenda(fazendaId);

                var fazenda = await db.Fazendas.FirstAsync(f => f.Id == fazendaId, parar);

                // Resumo por e-mail depende do plano
                var plano = await escopo.ServiceProvider.GetRequiredService<IPlanoService>().ObterSituacaoAsync(fazendaId);
                if (!plano.Tem(Recurso.ResumoDiarioPorEmail))
                {
                    fazenda.UltimoResumoEm = hoje;
                    await db.SaveChangesAsync(parar);
                    continue;
                }
                var agenda = await escopo.ServiceProvider.GetRequiredService<IAgendaService>().ObterAsync(hoje, 0, incluirFinanceiro: true);

                if (agenda.Count > 0)
                {
                    var agoraUtc = DateTimeOffset.UtcNow;
                    var destinatarios = await db.Users
                        .Where(u => u.FazendaId == fazendaId && u.EmailConfirmed
                                 && (u.Perfil == PerfilUsuario.Dono || u.Perfil == PerfilUsuario.Gerente)
                                 && (u.LockoutEnd == null || u.LockoutEnd < agoraUtc))
                        .Select(u => u.Email!)
                        .ToListAsync(parar);

                    if (destinatarios.Count > 0)
                    {
                        var link = EnderecoDoSite() is string site ? site + "/Agenda?dias=7" : null;
                        var (assunto, html) = ModelosDeEmail.ResumoDiario(fazenda.Nome, hoje, agenda, link);
                        var emails = escopo.ServiceProvider.GetRequiredService<IEmailSender>();
                        foreach (var email in destinatarios)
                            await emails.SendEmailAsync(email, assunto, html);
                        enviados++;
                    }
                }

                fazenda.UltimoResumoEm = hoje;
                await db.SaveChangesAsync(parar);
            }

            if (enviados > 0) _logger.LogInformation("Resumo diário enviado para {Quantidade} fazenda(s).", enviados);
            return enviados;
        }

        private string? EnderecoDoSite()
        {
            var site = !string.IsNullOrWhiteSpace(_config.EnderecoDoSite)
                ? _config.EnderecoDoSite
                : Environment.GetEnvironmentVariable("RENDER_EXTERNAL_URL");
            return string.IsNullOrWhiteSpace(site) ? null : site.TrimEnd('/');
        }
    }
}
