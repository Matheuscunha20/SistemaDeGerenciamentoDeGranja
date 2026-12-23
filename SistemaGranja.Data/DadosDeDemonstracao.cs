using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using SistemaGranja.Domain;

namespace SistemaGranja.Data
{
    // Dados de exemplo da fazenda de demonstração: rebanho bovino com engorda, matrizes,
    // pesagens de 4 meses, vacinas, reprodução, estoque e financeiro.
    // Use depois de SemeadorDeDados.SemearFazendaNovaAsync (espécies, raças, vacinas e categorias).
    public static class DadosDeDemonstracao
    {
        public static async Task PreencherAsync(AppDbContext db, DateTime hoje)
        {
            hoje = hoje.Date;
            var aleatorio = new Random(2026);

            var nelore = await db.Racas.FirstAsync(r => r.Nome == "Nelore");
            var girolando = await db.Racas.FirstOrDefaultAsync(r => r.Nome == "Girolando") ?? nelore;
            var vacinas = await db.TiposVacina.ToListAsync();
            var categorias = await db.CategoriasFinanceiras.ToListAsync();
            CategoriaFinanceira Categoria(string nome) => categorias.First(c => c.Nome == nome);

            // Equipe e instalações
            var joao = new Funcionario { NomeCompleto = "João Pereira (exemplo)", Cpf = Cpf(1), Cargo = "Vaqueiro", DataAdmissao = hoje.AddYears(-3), Ativo = true };
            var ana = new Funcionario { NomeCompleto = "Ana Souza (exemplo)", Cpf = Cpf(2), Cargo = "Gerente de campo", DataAdmissao = hoje.AddYears(-1), Ativo = true };
            db.Funcionarios.AddRange(joao, ana);

            var galpaoEngorda = new Galpao { NomeOuNumero = "Confinamento 1", TipoInstalacao = "Engorda", CapacidadeMaxima = 40, LocalizacaoDescricao = "Setor norte" };
            var maternidade = new Galpao { NomeOuNumero = "Maternidade", TipoInstalacao = "Maternidade", CapacidadeMaxima = 20, LocalizacaoDescricao = "Perto da sede" };
            var piquete = new Galpao { NomeOuNumero = "Piquete 3", TipoInstalacao = "Recria", CapacidadeMaxima = 30, LocalizacaoDescricao = "Setor sul" };
            db.Galpoes.AddRange(galpaoEngorda, maternidade, piquete);

            var loteEngorda = new Lote { CodigoLote = "ENGORDA-2026-A", Descricao = "Garrotes Nelore em terminação", DataCriacao = hoje.AddDays(-120), PesoAlvoKg = 480 };
            var loteMatrizes = new Lote { CodigoLote = "MATRIZES", Descricao = "Vacas de cria", DataCriacao = hoje.AddYears(-2) };
            var loteBezerros = new Lote { CodigoLote = "BEZERROS-2026", Descricao = "Bezerros nascidos na estação", DataCriacao = hoje.AddDays(-60) };
            db.Lotes.AddRange(loteEngorda, loteMatrizes, loteBezerros);
            await db.SaveChangesAsync();

            // Engorda: 16 garrotes pesados a cada 30 dias
            var garrotes = new List<Animal>();
            for (var i = 1; i <= 16; i++)
            {
                var pesoInicial = 300 + aleatorio.Next(0, 70);
                var gmd = i == 7 ? 0.38 : 0.75 + aleatorio.NextDouble() * 0.4; // o 7 ganha pouco, para aparecer em vermelho
                var animal = new Animal
                {
                    TagIdentificacao = $"NEL-{i:000}",
                    Sexo = "Macho",
                    RacaId = nelore.Id,
                    DataNascimento = hoje.AddMonths(-20).AddDays(-aleatorio.Next(0, 60)),
                    GalpaoId = galpaoEngorda.Id,
                    LoteId = loteEngorda.Id,
                    StatusSaude = i == 11 ? "Em tratamento" : "Saudável",
                    PesoAtual = Math.Round(pesoInicial + gmd * 120, 1)
                };
                garrotes.Add(animal);
                db.Animais.Add(animal);
                for (var d = 120; d >= 0; d -= 30)
                    db.Pesagens.Add(new Pesagem
                    {
                        Animal = animal,
                        Data = hoje.AddDays(-d),
                        PesoKg = Math.Round(pesoInicial + gmd * (120 - d) + (aleatorio.NextDouble() - 0.5) * 4, 1),
                        CriadoEm = hoje.AddDays(-d)
                    });
            }

            // Três saíram do lote: dois vendidos e um morto
            var vendidos = new List<Animal>();
            for (var i = 17; i <= 19; i++)
            {
                var morte = i == 19;
                var animal = new Animal
                {
                    TagIdentificacao = $"NEL-{i:000}",
                    Sexo = "Macho",
                    RacaId = nelore.Id,
                    DataNascimento = hoje.AddMonths(-22),
                    LoteId = loteEngorda.Id,
                    PesoAtual = morte ? 342 : 496,
                    Ativo = false,
                    DataSaida = hoje.AddDays(morte ? -75 : -20),
                    MotivoSaida = morte ? MotivoSaidaAnimal.Morte : MotivoSaidaAnimal.Venda,
                    ValorVenda = morte ? null : 4650m
                };
                if (!morte) vendidos.Add(animal);
                db.Animais.Add(animal);
                db.Pesagens.Add(new Pesagem { Animal = animal, Data = hoje.AddDays(-120), PesoKg = morte ? 330 : 395, CriadoEm = hoje.AddDays(-120) });
                db.Pesagens.Add(new Pesagem { Animal = animal, Data = morte ? hoje.AddDays(-90) : hoje.AddDays(-20), PesoKg = morte ? 342 : 496, CriadoEm = hoje.AddDays(-20) });
            }

            // Matrizes e touro
            var touro = new Animal { TagIdentificacao = "TOURO-01", Nome = "Imperador", Sexo = "Macho", RacaId = nelore.Id, DataNascimento = hoje.AddYears(-5), GalpaoId = piquete.Id, PesoAtual = 820 };
            db.Animais.Add(touro);
            var vacas = new List<Animal>();
            var nomes = new[] { "Mimosa", "Estrela", "Pintada", "Serena", "Bonita", "Princesa", "Malhada", "Formosa", "Jade", "Aurora" };
            for (var i = 0; i < nomes.Length; i++)
            {
                var vaca = new Animal
                {
                    TagIdentificacao = $"VACA-{i + 1:00}",
                    Nome = nomes[i],
                    Sexo = "Fêmea",
                    RacaId = i % 3 == 0 ? girolando.Id : nelore.Id,
                    DataNascimento = hoje.AddYears(-4).AddMonths(-aleatorio.Next(0, 24)),
                    GalpaoId = maternidade.Id,
                    LoteId = loteMatrizes.Id,
                    PesoAtual = 440 + aleatorio.Next(0, 90)
                };
                vacas.Add(vaca);
                db.Animais.Add(vaca);
                db.Pesagens.Add(new Pesagem { Animal = vaca, Data = hoje.AddDays(-45), PesoKg = vaca.PesoAtual, CriadoEm = hoje.AddDays(-45) });
            }
            await db.SaveChangesAsync();

            // Reprodução: 4 partos há 2 meses (com bezerros), 3 prenhes, 1 aguardando diagnóstico, 1 vazia
            var bezerros = new List<Animal>();
            for (var i = 0; i < 4; i++)
            {
                var dataParto = hoje.AddDays(-60 + i * 3);
                var cobertura = new Cobertura
                {
                    FemeaId = vacas[i].Id, MachoId = touro.Id, Tipo = TipoCobertura.MontaNatural,
                    Data = dataParto.AddDays(-285), Diagnostico = ResultadoPrenhez.Prenhe, DataDiagnostico = dataParto.AddDays(-240),
                    PartoPrevisto = dataParto.AddDays(-2), DataParto = dataParto, NascidosVivos = 1, NascidosMortos = 0
                };
                db.Coberturas.Add(cobertura);
                var femea = i % 2 == 0;
                var bezerro = new Animal
                {
                    TagIdentificacao = $"BEZ-{i + 1:00}",
                    Sexo = femea ? "Fêmea" : "Macho",
                    RacaId = vacas[i].RacaId,
                    DataNascimento = dataParto,
                    GalpaoId = maternidade.Id,
                    LoteId = loteBezerros.Id,
                    MaeId = vacas[i].Id,
                    PaiId = touro.Id,
                    PesoAtual = 32 + i * 2 + 0.85 * (hoje - dataParto).Days
                };
                bezerros.Add(bezerro);
                db.Animais.Add(bezerro);
                db.Pesagens.Add(new Pesagem { Animal = bezerro, Data = dataParto, PesoKg = 32 + i * 2, Observacoes = "Peso ao nascer", CriadoEm = dataParto });
                db.Pesagens.Add(new Pesagem { Animal = bezerro, Data = hoje.AddDays(-1), PesoKg = bezerro.PesoAtual, CriadoEm = hoje.AddDays(-1) });
            }
            int[] diasParaParto = { 9, 24, 71 };
            for (var i = 0; i < 3; i++)
            {
                var data = hoje.AddDays(diasParaParto[i] - 283);
                db.Coberturas.Add(new Cobertura
                {
                    FemeaId = vacas[4 + i].Id, MachoId = i == 2 ? null : touro.Id,
                    Tipo = i == 2 ? TipoCobertura.Inseminacao : TipoCobertura.MontaNatural,
                    ReprodutorExterno = i == 2 ? "Sêmen Nelore PO - partida 4471" : string.Empty,
                    Data = data, Diagnostico = ResultadoPrenhez.Prenhe, DataDiagnostico = data.AddDays(40), PartoPrevisto = data.AddDays(283)
                });
            }
            db.Coberturas.Add(new Cobertura { FemeaId = vacas[7].Id, MachoId = touro.Id, Data = hoje.AddDays(-34), PartoPrevisto = hoje.AddDays(-34 + 283) });
            db.Coberturas.Add(new Cobertura { FemeaId = vacas[8].Id, Tipo = TipoCobertura.Inseminacao, ReprodutorExterno = "Sêmen Angus - partida 1020", Data = hoje.AddDays(-80), Diagnostico = ResultadoPrenhez.Vazia, DataDiagnostico = hoje.AddDays(-40) });

            // Salva aqui: no MySQL os Ids dos bezerros só existem depois de gravar
            await db.SaveChangesAsync();

            // Vacinas: clostridioses em todo o rebanho; raiva com reforço chegando; leptospirose atrasada nas vacas
            var clostridioses = vacinas.FirstOrDefault(v => v.NomeVacina.StartsWith("Clostridioses"));
            var raiva = vacinas.FirstOrDefault(v => v.NomeVacina == "Raiva");
            var lepto = vacinas.FirstOrDefault(v => v.NomeVacina == "Leptospirose");
            foreach (var g in garrotes)
            {
                if (clostridioses != null)
                    db.RegistrosVacinacao.Add(new RegistroVacinacao { AnimalId = g.Id, TipoVacinaId = clostridioses.Id, DataVacinacao = hoje.AddDays(-110), DoseAplicada = "5 ml", FuncionarioId = joao.Id, DataProximaDoseRecomendada = clostridioses.IntervaloReforcoDias is int ic ? hoje.AddDays(-110 + ic) : null });
                if (raiva != null)
                    db.RegistrosVacinacao.Add(new RegistroVacinacao { AnimalId = g.Id, TipoVacinaId = raiva.Id, DataVacinacao = hoje.AddDays(-358), DoseAplicada = "2 ml", FuncionarioId = joao.Id, DataProximaDoseRecomendada = hoje.AddDays(7) });
            }
            if (lepto != null)
                foreach (var v in vacas.Take(6))
                    db.RegistrosVacinacao.Add(new RegistroVacinacao { AnimalId = v.Id, TipoVacinaId = lepto.Id, DataVacinacao = hoje.AddDays(-185), DoseAplicada = "5 ml", FuncionarioId = ana.Id, DataProximaDoseRecomendada = hoje.AddDays(-5) });

            // Saúde
            db.RegistrosSaude.Add(new RegistroSaude
            {
                AnimalId = garrotes[10].Id, DataOcorrencia = hoje.AddDays(-3), TipoOcorrencia = TipoOcorrenciaSaude.DoencaDiagnosticada,
                DescricaoDetalhada = "Mancando da pata traseira direita", Diagnostico = "Pododermatite", TratamentoRealizado = "Limpeza e curativo",
                MedicamentosAdministrados = "Antibiótico por 5 dias", FuncionarioId = joao.Id
            });
            db.RegistrosSaude.Add(new RegistroSaude
            {
                AnimalId = bezerros[1].Id, DataOcorrencia = hoje.AddDays(-50), TipoOcorrencia = TipoOcorrenciaSaude.ObservacaoRotina,
                DescricaoDetalhada = "Cura do umbigo", TratamentoRealizado = "Iodo 10%", FuncionarioId = ana.Id
            });

            // Estoque: compras de ração (com despesa no financeiro) e consumo semanal do lote de engorda
            var racao = new TipoAlimento { Nome = "Ração de engorda", UnidadeMedidaPadrao = "Kg", Fabricante = "Exemplo Nutrição", EstoqueMinimo = 1500 };
            var sal = new TipoAlimento { Nome = "Sal mineral", UnidadeMedidaPadrao = "Kg", Fabricante = "Exemplo Nutrição", EstoqueMinimo = 100 };
            var silagem = new TipoAlimento { Nome = "Silagem de milho", UnidadeMedidaPadrao = "Kg", EstoqueMinimo = 2000 };
            db.TiposAlimento.AddRange(racao, sal, silagem);
            await db.SaveChangesAsync();

            var categoriaRacao = Categoria("Ração e alimentação");
            void Compra(TipoAlimento alimento, int diasAtras, double quantidade, decimal preco, string fornecedor, bool paga = true)
            {
                var mov = new MovimentacaoEstoqueAlimento
                {
                    TipoAlimentoId = alimento.Id, TipoMovimentacao = TipoMovimentacaoEstoque.EntradaCompra, DataMovimentacao = hoje.AddDays(-diasAtras),
                    Quantidade = quantidade, UnidadeMedida = alimento.UnidadeMedidaPadrao, PrecoUnitario = preco, FornecedorOuDestino = fornecedor,
                    NotaFiscal = $"NF {1000 + diasAtras}", FuncionarioId = ana.Id
                };
                db.MovimentacoesEstoqueAlimento.Add(mov);
                db.LancamentosFinanceiros.Add(new LancamentoFinanceiro
                {
                    Tipo = TipoLancamento.Despesa, Descricao = $"Compra de {alimento.Nome.ToLowerInvariant()}", Valor = Math.Round(preco * (decimal)quantidade, 2),
                    Data = hoje.AddDays(-diasAtras + (paga ? 0 : 20)), Pago = paga, DataPagamento = paga ? hoje.AddDays(-diasAtras) : null,
                    CategoriaId = categoriaRacao.Id, FormaPagamento = paga ? FormaPagamento.Pix : FormaPagamento.Boleto, MovimentacaoEstoque = mov
                });
            }
            Compra(racao, 118, 4000, 1.85m, "Cerealista Exemplo");
            Compra(racao, 80, 4000, 1.92m, "Cerealista Exemplo");
            Compra(racao, 40, 4000, 2.05m, "Cerealista Exemplo");
            Compra(racao, 6, 2500, 2.10m, "Cerealista Exemplo", paga: false);
            Compra(sal, 100, 300, 3.40m, "Agropecuária Exemplo");
            Compra(silagem, 115, 25000, 0.28m, "Produção própria");

            for (var semana = 17; semana >= 1; semana--)
            {
                db.MovimentacoesEstoqueAlimento.Add(new MovimentacaoEstoqueAlimento
                {
                    TipoAlimentoId = racao.Id, TipoMovimentacao = TipoMovimentacaoEstoque.SaidaConsumo, DataMovimentacao = hoje.AddDays(-semana * 7),
                    Quantidade = 16 * 7 * 6.2, UnidadeMedida = "Kg", FornecedorOuDestino = "Confinamento 1", LoteId = loteEngorda.Id, FuncionarioId = joao.Id
                });
                db.MovimentacoesEstoqueAlimento.Add(new MovimentacaoEstoqueAlimento
                {
                    TipoAlimentoId = silagem.Id, TipoMovimentacao = TipoMovimentacaoEstoque.SaidaConsumo, DataMovimentacao = hoje.AddDays(-semana * 7),
                    // Silagem (volumoso) não entra na conversão alimentar do lote: só a ração
                    Quantidade = 1300, UnidadeMedida = "Kg", FornecedorOuDestino = "Confinamento 1", FuncionarioId = joao.Id
                });
                db.MovimentacoesEstoqueAlimento.Add(new MovimentacaoEstoqueAlimento
                {
                    TipoAlimentoId = sal.Id, TipoMovimentacao = TipoMovimentacaoEstoque.SaidaConsumo, DataMovimentacao = hoje.AddDays(-semana * 7),
                    Quantidade = 13, UnidadeMedida = "Kg", FornecedorOuDestino = "Matrizes", LoteId = loteMatrizes.Id, FuncionarioId = joao.Id
                });
            }

            // Financeiro: vendas, despesas do mês a mês e contas em aberto
            var vendaAnimais = Categoria("Venda de animais");
            db.LancamentosFinanceiros.Add(new LancamentoFinanceiro
            {
                Tipo = TipoLancamento.Receita, Descricao = "Venda de 2 bois gordos (NEL-017, NEL-018)", Valor = vendidos.Sum(v => v.ValorVenda ?? 0),
                Data = hoje.AddDays(-20), Pago = true, DataPagamento = hoje.AddDays(-20), CategoriaId = vendaAnimais.Id, FormaPagamento = FormaPagamento.Transferencia, LoteId = loteEngorda.Id
            });
            db.LancamentosFinanceiros.Add(new LancamentoFinanceiro
            {
                Tipo = TipoLancamento.Receita, Descricao = "Venda de bezerros desmamados (a receber)", Valor = 9800m,
                Data = hoje.AddDays(15), Pago = false, CategoriaId = vendaAnimais.Id, FormaPagamento = FormaPagamento.Boleto, LoteId = loteBezerros.Id
            });
            if (categorias.Any(c => c.Nome == "Venda de leite"))
                for (var m = 3; m >= 1; m--)
                    db.LancamentosFinanceiros.Add(new LancamentoFinanceiro
                    {
                        Tipo = TipoLancamento.Receita, Descricao = "Leite entregue no laticínio", Valor = 3100m + m * 120,
                        Data = hoje.AddMonths(-m).AddDays(5), Pago = true, DataPagamento = hoje.AddMonths(-m).AddDays(5), CategoriaId = Categoria("Venda de leite").Id, FormaPagamento = FormaPagamento.Transferencia
                    });
            for (var m = 4; m >= 0; m--)
            {
                var data = new DateTime(hoje.Year, hoje.Month, 5).AddMonths(-m);
                var paga = data <= hoje;
                db.LancamentosFinanceiros.Add(new LancamentoFinanceiro
                {
                    Tipo = TipoLancamento.Despesa, Descricao = "Salários da equipe", Valor = 5400m, Data = data, Pago = paga, DataPagamento = paga ? data : null,
                    CategoriaId = Categoria("Mão de obra").Id, FormaPagamento = FormaPagamento.Transferencia
                });
                db.LancamentosFinanceiros.Add(new LancamentoFinanceiro
                {
                    Tipo = TipoLancamento.Despesa, Descricao = "Conta de energia", Valor = 610m + m * 15, Data = data.AddDays(10), Pago = data.AddDays(10) < hoje,
                    DataPagamento = data.AddDays(10) < hoje ? data.AddDays(10) : null, CategoriaId = Categoria("Energia e água").Id, FormaPagamento = FormaPagamento.Boleto
                });
            }
            db.LancamentosFinanceiros.Add(new LancamentoFinanceiro
            {
                Tipo = TipoLancamento.Despesa, Descricao = "Vermífugo e antibióticos", Valor = 860m, Data = hoje.AddDays(-30), Pago = true, DataPagamento = hoje.AddDays(-30),
                CategoriaId = Categoria("Vacinas e medicamentos").Id, FormaPagamento = FormaPagamento.CartaoCredito, LoteId = loteEngorda.Id
            });
            db.LancamentosFinanceiros.Add(new LancamentoFinanceiro
            {
                Tipo = TipoLancamento.Despesa, Descricao = "Visita do veterinário", Valor = 450m, Data = hoje.AddDays(-2), Pago = false,
                CategoriaId = Categoria("Veterinário").Id, FormaPagamento = FormaPagamento.Pix
            });

            await db.SaveChangesAsync();
        }

        // CPF válido (fictício) para os funcionários de exemplo
        public static string Cpf(int semente)
        {
            var d = new int[11];
            for (var i = 0; i < 9; i++) d[i] = (semente * 7 + i * 3 + 1) % 10;
            for (var j = 9; j < 11; j++)
            {
                var soma = 0;
                for (var i = 0; i < j; i++) soma += d[i] * (j + 1 - i);
                var resto = soma % 11;
                d[j] = resto < 2 ? 0 : 11 - resto;
            }
            return string.Concat(d);
        }
    }
}
