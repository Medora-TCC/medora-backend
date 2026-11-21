#!/usr/bin/env bash
# Cria no Documenso local a conta e o token de API que a API e o Worker usam.
# Rodar depois do `up` do compose. Pode rodar de novo: o que já existe é mantido.
#
# Login no Documenso (http://localhost:10011): assinatura@medora.local / medora_dev
#
# Uso: tools/documenso/criar-conta-dev.sh

set -euo pipefail

DIR="$(cd "$(dirname "$0")" && pwd)"
CONTAINER=medora_documenso

# Precisa bater com Documenso:ApiKey nos appsettings da API e do Worker.
TOKEN=api_medoradev0000000

RUNTIME="$(command -v podman || command -v docker || true)"
if [[ -z "$RUNTIME" ]]; then
  echo "Nem podman nem docker encontrados." >&2
  exit 1
fi

echo "Esperando o Documenso subir..."
for _ in $(seq 60); do
  curl -sf http://localhost:10011/api/health > /dev/null && break
  sleep 2
done

if ! curl -sf http://localhost:10011/api/health > /dev/null; then
  echo "O Documenso não respondeu em http://localhost:10011. Ele está rodando?" >&2
  exit 1
fi

"$RUNTIME" exec -i -w /app/apps/remix \
  -e CONTA_NOME="Medora Assinatura Institucional" \
  -e CONTA_EMAIL=assinatura@medora.local \
  -e CONTA_SENHA=medora_dev \
  -e CONTA_TOKEN="$TOKEN" \
  "$CONTAINER" node --input-type=module < "$DIR/conta-dev.mjs"
