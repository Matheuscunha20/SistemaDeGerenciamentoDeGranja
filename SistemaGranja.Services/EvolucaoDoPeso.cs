using System;
using System.Collections.Generic;
using System.Linq;
using SistemaGranja.Domain;

namespace SistemaGranja.Services
{
    // Um ponto do gráfico de peso
    public record PontoDePeso(DateTime Data, double PesoKg);

    // Evolução do peso de um animal
    public class EvolucaoDoPeso
    {
        public List<PontoDePeso> Pontos { get; init; } = new();

        public PontoDePeso? Primeira => Pontos.FirstOrDefault();
        public PontoDePeso? Ultima => Pontos.LastOrDefault();

        public double? GanhoTotalKg => Pontos.Count >= 2 ? Ultima!.PesoKg - Primeira!.PesoKg : null;

        // GMD: ganho médio diário (kg/dia) entre a primeira e a última pesagem
        public double? Gmd => CalculoDePeso.Gmd(Primeira, Ultima);

        // GMD entre as duas últimas pesagens (mostra se o animal está ganhando bem agora)
        public double? GmdRecente => Pontos.Count >= 2 ? CalculoDePeso.Gmd(Pontos[^2], Pontos[^1]) : null;
    }

    // Evolução do peso de um lote
    public class EvolucaoDoLote
    {
        public int Animais { get; init; }
        public int AnimaisPesados { get; init; }
        public double PesoMedioKg { get; init; }
        public double PesoTotalKg { get; init; }

        // Média dos GMDs dos animais que têm pelo menos duas pesagens
        public double? GmdMedio { get; init; }

        public double? PesoAlvoKg { get; init; }

        // Quantos dias faltam para o peso médio chegar ao peso de venda, no ritmo atual
        public int? DiasParaOPesoDeVenda { get; init; }
        public DateTime? PrevisaoDeVenda { get; init; }
        public bool PesoDeVendaAtingido { get; init; }

        // Peso médio do lote em cada dia de pesagem (para o gráfico)
        public List<PontoDePeso> PesoMedioPorData { get; init; } = new();

        // GMD de cada animal (para destacar quem está ganhando pouco)
        public Dictionary<int, double?> GmdPorAnimal { get; init; } = new();
        public Dictionary<int, DateTime?> UltimaPesagemPorAnimal { get; init; } = new();
    }

    public static class CalculoDePeso
    {
        public static double? Gmd(PontoDePeso? de, PontoDePeso? ate)
        {
            if (de == null || ate == null) return null;
            var dias = (ate.Data.Date - de.Data.Date).TotalDays;
            if (dias < 1) return null;
            return (ate.PesoKg - de.PesoKg) / dias;
        }

        public static EvolucaoDoPeso Evolucao(IEnumerable<Pesagem> pesagens)
        {
            // Mais de uma pesagem no mesmo dia: vale a última registrada
            var pontos = pesagens
                .GroupBy(p => p.Data.Date)
                .Select(g => g.OrderBy(p => p.CriadoEm).ThenBy(p => p.Id).Last())
                .OrderBy(p => p.Data)
                .Select(p => new PontoDePeso(p.Data.Date, p.PesoKg))
                .ToList();
            return new EvolucaoDoPeso { Pontos = pontos };
        }

        public static int? DiasParaOPeso(double pesoAtual, double pesoAlvo, double? gmd)
        {
            if (pesoAtual >= pesoAlvo) return 0;
            if (gmd is not > 0) return null;
            return (int)Math.Ceiling((pesoAlvo - pesoAtual) / gmd.Value);
        }
    }
}
