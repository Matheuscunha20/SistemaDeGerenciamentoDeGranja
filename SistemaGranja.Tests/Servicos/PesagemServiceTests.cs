using SistemaGranja.Domain;
using SistemaGranja.Services;

namespace SistemaGranja.Tests.Servicos
{
    public class PesagemServiceTests
    {
        [Fact]
        public async Task Pesagem_mais_recente_vira_o_peso_atual()
        {
            using var db = BancoDeTeste.Criar();
            var animal = BancoDeTeste.NovoAnimal(db, "B-01");
            var servico = new PesagemService(db);

            await servico.RegistrarAsync(new Pesagem { AnimalId = animal.Id, Data = DateTime.Today.AddDays(-30), PesoKg = 300 });
            await servico.RegistrarAsync(new Pesagem { AnimalId = animal.Id, Data = DateTime.Today, PesoKg = 330 });
            // Pesagem antiga lançada depois não muda o peso atual
            await servico.RegistrarAsync(new Pesagem { AnimalId = animal.Id, Data = DateTime.Today.AddDays(-60), PesoKg = 270 });

            Assert.Equal(330, db.Animais.Single().PesoAtual);
            var evolucao = await servico.ObterEvolucaoDoAnimalAsync(animal.Id);
            Assert.Equal(3, evolucao.Pontos.Count);
            Assert.Equal(1.0, evolucao.Gmd!.Value, 3);        // 60 kg em 60 dias
            Assert.Equal(1.0, evolucao.GmdRecente!.Value, 3); // 30 kg em 30 dias
            Assert.Equal(60, evolucao.GanhoTotalKg);
        }

        [Fact]
        public async Task Excluir_pesagem_recalcula_o_peso_atual()
        {
            using var db = BancoDeTeste.Criar();
            var animal = BancoDeTeste.NovoAnimal(db, "B-02");
            var servico = new PesagemService(db);
            await servico.RegistrarAsync(new Pesagem { AnimalId = animal.Id, Data = DateTime.Today.AddDays(-10), PesoKg = 200 });
            await servico.RegistrarAsync(new Pesagem { AnimalId = animal.Id, Data = DateTime.Today, PesoKg = 215 });
            var ultima = db.Pesagens.Single(p => p.PesoKg == 215);

            var animalId = await servico.RemoverAsync(ultima.Id);

            Assert.Equal(animal.Id, animalId);
            Assert.Equal(200, db.Animais.Single().PesoAtual);
        }

        [Fact]
        public async Task Pesagem_do_lote_registra_so_animais_do_lote_e_preve_a_venda()
        {
            using var db = BancoDeTeste.Criar();
            var lote = new Lote { CodigoLote = "ENGORDA", PesoAlvoKg = 400 };
            db.Lotes.Add(lote);
            db.SaveChanges();
            var a1 = BancoDeTeste.NovoAnimal(db, "L-01", loteId: lote.Id);
            var a2 = BancoDeTeste.NovoAnimal(db, "L-02", loteId: lote.Id);
            var deFora = BancoDeTeste.NovoAnimal(db, "FORA");
            var servico = new PesagemService(db);

            var hoje = DateTime.Today;
            await servico.RegistrarDoLoteAsync(lote.Id, hoje.AddDays(-20), new Dictionary<int, double> { [a1.Id] = 300, [a2.Id] = 320 });
            var registradas = await servico.RegistrarDoLoteAsync(lote.Id, hoje,
                new Dictionary<int, double> { [a1.Id] = 320, [a2.Id] = 340, [deFora.Id] = 999 });

            Assert.Equal(2, registradas);
            Assert.Equal(0, db.Pesagens.Count(p => p.AnimalId == deFora.Id));

            var evolucao = await servico.ObterEvolucaoDoLoteAsync(lote.Id, hoje);
            Assert.Equal(330, evolucao.PesoMedioKg);
            Assert.Equal(1.0, evolucao.GmdMedio!.Value, 3);       // 20 kg em 20 dias
            Assert.Equal(70, evolucao.DiasParaOPesoDeVenda);     // faltam 70 kg a 1 kg/dia
            Assert.Equal(hoje.AddDays(70), evolucao.PrevisaoDeVenda);
            Assert.Equal(2, evolucao.PesoMedioPorData.Count);
            Assert.Equal(310, evolucao.PesoMedioPorData[0].PesoKg);
        }

        [Fact]
        public async Task Cadastro_e_edicao_do_animal_entram_no_historico()
        {
            using var db = BancoDeTeste.Criar();
            var servico = new AnimalService(db);
            var animal = new Animal { TagIdentificacao = "NOVO", Sexo = "Macho", PesoAtual = 180 };
            await servico.AdicionarAsync(animal);
            Assert.Equal(180, db.Pesagens.Single().PesoKg);

            db.ChangeTracker.Clear();
            var editado = new Animal { Id = animal.Id, TagIdentificacao = "NOVO", Sexo = "Macho", PesoAtual = 190 };
            await servico.AtualizarAsync(editado);
            Assert.Equal(2, db.Pesagens.Count());
        }

        [Fact]
        public void Previsao_sem_ganho_de_peso_nao_e_calculada()
        {
            Assert.Null(CalculoDePeso.DiasParaOPeso(300, 400, null));
            Assert.Null(CalculoDePeso.DiasParaOPeso(300, 400, -0.2));
            Assert.Equal(0, CalculoDePeso.DiasParaOPeso(410, 400, 0.5));
            Assert.Equal(100, CalculoDePeso.DiasParaOPeso(350, 400, 0.5));
        }
    }
}
