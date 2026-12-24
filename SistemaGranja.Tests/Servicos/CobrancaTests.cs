using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using SistemaGranja.Domain;
using SistemaGranja.Web.Cobranca;

namespace SistemaGranja.Tests.Servicos
{
    public class CobrancaTests
    {
        private static Fazenda Fazenda(SistemaGranja.Data.AppDbContext db) => db.Fazendas.Single(f => f.Id == db.FazendaAtualId);

        private static EventoAsaas Evento(string id, string tipo, string assinatura, string vencimento = "2027-01-10", decimal valor = 49.90m) => new()
        {
            Id = id, Event = tipo,
            Payment = new PagamentoAsaas { Id = "pay_" + id, Subscription = assinatura, Value = valor, DueDate = vencimento, Status = "RECEIVED", BillingType = "PIX" }
        };

        [Fact]
        public async Task Pagamento_recebido_ativa_o_plano_por_um_mes_com_tolerancia()
        {
            using var db = BancoDeTeste.Criar();
            var f = Fazenda(db); f.CobrancaAssinaturaId = "sub_1"; f.CobrancaPlano = TipoPlano.Fazenda; db.SaveChanges();
            var proc = new ProcessadorDeCobranca(db, NullLogger<ProcessadorDeCobranca>.Instance);

            Assert.Equal("plano ativo", await proc.ProcessarAsync(Evento("evt_1", "PAYMENT_RECEIVED", "sub_1"), new DateTime(2027, 1, 10)));

            f = Fazenda(db);
            Assert.Equal(TipoPlano.Fazenda, f.Plano);
            Assert.Equal(new DateTime(2027, 2, 10).AddDays(ProcessadorDeCobranca.DiasDeTolerancia), f.PlanoValidoAte);

            // O mesmo aviso de novo não muda nada
            Assert.Equal("repetido", await proc.ProcessarAsync(Evento("evt_1", "PAYMENT_RECEIVED", "sub_1"), new DateTime(2027, 1, 10)));
            Assert.Single(db.EventosDeCobranca);
        }

        [Fact]
        public async Task Estorno_encerra_e_cancelamento_mantem_o_periodo_pago()
        {
            using var db = BancoDeTeste.Criar();
            var f = Fazenda(db); f.CobrancaAssinaturaId = "sub_2"; f.CobrancaPlano = TipoPlano.Produtor; db.SaveChanges();
            var proc = new ProcessadorDeCobranca(db, NullLogger<ProcessadorDeCobranca>.Instance);
            var hoje = new DateTime(2027, 1, 12);

            await proc.ProcessarAsync(Evento("e1", "PAYMENT_CONFIRMED", "sub_2"), hoje);
            await proc.ProcessarAsync(new EventoAsaas { Id = "e2", Event = "SUBSCRIPTION_DELETED", Subscription = new AssinaturaAsaas { Id = "sub_2" } }, hoje);
            f = Fazenda(db);
            Assert.Null(f.CobrancaAssinaturaId);
            Assert.True(f.PlanoValidoAte > hoje);   // continua até o fim do período pago

            f.CobrancaAssinaturaId = "sub_2"; db.SaveChanges();
            Assert.Equal("plano encerrado", await proc.ProcessarAsync(Evento("e3", "PAYMENT_REFUNDED", "sub_2"), hoje));
            Assert.Equal(hoje.AddDays(-1), Fazenda(db).PlanoValidoAte);
        }

        [Fact]
        public async Task Aviso_de_assinatura_desconhecida_e_so_registrado()
        {
            using var db = BancoDeTeste.Criar();
            var proc = new ProcessadorDeCobranca(db, NullLogger<ProcessadorDeCobranca>.Instance);
            Assert.Equal("registrado", await proc.ProcessarAsync(Evento("x1", "PAYMENT_RECEIVED", "sub_de_outro"), DateTime.Today));
            Assert.Null(db.EventosDeCobranca.Single().FazendaId);
            Assert.Equal(TipoPlano.Gratis, Fazenda(db).Plano);
        }

        // Finge ser o Asaas: guarda os pedidos e responde como a API
        private sealed class AsaasDeMentira : HttpMessageHandler
        {
            public List<(string Metodo, string Caminho, string Corpo, string Chave)> Pedidos { get; } = new();
            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken c)
            {
                var corpo = r.Content == null ? "" : await r.Content.ReadAsStringAsync(c);
                var caminho = r.RequestUri!.AbsolutePath;
                Pedidos.Add((r.Method.Method, caminho, corpo, r.Headers.TryGetValues("access_token", out var v) ? v.First() : ""));
                string json = caminho.EndsWith("/customers") ? "{\"id\":\"cus_1\"}"
                    : caminho.EndsWith("/payments") ? "{\"data\":[{\"id\":\"pay_9\",\"value\":49.9,\"dueDate\":\"2027-01-10\",\"status\":\"PENDING\",\"invoiceUrl\":\"https://sandbox.asaas.com/i/abc\"}]}"
                    : caminho.Contains("/subscriptions") ? "{\"id\":\"sub_1\"}"
                    : "{\"id\":\"cus_1\"}";
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
            }
        }

        [Fact]
        public async Task Assinar_cria_cliente_e_assinatura_e_devolve_o_link_de_pagamento()
        {
            using var db = BancoDeTeste.Criar();
            var f = Fazenda(db); f.TesteGratisAte = DateTime.Today.AddDays(5); db.SaveChanges();
            var falso = new AsaasDeMentira();
            var config = Options.Create(new ConfiguracaoCobranca { ChaveApi = "chave-teste", TokenWebhook = "t" });
            var cliente = new ClienteAsaas(new HttpClient(falso), config, NullLogger<ClienteAsaas>.Instance);
            var servico = new ServicoDeAssinatura(db, cliente, config);

            var link = await servico.AssinarAsync(f.Id, TipoPlano.Produtor, "Maria da Silva", "529.982.247-25", "maria@exemplo.com");

            Assert.Equal("https://sandbox.asaas.com/i/abc", link);
            Assert.Equal(new[] { "/v3/customers", "/v3/subscriptions", "/v3/subscriptions/sub_1/payments" }, falso.Pedidos.Select(p => p.Caminho));
            Assert.All(falso.Pedidos, p => Assert.Equal("chave-teste", p.Chave));
            var assinatura = JsonDocument.Parse(falso.Pedidos[1].Corpo).RootElement;
            Assert.Equal("UNDEFINED", assinatura.GetProperty("billingType").GetString());
            Assert.Equal("MONTHLY", assinatura.GetProperty("cycle").GetString());
            Assert.Equal(49.90m, assinatura.GetProperty("value").GetDecimal());
            Assert.Equal(DateTime.Today.AddDays(5).ToString("yyyy-MM-dd"), assinatura.GetProperty("nextDueDate").GetString()); // vence no fim do teste
            Assert.Contains("52998224725", falso.Pedidos[0].Corpo);

            f = Fazenda(db);
            Assert.Equal("sub_1", f.CobrancaAssinaturaId);
            Assert.Equal(TipoPlano.Produtor, f.CobrancaPlano);

            // Trocar de plano atualiza a assinatura que já existe
            await servico.AssinarAsync(f.Id, TipoPlano.Fazenda, "Maria da Silva", "52998224725", "maria@exemplo.com");
            Assert.Contains(falso.Pedidos, p => p.Metodo == "POST" && p.Caminho == "/v3/subscriptions/sub_1");
            Assert.Equal(TipoPlano.Fazenda, Fazenda(db).CobrancaPlano);
        }

        [Fact]
        public async Task Webhook_recusa_token_errado()
        {
            using var db = BancoDeTeste.Criar();
            var controller = new WebhooksController(new ProcessadorDeCobranca(db, NullLogger<ProcessadorDeCobranca>.Instance),
                Options.Create(new ConfiguracaoCobranca { TokenWebhook = "senha-certa-com-mais-de-32-caracteres" }), NullLogger<WebhooksController>.Instance)
            {
                ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
            };
            controller.Request.Headers["asaas-access-token"] = "errada";
            Assert.IsType<UnauthorizedResult>(await controller.Asaas(Evento("w1", "PAYMENT_RECEIVED", "sub")));

            controller.Request.Headers["asaas-access-token"] = "senha-certa-com-mais-de-32-caracteres";
            Assert.IsType<OkObjectResult>(await controller.Asaas(Evento("w1", "PAYMENT_RECEIVED", "sub")));
        }

        [Theory]
        [InlineData("11.222.333/0001-81", true)]
        [InlineData("11222333000180", false)]
        [InlineData("529.982.247-25", true)]
        [InlineData("111.111.111-11", false)]
        public void Valida_cpf_e_cnpj(string documento, bool valido)
        {
            Assert.Equal(valido, Cnpj.CpfOuCnpjValido(documento));
        }
    }
}
