#!/usr/bin/env bash
# Gera um backup do banco do AgroArca, compactado e criptografado.
# Uso: backup-banco.sh <pasta-de-saida>
# Variáveis: BANCO_HOST, BANCO_PORTA (4000), BANCO_USUARIO, BANCO_SENHA,
#            BANCO_NOME (AgroArcaDB), BACKUP_SENHA, BANCO_SSL (REQUIRED ou DISABLED)
#
# Para abrir um backup no seu computador (Git Bash ou Linux):
#   openssl enc -d -aes-256-cbc -pbkdf2 -iter 200000 -in arquivo.sql.gz.enc -out arquivo.sql.gz
#   gunzip arquivo.sql.gz        # gera o arquivo.sql, que pode ser importado no MySQL
set -euo pipefail

PASTA="${1:-backup}"
PORTA="${BANCO_PORTA:-4000}"
NOME="${BANCO_NOME:-AgroArcaDB}"
SSL="${BANCO_SSL:-REQUIRED}"
: "${BANCO_HOST:?Informe BANCO_HOST}"
: "${BANCO_USUARIO:?Informe BANCO_USUARIO}"
: "${BACKUP_SENHA:?Informe BACKUP_SENHA}"

mkdir -p "$PASTA"
ARQUIVO="$PASTA/agroarca-$(date -u +%Y-%m-%d-%H%M).sql.gz.enc"

# A senha do banco vai por variável de ambiente, nunca aparece no log
# Sem --single-transaction: o TiDB não aceita os "savepoints" que ela usa.
# O backup roda de madrugada, quando ninguém está lançando dados.
export MYSQL_PWD="${BANCO_SENHA:-}"

mysqldump \
  --host="$BANCO_HOST" --port="$PORTA" --user="$BANCO_USUARIO" \
  --ssl-mode="$SSL" \
  --skip-lock-tables --no-tablespaces \
  --set-gtid-purged=OFF --column-statistics=0 \
  --skip-routines --triggers \
  --databases "$NOME" \
  | gzip -9 \
  | openssl enc -aes-256-cbc -pbkdf2 -iter 200000 -salt -pass env:BACKUP_SENHA -out "$ARQUIVO"

TAMANHO=$(stat -c %s "$ARQUIVO")
if [ "$TAMANHO" -lt 200 ]; then
  echo "Backup muito pequeno ($TAMANHO bytes): algo deu errado."
  exit 1
fi
echo "Backup gerado: $ARQUIVO ($TAMANHO bytes)"
