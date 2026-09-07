# seed-master.ps1
$repoRoot = Join-Path $PSScriptRoot ".."
Push-Location $repoRoot

try {
    $env:RUN_SEED = "true"
    dotnet test --filter "FullyQualifiedName~DatabaseSeeder"
}
finally {
    Remove-Item Env:RUN_SEED -ErrorAction SilentlyContinue
    Pop-Location
}