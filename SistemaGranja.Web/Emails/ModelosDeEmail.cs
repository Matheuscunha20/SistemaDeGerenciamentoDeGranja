using System.Net;

namespace SistemaGranja.Web.Emails
{
    // Textos dos e-mails do AgroArca, num visual simples que funciona em qualquer leitor de e-mail
    public static class ModelosDeEmail
    {
        public static (string Assunto, string Html) ConfirmarEmail(string link) => (
            "Confirme seu e-mail no AgroArca",
            Montar("Confirme seu e-mail",
                "Falta pouco! Clique no botão abaixo para confirmar o seu e-mail no AgroArca.",
                "Confirmar e-mail", link));

        public static (string Assunto, string Html) TrocarEmail(string link) => (
            "Confirme o seu novo e-mail no AgroArca",
            Montar("Confirme o novo e-mail",
                "Você pediu para trocar o e-mail da sua conta no AgroArca. Clique no botão para confirmar. Se não foi você, ignore esta mensagem.",
                "Confirmar novo e-mail", link));

        public static (string Assunto, string Html) RedefinirSenha(string link) => (
            "Redefinir sua senha do AgroArca",
            Montar("Redefinir senha",
                "Recebemos um pedido para redefinir a sua senha. Clique no botão para criar uma nova. Se não foi você, ignore esta mensagem: sua senha continua a mesma.",
                "Criar nova senha", link));

        public static (string Assunto, string Html) Convite(string nomeFazenda, string perfil, string link, int diasDeValidade) => (
            $"Convite para a equipe da {nomeFazenda} no AgroArca",
            Montar("Você foi convidado!",
                $"Você foi convidado(a) para a equipe da {nomeFazenda} no AgroArca, com o perfil {perfil}. Clique no botão para criar sua senha. O convite vale por {diasDeValidade} dias.",
                "Aceitar convite", link));

        // Resumo diário: tarefas de hoje e atrasadas da agenda
        public static (string Assunto, string Html) ResumoDiario(string nomeFazenda, DateTime hoje, IReadOnlyList<SistemaGranja.Services.Compromisso> itens, string? link)
        {
            var atrasados = itens.Count(i => i.Atrasado(hoje));
            var assunto = $"{nomeFazenda}: {itens.Count} {(itens.Count == 1 ? "tarefa" : "tarefas")} para hoje" + (atrasados > 0 ? $" ({atrasados} atrasada{(atrasados == 1 ? "" : "s")})" : "");
            var linhas = new System.Text.StringBuilder();
            foreach (var i in itens.Take(30))
            {
                var cor = i.Atrasado(hoje) ? "#b42318" : "#555";
                var quando = i.Atrasado(hoje) ? $" · atrasado desde {i.Data:dd/MM}" : "";
                var valor = i.Valor.HasValue ? $" · {i.Valor.Value.ToString("C", new System.Globalization.CultureInfo("pt-BR"))}" : "";
                linhas.Append($@"<tr><td style=""padding:8px 0;border-bottom:1px solid #eee"">
  <span style=""display:inline-block;min-width:78px;font-size:12px;font-weight:bold;color:#2e7d32"">{WebUtility.HtmlEncode(i.NomeDoTipo)}</span>
  <span style=""font-size:14px;color:#1f2a1f"">{WebUtility.HtmlEncode(i.Titulo)}</span><br>
  <span style=""font-size:12px;color:{cor}"">{WebUtility.HtmlEncode(i.Detalhe + valor + quando)}</span></td></tr>");
            }
            if (itens.Count > 30)
                linhas.Append($@"<tr><td style=""padding:8px 0;font-size:12px;color:#666"">E mais {itens.Count - 30} na agenda.</td></tr>");

            var botao = string.IsNullOrWhiteSpace(link) ? "" :
                $@"<p style=""margin:20px 0""><a href=""{WebUtility.HtmlEncode(link)}"" style=""background:#2e7d32;color:#fff;text-decoration:none;padding:12px 22px;border-radius:6px;display:inline-block;font-weight:bold"">Abrir a agenda</a></p>";

            var html = $@"<div style=""font-family:Arial,Helvetica,sans-serif;max-width:560px;margin:0 auto;padding:24px;color:#1f2a1f"">
  <div style=""font-size:22px;font-weight:bold;color:#2e7d32;margin-bottom:16px"">AgroArca</div>
  <h1 style=""font-size:20px;margin:0 0 4px"">Bom dia! Agenda de hoje</h1>
  <p style=""font-size:14px;color:#666;margin:0 0 16px"">{WebUtility.HtmlEncode(nomeFazenda)} · {hoje:dd/MM/yyyy}</p>
  <table style=""width:100%;border-collapse:collapse"">{linhas}</table>
  {botao}
  <hr style=""border:none;border-top:1px solid #ddd;margin:24px 0"">
  <p style=""font-size:12px;color:#888"">Você recebe este resumo como dono ou gerente. Para desligar, vá em Equipe e fazenda &gt; Dados da fazenda.</p>
</div>";
            return (assunto, html);
        }

        // Monta o HTML do e-mail. Todo texto é escapado (o nome da fazenda vem do usuário).
        public static string Montar(string titulo, string texto, string textoDoBotao, string link)
        {
            var t = WebUtility.HtmlEncode(titulo);
            var p = WebUtility.HtmlEncode(texto);
            var b = WebUtility.HtmlEncode(textoDoBotao);
            var l = WebUtility.HtmlEncode(link);
            return $@"<div style=""font-family:Arial,Helvetica,sans-serif;max-width:520px;margin:0 auto;padding:24px;color:#1f2a1f"">
  <div style=""font-size:22px;font-weight:bold;color:#2e7d32;margin-bottom:16px"">AgroArca</div>
  <h1 style=""font-size:20px;margin:0 0 12px"">{t}</h1>
  <p style=""font-size:15px;line-height:1.5;margin:0 0 24px"">{p}</p>
  <p style=""margin:0 0 24px""><a href=""{l}"" style=""background:#2e7d32;color:#fff;text-decoration:none;padding:12px 22px;border-radius:6px;display:inline-block;font-weight:bold"">{b}</a></p>
  <p style=""font-size:12px;color:#666;line-height:1.5"">Se o botão não funcionar, copie e cole este endereço no navegador:<br><span style=""word-break:break-all"">{l}</span></p>
  <hr style=""border:none;border-top:1px solid #ddd;margin:24px 0"">
  <p style=""font-size:12px;color:#888"">AgroArca · Cuide do seu rebanho como um bom pastor.</p>
</div>";
        }
    }
}
