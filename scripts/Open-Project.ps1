param([Parameter(Mandatory)][string]$Path)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'Get-Dotnet.ps1')
$dotnetExecutable = Get-SimuladorDotnet
$projectPath = [System.IO.Path]::GetFullPath($Path)
Push-Location (Join-Path $PSScriptRoot '..')
try {
    & $dotnetExecutable run --project samples/Simulador.Sample -c Release -- --project $projectPath
    if ($LASTEXITCODE -ne 0) { throw 'No se pudo abrir o ejecutar el proyecto.' }
} finally { Pop-Location }
