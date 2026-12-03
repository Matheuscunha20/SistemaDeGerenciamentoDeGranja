using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using SistemaGranja.Data;
using SistemaGranja.Domain;

namespace SistemaGranja.Services
{
    public enum TipoCompromisso
    {
        Vacina,
        Parto,
        Diagnostico,
        ContaAPagar,
        ContaAReceber,
        Estoque,
        VendaDeLote
    }

    // Um item da agenda: o que fazer, quando, e onde clicar para resolver
    public class Compromisso
    {
        public DateTime Data { get; init; }
        public TipoCompromisso Tipo { get; init; }
        public string Titulo { get; init; } = string.Empty;
        public string Detalhe { get; init; } = string.Empty;
        public string Controller { get; init; } = string.Empty;
        public string Action { get; init; } = "Index";
        public int? Id { get; init; }
        // Parâmetros extras do link (ex.: animal e vacina já escolhidos)
        public Dictionary<string, string> Parametros { get; init; } = new();

        public Dictionary<string, string> Rota()
        {
            var rota = new Dictionary<string, string>(Parametros);
            if (Id.HasValue) rota["id"] = Id.Value.ToString();
            return rota;
        }
        public decimal? Valor { get; init; }
        public bool Financeiro => Tipo is TipoCompromisso.ContaAPagar or TipoCompromisso.ContaAReceber;

        public bool Atrasado(DateTime hoje) => Data.Date < hoje.Date;

        public string NomeDoTipo => Tipo switch
        {
            TipoCompromisso.Vacina => "Vacina",
            TipoCompromisso.Parto => "Parto",
            TipoCompromisso.Diagnostico => "Diagnóstico",
            TipoCompromisso.ContaAPagar => "Pagar",
            TipoCompromisso.ContaAReceber => "Receber",
            TipoCompromisso.Estoque => "Estoque",
            _ => "Venda"
        };

        public string Cor => Tipo switch
        {
            TipoCompromisso.Vacina => "selo-info",
            TipoCompromisso.Parto or TipoCompromisso.Diagnostico => "selo-sucesso",
            TipoCompromisso.ContaAPagar => "selo-perigo",
            TipoCompromisso.ContaAReceber => "selo-sucesso",
            TipoCompromisso.Estoque => "selo-atencao",
            _ => "selo-neutro"
        };
    }

    public interface IAgendaService
    {
        // Compromissos atrasados e dos próximos "dias" dias. Sem financeiro para quem não pode ver.
        Task<List<Compromisso>> ObterAsync(DateTime hoje, int dias, bool incluirFinanceiro);
    }

    public class AgendaService : IAgendaService
    {
        // Dias depois da cobertura para fazer o diagnóstico de prenhez
        public const int DiasParaDiagnostico = 30;

        private readonly AppDbContext _context;
        private readonly IVacinacaoService _vacinacao;
        private readonly IEstoqueService _estoque;
        private readonly IPesagemService _pesagens;

        public AgendaService(AppDbContext context, IVacinacaoService vacinacao, IEstoqueService estoque, IPesagemService pesagens)
        {
            _context = context;
            _vacinacao = vacinacao;
            _estoque = estoque;
            _pesagens = pesagens;
        }

        public async Task<List<Compromisso>> ObterAsync(DateTime hoje, int dias, bool incluirFinanceiro)
        {
            hoje = hoje.Date;
            var limite = hoje.AddDays(dias);
            var itens = new List<Compromisso>();

            // Vacinas: próxima dose de cada animal + vacina
            foreach (var r in await _vacinacao.ObterProximasDosesAsync(dias))
            {
                itens.Add(new Compromisso
                {
                    Data = r.DataProximaDoseRecomendada!.Value.Date,
                    Tipo = TipoCompromisso.Vacina,
                    Titulo = $"{r.TipoVacina?.NomeVacina} · {r.Animal?.TagIdentificacao}",
                    Detalhe = $"Última dose em {r.DataVacinacao:dd/MM/yyyy}",
                    Controller = "Vacinacoes",
                    Action = "Create",
                    Parametros = new() { ["animalId"] = r.AnimalId.ToString(), ["tipoVacinaId"] = r.TipoVacinaId.ToString() }
                });
            }

            // Reprodução: partos previstos e diagnósticos a fazer
            var coberturas = await _context.Coberturas.AsNoTracking()
                .Include(c => c.Femea)
                .Where(c => c.DataParto == null && c.Diagnostico != ResultadoPrenhez.Vazia && c.Femea!.Ativo)
                .ToListAsync();
            foreach (var c in coberturas)
            {
                if (c.Diagnostico == ResultadoPrenhez.Pendente)
                {
                    var dataDiagnostico = c.Data.AddDays(DiasParaDiagnostico);
                    if (dataDiagnostico <= limite)
                        itens.Add(new Compromisso
                        {
                            Data = dataDiagnostico,
                            Tipo = TipoCompromisso.Diagnostico,
                            Titulo = $"Diagnóstico de prenhez · {c.Femea?.TagIdentificacao}",
                            Detalhe = $"Coberta em {c.Data:dd/MM/yyyy}",
                            Controller = "Reproducao"
                        });
                }
                if (c.PartoPrevisto.HasValue && c.PartoPrevisto.Value <= limite)
                    itens.Add(new Compromisso
                    {
                        Data = c.PartoPrevisto.Value,
                        Tipo = TipoCompromisso.Parto,
                        Titulo = $"Parto previsto · {c.Femea?.TagIdentificacao}",
                        Detalhe = c.Diagnostico == ResultadoPrenhez.Prenhe ? "Prenhez confirmada" : "Prenhez ainda não confirmada",
                        Controller = "Reproducao",
                        Action = "Parto",
                        Id = c.Id
                    });
            }

            // Lotes que chegam ao peso de venda
            var lotes = await _context.Lotes.AsNoTracking()
                .Where(l => l.Ativo && l.PesoAlvoKg != null)
                .Select(l => new { l.Id, l.CodigoLote })
                .ToListAsync();
            foreach (var lote in lotes)
            {
                var evolucao = await _pesagens.ObterEvolucaoDoLoteAsync(lote.Id, hoje);
                if (evolucao.PrevisaoDeVenda is DateTime previsao && previsao <= limite && evolucao.Animais > 0)
                    itens.Add(new Compromisso
                    {
                        Data = previsao < hoje ? hoje : previsao,
                        Tipo = TipoCompromisso.VendaDeLote,
                        Titulo = $"Lote {lote.CodigoLote} no peso de venda",
                        Detalhe = $"Peso médio {evolucao.PesoMedioKg:N0} kg de {evolucao.PesoAlvoKg:N0} kg",
                        Controller = "Lotes",
                        Action = "Details",
                        Id = lote.Id
                    });
            }

            // Estoque: zerado ou abaixo do mínimo entra hoje; acabando entra no dia previsto
            foreach (var s in await _estoque.ObterSaldosAsync())
            {
                DateTime? quando = s.Situacao != SituacaoEstoque.Normal ? hoje
                    : s.DiasRestantes is double d && d <= dias ? hoje.AddDays(Math.Floor(d)) : null;
                if (quando == null) continue;
                itens.Add(new Compromisso
                {
                    Data = quando.Value,
                    Tipo = TipoCompromisso.Estoque,
                    Titulo = s.Situacao == SituacaoEstoque.Zerado ? $"{s.Alimento.Nome} acabou" : $"Comprar {s.Alimento.Nome}",
                    Detalhe = $"Saldo: {s.Saldo:N1} {s.Alimento.UnidadeMedidaPadrao}" + (s.DiasRestantes is double r ? $" · dura cerca de {Math.Floor(r):N0} dias" : ""),
                    Controller = "Estoque",
                    Action = "Create",
                    Parametros = new() { ["tipoAlimentoId"] = s.Alimento.Id.ToString() }
                });
            }

            // Financeiro: contas em aberto até o limite (vencidas incluídas)
            if (incluirFinanceiro)
            {
                var contas = await _context.LancamentosFinanceiros.AsNoTracking()
                    .Where(l => !l.Pago && l.Data <= limite)
                    .ToListAsync();
                foreach (var l in contas)
                    itens.Add(new Compromisso
                    {
                        Data = l.Data.Date,
                        Tipo = l.Tipo == TipoLancamento.Despesa ? TipoCompromisso.ContaAPagar : TipoCompromisso.ContaAReceber,
                        Titulo = l.Descricao,
                        Detalhe = l.Tipo == TipoLancamento.Despesa ? "Conta a pagar" : "Conta a receber",
                        Valor = l.Valor,
                        Controller = "Financeiro",
                        Action = "Contas"
                    });
            }

            return itens.OrderBy(i => i.Data).ThenBy(i => i.Tipo).ThenBy(i => i.Titulo).ToList();
        }
    }
}
