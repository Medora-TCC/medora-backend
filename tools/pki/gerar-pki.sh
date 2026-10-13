#!/usr/bin/env bash
# Gera a cadeia de certificados simulada que o Documenso usa para assinar os PDFs.
#
# A senha dos .p12 vem de PKI_PASSPHRASE no compose/.env.
#
# Uso: tools/pki/gerar-pki.sh [--force]

set -euo pipefail

DIR="$(cd "$(dirname "$0")" && pwd)"
OUT="$DIR/out"
ENV_FILE="$DIR/../../compose/.env"

if [[ -d "$OUT" && "${1:-}" != "--force" ]]; then
  echo "$OUT ja existe. Use --force para apagar e gerar uma cadeia nova." >&2
  exit 1
fi

PKI_PASSPHRASE="$(grep -E '^PKI_PASSPHRASE=' "$ENV_FILE" 2>/dev/null | cut -d= -f2- || true)"
if [[ -z "$PKI_PASSPHRASE" ]]; then
  echo "Defina PKI_PASSPHRASE em compose/.env (ex.: openssl rand -base64 32)." >&2
  exit 1
fi
export PKI_PASSPHRASE

rm -rf "$OUT"
mkdir -p "$OUT"
cd "$OUT"

DN_AC="/C=BR/O=Medora TCC/OU=PKI Simulada para Fins Academicos"
DN_TITULAR="/C=BR/O=ICP-Brasil SIMULADA/OU=Medora TCC - NAO CREDENCIADA"

cat > ext.cnf <<'EOF'
[raiz]
basicConstraints=critical,CA:TRUE
keyUsage=critical,keyCertSign,cRLSign
subjectKeyIdentifier=hash

[intermediaria]
basicConstraints=critical,CA:TRUE,pathlen:0
keyUsage=critical,keyCertSign,cRLSign
subjectKeyIdentifier=hash
authorityKeyIdentifier=keyid:always

[platform]
basicConstraints=critical,CA:FALSE
keyUsage=critical,digitalSignature,nonRepudiation
extendedKeyUsage=emailProtection
subjectKeyIdentifier=hash
authorityKeyIdentifier=keyid:always
subjectAltName=@san_platform

[doctor]
basicConstraints=critical,CA:FALSE
keyUsage=critical,digitalSignature,nonRepudiation
extendedKeyUsage=emailProtection
subjectKeyIdentifier=hash
authorityKeyIdentifier=keyid:always
subjectAltName=@san_doctor

# CNPJ (14 digitos)
[san_platform]
otherName.0=2.16.76.1.3.3;UTF8:00000000000000

# Pessoa fisica: 8 nascimento + 11 CPF + 11 NIS + 15 RG + 10 orgao/UF.
# Depois: numero do CRM, UF do CRM e especialidade.
[san_doctor]
otherName.0=2.16.76.1.3.1;UTF8:0101199011111111111000000000000000000000000000000000000
otherName.1=2.16.76.1.4.2.2.1;UTF8:999999
otherName.2=2.16.76.1.4.2.2.2;UTF8:RS
otherName.3=2.16.76.1.4.2.2.3;UTF8:99999
EOF

# emitir <nome> <bits> <dias> <subject> <secao do ext.cnf> <quem assina>
# Sem "quem assina", o certificado e assinado pela propria chave (a raiz).
emitir() {
  local nome="$1" bits="$2" dias="$3" subj="$4" secao="$5" ca="${6:-}"
  openssl req -new -newkey "rsa:$bits" -nodes -sha256 \
    -keyout "$nome.key" -out "$nome.csr" -subj "$subj" 2>/dev/null
  if [[ -z "$ca" ]]; then
    openssl x509 -req -in "$nome.csr" -sha256 -days "$dias" -key "$nome.key" \
      -extfile ext.cnf -extensions "$secao" -out "$nome.crt"
  else
    openssl x509 -req -in "$nome.csr" -sha256 -days "$dias" \
      -CA "$ca.crt" -CAkey "$ca.key" -CAcreateserial \
      -extfile ext.cnf -extensions "$secao" -out "$nome.crt"
  fi
}

emitir root 4096 7300 "$DN_AC/CN=AC Raiz Simulada Medora - NAO CREDENCIADA ICP-BRASIL" raiz
emitir intermediate 4096 3650 "$DN_AC/CN=AC Simulada Medora v1 - NAO CREDENCIADA ICP-BRASIL" intermediaria root
emitir platform 2048 825 "$DN_TITULAR/CN=MEDORA DEMO NAO CREDENCIADA ICP-BRASIL:00000000000000" platform intermediate
emitir doctor-demo 2048 825 "$DN_TITULAR/CN=MEDICO DEMO MEDORA NAO CREDENCIADA ICP-BRASIL:11111111111" doctor intermediate

cat intermediate.crt root.crt > chain.pem

for nome in platform doctor-demo; do
  openssl pkcs12 -export -inkey "$nome.key" -in "$nome.crt" -certfile chain.pem \
    -out "$nome.p12" -passout env:PKI_PASSPHRASE
done

rm ext.cnf
openssl verify -CAfile root.crt -untrusted intermediate.crt platform.crt doctor-demo.crt
echo "Pronto. O Documenso le $OUT/platform.p12."
