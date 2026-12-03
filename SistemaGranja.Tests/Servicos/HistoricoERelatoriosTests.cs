using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using SistemaGranja.Data;
using SistemaGranja.Domain;
using SistemaGranja.Web.Relatorios;

namespace SistemaGranja.Tests.Servicos
{
    public class HistoricoERelatoriosTests
    {
        private sealed class UsuarioDeTeste : IFazendaAtual
        {
            public int? FazendaId { get; init; }
            public string? Usuario { get; init; }
        }

        private static AppDbContext ComUsuario(string banco, int fazendaId, string? usuario)
        {
            var opcoes = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(banco).Options;
            return new AppDbContext(opcoes, new UsuarioDeTeste { FazendaId = fazendaId, Usuario = usuario });
        }

        [Fact]
        public async Task Historico_registra_quem_criou_alterou_e_excluiu()
        {
            var banco = BancoDeTeste.NovoNomeDeBanco();
            int fazendaId;
            using (var inicial = BancoDeTeste.CriarParaFazenda(banco, "Fazenda A")) fazendaId = inicial.FazendaAtualId!.Value;

            int animalId;
            using (var db = ComUsuario(banco, fazendaId, "dono@fazenda.com"))
            {
                var animal = new Animal { TagIdentificacao = "B-01", Sexo = "Fêmea", PesoAtual = 300 };
                db.Animais.Add(animal);
                await db.SaveChangesAsync();
                animalId = animal.Id;
            }
            using (var db = ComUsuario(banco, fazendaId, "gerente@fazenda.com"))
            {
                var animal = await db.Animais.FirstAsync();
                animal.PesoAtual = 330;
                animal.StatusSaude = "Em observação";
                await db.SaveChangesAsync();
                db.Animais.Remove(animal);
                await db.SaveChangesAsync();
            }

            using var leitura = ComUsuario(banco, fazendaId, null);
            var registros = await leitura.RegistrosAlteracao.OrderBy(r => r.Id).ToListAsync();
            Assert.Equal(new[] { AcaoAlteracao.Criou, AcaoAlteracao.Alterou, AcaoAlteracao.Excluiu }, registros.Select(r => r.Acao));
            Assert.All(registros, r => Assert.Equal("B-01", r.Registro));
            Assert.Equal(animalId.ToString(), registros[0].EntidadeId);
            Assert.Equal("dono@fazenda.com", registros[0].Usuario);
            Assert.Equal("gerente@fazenda.com", registros[1].Usuario);
            Assert.Contains("Peso atual (kg): 300 → 330", registros[1].Detalhes);
            Assert.Contains("Estado de saúde: \"Saudável\" → \"Em observação\"", registros[1].Detalhes);
            Assert.Equal("Animal", registros[2].Entidade);
        }

        [Fact]
        public async Task Sem_usuario_logado_nao_grava_historico()
        {
            using var db = BancoDeTeste.Criar();
            BancoDeTeste.NovoAnimal(db, "SEM-USUARIO");
            Assert.Equal(0, await db.RegistrosAlteracao.CountAsync());
        }

        [Fact]
        public async Task Relatorios_geram_excel_com_uma_aba_por_assunto()
        {
            using var db = BancoDeTeste.Criar();
            var animal = BancoDeTeste.NovoAnimal(db, "B-77");
            db.Pesagens.Add(new Pesagem { AnimalId = animal.Id, Data = DateTime.Today, PesoKg = 250 });
            db.SaveChanges();
            var gerador = new GeradorDeRelatorios(db);

            var rebanho = await gerador.RebanhoAsync();
            Assert.Single(rebanho.Linhas);
            Assert.Equal("B-77", rebanho.Linhas[0][0]);

            var arquivo = await gerador.ExportarTudoAsync();
            using var pasta = new XLWorkbook(new MemoryStream(arquivo));
            Assert.Contains(pasta.Worksheets, a => a.Name == "Pesagens");
            Assert.Equal(250, pasta.Worksheet("Pesagens").Cell(2, 4).GetDouble());
            Assert.Equal(8, pasta.Worksheets.Count);
        }
    }
}
