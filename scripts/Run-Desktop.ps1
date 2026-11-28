$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'Get-Dotnet.ps1')
$dotnetExecutable = Get-SimuladorDotnet
Push-Location (Join-Path $PSScriptRoot '..')
try {
    & $dotnetExecutable run --project src/Simulador.Desktop -c Release
    if ($LASTEXITCODE -ne 0) { throw 'No se pudo iniciar el editor.' }
} finally { Pop-Location }
