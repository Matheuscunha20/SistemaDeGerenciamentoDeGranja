using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SistemaGranja.Data;
using SistemaGranja.Domain;

namespace SistemaGranja.Web.Cobranca
{
    // Assinar, trocar de plano, pagar a fatura em aberto e cancelar
    public class ServicoDeAssinatura
    {
        private readonly AppDbContext _db;
        private readonly ClienteAsaas _asaas;
        private readonly ConfiguracaoCobranca _config;

        public ServicoDeAssinatura(AppDbContext db, ClienteAsaas asaas, IOptions<ConfiguracaoCobranca> config)
        {
            _db = db;
            _asaas = asaas;
            _config = config.Value;
        }

        public bool Ativa => _config.Ativa;
        public bool EhTeste => _config.EhTeste;

        // Cria (ou troca) a assinatura e devolve o link da página de pagamento
        public async Task<string?> AssinarAsync(int fazendaId, TipoPlano plano, string nome, string cpfCnpj, string email)
        {
            if (plano == TipoPlano.Gratis) throw new ErroDeCobranca("O plano Grátis não precisa de assinatura.");
            var definicao = CatalogoDePlanos.Obter(plano);
            var fazenda = await _db.Fazendas.FirstAsync(f => f.Id == fazendaId);
            var referencia = $"fazenda-{fazenda.Id}";
            var descricao = $"AgroArca - plano {definicao.Nome} ({fazenda.Nome})";

            fazenda.CobrancaClienteId = await _asaas.SalvarClienteAsync(fazenda.CobrancaClienteId, nome.Trim(), CpfAttribute.SomenteNumeros(cpfCnpj), email.Trim(), referencia);

            if (!string.IsNullOrEmpty(fazenda.CobrancaAssinaturaId))
            {
                await _asaas.AtualizarAssinaturaAsync(fazenda.CobrancaAssinaturaId, definicao.PrecoMensal, descricao);
                // Já pago e trocando de plano: o novo plano vale a partir de agora até a data paga
                if (fazenda.PlanoValidoAte >= DateTime.Today && fazenda.Plano != TipoPlano.Gratis) fazenda.Plano = plano;
            }
            else
            {
                // Primeira fatura: vence no fim do teste grátis (ou hoje, se o teste acabou)
                var vencimento = fazenda.TesteGratisAte is DateTime fim && fim.Date >= DateTime.Today ? fim.Date : DateTime.Today;
                fazenda.CobrancaAssinaturaId = await _asaas.CriarAssinaturaAsync(fazenda.CobrancaClienteId, definicao.PrecoMensal, descricao, referencia, vencimento);
            }
            fazenda.CobrancaPlano = plano;
            await _db.SaveChangesAsync();

            return (await _asaas.ObterFaturaEmAbertoAsync(fazenda.CobrancaAssinaturaId!))?.Link;
        }

        public async Task<FaturaEmAberto?> ObterFaturaEmAbertoAsync(int fazendaId)
        {
            var fazenda = await _db.Fazendas.AsNoTracking().FirstAsync(f => f.Id == fazendaId);
            return string.IsNullOrEmpty(fazenda.CobrancaAssinaturaId) || !_config.Ativa ? null
                : await _asaas.ObterFaturaEmAbertoAsync(fazenda.CobrancaAssinaturaId);
        }

        public async Task CancelarAsync(int fazendaId)
        {
            var fazenda = await _db.Fazendas.FirstAsync(f => f.Id == fazendaId);
            if (string.IsNullOrEmpty(fazenda.CobrancaAssinaturaId)) return;
            await _asaas.CancelarAssinaturaAsync(fazenda.CobrancaAssinaturaId);
            fazenda.CobrancaAssinaturaId = null;
            await _db.SaveChangesAsync();
        }

        public Task<List<EventoDeCobranca>> ObterPagamentosAsync(int fazendaId) =>
            _db.EventosDeCobranca.AsNoTracking()
                .Where(e => e.FazendaId == fazendaId && (e.Tipo == "PAYMENT_RECEIVED" || e.Tipo == "PAYMENT_CONFIRMED" || e.Tipo == "PAYMENT_REFUNDED"))
                .OrderByDescending(e => e.RecebidoEm)
                .Take(24)
                .ToListAsync();
    }
}
