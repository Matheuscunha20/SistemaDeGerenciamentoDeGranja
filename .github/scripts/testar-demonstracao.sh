#!/usr/bin/env bash
# Entra na demonstração (fazenda de exemplo com dados) e abre as telas com dados de verdade,
# inclusive os detalhes de um lote, de um animal e de uma pesagem de lote.
# Uso: testar-demonstracao.sh http://localhost:8080
set -euo pipefail
URL="${1:-http://localhost:8080}"
COOKIES=$(mktemp)

PAGINA=$(curl -fsS -c "$COOKIES" "$URL/")
TOKEN=$(echo "$PAGINA" | grep -o '<input[^>]*__RequestVerificationToken[^>]*>' | head -1 | sed -n 's/.*value="\([^"]*\)".*/\1/p')
if [ -z "$TOKEN" ]; then echo "Não achei o botão da demonstração."; exit 1; fi

CODIGO=$(curl -s -o /dev/null -w "%{http_code}" -b "$COOKIES" -c "$COOKIES" \
  --data-urlencode "__RequestVerificationToken=$TOKEN" "$URL/Demonstracao/Entrar")
echo "Entrar na demonstração -> $CODIGO"
[ "$CODIGO" = "302" ] || exit 1

abrir() {
  local codigo
  codigo=$(curl -s -o /tmp/demo.html -w "%{http_code}" -b "$COOKIES" "$URL$1")
  echo "$1 -> $codigo"
  [ "$codigo" = "200" ]
}

abrir /
grep -q "Demonstração" /tmp/demo.html || { echo "Faixa da demonstração não apareceu."; exit 1; }
abrir /Lotes
LOTE=$(grep -o '/Lotes/Details/[0-9]*' /tmp/demo.html | head -1)
abrir /Animais
ANIMAL=$(grep -o '/Animais/Details/[0-9]*' /tmp/demo.html | head -1)
for pagina in "$LOTE" "$ANIMAL" "${LOTE/Lotes\/Details/Pesagens\/Lote}" /Agenda /Agenda?dias=90 /Reproducao "/Reproducao?aba=historico" \
              /Financeiro /Financeiro/Contas /Financeiro/Resultados /Estoque /Vacinacoes /Saude /Busca?q=NEL /Historico \
              /Relatorios/Ver/financeiro /Relatorios/Ver/rebanho /Relatorios/ExportarTudo; do
  abrir "$pagina"
done

# Bloqueios da demonstração
CODIGO=$(curl -s -o /dev/null -w "%{redirect_url}" -b "$COOKIES" "$URL/Identity/Account/Manage")
echo "Conta na demonstração -> $CODIGO"
case "$CODIGO" in *demonstracao=bloqueado*) ;; *) echo "A demonstração deveria bloquear a troca de e-mail/senha."; exit 1 ;; esac
echo "Demonstração OK."
