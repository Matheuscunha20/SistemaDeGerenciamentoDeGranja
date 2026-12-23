using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Linq;
using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using SistemaGranja.Domain;

namespace SistemaGranja.Data
{
    // Histórico de alterações: cada cadastro, alteração ou exclusão feita por um usuário
    // vira um RegistroAlteracao (quem, quando, o quê e quais campos mudaram).
    public partial class AppDbContext
    {
        private static readonly CultureInfo Br = new("pt-BR");

        // Valores que estavam no banco antes da alteração (lidos na checagem da fazenda)
        private readonly Dictionary<object, PropertyValues?> _valoresNoBanco = new(ReferenceEqualityComparer.Instance);

        private static readonly Dictionary<Type, string> NomesAmigaveis = new()
        {
            [typeof(Animal)] = "Animal",
            [typeof(Lote)] = "Lote",
            [typeof(Galpao)] = "Galpão",
            [typeof(Pesagem)] = "Pesagem",
            [typeof(Cobertura)] = "Reprodução",
            [typeof(RegistroVacinacao)] = "Vacinação",
            [typeof(RegistroSaude)] = "Saúde",
            [typeof(MovimentacaoEstoqueAlimento)] = "Estoque",
            [typeof(TipoAlimento)] = "Alimento",
            [typeof(TipoVacina)] = "Vacina",
            [typeof(Funcionario)] = "Funcionário",
            [typeof(Especie)] = "Espécie",
            [typeof(Raca)] = "Raça",
            [typeof(LancamentoFinanceiro)] = "Financeiro",
            [typeof(CategoriaFinanceira)] = "Categoria financeira",
            [typeof(Convite)] = "Convite"
        };

        // Campos que não interessam no histórico
        private static readonly HashSet<string> CamposIgnorados = new() { "Id", "FazendaId", "CriadoEm", "Token" };

        private sealed class Alteracao
        {
            public EntityEntry Entrada = null!;
            public AcaoAlteracao Acao;
            public string Registro = string.Empty;
            public string EntidadeId = string.Empty;
            public string Detalhes = string.Empty;
        }

        public static string NomeAmigavel(Type tipo) => NomesAmigaveis.TryGetValue(tipo, out var nome) ? nome : tipo.Name;

        // Desliga o histórico (ex.: ao apagar uma fazenda inteira, não há onde guardar o histórico)
        public bool HistoricoDesligado { get; set; }

        private List<Alteracao> ColetarAlteracoes()
        {
            var lista = new List<Alteracao>();
            if (HistoricoDesligado || string.IsNullOrEmpty(_fazendaAtual?.Usuario)) return lista;

            foreach (var entrada in ChangeTracker.Entries<IPertenceAFazenda>().ToList())
            {
                if (entrada.Entity is RegistroAlteracao) continue;
                switch (entrada.State)
                {
                    case EntityState.Added:
                        lista.Add(new Alteracao { Entrada = entrada, Acao = AcaoAlteracao.Criou });
                        break;
                    case EntityState.Deleted:
                        lista.Add(new Alteracao
                        {
                            Entrada = entrada,
                            Acao = AcaoAlteracao.Excluiu,
                            Registro = Descrever(entrada.Entity),
                            EntidadeId = Chave(entrada)
                        });
                        break;
                    case EntityState.Modified:
                        var detalhes = CamposAlterados(entrada);
                        if (detalhes.Length == 0) continue; // salvou sem mudar nada
                        lista.Add(new Alteracao
                        {
                            Entrada = entrada,
                            Acao = AcaoAlteracao.Alterou,
                            Registro = Descrever(entrada.Entity),
                            EntidadeId = Chave(entrada),
                            Detalhes = detalhes
                        });
                        break;
                }
            }
            return lista;
        }

        // Depois de salvar: grava o histórico (os registros novos já têm Id)
        private bool GravarHistorico(List<Alteracao> alteracoes)
        {
            if (alteracoes.Count == 0 || FazendaAtualId is not int fazendaId) return false;
            var usuario = _fazendaAtual?.Usuario ?? string.Empty;
            var agora = DateTime.Now;

            foreach (var a in alteracoes)
            {
                if (a.Acao == AcaoAlteracao.Criou)
                {
                    a.EntidadeId = Chave(a.Entrada);
                    a.Registro = Descrever(a.Entrada.Entity);
                }
                RegistrosAlteracao.Add(new RegistroAlteracao
                {
                    FazendaId = fazendaId,
                    Data = agora,
                    Usuario = Cortar(usuario, 256),
                    Acao = a.Acao,
                    Entidade = NomeAmigavel(a.Entrada.Metadata.ClrType),
                    EntidadeId = Cortar(a.EntidadeId, 40),
                    Registro = Cortar(a.Registro, 150),
                    Detalhes = Cortar(a.Detalhes, 1000)
                });
            }
            return true;
        }

        private static string Chave(EntityEntry entrada) =>
            string.Join("-", entrada.Metadata.FindPrimaryKey()!.Properties.Select(p => entrada.Property(p.Name).CurrentValue));

        private string CamposAlterados(EntityEntry entrada)
        {
            _valoresNoBanco.TryGetValue(entrada.Entity, out var antes);
            var partes = new List<string>();
            foreach (var propriedade in entrada.Properties)
            {
                var nome = propriedade.Metadata.Name;
                if (CamposIgnorados.Contains(nome) || propriedade.Metadata.IsShadowProperty()) continue;

                var valorAntes = antes != null ? antes[propriedade.Metadata] : propriedade.OriginalValue;
                var valorDepois = propriedade.CurrentValue;
                if (Iguais(valorAntes, valorDepois)) continue;

                var rotulo = NomeDoCampo(entrada.Metadata.ClrType, nome);
                if (propriedade.Metadata.IsForeignKey())
                {
                    var principal = propriedade.Metadata.GetContainingForeignKeys().First().PrincipalEntityType.ClrType;
                    partes.Add($"{rotulo}: {DescreverLigado(principal, valorAntes)} → {DescreverLigado(principal, valorDepois)}");
                }
                else
                {
                    partes.Add($"{rotulo}: {Formatar(valorAntes)} → {Formatar(valorDepois)}");
                }
            }
            return string.Join("; ", partes);
        }

        private static bool Iguais(object? a, object? b)
        {
            if (a is string sa && b is string sb) return string.Equals(sa.Trim(), sb.Trim(), StringComparison.Ordinal);
            if (a is double da && b is double db) return Math.Abs(da - db) < 0.0001;
            if ((a is null || a is string { Length: 0 }) && (b is null || b is string { Length: 0 })) return true;
            return Equals(a, b);
        }

        private static string NomeDoCampo(Type tipo, string nome)
        {
            var prop = tipo.GetProperty(nome);
            return prop?.GetCustomAttribute<DisplayAttribute>()?.GetName() ?? nome;
        }

        private static string Formatar(object? valor) => valor switch
        {
            null => "vazio",
            string s when s.Length == 0 => "vazio",
            string s => "\"" + Cortar(s, 40) + "\"",
            bool b => b ? "sim" : "não",
            DateTime d => d.TimeOfDay == TimeSpan.Zero ? d.ToString("dd/MM/yyyy") : d.ToString("dd/MM/yyyy HH:mm"),
            decimal m => m.ToString("N2", Br),
            double x => x.ToString("0.##", Br),
            Enum e => NomeDoEnum(e),
            _ => Convert.ToString(valor, Br) ?? ""
        };

        private static string NomeDoEnum(Enum e) =>
            e.GetType().GetField(e.ToString())?.GetCustomAttribute<DisplayAttribute>()?.GetName() ?? e.ToString();

        private string DescreverLigado(Type tipo, object? id)
        {
            if (id == null) return "vazio";
            try
            {
                var ligado = Find(tipo, id);
                return ligado != null ? Descrever(ligado) : $"#{id}";
            }
            catch
            {
                return $"#{id}";
            }
        }

        // Texto que identifica o registro para as pessoas: brinco, código do lote, nome...
        private string Descrever(object entidade)
        {
            var tipo = entidade.GetType();
            foreach (var nome in new[] { "TagIdentificacao", "CodigoLote", "NomeOuNumero", "NomeCompleto", "NomeVacina", "Nome", "Descricao", "Email" })
            {
                if (tipo.GetProperty(nome)?.GetValue(entidade) is string texto && !string.IsNullOrWhiteSpace(texto))
                    return texto.Trim();
            }

            // Registros de um animal (pesagem, vacina, saúde, reprodução): mostra o brinco
            var partes = new List<string>();
            foreach (var nome in new[] { "AnimalId", "FemeaId" })
            {
                if (tipo.GetProperty(nome)?.GetValue(entidade) is int animalId && animalId > 0)
                {
                    partes.Add(DescreverLigado(typeof(Animal), animalId));
                    break;
                }
            }
            if (tipo.GetProperty("TipoAlimentoId")?.GetValue(entidade) is int alimentoId && alimentoId > 0)
                partes.Add(DescreverLigado(typeof(TipoAlimento), alimentoId));
            if (entidade is Pesagem p) partes.Add($"{p.PesoKg.ToString("0.#", Br)} kg");
            if (entidade is MovimentacaoEstoqueAlimento m) partes.Add($"{m.Quantidade.ToString("0.##", Br)} {m.UnidadeMedida}");

            return partes.Count > 0 ? string.Join(" · ", partes) : $"#{tipo.GetProperty("Id")?.GetValue(entidade)}";
        }

        private static string Cortar(string texto, int maximo) =>
            texto.Length <= maximo ? texto : texto[..(maximo - 1)] + "…";
    }
}
