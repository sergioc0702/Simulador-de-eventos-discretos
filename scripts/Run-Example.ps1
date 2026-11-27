param([ValidateSet('line', 'network')][string]$Scenario = 'line')
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'Get-Dotnet.ps1')
$dotnetExecutable = Get-SimuladorDotnet
Push-Location (Join-Path $PSScriptRoot '..')
try {
    $exampleArguments = @()
    if ($Scenario -eq 'network') { $exampleArguments = @('--network') }
    & $dotnetExecutable run --project samples/Simulador.Sample -c Release -- @exampleArguments
    if ($LASTEXITCODE -ne 0) { throw 'Falló el ejemplo.' }
} finally { Pop-Location }
