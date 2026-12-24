using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using SistemaGranja.Data;
using SistemaGranja.Domain;

namespace SistemaGranja.Services
{
    // Situação do plano da fazenda: qual vale hoje, limites e quanto já foi usado
    public class SituacaoDoPlano
    {
        public DefinicaoDePlano Atual { get; init; } = CatalogoDePlanos.Obter(TipoPlano.Gratis);
        public TipoPlano Contratado { get; init; }
        public DateTime? ValidoAte { get; init; }
        public bool EmTeste { get; init; }
        public DateTime? TesteAte { get; init; }
        public int DiasDeTesteRestantes { get; init; }
        public bool TesteTerminou { get; init; }   // já teve teste e ele acabou
        public bool Demonstracao { get; init; }
        public int AnimaisAtivos { get; init; }
        public int Usuarios { get; init; }          // pessoas com acesso + convites pendentes
        public bool TemAssinatura { get; init; }     // assinatura recorrente ativa na plataforma de pagamento
        public TipoPlano? PlanoAssinado { get; init; }

        public int VagasDeAnimais => Math.Max(0, Atual.LimiteDeAnimais - AnimaisAtivos);
        public bool PodeAdicionarAnimais(int quantidade = 1) => AnimaisAtivos + quantidade <= Atual.LimiteDeAnimais;
        public bool PodeAdicionarUsuario => Usuarios < Atual.LimiteDeUsuarios;
        public bool AcimaDoLimite => AnimaisAtivos > Atual.LimiteDeAnimais || Usuarios > Atual.LimiteDeUsuarios;
        public bool Tem(Recurso recurso) => Atual.Tem(recurso);

        public string MensagemLimiteDeAnimais =>
            $"Seu plano {Atual.Nome} permite até {Atual.LimiteDeAnimais} animais no rebanho e você já tem {AnimaisAtivos}. " +
            "Para cadastrar mais, veja os planos em Meu plano.";
    }

    public interface IPlanoService
    {
        Task<SituacaoDoPlano> ObterSituacaoAsync();
        Task<SituacaoDoPlano> ObterSituacaoAsync(int fazendaId);
        // Só para o administrador do sistema (ou a cobrança, na próxima etapa)
        Task DefinirPlanoAsync(int fazendaId, TipoPlano plano, DateTime? validoAte);
    }

    public class PlanoService : IPlanoService
    {
        private readonly AppDbContext _db;

        public PlanoService(AppDbContext db)
        {
            _db = db;
        }

        public Task<SituacaoDoPlano> ObterSituacaoAsync() =>
            _db.FazendaAtualId is int id ? ObterSituacaoAsync(id) : Task.FromResult(new SituacaoDoPlano());

        public async Task<SituacaoDoPlano> ObterSituacaoAsync(int fazendaId)
        {
            var fazenda = await _db.Fazendas.AsNoTracking().FirstOrDefaultAsync(f => f.Id == fazendaId);
            if (fazenda == null) return new SituacaoDoPlano();

            var hoje = DateTime.Today;
            var pago = fazenda.PlanoValidoAte.HasValue && fazenda.PlanoValidoAte.Value.Date >= hoje && fazenda.Plano != TipoPlano.Gratis;
            var emTeste = !pago && fazenda.TesteGratisAte.HasValue && fazenda.TesteGratisAte.Value.Date >= hoje;
            var tipo = fazenda.Demonstracao ? TipoPlano.Fazenda
                     : pago ? fazenda.Plano
                     : emTeste ? TipoPlano.Produtor
                     : TipoPlano.Gratis;

            var agoraUtc = DateTimeOffset.UtcNow;
            var usuarios = await _db.Users.CountAsync(u => u.FazendaId == fazendaId && (u.LockoutEnd == null || u.LockoutEnd < agoraUtc));
            var convitesPendentes = await _db.Convites.IgnoreQueryFilters()
                .CountAsync(c => c.FazendaId == fazendaId && c.AceitoEm == null && c.ExpiraEm > DateTime.UtcNow);
            var animais = await _db.Animais.IgnoreQueryFilters().CountAsync(a => a.FazendaId == fazendaId && a.Ativo);

            return new SituacaoDoPlano
            {
                Atual = CatalogoDePlanos.Obter(tipo),
                Contratado = fazenda.Plano,
                ValidoAte = fazenda.PlanoValidoAte,
                EmTeste = emTeste,
                TesteAte = fazenda.TesteGratisAte,
                DiasDeTesteRestantes = emTeste ? (fazenda.TesteGratisAte!.Value.Date - hoje).Days + 1 : 0,
                TesteTerminou = !pago && fazenda.TesteGratisAte.HasValue && !emTeste,
                Demonstracao = fazenda.Demonstracao,
                AnimaisAtivos = animais,
                TemAssinatura = !string.IsNullOrEmpty(fazenda.CobrancaAssinaturaId),
                PlanoAssinado = fazenda.CobrancaPlano,
                Usuarios = usuarios + convitesPendentes
            };
        }

        public async Task DefinirPlanoAsync(int fazendaId, TipoPlano plano, DateTime? validoAte)
        {
            var fazenda = await _db.Fazendas.FirstAsync(f => f.Id == fazendaId);
            fazenda.Plano = plano;
            fazenda.PlanoValidoAte = validoAte?.Date;
            await _db.SaveChangesAsync();
        }
    }
}
