using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using SistemaGranja.Domain;
using SistemaGranja.Services;

namespace SistemaGranja.Tests.Servicos
{
    public class CampoTests
    {
        [Fact]
        public async Task Sincronizar_salva_pesagens_e_vacinas_sem_duplicar_e_recusa_dados_errados()
        {
            using var db = BancoDeTeste.Criar();
            var animal = BancoDeTeste.NovoAnimal(db, "C-01");
            var vacina = new TipoVacina { NomeVacina = "Raiva", DoencaAlvo = "Raiva", IntervaloReforcoDias = 365, DosagemPadraoRecomendada = "2 ml", ViaAdministracaoComum = "SC" };
            db.TiposVacina.Add(vacina);
            db.SaveChanges();
            var controller = new CampoController(db, new PesagemService(db), new VacinacaoService(db), NullLogger<CampoController>.Instance);

            var registros = new List<CampoController.RegistroDeCampo>
            {
                new() { IdLocal = "a", Tipo = "pesagem", AnimalId = animal.Id, Data = DateTime.Today, PesoKg = 412.5 },
                new() { IdLocal = "b", Tipo = "vacina", AnimalId = animal.Id, Data = DateTime.Today, TipoVacinaId = vacina.Id, Dose = "2 ml" },
                new() { IdLocal = "c", Tipo = "pesagem", AnimalId = animal.Id, Data = DateTime.Today, PesoKg = -3 },
                new() { IdLocal = "d", Tipo = "pesagem", AnimalId = 999, Data = DateTime.Today, PesoKg = 100 }
            };

            var resposta = (JsonResult)await controller.Sincronizar(registros);
            var resultados = ((IEnumerable<CampoController.ResultadoDoRegistro>)resposta.Value!).ToList();

            Assert.True(resultados.Single(r => r.IdLocal == "a").Ok);
            Assert.True(resultados.Single(r => r.IdLocal == "b").Ok);
            Assert.False(resultados.Single(r => r.IdLocal == "c").Ok);
            Assert.False(resultados.Single(r => r.IdLocal == "d").TentarDeNovo);
            Assert.Equal(412.5, db.Animais.Single().PesoAtual);
            Assert.Equal(DateTime.Today.AddDays(365), db.RegistrosVacinacao.Single().DataProximaDoseRecomendada);

            // O celular não recebeu a resposta e manda de novo: não duplica
            await controller.Sincronizar(registros.Take(2).ToList());
            Assert.Equal(1, db.Pesagens.Count());
            Assert.Equal(1, db.RegistrosVacinacao.Count());
        }
    }
}
