using SistemaGranja.Domain;
using SistemaGranja.Services;

namespace SistemaGranja.Tests.Servicos
{
    public class ReproducaoServiceTests
    {
        private static (Animal femea, Animal macho) CriarCasal(SistemaGranja.Data.AppDbContext db, int? gestacao = 283)
        {
            var especie = new Especie { Nome = "Bovino", DiasGestacao = gestacao };
            var raca = new Raca { Nome = "Nelore", Especie = especie };
            db.Racas.Add(raca);
            db.SaveChanges();
            var femea = BancoDeTeste.NovoAnimal(db, "VACA-1");
            femea.RacaId = raca.Id;
            var macho = BancoDeTeste.NovoAnimal(db, "TOURO-1");
            macho.Sexo = "Macho";
            db.SaveChanges();
            return (femea, macho);
        }

        [Fact]
        public async Task Cobertura_calcula_o_parto_previsto_pela_gestacao_da_especie()
        {
            using var db = BancoDeTeste.Criar();
            var (femea, macho) = CriarCasal(db);
            var servico = new ReproducaoService(db);
            var data = DateTime.Today.AddDays(-10);

            var c = new Cobertura { FemeaId = femea.Id, MachoId = macho.Id, Data = data };
            Assert.Empty(await servico.ValidarAsync(c));
            await servico.SalvarAsync(c);

            Assert.Equal(data.AddDays(283), db.Coberturas.Single().PartoPrevisto);
        }

        [Fact]
        public async Task Valida_sexo_da_femea_e_do_reprodutor()
        {
            using var db = BancoDeTeste.Criar();
            var (femea, macho) = CriarCasal(db);
            var erros = await new ReproducaoService(db).ValidarAsync(new Cobertura { FemeaId = macho.Id, MachoId = femea.Id });
            Assert.Equal(2, erros.Count);
        }

        [Fact]
        public async Task Parto_cadastra_os_filhotes_com_mae_pai_e_peso()
        {
            using var db = BancoDeTeste.Criar();
            var (femea, macho) = CriarCasal(db);
            var servico = new ReproducaoService(db);
            var c = new Cobertura { FemeaId = femea.Id, MachoId = macho.Id, Data = DateTime.Today.AddDays(-280) };
            await servico.SalvarAsync(c);

            var resultado = await servico.RegistrarPartoAsync(c.Id, DateTime.Today, 1, 0,
                new[] { new FilhoteNovo { Tag = "BEZ-1", Sexo = "Fêmea", PesoKg = 32 } }, "parto normal");

            Assert.True(resultado.Sucesso);
            var filhote = db.Animais.Single(a => a.TagIdentificacao == "BEZ-1");
            Assert.Equal(femea.Id, filhote.MaeId);
            Assert.Equal(macho.Id, filhote.PaiId);
            Assert.Equal(femea.RacaId, filhote.RacaId);
            Assert.Equal(32, db.Pesagens.Single(p => p.AnimalId == filhote.Id).PesoKg);
            Assert.Equal(SituacaoReprodutiva.Parida, db.Coberturas.Single().Situacao);
        }

        [Fact]
        public async Task Parto_recusa_brinco_que_ja_existe()
        {
            using var db = BancoDeTeste.Criar();
            var (femea, _) = CriarCasal(db);
            var servico = new ReproducaoService(db);
            var c = new Cobertura { FemeaId = femea.Id, Data = DateTime.Today.AddDays(-280) };
            await servico.SalvarAsync(c);

            var resultado = await servico.RegistrarPartoAsync(c.Id, DateTime.Today, 1, 0,
                new[] { new FilhoteNovo { Tag = "TOURO-1", Sexo = "Macho" } }, null);

            Assert.False(resultado.Sucesso);
            Assert.Null(db.Coberturas.Single().DataParto);
        }

        [Fact]
        public async Task Indicadores_contam_prenhez_e_nascimentos()
        {
            using var db = BancoDeTeste.Criar();
            var (femea, _) = CriarCasal(db);
            var hoje = DateTime.Today;
            db.Coberturas.AddRange(
                new Cobertura { FemeaId = femea.Id, Data = hoje.AddDays(-60), Diagnostico = ResultadoPrenhez.Prenhe, PartoPrevisto = hoje.AddDays(20) },
                new Cobertura { FemeaId = femea.Id, Data = hoje.AddDays(-90), Diagnostico = ResultadoPrenhez.Vazia },
                new Cobertura { FemeaId = femea.Id, Data = hoje.AddDays(-10) },
                new Cobertura { FemeaId = femea.Id, Data = hoje.AddDays(-300), Diagnostico = ResultadoPrenhez.Prenhe, DataParto = hoje.AddDays(-20), NascidosVivos = 1, NascidosMortos = 1 });
            db.SaveChanges();

            var ind = await new ReproducaoService(db).ObterIndicadoresAsync(hoje.AddMonths(-12), hoje);

            Assert.Equal(3, ind.Diagnosticadas);
            Assert.Equal(2, ind.Prenhes);
            Assert.Equal(1, ind.AguardandoDiagnostico);
            Assert.Equal(1, ind.PartosProximos30Dias);
            Assert.Equal(1, ind.NascidosVivos);
            Assert.Equal(0.5m, ind.NatimortalidadeTaxa);
        }
    }
}
