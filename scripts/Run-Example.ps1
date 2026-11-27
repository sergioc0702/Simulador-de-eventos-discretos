param([ValidateSet('line', 'network', 'persistence')][string]$Scenario = 'line')
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'Get-Dotnet.ps1')
$dotnetExecutable = Get-SimuladorDotnet
Push-Location (Join-Path $PSScriptRoot '..')
try {
    $exampleArguments = @()
    if ($Scenario -eq 'network') { $exampleArguments = @('--network') }
    if ($Scenario -eq 'persistence') { $exampleArguments = @('--persistence') }
    & $dotnetExecutable run --project samples/Simulador.Sample -c Release -- @exampleArguments
    if ($LASTEXITCODE -ne 0) { throw 'Falló el ejemplo.' }
} finally { Pop-Location }
