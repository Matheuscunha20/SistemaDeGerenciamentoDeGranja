using System.Globalization;
using ClosedXML.Excel;

namespace SistemaGranja.Web.Relatorios
{
    public enum FormatoColuna { Texto, Data, Numero, Dinheiro, Inteiro }

    public record Coluna(string Nome, FormatoColuna Formato = FormatoColuna.Texto);

    // Um relatório em forma de tabela: a mesma informação vira página para imprimir/PDF e planilha Excel
    public class Relatorio
    {
        private static readonly CultureInfo Br = new("pt-BR");

        public string Chave { get; init; } = string.Empty;
        public string Titulo { get; init; } = string.Empty;
        public string Periodo { get; init; } = string.Empty;
        public List<Coluna> Colunas { get; init; } = new();
        public List<object?[]> Linhas { get; init; } = new();
        public List<(string Rotulo, string Valor)> Resumo { get; init; } = new();

        public static string Formatar(object? valor, FormatoColuna formato) => valor switch
        {
            null => "",
            DateTime d => d.ToString("dd/MM/yyyy"),
            decimal m when formato == FormatoColuna.Dinheiro => m.ToString("C", Br),
            decimal m => m.ToString("N2", Br),
            double x when formato == FormatoColuna.Inteiro => x.ToString("N0", Br),
            double x => x.ToString("N2", Br),
            int i => i.ToString("N0", Br),
            _ => Convert.ToString(valor, Br) ?? ""
        };

        public bool EhNumerica(int coluna) => Colunas[coluna].Formato is FormatoColuna.Numero or FormatoColuna.Dinheiro or FormatoColuna.Inteiro;

        // Gera um arquivo Excel com uma aba por relatório
        public static byte[] Excel(params Relatorio[] relatorios)
        {
            using var pasta = new XLWorkbook();
            foreach (var r in relatorios)
            {
                var nomeAba = new string(r.Titulo.Where(c => !"[]:*?/\\".Contains(c)).ToArray());
                if (nomeAba.Length > 31) nomeAba = nomeAba[..31];
                var aba = pasta.Worksheets.Add(nomeAba);

                for (var c = 0; c < r.Colunas.Count; c++)
                {
                    var celula = aba.Cell(1, c + 1);
                    celula.Value = r.Colunas[c].Nome;
                    celula.Style.Font.Bold = true;
                    celula.Style.Fill.BackgroundColor = XLColor.FromHtml("#E8F1EA");
                }

                for (var l = 0; l < r.Linhas.Count; l++)
                {
                    for (var c = 0; c < r.Colunas.Count; c++)
                    {
                        var celula = aba.Cell(l + 2, c + 1);
                        var valor = c < r.Linhas[l].Length ? r.Linhas[l][c] : null;
                        switch (valor)
                        {
                            case null: break;
                            case DateTime d: celula.Value = d; celula.Style.DateFormat.Format = "dd/mm/yyyy"; break;
                            case decimal m: celula.Value = m; break;
                            case double x: celula.Value = x; break;
                            case int i: celula.Value = i; break;
                            case long n: celula.Value = n; break;
                            default: celula.Value = Convert.ToString(valor, Br); break;
                        }
                        switch (r.Colunas[c].Formato)
                        {
                            case FormatoColuna.Dinheiro: celula.Style.NumberFormat.Format = "\"R$\" #,##0.00"; break;
                            case FormatoColuna.Numero: celula.Style.NumberFormat.Format = "#,##0.00"; break;
                            case FormatoColuna.Inteiro: celula.Style.NumberFormat.Format = "#,##0"; break;
                        }
                    }
                }

                aba.SheetView.FreezeRows(1);
                if (r.Linhas.Count > 0) aba.Range(1, 1, r.Linhas.Count + 1, r.Colunas.Count).SetAutoFilter();
                aba.Columns().AdjustToContents(1, Math.Min(r.Linhas.Count + 1, 300), 8, 60);
            }

            using var memoria = new MemoryStream();
            pasta.SaveAs(memoria);
            return memoria.ToArray();
        }
    }
}
