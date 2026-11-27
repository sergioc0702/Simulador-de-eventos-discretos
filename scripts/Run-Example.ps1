$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'Get-Dotnet.ps1')
$dotnetExecutable = Get-SimuladorDotnet
Push-Location (Join-Path $PSScriptRoot '..')
try {
    & $dotnetExecutable run --project samples/Simulador.Sample -c Release
    if ($LASTEXITCODE -ne 0) { throw 'Falló el ejemplo.' }
} finally { Pop-Location }
