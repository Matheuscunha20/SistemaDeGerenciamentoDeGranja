using SistemaGranja.Domain;
using SistemaGranja.Services;

namespace SistemaGranja.Tests.Servicos
{
    public class PlanoServiceTests
    {
        private static void AjustarFazenda(SistemaGranja.Data.AppDbContext db, Action<Fazenda> ajuste)
        {
            var fazenda = db.Fazendas.Single(f => f.Id == db.FazendaAtualId);
            ajuste(fazenda);
            db.SaveChanges();
        }

        [Fact]
        public async Task Teste_gratis_libera_o_plano_Produtor()
        {
            using var db = BancoDeTeste.Criar();
            AjustarFazenda(db, f => f.TesteGratisAte = DateTime.Today.AddDays(3));

            var s = await new PlanoService(db).ObterSituacaoAsync();

            Assert.Equal(TipoPlano.Produtor, s.Atual.Tipo);
            Assert.True(s.EmTeste);
            Assert.Equal(4, s.DiasDeTesteRestantes);
            Assert.True(s.Tem(Recurso.Relatorios));
        }

        [Fact]
        public async Task Teste_vencido_vira_Gratis_com_limite_de_animais()
        {
            using var db = BancoDeTeste.Criar();
            AjustarFazenda(db, f => f.TesteGratisAte = DateTime.Today.AddDays(-1));
            var limite = CatalogoDePlanos.Obter(TipoPlano.Gratis).LimiteDeAnimais;
            for (var i = 0; i < limite; i++) BancoDeTeste.NovoAnimal(db, $"A{i}");

            var s = await new PlanoService(db).ObterSituacaoAsync();

            Assert.Equal(TipoPlano.Gratis, s.Atual.Tipo);
            Assert.True(s.TesteTerminou);
            Assert.False(s.PodeAdicionarAnimais());
            Assert.False(s.Tem(Recurso.Relatorios));
            Assert.False(s.AcimaDoLimite);   // no limite, não acima
        }

        [Fact]
        public async Task Animais_que_sairam_nao_contam_no_limite()
        {
            using var db = BancoDeTeste.Criar();
            var vendido = BancoDeTeste.NovoAnimal(db, "VENDIDO");
            vendido.Ativo = false;
            db.SaveChanges();
            BancoDeTeste.NovoAnimal(db, "NO-REBANHO");

            Assert.Equal(1, (await new PlanoService(db).ObterSituacaoAsync()).AnimaisAtivos);
        }

        [Fact]
        public async Task Plano_pago_vale_ate_a_data_e_depois_volta_ao_Gratis()
        {
            using var db = BancoDeTeste.Criar();
            var servico = new PlanoService(db);
            await servico.DefinirPlanoAsync(db.FazendaAtualId!.Value, TipoPlano.Fazenda, DateTime.Today);
            Assert.Equal(TipoPlano.Fazenda, (await servico.ObterSituacaoAsync()).Atual.Tipo);

            await servico.DefinirPlanoAsync(db.FazendaAtualId!.Value, TipoPlano.Fazenda, DateTime.Today.AddDays(-1));
            Assert.Equal(TipoPlano.Gratis, (await servico.ObterSituacaoAsync()).Atual.Tipo);
        }

        [Fact]
        public async Task Convites_pendentes_contam_como_pessoas()
        {
            using var db = BancoDeTeste.Criar();
            db.Users.Add(new SistemaGranja.Data.ApplicationUser { UserName = "dono@x", Email = "dono@x", FazendaId = db.FazendaAtualId });
            db.Convites.Add(new Convite { Email = "peao@x", Perfil = PerfilUsuario.Funcionario, Token = "t1" });
            db.SaveChanges();

            var s = await new PlanoService(db).ObterSituacaoAsync();
            Assert.Equal(2, s.Usuarios);
            Assert.False(s.PodeAdicionarUsuario); // Grátis: só o dono
        }

        [Fact]
        public async Task Demonstracao_usa_o_plano_Fazenda()
        {
            using var db = BancoDeTeste.Criar();
            AjustarFazenda(db, f => f.Demonstracao = true);
            Assert.Equal(TipoPlano.Fazenda, (await new PlanoService(db).ObterSituacaoAsync()).Atual.Tipo);
        }
    }
}
