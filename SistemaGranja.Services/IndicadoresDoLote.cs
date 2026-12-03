using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using SistemaGranja.Data;
using SistemaGranja.Domain;

namespace SistemaGranja.Services
{
    // Indicadores de desempenho do lote: transformam os registros em decisão
    public class IndicadoresDoLote
    {
        public int TotalDeAnimais { get; init; }   // no lote + que já saíram
        public int Mortes { get; init; }
        public decimal? Mortalidade => TotalDeAnimais > 0 ? (decimal)Mortes / TotalDeAnimais : null;

        public double RacaoConsumidaKg { get; init; }
        public bool TemConsumoForaDeKg { get; init; }  // saídas em outra unidade (saco, litro...) ficam fora do kg
        public decimal CustoDaRacao { get; init; }     // consumo x custo médio de compra de cada alimento
        public decimal DespesasLancadas { get; init; }  // despesas do financeiro ligadas ao lote
        public decimal CustoTotal => CustoDaRacao + DespesasLancadas;

        public double GanhoDePesoKg { get; init; }      // soma do que cada animal ganhou entre a 1ª e a última pesagem

        public decimal? CustoPorAnimal => TotalDeAnimais > 0 ? Math.Round(CustoTotal / TotalDeAnimais, 2) : null;
        public decimal? CustoPorKgProduzido => GanhoDePesoKg > 0 ? Math.Round(CustoTotal / (decimal)GanhoDePesoKg, 2) : null;

        // Conversão alimentar: kg de ração para cada kg de peso ganho (quanto menor, melhor)
        public double? ConversaoAlimentar => GanhoDePesoKg > 0 && RacaoConsumidaKg > 0 ? RacaoConsumidaKg / GanhoDePesoKg : null;

        public List<ConsumoPorAlimento> ConsumoPorAlimento { get; init; } = new();
    }

    public record ConsumoPorAlimento(string Alimento, double Quantidade, string Unidade, decimal Custo);

    public interface IIndicadoresService
    {
        Task<IndicadoresDoLote> ObterDoLoteAsync(int loteId);
    }

    public class IndicadoresService : IIndicadoresService
    {
        private readonly AppDbContext _context;

        public IndicadoresService(AppDbContext context)
        {
            _context = context;
        }

        // Fator para converter a unidade do alimento em kg (null: não dá para converter)
        public static double? FatorParaKg(string? unidade)
        {
            var u = (unidade ?? string.Empty).Trim().ToLowerInvariant().TrimEnd('.');
            return u switch
            {
                "kg" or "kgs" or "quilo" or "quilos" or "quilograma" or "quilogramas" => 1,
                "g" or "grama" or "gramas" => 0.001,
                "t" or "ton" or "tonelada" or "toneladas" => 1000,
                _ => null
            };
        }

        public async Task<IndicadoresDoLote> ObterDoLoteAsync(int loteId)
        {
            var animais = await _context.Animais.AsNoTracking()
                .Where(a => a.LoteId == loteId)
                .Select(a => new { a.Id, a.Ativo, a.MotivoSaida })
                .ToListAsync();
            var ids = animais.Select(a => a.Id).ToList();

            // Consumo do lote
            var consumos = await _context.MovimentacoesEstoqueAlimento.AsNoTracking()
                .Where(m => m.LoteId == loteId && m.TipoMovimentacao == TipoMovimentacaoEstoque.SaidaConsumo)
                .Include(m => m.TipoAlimento)
                .ToListAsync();

            // Custo médio de compra de cada alimento consumido
            var alimentoIds = consumos.Select(c => c.TipoAlimentoId).Distinct().ToList();
            var compras = await _context.MovimentacoesEstoqueAlimento.AsNoTracking()
                .Where(m => alimentoIds.Contains(m.TipoAlimentoId)
                         && m.TipoMovimentacao == TipoMovimentacaoEstoque.EntradaCompra
                         && m.PrecoUnitario > 0)
                .Select(m => new { m.TipoAlimentoId, m.Quantidade, m.PrecoUnitario })
                .ToListAsync();
            var custoMedio = compras.GroupBy(c => c.TipoAlimentoId).ToDictionary(
                g => g.Key,
                g => g.Sum(c => c.Quantidade) > 0
                    ? g.Sum(c => c.PrecoUnitario * (decimal)c.Quantidade) / (decimal)g.Sum(c => c.Quantidade)
                    : 0m);

            var porAlimento = consumos
                .GroupBy(c => new { c.TipoAlimentoId, Nome = c.TipoAlimento?.Nome ?? "Alimento", c.UnidadeMedida })
                .Select(g =>
                {
                    var qtd = g.Sum(c => c.Quantidade);
                    custoMedio.TryGetValue(g.Key.TipoAlimentoId, out var preco);
                    return new { g.Key.Nome, g.Key.UnidadeMedida, Quantidade = qtd, Custo = Math.Round(preco * (decimal)qtd, 2) };
                })
                .OrderByDescending(x => x.Custo)
                .ToList();

            double racaoKg = 0;
            var foraDeKg = false;
            foreach (var item in porAlimento)
            {
                var fator = FatorParaKg(item.UnidadeMedida);
                if (fator.HasValue) racaoKg += item.Quantidade * fator.Value;
                else foraDeKg = true;
            }

            // Despesas do financeiro ligadas ao lote
            var despesas = await _context.LancamentosFinanceiros.AsNoTracking()
                .Where(l => l.LoteId == loteId && l.Tipo == TipoLancamento.Despesa)
                .SumAsync(l => (decimal?)l.Valor) ?? 0m;

            // Ganho de peso de cada animal que passou pelo lote
            var pesagens = await _context.Pesagens.AsNoTracking()
                .Where(p => ids.Contains(p.AnimalId))
                .ToListAsync();
            var ganho = pesagens.GroupBy(p => p.AnimalId)
                .Select(g => CalculoDePeso.Evolucao(g).GanhoTotalKg ?? 0)
                .Where(g => g > 0)
                .Sum();

            return new IndicadoresDoLote
            {
                TotalDeAnimais = animais.Count,
                Mortes = animais.Count(a => !a.Ativo && a.MotivoSaida == MotivoSaidaAnimal.Morte),
                RacaoConsumidaKg = racaoKg,
                TemConsumoForaDeKg = foraDeKg,
                CustoDaRacao = porAlimento.Sum(x => x.Custo),
                DespesasLancadas = despesas,
                GanhoDePesoKg = ganho,
                ConsumoPorAlimento = porAlimento.Select(x => new ConsumoPorAlimento(x.Nome, x.Quantidade, x.UnidadeMedida, x.Custo)).ToList()
            };
        }
    }
}
