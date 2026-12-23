#!/usr/bin/env bash
# LGPD: cria uma conta, exclui a conta (o dono apaga a fazenda inteira) e confere que não entra mais.
# Uso: testar-exclusao.sh http://localhost:8080
set -euo pipefail
URL="${1:-http://localhost:8080}"
COOKIES=$(mktemp)
EMAIL="${EMAIL_TESTE:-exclusao-ci@exemplo.com.br}"
SENHA="Rebanho@2026"
FAZENDA="Fazenda Para Excluir"

token() { grep -o 'name="__RequestVerificationToken" type="hidden" value="[^"]*"' | head -1 | sed 's/.*value="\(.*\)"/\1/'; }

T=$(curl -s -c "$COOKIES" "$URL/Identity/Account/Register" | token)
curl -s -o /dev/null -b "$COOKIES" -c "$COOKIES" --data-urlencode "__RequestVerificationToken=$T" \
  --data-urlencode "Input.NomeFazenda=$FAZENDA" --data-urlencode "Input.Email=$EMAIL" \
  --data-urlencode "Input.Senha=$SENHA" --data-urlencode "Input.ConfirmarSenha=$SENHA" \
  --data-urlencode "Input.AceitoTermos=true" "$URL/Identity/Account/Register"

# Cadastra um animal para ter dados na fazenda
PAGINA=$(curl -s -b "$COOKIES" "$URL/Animais/Create")
T=$(echo "$PAGINA" | token)
ESPECIE=$(echo "$PAGINA" | grep -o '<option value="[0-9][0-9]*"' | head -1 | grep -o '[0-9][0-9]*')
RACA=$(curl -s -b "$COOKIES" "$URL/Animais/RacasPorEspecie?especieId=$ESPECIE" | grep -o '"id":[0-9]*' | head -1 | cut -d: -f2)
CODIGO=$(curl -s -o /dev/null -w "%{http_code}" -b "$COOKIES" --data-urlencode "__RequestVerificationToken=$T" \
  --data-urlencode "TagIdentificacao=EXC-01" --data-urlencode "Sexo=Fêmea" --data-urlencode "PesoAtual=300" \
  --data-urlencode "StatusSaude=Saudável" --data-urlencode "DataNascimento=2024-01-01" --data-urlencode "RacaId=$RACA" "$URL/Animais/Create")
echo "Animal de teste -> $CODIGO"
[ "$CODIGO" = "302" ] || { echo "Não consegui cadastrar o animal de teste."; exit 1; }

T=$(curl -s -b "$COOKIES" "$URL/Identity/Account/Manage/Privacidade" | token)
CODIGO=$(curl -s -o /tmp/exclusao.html -w "%{http_code}" -b "$COOKIES" -c "$COOKIES" --data-urlencode "__RequestVerificationToken=$T" \
  --data-urlencode "Confirmacao=$FAZENDA" --data-urlencode "Senha=$SENHA" "$URL/Identity/Account/Manage/Privacidade?handler=Excluir")
echo "Excluir conta -> $CODIGO"
[ "$CODIGO" = "302" ] || { grep -o 'text-danger[^<]*>[^<]*' /tmp/exclusao.html | head -5; exit 1; }

# A conta não existe mais: o login falha
T=$(curl -s -c "$COOKIES" "$URL/Identity/Account/Login" | token)
CODIGO=$(curl -s -o /dev/null -w "%{http_code}" -b "$COOKIES" -c "$COOKIES" --data-urlencode "__RequestVerificationToken=$T" \
  --data-urlencode "Input.Email=$EMAIL" --data-urlencode "Input.Senha=$SENHA" "$URL/Identity/Account/Login")
echo "Login depois de excluir -> $CODIGO (esperado 200, com erro)"
[ "$CODIGO" = "200" ] || exit 1
echo "Exclusão da conta OK."
