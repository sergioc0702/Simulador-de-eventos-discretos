# Compara la línea L1 de una rama base con el código actual: pares intercalados base/actual,
# medianas y razón pareada. Sale con código 1 si la regresión pasa del 3 %.
param(
    [string]$BaseRef = 'programa-flexsim',
    [ValidateRange(3, 40)][int]$Pairs = 15
)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'Get-Dotnet.ps1')
$dotnetExecutable = Get-SimuladorDotnet
$root = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
$baseDirectory = Join-Path $root ('artifacts/l1-base-' + [DateTime]::UtcNow.ToString('yyyyMMddHHmmss'))
$benchmark = 'benchmarks/Simulador.Benchmarks'
$dll = 'benchmarks/Simulador.Benchmarks/bin/Release/net10.0/Simulador.Benchmarks.dll'
$regression = $false

function Get-LineRate([string]$path) {
    $json = & $dotnetExecutable $path --line
    if ($LASTEXITCODE -ne 0) { throw "Falló el benchmark $path." }
    return [double](($json -join "`n") | ConvertFrom-Json).EventsPerSecond
}

function Get-Median([double[]]$values) {
    $sorted = @($values | Sort-Object)
    $count = $sorted.Count
    if ($count % 2 -eq 1) { return $sorted[[int][Math]::Floor($count / 2)] }
    return ($sorted[[int]($count / 2) - 1] + $sorted[[int]($count / 2)]) / 2
}

Push-Location $root
try {
    git worktree prune
    git worktree add --detach $baseDirectory $BaseRef | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "No se pudo preparar la base '$BaseRef'." }
    & $dotnetExecutable build (Join-Path $baseDirectory $benchmark) -c Release --verbosity quiet
    if ($LASTEXITCODE -ne 0) { throw 'Falló la compilación de la base.' }
    & $dotnetExecutable build $benchmark -c Release --verbosity quiet
    if ($LASTEXITCODE -ne 0) { throw 'Falló la compilación actual.' }

    $baseRates = @(); $currentRates = @(); $ratios = @()
    for ($pair = 1; $pair -le $Pairs; $pair++) {
        $baseRate = Get-LineRate (Join-Path $baseDirectory $dll)
        $currentRate = Get-LineRate (Join-Path $root $dll)
        $baseRates += $baseRate
        $currentRates += $currentRate
        $ratios += $currentRate / $baseRate
        Write-Output ('{0,2}  base {1,12:N0}  actual {2,12:N0}  {3:+0.0;-0.0} %' -f $pair, $baseRate, $currentRate, (($currentRate / $baseRate - 1) * 100))
    }
    $ratio = Get-Median $ratios
    Write-Output ('Mediana base {0:N0} · actual {1:N0} eventos/s · razón pareada {2:+0.0;-0.0} %' -f
        (Get-Median $baseRates), (Get-Median $currentRates), (($ratio - 1) * 100))
    if ($ratio -lt 0.97) {
        Write-Output 'Regresión mayor que 3 %: revisa antes de integrar.'
        $regression = $true
    }
} finally {
    if (Test-Path -LiteralPath $baseDirectory) { git worktree remove --force $baseDirectory }
    Pop-Location
}
if ($regression) { exit 1 }
