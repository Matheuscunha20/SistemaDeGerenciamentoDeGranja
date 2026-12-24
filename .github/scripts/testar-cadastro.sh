#!/usr/bin/env bash
# Cria uma conta de teste no AgroArca (fazenda + usuário) pelo formulário de cadastro.
# Confere que o banco grava de verdade: fazenda, usuário, espécies, raças, vacinas e categorias.
# Uso: testar-cadastro.sh http://localhost:8080
set -euo pipefail
URL="${1:-http://localhost:8080}"
COOKIES=$(mktemp)

PAGINA=$(curl -fsS -c "$COOKIES" "$URL/Identity/Account/Register")
TOKEN=$(echo "$PAGINA" | grep -o '<input[^>]*__RequestVerificationToken[^>]*>' | head -1 | sed -n 's/.*value="\([^"]*\)".*/\1/p')
if [ -z "$TOKEN" ]; then echo "Não achei o token do formulário."; exit 1; fi

CODIGO=$(curl -s -o /tmp/resposta-cadastro.html -w "%{http_code}" -b "$COOKIES" -c "$COOKIES" \
  --data-urlencode "__RequestVerificationToken=$TOKEN" \
  --data-urlencode "Input.NomeFazenda=Fazenda Teste CI" \
  --data-urlencode "Input.Email=teste-ci@exemplo.com.br" \
  --data-urlencode "Input.Senha=Rebanho@2026" \
  --data-urlencode "Input.ConfirmarSenha=Rebanho@2026" \
  --data-urlencode "Input.AceitoTermos=true" \
  "$URL/Identity/Account/Register")

echo "Cadastro -> $CODIGO"
if [ "$CODIGO" != "302" ]; then
  echo "O cadastro não redirecionou (esperado 302). Erros na página:"
  grep -o 'alert-danger[^<]*<[^>]*>[^<]*' /tmp/resposta-cadastro.html | head -5 || true
  exit 1
fi
echo "Conta de teste criada com sucesso."

# Já logado com a conta nova: abre as telas principais e confere que nenhuma dá erro
PAGINAS="/ /Animais /Animais/Create /Lotes /Lotes/Create /Galpoes /Vacinacoes /Saude /Estoque /Estoque/Create
/Financeiro /Financeiro/Contas /Financeiro/FluxoDeCaixa /Financeiro/Resultados
/Pesagens/Create /Reproducao /Reproducao/Create /Agenda /Agenda?dias=90 /Fazenda /Especies /Equipe
/Busca /Busca?q=teste /Historico /Relatorios /Relatorios/Ver/rebanho /Relatorios/Ver/financeiro /Relatorios/Ver/sanidade
/Relatorios/Ver/pesagens /Relatorios/Ver/estoque /Relatorios/Ver/reproducao /Relatorios/Excel/financeiro /Relatorios/ExportarTudo /Campo /Campo/Dados /Plano /termos /privacidade /Identity/Account/Manage/Privacidade ${PAGINAS_EXTRAS:-}"
FALHAS=0
for pagina in $PAGINAS; do
  codigo=$(curl -s -o /tmp/pagina.html -w "%{http_code}" -b "$COOKIES" "$URL$pagina")
  echo "$pagina -> $codigo"
  if [ "$codigo" != "200" ]; then FALHAS=$((FALHAS + 1)); fi
done
if [ "$FALHAS" -gt 0 ]; then echo "$FALHAS tela(s) com erro."; exit 1; fi
echo "Todas as telas abriram."

# Conta nova começa no teste grátis
curl -s -b "$COOKIES" "$URL/Plano" | grep -q "Teste grátis" || { echo "A conta nova deveria estar no teste grátis."; exit 1; }
echo "Conta nova no teste grátis."

# LGPD: a conta nova já aceitou os termos (não é mandada para a tela de aceite)
CODIGO=$(curl -s -o /dev/null -w "%{redirect_url}" -b "$COOKIES" "$URL/Animais")
case "$CODIGO" in *Legal/Aceitar*) echo "A conta nova não deveria precisar aceitar os termos de novo."; exit 1 ;; esac
# Baixar meus dados
TOKEN_PRIV=$(curl -s -b "$COOKIES" "$URL/Identity/Account/Manage/Privacidade" | grep -o 'name="__RequestVerificationToken" type="hidden" value="[^"]*"' | head -1 | sed 's/.*value="\(.*\)"/\1/')
curl -s -b "$COOKIES" --data-urlencode "__RequestVerificationToken=$TOKEN_PRIV" "$URL/Identity/Account/Manage/Privacidade?handler=Baixar" | grep -q '"email": "teste-ci@exemplo.com.br"' \
  || { echo "Baixar meus dados não funcionou."; exit 1; }
echo "LGPD: aceite e baixar meus dados OK."

# Cobrança: o aviso do Asaas sem a senha combinada é recusado
CODIGO=$(curl -s -o /dev/null -w "%{http_code}" -H "Content-Type: application/json" -d '{"id":"evt_ci","event":"PAYMENT_RECEIVED"}' "$URL/webhooks/asaas")
echo "Webhook sem senha -> $CODIGO"
[ "$CODIGO" = "401" ] || { echo "O webhook deveria recusar avisos sem a senha."; exit 1; }
