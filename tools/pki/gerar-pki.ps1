# Gera a cadeia de certificados simulada que o Documenso usa para assinar os PDFs.
#
# A senha dos .p12 vem de PKI_PASSPHRASE no compose/.env.
# Requer o openssl no PATH (ex.: o que vem com o Git for Windows em
# C:\Program Files\Git\usr\bin, ou `winget install ShiningLight.OpenSSL.Light`).
#
# Uso: .\tools\pki\gerar-pki.ps1 [-Force]

param([switch]$Force)

# Continue: o openssl escreve mensagens informativas no stderr, e com 'Stop' o
# Windows PowerShell 5.1 trataria isso como erro. O exit code é checado a mão.
$ErrorActionPreference = 'Continue'

$Dir = $PSScriptRoot
$Out = Join-Path $Dir 'out'
$EnvFile = Join-Path $Dir '..\..\compose\.env'

if (-not (Get-Command openssl -ErrorAction SilentlyContinue)) {
    # Procura nos lugares comuns (Git for Windows, instalador do OpenSSL, Scoop, Chocolatey).
    $candidatos = @(
        "$env:ProgramFiles\Git\usr\bin",
        "$env:ProgramFiles\Git\mingw64\bin",
        "C:\Programas\Git\mingw64\bin",
        "$env:ProgramFiles(x86)}\Git\usr\bin",
        "$env:LOCALAPPDATA\Programs\Git\usr\bin",
        "$env:ProgramFiles\OpenSSL-Win64\bin",
        "$env:ProgramFiles\OpenSSL\bin",
        "$env:USERPROFILE\scoop\apps\openssl\current\bin",
        "$env:ProgramData\chocolatey\bin"
    )
    foreach ($pasta in $candidatos) {
        if (Test-Path (Join-Path $pasta 'openssl.exe')) {
            $env:PATH = "$pasta;$env:PATH"
            Write-Host "openssl encontrado em $pasta"
            break
        }
    }
}
if (-not (Get-Command openssl -ErrorAction SilentlyContinue)) {
    Write-Error 'openssl não encontrado. Instale com: winget install ShiningLight.OpenSSL.Light (depois abra um novo terminal) ou instale o Git for Windows.'
    exit 1
}

if ((Test-Path $Out) -and -not $Force) {
    Write-Error "$Out já existe. Use -Force para apagar e gerar uma cadeia nova."
    exit 1
}

$Passphrase = $null
if (Test-Path $EnvFile) {
    $linha = Select-String -Path $EnvFile -Pattern '^PKI_PASSPHRASE=' | Select-Object -First 1
    if ($linha) { $Passphrase = $linha.Line.Substring('PKI_PASSPHRASE='.Length) }
}
if ([string]::IsNullOrEmpty($Passphrase)) {
    Write-Error 'Defina PKI_PASSPHRASE em compose/.env (ex.: openssl rand -base64 32).'
    exit 1
}
$env:PKI_PASSPHRASE = $Passphrase

if (Test-Path $Out) { Remove-Item -Recurse -Force $Out }
New-Item -ItemType Directory -Path $Out | Out-Null
Set-Location $Out

$DnAc = '/C=BR/O=Medora TCC/OU=PKI Simulada para Fins Academicos'
$DnTitular = '/C=BR/O=ICP-Brasil SIMULADA/OU=Medora TCC - NAO CREDENCIADA'

$extCnf = @'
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
'@

# UTF-8 sem BOM e finais de linha LF, para o openssl ler sem surpresas.
[System.IO.File]::WriteAllText(
    (Join-Path $Out 'ext.cnf'),
    ($extCnf -replace "`r`n", "`n"),
    [System.Text.UTF8Encoding]::new($false))

function Invoke-OpenSsl {
    & openssl @args 2>$null
    if ($LASTEXITCODE -ne 0) {
        throw "openssl $($args[0]) falhou (código $LASTEXITCODE)."
    }
}

# Emitir <nome> <bits> <dias> <subject> <secao do ext.cnf> [<quem assina>]
# Sem "quem assina", o certificado é assinado pela própria chave (a raiz).
function Emitir {
    param($Nome, $Bits, $Dias, $Subj, $Secao, $Ca = '')

    Invoke-OpenSsl req -new -newkey "rsa:$Bits" -nodes -sha256 `
        -keyout "$Nome.key" -out "$Nome.csr" -subj $Subj

    if ([string]::IsNullOrEmpty($Ca)) {
        Invoke-OpenSsl x509 -req -in "$Nome.csr" -sha256 -days $Dias -key "$Nome.key" `
            -extfile ext.cnf -extensions $Secao -out "$Nome.crt"
    } else {
        Invoke-OpenSsl x509 -req -in "$Nome.csr" -sha256 -days $Dias `
            -CA "$Ca.crt" -CAkey "$Ca.key" -CAcreateserial `
            -extfile ext.cnf -extensions $Secao -out "$Nome.crt"
    }
}

Emitir root 4096 7300 "$DnAc/CN=AC Raiz Simulada Medora - NAO CREDENCIADA ICP-BRASIL" raiz
Emitir intermediate 4096 3650 "$DnAc/CN=AC Simulada Medora v1 - NAO CREDENCIADA ICP-BRASIL" intermediaria root
Emitir platform 2048 825 "$DnTitular/CN=MEDORA DEMO NAO CREDENCIADA ICP-BRASIL:00000000000000" platform intermediate
Emitir doctor-demo 2048 825 "$DnTitular/CN=MEDICO DEMO MEDORA NAO CREDENCIADA ICP-BRASIL:11111111111" doctor intermediate

# chain.pem = intermediate.crt + root.crt
$bytes = [System.IO.File]::ReadAllBytes((Join-Path $Out 'intermediate.crt')) +
         [System.IO.File]::ReadAllBytes((Join-Path $Out 'root.crt'))
[System.IO.File]::WriteAllBytes((Join-Path $Out 'chain.pem'), $bytes)

foreach ($nome in 'platform', 'doctor-demo') {
    Invoke-OpenSsl pkcs12 -export -inkey "$nome.key" -in "$nome.crt" -certfile chain.pem `
        -out "$nome.p12" -passout env:PKI_PASSPHRASE
}

Remove-Item ext.cnf
& openssl verify -CAfile root.crt -untrusted intermediate.crt platform.crt doctor-demo.crt
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Write-Host "Pronto. O Documenso lê $Out\platform.p12."