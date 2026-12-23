using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using SistemaGranja.Data;
using SistemaGranja.Domain;
using SistemaGranja.Web.Legal;

namespace SistemaGranja.Tests.Servicos
{
    public class LgpdTests
    {
        private sealed class UsuarioDeTeste : IFazendaAtual
        {
            public int? FazendaId { get; init; }
            public string? Usuario { get; init; }
        }

        [Fact]
        public void Aceite_vale_so_para_a_versao_atual()
        {
            ClaimsPrincipal Com(string? versao) => new(new ClaimsIdentity(
                versao == null ? Array.Empty<Claim>() : new[] { new Claim(DocumentosLegais.ClaimVersaoAceita, versao) }, "teste"));

            Assert.True(DocumentosLegais.AceitouAVersaoAtual(Com(DocumentosLegais.VersaoAtual)));
            Assert.False(DocumentosLegais.AceitouAVersaoAtual(Com("2020-01-01")));
            Assert.False(DocumentosLegais.AceitouAVersaoAtual(Com(null)));
        }

        [Fact]
        public async Task Dono_logado_apaga_a_fazenda_sem_gravar_historico_dela()
        {
            var banco = BancoDeTeste.NovoNomeDeBanco();
            int fazendaId;
            using (var inicial = BancoDeTeste.CriarParaFazenda(banco, "Fazenda do Dono"))
            {
                fazendaId = inicial.FazendaAtualId!.Value;
                BancoDeTeste.NovoAnimal(inicial, "D-01");
            }

            var opcoes = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(banco).Options;
            using (var db = new AppDbContext(opcoes, new UsuarioDeTeste { FazendaId = fazendaId, Usuario = "dono@fazenda.com" }))
                await ExclusaoDeFazenda.ApagarTudoAsync(db, fazendaId);

            using var verificacao = new AppDbContext(opcoes, new UsuarioDeTeste { FazendaId = fazendaId });
            Assert.False(await verificacao.Fazendas.AnyAsync());
            Assert.Equal(0, await verificacao.RegistrosAlteracao.IgnoreQueryFilters().CountAsync());
            Assert.Equal(0, await verificacao.Animais.IgnoreQueryFilters().CountAsync());
        }

        [Fact]
        public void Dados_da_empresa_usam_o_padrao_quando_nao_configurados()
        {
            var config = new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build();
            var empresa = DadosDaEmpresa.De(config);
            Assert.Equal("AgroArca", empresa.Identificacao);
            Assert.Equal("pelos canais de atendimento do AgroArca", empresa.ContatoTexto);
        }
    }
}
