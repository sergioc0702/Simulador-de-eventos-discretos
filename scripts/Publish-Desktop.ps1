param([string]$OutputDirectory = 'artifacts/desktop-history')
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'Get-Dotnet.ps1')
$dotnetExecutable = Get-SimuladorDotnet
Push-Location (Join-Path $PSScriptRoot '..')
try {
    & $dotnetExecutable publish src/Simulador.Desktop -c Release -r win-x64 --self-contained true -o $OutputDirectory
    if ($LASTEXITCODE -ne 0) { throw 'Falló la publicación del editor.' }
} finally { Pop-Location }
