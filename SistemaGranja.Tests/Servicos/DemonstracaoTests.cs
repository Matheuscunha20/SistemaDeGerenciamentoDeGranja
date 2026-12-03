using Microsoft.EntityFrameworkCore;
using SistemaGranja.Data;
using SistemaGranja.Domain;
using SistemaGranja.Services;

namespace SistemaGranja.Tests.Servicos
{
    public class DemonstracaoTests
    {
        [Fact]
        public async Task Fazenda_de_demonstracao_vem_com_dados_que_aparecem_nas_telas()
        {
            using var db = BancoDeTeste.Criar();
            await SemeadorDeDados.SemearFazendaNovaAsync(db);
            await DadosDeDemonstracao.PreencherAsync(db, DateTime.Today);

            Assert.True(await db.Animais.CountAsync(a => a.Ativo) >= 30);
            Assert.True(await db.Pesagens.CountAsync() > 80);

            // Os dados alimentam os diferenciais: GMD, previsão de venda, indicadores, reprodução e agenda
            var lote = await db.Lotes.FirstAsync(l => l.CodigoLote == "ENGORDA-2026-A");
            var evolucao = await new PesagemService(db).ObterEvolucaoDoLoteAsync(lote.Id, DateTime.Today);
            Assert.True(evolucao.GmdMedio > 0.5);
            Assert.NotNull(evolucao.PrevisaoDeVenda);

            var indicadores = await new IndicadoresService(db).ObterDoLoteAsync(lote.Id);
            Assert.NotNull(indicadores.ConversaoAlimentar);
            Assert.Equal(1, indicadores.Mortes);

            var reproducao = await new ReproducaoService(db).ObterIndicadoresAsync(DateTime.Today.AddMonths(-12), DateTime.Today);
            Assert.Equal(3, reproducao.PrenhesAgora);

            var agenda = await new AgendaService(db, new VacinacaoService(db), new EstoqueService(db), new PesagemService(db)).ObterAsync(DateTime.Today, 30, true);
            Assert.Contains(agenda, c => c.Tipo == TipoCompromisso.Vacina && c.Atrasado(DateTime.Today));
            Assert.Contains(agenda, c => c.Tipo == TipoCompromisso.Parto);
            Assert.Contains(agenda, c => c.Tipo == TipoCompromisso.Diagnostico);
        }

        [Fact]
        public async Task Apagar_fazenda_remove_tudo_dela_e_nada_das_outras()
        {
            var banco = BancoDeTeste.NovoNomeDeBanco();
            using (var outra = BancoDeTeste.CriarParaFazenda(banco, "Cliente de verdade"))
                BancoDeTeste.NovoAnimal(outra, "NAO-APAGAR");

            int demoId;
            using (var db = BancoDeTeste.CriarParaFazenda(banco, "Fazenda Demonstração"))
            {
                demoId = db.FazendaAtualId!.Value;
                await SemeadorDeDados.SemearFazendaNovaAsync(db);
                await DadosDeDemonstracao.PreencherAsync(db, DateTime.Today);
                db.Users.Add(new ApplicationUser { UserName = "visitante@demo", Email = "visitante@demo", FazendaId = demoId });
                await db.SaveChangesAsync();
            }

            using (var db = BancoDeTeste.CriarParaFazenda(banco, "Fazenda Demonstração"))
                await ExclusaoDeFazenda.ApagarTudoAsync(db, demoId);

            using var verificacao = BancoDeTeste.CriarParaFazenda(banco, "Cliente de verdade");
            Assert.False(await verificacao.Fazendas.AnyAsync(f => f.Id == demoId));
            Assert.Equal(0, await verificacao.Animais.IgnoreQueryFilters().CountAsync(a => a.FazendaId == demoId));
            Assert.Equal(0, await verificacao.LancamentosFinanceiros.IgnoreQueryFilters().CountAsync(l => l.FazendaId == demoId));
            Assert.False(await verificacao.Users.AnyAsync(u => u.FazendaId == demoId));
            Assert.Equal("NAO-APAGAR", (await verificacao.Animais.SingleAsync()).TagIdentificacao);
        }

        [Fact]
        public void Cpf_dos_funcionarios_de_exemplo_e_valido()
        {
            var validador = new CpfAttribute();
            Assert.True(validador.IsValid(DadosDeDemonstracao.Cpf(1)));
            Assert.True(validador.IsValid(DadosDeDemonstracao.Cpf(2)));
        }
    }
}
