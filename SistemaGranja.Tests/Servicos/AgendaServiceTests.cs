using SistemaGranja.Domain;
using SistemaGranja.Services;
using SistemaGranja.Web.Emails;

namespace SistemaGranja.Tests.Servicos
{
    public class AgendaServiceTests
    {
        private static AgendaService Criar(SistemaGranja.Data.AppDbContext db) =>
            new(db, new VacinacaoService(db), new EstoqueService(db), new PesagemService(db));

        [Fact]
        public async Task Junta_partos_diagnosticos_e_contas_em_ordem_de_data()
        {
            using var db = BancoDeTeste.Criar();
            var hoje = DateTime.Today;
            var vaca = BancoDeTeste.NovoAnimal(db, "VACA");
            db.Coberturas.AddRange(
                new Cobertura { FemeaId = vaca.Id, Data = hoje.AddDays(-40) },  // diagnóstico atrasado 10 dias
                new Cobertura { FemeaId = vaca.Id, Data = hoje.AddDays(-270), Diagnostico = ResultadoPrenhez.Prenhe, PartoPrevisto = hoje.AddDays(13) });
            var categoria = new CategoriaFinanceira { Nome = "Outros", Tipo = TipoLancamento.Despesa };
            db.CategoriasFinanceiras.Add(categoria);
            db.SaveChanges();
            db.LancamentosFinanceiros.Add(new LancamentoFinanceiro { Tipo = TipoLancamento.Despesa, Descricao = "Energia", Valor = 300, Data = hoje.AddDays(5), Pago = false, CategoriaId = categoria.Id });
            db.SaveChanges();

            var agenda = await Criar(db).ObterAsync(hoje, 30, incluirFinanceiro: true);

            Assert.Equal(new[] { TipoCompromisso.Diagnostico, TipoCompromisso.ContaAPagar, TipoCompromisso.Parto }, agenda.Select(a => a.Tipo));
            Assert.True(agenda[0].Atrasado(hoje));

            // Funcionário não vê o financeiro
            var semFinanceiro = await Criar(db).ObterAsync(hoje, 30, incluirFinanceiro: false);
            Assert.DoesNotContain(semFinanceiro, a => a.Financeiro);
        }

        [Fact]
        public async Task Vacina_atrasada_entra_com_o_link_ja_preenchido()
        {
            using var db = BancoDeTeste.Criar();
            var animal = BancoDeTeste.NovoAnimal(db, "B-9");
            var vacina = new TipoVacina { NomeVacina = "Aftosa", DoencaAlvo = "Febre aftosa", DosagemPadraoRecomendada = "5 ml", ViaAdministracaoComum = "IM" };
            db.TiposVacina.Add(vacina);
            db.SaveChanges();
            db.RegistrosVacinacao.Add(new RegistroVacinacao { AnimalId = animal.Id, TipoVacinaId = vacina.Id, DataVacinacao = DateTime.Today.AddDays(-200), DataProximaDoseRecomendada = DateTime.Today.AddDays(-20) });
            db.SaveChanges();

            var item = Assert.Single(await Criar(db).ObterAsync(DateTime.Today, 7, false));
            Assert.Equal(TipoCompromisso.Vacina, item.Tipo);
            Assert.Equal(animal.Id.ToString(), item.Rota()["animalId"]);
        }

        [Fact]
        public void Email_do_resumo_escapa_textos_e_conta_atrasados()
        {
            var hoje = DateTime.Today;
            var itens = new List<Compromisso>
            {
                new() { Data = hoje.AddDays(-2), Tipo = TipoCompromisso.ContaAPagar, Titulo = "<script>", Detalhe = "x", Valor = 10 },
                new() { Data = hoje, Tipo = TipoCompromisso.Parto, Titulo = "Parto", Detalhe = "y" }
            };

            var (assunto, html) = ModelosDeEmail.ResumoDiario("Fazenda Boa Vista", hoje, itens, "https://exemplo.com/Agenda");

            Assert.Equal("Fazenda Boa Vista: 2 tarefas para hoje (1 atrasada)", assunto);
            Assert.DoesNotContain("<script>", html);
            Assert.Contains("https://exemplo.com/Agenda", html);
        }
    }
}
