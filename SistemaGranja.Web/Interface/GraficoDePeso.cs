using System.Globalization;
using System.Net;
using System.Text;
using Microsoft.AspNetCore.Html;
using SistemaGranja.Services;

namespace SistemaGranja.Web.Interface
{
    // Gráfico de linha do peso ao longo do tempo: SVG montado no servidor, sem bibliotecas.
    // Uso na tela: @GraficoDePeso.Svg(pontos)
    public static class GraficoDePeso
    {
        private const double Largura = 600, Altura = 200, Esq = 46, Dir = 14, Topo = 14, Base = 28;
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        private static readonly CultureInfo Br = new("pt-BR");

        public static IHtmlContent Svg(IReadOnlyList<PontoDePeso>? pontos, string unidade = "kg")
        {
            if (pontos == null || pontos.Count == 0) return HtmlString.Empty;

            var min = pontos.Min(p => p.PesoKg);
            var max = pontos.Max(p => p.PesoKg);
            if (max - min < 1) { min -= 1; max += 1; }
            var folga = (max - min) * 0.1;
            min = Math.Max(0, min - folga);
            max += folga;

            var inicio = pontos[0].Data;
            var fim = pontos[^1].Data;
            var dias = Math.Max(1, (fim - inicio).TotalDays);

            double X(DateTime d) => pontos.Count == 1
                ? Esq + (Largura - Esq - Dir) / 2
                : Esq + (d - inicio).TotalDays / dias * (Largura - Esq - Dir);
            double Y(double v) => Topo + (1 - (v - min) / (max - min)) * (Altura - Topo - Base);
            static string N(double v) => v.ToString("0.#", Inv);
            static string T(string s) => WebUtility.HtmlEncode(s);

            var descricao = $"Evolução de {pontos[0].PesoKg.ToString("N1", Br)} {unidade} até {pontos[^1].PesoKg.ToString("N1", Br)} {unidade}";
            var svg = new StringBuilder();
            svg.Append($"<svg class=\"grafico-peso\" viewBox=\"0 0 {N(Largura)} {N(Altura)}\" role=\"img\" aria-label=\"{T(descricao)}\">");

            foreach (var m in new[] { min, (min + max) / 2, max })
            {
                svg.Append($"<line x1=\"{N(Esq)}\" x2=\"{N(Largura - Dir)}\" y1=\"{N(Y(m))}\" y2=\"{N(Y(m))}\" class=\"grafico-peso-grade\"/>");
                svg.Append($"<text x=\"{N(Esq - 6)}\" y=\"{N(Y(m))}\" class=\"grafico-peso-eixo\" text-anchor=\"end\" dominant-baseline=\"middle\">{T(m.ToString("N0", Br))}</text>");
            }

            svg.Append($"<text x=\"{N(Esq)}\" y=\"{N(Altura - 8)}\" class=\"grafico-peso-eixo\">{inicio:dd/MM/yy}</text>");
            if (pontos.Count > 1)
            {
                svg.Append($"<text x=\"{N(Largura - Dir)}\" y=\"{N(Altura - 8)}\" class=\"grafico-peso-eixo\" text-anchor=\"end\">{fim:dd/MM/yy}</text>");
                var linha = string.Join(" ", pontos.Select(p => $"{N(X(p.Data))},{N(Y(p.PesoKg))}"));
                svg.Append($"<polyline points=\"{linha}\" class=\"grafico-peso-linha\"/>");
            }

            foreach (var p in pontos)
                svg.Append($"<circle cx=\"{N(X(p.Data))}\" cy=\"{N(Y(p.PesoKg))}\" r=\"4\" class=\"grafico-peso-ponto\"><title>{p.Data:dd/MM/yyyy}: {T(p.PesoKg.ToString("N1", Br))} {unidade}</title></circle>");

            svg.Append("</svg>");
            return new HtmlString(svg.ToString());
        }
    }
}
