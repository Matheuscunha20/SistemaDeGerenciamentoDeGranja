using SistemaGranja.Domain;
using SistemaGranja.Services;

namespace SistemaGranja.Tests.Servicos
{
    public class IndicadoresServiceTests
    {
        [Fact]
        public async Task Calcula_custos_conversao_e_mortalidade_do_lote()
        {
            using var db = BancoDeTeste.Criar();
            var lote = new Lote { CodigoLote = "ENGORDA" };
            db.Lotes.Add(lote);
            db.SaveChanges();
            var a1 = BancoDeTeste.NovoAnimal(db, "A1", loteId: lote.Id);
            var a2 = BancoDeTeste.NovoAnimal(db, "A2", loteId: lote.Id);
            var morto = BancoDeTeste.NovoAnimal(db, "A3", loteId: lote.Id);
            morto.Ativo = false;
            morto.MotivoSaida = MotivoSaidaAnimal.Morte;
            var racao = BancoDeTeste.NovoAlimento(db, "Ração");

            // Compras: 1000 kg a R$ 2,00 e 1000 kg a R$ 3,00 -> custo médio R$ 2,50
            db.MovimentacoesEstoqueAlimento.AddRange(
                new MovimentacaoEstoqueAlimento { TipoAlimentoId = racao.Id, TipoMovimentacao = TipoMovimentacaoEstoque.EntradaCompra, Quantidade = 1000, PrecoUnitario = 2, UnidadeMedida = "Kg" },
                new MovimentacaoEstoqueAlimento { TipoAlimentoId = racao.Id, TipoMovimentacao = TipoMovimentacaoEstoque.EntradaCompra, Quantidade = 1000, PrecoUnitario = 3, UnidadeMedida = "Kg" },
                // Consumo do lote: 300 kg; consumo sem lote não conta
                new MovimentacaoEstoqueAlimento { TipoAlimentoId = racao.Id, TipoMovimentacao = TipoMovimentacaoEstoque.SaidaConsumo, Quantidade = 300, UnidadeMedida = "Kg", LoteId = lote.Id },
                new MovimentacaoEstoqueAlimento { TipoAlimentoId = racao.Id, TipoMovimentacao = TipoMovimentacaoEstoque.SaidaConsumo, Quantidade = 500, UnidadeMedida = "Kg" });

            // Ganho: 60 kg + 40 kg = 100 kg
            var hoje = DateTime.Today;
            db.Pesagens.AddRange(
                new Pesagem { AnimalId = a1.Id, Data = hoje.AddDays(-30), PesoKg = 200 },
                new Pesagem { AnimalId = a1.Id, Data = hoje, PesoKg = 260 },
                new Pesagem { AnimalId = a2.Id, Data = hoje.AddDays(-30), PesoKg = 210 },
                new Pesagem { AnimalId = a2.Id, Data = hoje, PesoKg = 250 });

            var categoria = new CategoriaFinanceira { Nome = "Medicamentos", Tipo = TipoLancamento.Despesa };
            db.CategoriasFinanceiras.Add(categoria);
            db.SaveChanges();
            db.LancamentosFinanceiros.Add(new LancamentoFinanceiro { Tipo = TipoLancamento.Despesa, Descricao = "Vermífugo", Valor = 150, CategoriaId = categoria.Id, LoteId = lote.Id });
            db.SaveChanges();

            var ind = await new IndicadoresService(db).ObterDoLoteAsync(lote.Id);

            Assert.Equal(300, ind.RacaoConsumidaKg);
            Assert.Equal(750m, ind.CustoDaRacao);       // 300 x 2,50
            Assert.Equal(150m, ind.DespesasLancadas);
            Assert.Equal(900m, ind.CustoTotal);
            Assert.Equal(100, ind.GanhoDePesoKg);
            Assert.Equal(3.0, ind.ConversaoAlimentar!.Value, 3);
            Assert.Equal(9m, ind.CustoPorKgProduzido);
            Assert.Equal(300m, ind.CustoPorAnimal);     // 900 / 3 animais
            Assert.Equal(1, ind.Mortes);
            Assert.Equal(1m / 3m, ind.Mortalidade);
        }

        [Theory]
        [InlineData("Kg", 1.0)]
        [InlineData("kg.", 1.0)]
        [InlineData("Tonelada", 1000.0)]
        [InlineData("g", 0.001)]
        public void Converte_unidades_para_kg(string unidade, double fator)
        {
            Assert.Equal(fator, IndicadoresService.FatorParaKg(unidade));
        }

        [Fact]
        public void Unidade_desconhecida_nao_converte()
        {
            Assert.Null(IndicadoresService.FatorParaKg("Saco"));
        }
    }
}
