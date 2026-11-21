# Cria no Documenso local a conta e o token de API que a API e o Worker usam.
# Rodar depois do `up` do compose. Pode rodar de novo: o que já existe é mantido.
#
# Login no Documenso (http://localhost:10011): assinatura@medora.local / medora_dev
#
# Uso (PowerShell): .\tools\documenso\criar-conta-dev.ps1
# Se a execução de scripts estiver bloqueada:
#   powershell -ExecutionPolicy Bypass -File .\tools\documenso\criar-conta-dev.ps1

$ErrorActionPreference = 'Stop'

$Dir = $PSScriptRoot
$Container = 'medora_documenso'
$HealthUrl = 'http://localhost:10011/api/health'

# Precisa bater com Documenso:ApiKey nos appsettings da API e do Worker.
$Token = 'api_medoradev0000000'

$Runtime = $null
foreach ($nome in 'podman', 'docker') {
    $cmd = Get-Command $nome -ErrorAction SilentlyContinue
    if ($cmd) { $Runtime = $cmd.Source; break }
}
if (-not $Runtime) {
    Write-Error 'Nem podman nem docker encontrados.'
    exit 1
}

function Test-Documenso {
    try {
        $r = Invoke-WebRequest -Uri $HealthUrl -UseBasicParsing -TimeoutSec 3
        return ($r.StatusCode -ge 200 -and $r.StatusCode -lt 300)
    } catch {
        return $false
    }
}

Write-Host 'Esperando o Documenso subir...'
$ok = $false
for ($i = 0; $i -lt 60; $i++) {
    if (Test-Documenso) { $ok = $true; break }
    Start-Sleep -Seconds 2
}

if (-not $ok) {
    Write-Error "O Documenso não respondeu em http://localhost:10011. Ele está rodando?"
    exit 1
}

# Envia o .mjs por stdin em UTF-8 sem BOM (o padrão do Windows PowerShell 5.1 seria ASCII).
$OutputEncoding = [System.Text.UTF8Encoding]::new($false)
$script = Get-Content -Raw -Encoding UTF8 -Path (Join-Path $Dir 'conta-dev.mjs')

$script | & $Runtime exec -i -w /app/apps/remix `
    -e 'CONTA_NOME=Medora Assinatura Institucional' `
    -e 'CONTA_EMAIL=assinatura@medora.local' `
    -e 'CONTA_SENHA=medora_dev' `
    -e "CONTA_TOKEN=$Token" `
    $Container node --input-type=module

if ($LASTEXITCODE -ne 0) {
    Write-Error "Falha ao criar a conta (código $LASTEXITCODE)."
    exit $LASTEXITCODE
}