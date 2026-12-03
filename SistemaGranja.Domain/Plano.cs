using System;
using System.Collections.Generic;
using System.Linq;

namespace SistemaGranja.Domain
{
    // Os números ficam gravados no banco: não altere os existentes.
    public enum TipoPlano
    {
        Gratis = 0,
        Produtor = 1,
        Fazenda = 2
    }

    // Recursos que dependem do plano (o restante do sistema vale para todos)
    public enum Recurso
    {
        Relatorios,
        HistoricoDeAlteracoes,
        ResumoDiarioPorEmail,
        IndicadoresDoLote
    }

    public class DefinicaoDePlano
    {
        public TipoPlano Tipo { get; init; }
        public string Nome { get; init; } = string.Empty;
        public string Resumo { get; init; } = string.Empty;
        public decimal PrecoMensal { get; init; }
        public int LimiteDeAnimais { get; init; }
        public int LimiteDeUsuarios { get; init; }
        public IReadOnlyCollection<Recurso> Recursos { get; init; } = Array.Empty<Recurso>();
        public bool Destaque { get; init; }

        public bool Tem(Recurso recurso) => Recursos.Contains(recurso);
    }

    // Catálogo dos planos: para mudar preço ou limite, altere só aqui
    public static class CatalogoDePlanos
    {
        public const int DiasDeTesteGratis = 14;

        private static readonly Recurso[] Todos = Enum.GetValues<Recurso>();

        public static readonly IReadOnlyList<DefinicaoDePlano> Planos = new[]
        {
            new DefinicaoDePlano
            {
                Tipo = TipoPlano.Gratis, Nome = "Grátis", PrecoMensal = 0m,
                Resumo = "Para começar a organizar uma criação pequena.",
                LimiteDeAnimais = 30, LimiteDeUsuarios = 1
            },
            new DefinicaoDePlano
            {
                Tipo = TipoPlano.Produtor, Nome = "Produtor", PrecoMensal = 49.90m, Destaque = true,
                Resumo = "Para o produtor que quer controle completo e a equipe junto.",
                LimiteDeAnimais = 300, LimiteDeUsuarios = 3, Recursos = Todos
            },
            new DefinicaoDePlano
            {
                Tipo = TipoPlano.Fazenda, Nome = "Fazenda", PrecoMensal = 129.90m,
                Resumo = "Para fazendas maiores, com vários lotes e equipe grande.",
                LimiteDeAnimais = 3000, LimiteDeUsuarios = 15, Recursos = Todos
            }
        };

        public static DefinicaoDePlano Obter(TipoPlano tipo) => Planos.First(p => p.Tipo == tipo);

        public static string NomeDoRecurso(Recurso recurso) => recurso switch
        {
            Recurso.Relatorios => "Relatórios em PDF e Excel",
            Recurso.HistoricoDeAlteracoes => "Histórico de alterações",
            Recurso.ResumoDiarioPorEmail => "Resumo diário por e-mail",
            Recurso.IndicadoresDoLote => "Indicadores do lote (custo por kg, conversão alimentar)",
            _ => recurso.ToString()
        };
    }
}
