using Microsoft.EntityFrameworkCore;
using SistemaGranja.Domain;
using SistemaGranja.Services;

namespace SistemaGranja.Tests.Servicos
{
    // Fase 6, etapa 1: base para o app offline
    public class SincronizacaoBaseTests
    {
        [Fact]
        public async Task Registro_novo_ganha_Uid_e_data_de_alteracao()
        {
            using var db = BancoDeTeste.Criar();
            var antes = DateTime.UtcNow.AddSeconds(-1);
            var animal = BancoDeTeste.NovoAnimal(db, "U-01");

            Assert.NotEqual(Guid.Empty, animal.Uid);
            Assert.True(animal.AtualizadoEm >= antes);
        }

        [Fact]
        public async Task Uid_criado_no_app_e_mantido()
        {
            using var db = BancoDeTeste.Criar();
            var uid = Guid.NewGuid();
            db.Lotes.Add(new Lote { CodigoLote = "DO-APP", Uid = uid });
            await db.SaveChangesAsync();
            Assert.Equal(uid, (await db.Lotes.SingleAsync()).Uid);
        }

        [Fact]
        public async Task Editar_pelo_formulario_nao_apaga_o_Uid_e_atualiza_a_data()
        {
            using var db = BancoDeTeste.Criar();
            var animal = BancoDeTeste.NovoAnimal(db, "U-02");
            var uid = animal.Uid;
            var primeira = animal.AtualizadoEm;
            db.ChangeTracker.Clear();
            await Task.Delay(5);

            // O formulário de edição não envia o Uid (chega vazio)
            await new AnimalService(db).AtualizarAsync(new Animal { Id = animal.Id, TagIdentificacao = "U-02", Sexo = "Fêmea", PesoAtual = 10, StatusSaude = "Saudável" });

            db.ChangeTracker.Clear();
            var salvo = await db.Animais.SingleAsync();
            Assert.Equal(uid, salvo.Uid);
            Assert.True(salvo.AtualizadoEm > primeira);
        }

        [Fact]
        public async Task Excluir_deixa_aviso_para_o_app()
        {
            using var db = BancoDeTeste.Criar();
            var lote = new Lote { CodigoLote = "APAGAR" };
            db.Lotes.Add(lote);
            await db.SaveChangesAsync();

            db.Lotes.Remove(lote);
            await db.SaveChangesAsync();

            var aviso = await db.RegistrosExcluidos.SingleAsync();
            Assert.Equal("Lote", aviso.Entidade);
            Assert.Equal(lote.Uid, aviso.Uid);
            Assert.Equal(db.FazendaAtualId, aviso.FazendaId);
        }
    }
}
