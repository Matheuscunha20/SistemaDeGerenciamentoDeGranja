using Microsoft.EntityFrameworkCore;
using SistemaGranja.Data;
using SistemaGranja.Domain;

namespace SistemaGranja.Web.Relatorios
{
    // Monta os relatórios a partir do banco (sempre da fazenda de quem está logado)
    public class GeradorDeRelatorios
    {
        private readonly AppDbContext _db;

        public GeradorDeRelatorios(AppDbContext db)
        {
            _db = db;
        }

        public static readonly (string Chave, string Nome, string Descricao, bool UsaPeriodo)[] Disponiveis =
        {
            ("rebanho", "Rebanho atual", "Todos os animais no rebanho, com raça, idade, peso, galpão, lote, mãe e pai.", false),
            ("financeiro", "Financeiro", "Receitas e despesas do período, com totais por categoria. Bom para o contador.", true),
            ("sanidade", "Sanidade", "Vacinas aplicadas e ocorrências de saúde do período.", true),
            ("pesagens", "Pesagens", "Todas as pesagens do período, por animal e lote.", true),
            ("estoque", "Estoque", "Entradas e saídas de alimentos do período, com valores.", true),
            ("reproducao", "Reprodução", "Coberturas, diagnósticos e partos do período.", true),
        };

        private static string Periodo(DateTime de, DateTime ate) => $"{de:dd/MM/yyyy} a {ate:dd/MM/yyyy}";

        public async Task<Relatorio?> GerarAsync(string chave, DateTime de, DateTime ate) => chave switch
        {
            "rebanho" => await RebanhoAsync(),
            "financeiro" => await FinanceiroAsync(de, ate),
            "sanidade" => await SanidadeAsync(de, ate),
            "pesagens" => await PesagensAsync(de, ate),
            "estoque" => await EstoqueAsync(de, ate),
            "reproducao" => await ReproducaoAsync(de, ate),
            _ => null
        };

        public async Task<Relatorio> RebanhoAsync(bool incluirQueSairam = false)
        {
            var animais = await _db.Animais.AsNoTracking()
                .Include(a => a.Raca).ThenInclude(r => r!.Especie)
                .Include(a => a.Galpao).Include(a => a.Lote)
                .Include(a => a.Mae).Include(a => a.Pai)
                .Where(a => incluirQueSairam || a.Ativo)
                .OrderBy(a => a.TagIdentificacao)
                .ToListAsync();

            var colunas = new List<Coluna>
            {
                new("Brinco"), new("Nome"), new("Espécie"), new("Raça"), new("Sexo"),
                new("Nascimento", FormatoColuna.Data), new("Idade"), new("Peso (kg)", FormatoColuna.Numero),
                new("Saúde"), new("Galpão"), new("Lote"), new("Mãe"), new("Pai")
            };
            if (incluirQueSairam) colunas.AddRange(new[] { new Coluna("Situação"), new Coluna("Data da saída", FormatoColuna.Data), new Coluna("Valor da venda", FormatoColuna.Dinheiro) });

            return new Relatorio
            {
                Chave = "rebanho",
                Titulo = incluirQueSairam ? "Animais" : "Rebanho atual",
                Periodo = $"Posição em {DateTime.Today:dd/MM/yyyy}",
                Colunas = colunas,
                Linhas = animais.Select(a =>
                {
                    var linha = new List<object?>
                    {
                        a.TagIdentificacao, a.Nome, a.Raca?.Especie?.Nome, a.Raca?.Nome, a.Sexo,
                        a.DataNascimento, a.IdadeDescricao, a.PesoAtual, a.StatusSaude,
                        a.Galpao?.NomeOuNumero, a.Lote?.CodigoLote, a.Mae?.TagIdentificacao, a.Pai?.TagIdentificacao
                    };
                    if (incluirQueSairam) linha.AddRange(new object?[] { a.Ativo ? "No rebanho" : a.MotivoSaida?.NomeExibicao(), a.DataSaida, a.ValorVenda });
                    return linha.ToArray();
                }).ToList(),
                Resumo = new()
                {
                    ("Animais", animais.Count.ToString("N0")),
                    ("Peso total", animais.Sum(a => a.PesoAtual).ToString("N0") + " kg"),
                    ("Fêmeas / machos", $"{animais.Count(a => a.Sexo.StartsWith("F"))} / {animais.Count(a => !a.Sexo.StartsWith("F"))}")
                }
            };
        }

        public async Task<Relatorio> FinanceiroAsync(DateTime de, DateTime ate)
        {
            var lancamentos = await _db.LancamentosFinanceiros.AsNoTracking()
                .Include(l => l.Categoria).Include(l => l.Lote)
                .Where(l => l.Data >= de && l.Data <= ate)
                .OrderBy(l => l.Data).ThenBy(l => l.Id)
                .ToListAsync();

            var receitas = lancamentos.Where(l => l.Tipo == TipoLancamento.Receita).Sum(l => l.Valor);
            var despesas = lancamentos.Where(l => l.Tipo == TipoLancamento.Despesa).Sum(l => l.Valor);
            var resumo = new List<(string, string)>
            {
                ("Receitas", receitas.ToString("C")),
                ("Despesas", despesas.ToString("C")),
                ("Resultado", (receitas - despesas).ToString("C"))
            };
            resumo.AddRange(lancamentos
                .GroupBy(l => (l.Tipo, Nome: l.Categoria?.Nome ?? "Sem categoria"))
                .OrderBy(g => g.Key.Tipo).ThenByDescending(g => g.Sum(l => l.Valor))
                .Select(g => ($"{(g.Key.Tipo == TipoLancamento.Receita ? "Receita" : "Despesa")} · {g.Key.Nome}", g.Sum(l => l.Valor).ToString("C"))));

            return new Relatorio
            {
                Chave = "financeiro",
                Titulo = "Financeiro",
                Periodo = Periodo(de, ate),
                Colunas = new()
                {
                    new("Data", FormatoColuna.Data), new("Tipo"), new("Descrição"), new("Categoria"),
                    new("Valor", FormatoColuna.Dinheiro), new("Situação"), new("Pago em", FormatoColuna.Data),
                    new("Forma de pagamento"), new("Lote"), new("Observações")
                },
                Linhas = lancamentos.Select(l => new object?[]
                {
                    l.Data, l.Tipo.NomeExibicao(), l.Descricao, l.Categoria?.Nome,
                    l.Tipo == TipoLancamento.Despesa ? -l.Valor : l.Valor,
                    l.Pago ? (l.Tipo == TipoLancamento.Receita ? "Recebido" : "Pago") : "Em aberto",
                    l.DataPagamento, l.FormaPagamento.NomeExibicao(), l.Lote?.CodigoLote, l.Observacoes
                }).ToList(),
                Resumo = resumo
            };
        }

        public async Task<Relatorio> SanidadeAsync(DateTime de, DateTime ate)
        {
            var vacinas = await _db.RegistrosVacinacao.AsNoTracking()
                .Include(r => r.Animal).Include(r => r.TipoVacina).Include(r => r.Funcionario)
                .Where(r => r.DataVacinacao >= de && r.DataVacinacao <= ate)
                .ToListAsync();
            var saude = await _db.RegistrosSaude.AsNoTracking()
                .Include(r => r.Animal).Include(r => r.Funcionario)
                .Where(r => r.DataOcorrencia >= de && r.DataOcorrencia <= ate)
                .ToListAsync();

            var linhas = vacinas.Select(v => new object?[]
                {
                    v.DataVacinacao, "Vacina", v.Animal?.TagIdentificacao, v.TipoVacina?.NomeVacina,
                    string.Join(" · ", new[] { v.DoseAplicada, string.IsNullOrEmpty(v.LoteProdutoVacina) ? null : "lote " + v.LoteProdutoVacina }.Where(s => !string.IsNullOrEmpty(s))),
                    v.DataProximaDoseRecomendada, v.Funcionario?.NomeCompleto
                })
                .Concat(saude.Select(s => new object?[]
                {
                    s.DataOcorrencia, s.TipoOcorrencia.NomeExibicao(), s.Animal?.TagIdentificacao, s.DescricaoDetalhada,
                    string.Join(" · ", new[] { s.Diagnostico, s.TratamentoRealizado, s.MedicamentosAdministrados }.Where(x => !string.IsNullOrEmpty(x))),
                    null, s.Funcionario?.NomeCompleto
                }))
                .OrderBy(l => (DateTime)l[0]!)
                .ToList();

            return new Relatorio
            {
                Chave = "sanidade",
                Titulo = "Sanidade",
                Periodo = Periodo(de, ate),
                Colunas = new()
                {
                    new("Data", FormatoColuna.Data), new("Tipo"), new("Animal"), new("Vacina / ocorrência"),
                    new("Dose / tratamento"), new("Próxima dose", FormatoColuna.Data), new("Responsável")
                },
                Linhas = linhas,
                Resumo = new()
                {
                    ("Vacinas aplicadas", vacinas.Count.ToString("N0")),
                    ("Ocorrências de saúde", saude.Count.ToString("N0")),
                    ("Animais atendidos", vacinas.Select(v => v.AnimalId).Concat(saude.Select(s => s.AnimalId)).Distinct().Count().ToString("N0"))
                }
            };
        }

        public async Task<Relatorio> PesagensAsync(DateTime de, DateTime ate)
        {
            var pesagens = await _db.Pesagens.AsNoTracking()
                .Include(p => p.Animal).ThenInclude(a => a!.Lote)
                .Where(p => p.Data >= de && p.Data <= ate)
                .OrderBy(p => p.Data).ThenBy(p => p.Animal!.TagIdentificacao)
                .ToListAsync();
            return new Relatorio
            {
                Chave = "pesagens",
                Titulo = "Pesagens",
                Periodo = Periodo(de, ate),
                Colunas = new() { new("Data", FormatoColuna.Data), new("Animal"), new("Lote"), new("Peso (kg)", FormatoColuna.Numero), new("Observações") },
                Linhas = pesagens.Select(p => new object?[] { p.Data, p.Animal?.TagIdentificacao, p.Animal?.Lote?.CodigoLote, p.PesoKg, p.Observacoes }).ToList(),
                Resumo = new()
                {
                    ("Pesagens", pesagens.Count.ToString("N0")),
                    ("Animais pesados", pesagens.Select(p => p.AnimalId).Distinct().Count().ToString("N0")),
                    ("Peso médio", pesagens.Count > 0 ? pesagens.Average(p => p.PesoKg).ToString("N1") + " kg" : "—")
                }
            };
        }

        public async Task<Relatorio> EstoqueAsync(DateTime de, DateTime ate)
        {
            var movs = await _db.MovimentacoesEstoqueAlimento.AsNoTracking()
                .Include(m => m.TipoAlimento).Include(m => m.Lote)
                .Where(m => m.DataMovimentacao >= de && m.DataMovimentacao <= ate)
                .OrderBy(m => m.DataMovimentacao).ThenBy(m => m.Id)
                .ToListAsync();
            var compras = movs.Where(m => m.TipoMovimentacao == TipoMovimentacaoEstoque.EntradaCompra).Sum(m => m.ValorTotal);
            return new Relatorio
            {
                Chave = "estoque",
                Titulo = "Estoque",
                Periodo = Periodo(de, ate),
                Colunas = new()
                {
                    new("Data", FormatoColuna.Data), new("Alimento"), new("Movimentação"), new("Quantidade", FormatoColuna.Numero),
                    new("Unidade"), new("Preço unitário", FormatoColuna.Dinheiro), new("Valor total", FormatoColuna.Dinheiro),
                    new("Fornecedor / destino"), new("Lote"), new("Nota fiscal")
                },
                Linhas = movs.Select(m => new object?[]
                {
                    m.DataMovimentacao, m.TipoAlimento?.Nome, m.TipoMovimentacao.NomeExibicao(), m.QuantidadeComSinal, m.UnidadeMedida,
                    m.PrecoUnitario > 0 ? m.PrecoUnitario : null, m.PrecoUnitario > 0 ? m.ValorTotal : null,
                    m.FornecedorOuDestino, m.Lote?.CodigoLote, m.NotaFiscal
                }).ToList(),
                Resumo = new() { ("Movimentações", movs.Count.ToString("N0")), ("Gasto com compras", compras.ToString("C")) }
            };
        }

        public async Task<Relatorio> ReproducaoAsync(DateTime de, DateTime ate)
        {
            var coberturas = await _db.Coberturas.AsNoTracking()
                .Include(c => c.Femea).Include(c => c.Macho)
                .Where(c => (c.Data >= de && c.Data <= ate) || (c.DataParto >= de && c.DataParto <= ate))
                .OrderBy(c => c.Data)
                .ToListAsync();
            return new Relatorio
            {
                Chave = "reproducao",
                Titulo = "Reprodução",
                Periodo = Periodo(de, ate),
                Colunas = new()
                {
                    new("Cobertura", FormatoColuna.Data), new("Fêmea"), new("Tipo"), new("Reprodutor"), new("Situação"),
                    new("Parto previsto", FormatoColuna.Data), new("Parto", FormatoColuna.Data),
                    new("Nascidos vivos", FormatoColuna.Inteiro), new("Nascidos mortos", FormatoColuna.Inteiro)
                },
                Linhas = coberturas.Select(c => new object?[]
                {
                    c.Data, c.Femea?.TagIdentificacao, c.Tipo.NomeExibicao(),
                    c.Macho?.TagIdentificacao ?? (string.IsNullOrEmpty(c.ReprodutorExterno) ? null : c.ReprodutorExterno),
                    c.Situacao.NomeExibicao(), c.PartoPrevisto, c.DataParto, c.NascidosVivos, c.NascidosMortos
                }).ToList(),
                Resumo = new()
                {
                    ("Coberturas", coberturas.Count(c => c.Data >= de && c.Data <= ate).ToString("N0")),
                    ("Partos", coberturas.Count(c => c.DataParto >= de && c.DataParto <= ate).ToString("N0")),
                    ("Nascidos vivos", coberturas.Where(c => c.DataParto >= de && c.DataParto <= ate).Sum(c => c.NascidosVivos ?? 0).ToString("N0"))
                }
            };
        }

        // Todos os dados da fazenda numa planilha (cópia de segurança do cliente / portabilidade)
        public async Task<byte[]> ExportarTudoAsync()
        {
            var inicio = new DateTime(2000, 1, 1);
            var fim = DateTime.Today.AddYears(5);
            var lotes = await _db.Lotes.AsNoTracking().OrderBy(l => l.CodigoLote).ToListAsync();
            var galpoes = await _db.Galpoes.AsNoTracking().OrderBy(g => g.NomeOuNumero).ToListAsync();

            var relLotes = new Relatorio
            {
                Titulo = "Lotes",
                Colunas = new() { new("Código"), new("Criado em", FormatoColuna.Data), new("Situação"), new("Peso de venda (kg)", FormatoColuna.Numero), new("Descrição") },
                Linhas = lotes.Select(l => new object?[] { l.CodigoLote, l.DataCriacao, l.Ativo ? "Ativo" : "Encerrado", l.PesoAlvoKg, l.Descricao }).ToList()
            };
            var relGalpoes = new Relatorio
            {
                Titulo = "Galpões",
                Colunas = new() { new("Nome"), new("Tipo"), new("Capacidade", FormatoColuna.Inteiro) },
                Linhas = galpoes.Select(g => new object?[] { g.NomeOuNumero, g.TipoInstalacao, g.CapacidadeMaxima }).ToList()
            };

            return Relatorio.Excel(
                await RebanhoAsync(incluirQueSairam: true),
                await PesagensAsync(inicio, fim),
                await SanidadeAsync(inicio, fim),
                await ReproducaoAsync(inicio, fim),
                await EstoqueAsync(inicio, fim),
                await FinanceiroAsync(inicio, fim),
                relLotes,
                relGalpoes);
        }
    }
}
