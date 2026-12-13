param(
    [Parameter(Mandatory)][string]$Csv,
    [ValidateRange(1, 86400)][int]$ExpectedSeconds = 86400,
    [int]$WaitForProcess = 0
)

$ErrorActionPreference = 'Stop'
$path = (Resolve-Path -LiteralPath $Csv).Path
if ($WaitForProcess -gt 0) {
    $process = Get-Process -Id $WaitForProcess -ErrorAction SilentlyContinue
    if ($process) {
        if ($process.ProcessName -notin 'Simulador.Benchmarks', 'dotnet') {
            throw 'El proceso seleccionado no corresponde al ensayo.'
        }
        $process.WaitForExit()
    }
}

$rows = @(Import-Csv -LiteralPath $path)
if (!$rows.Count) { throw 'El ensayo no produjo muestras.' }
$last = $rows[-1]
$valid = $last.status -eq 'OK' -and [long]$last.seconds -ge $ExpectedSeconds
$previous = -1L
foreach ($row in $rows) {
    $count = [long]$row.completed
    if ($count -le $previous -or [long]$row.events -ne 2 * $count -or
        ($row -ne $last -and $row.status -ne 'RUN')) { $valid = $false }
    $previous = $count
}
$result = if ($valid) { 'OK' } else { 'INCOMPLETO O CON ERROR' }
$window = [Math]::Min(60, [Math]::Max(1, [int][Math]::Floor($rows.Count / 2)))
$report = @(
    "# Ensayo del motor · $result"
    ''
    "Inicio UTC $($rows[0].utc). Última muestra UTC $($last.utc)."
    "Duración registrada $($last.seconds) de $ExpectedSeconds s. Estado final del motor $($last.status)."
    "Eventos $($last.events). Salidas $($last.completed). Muestras $($rows.Count)."
    ''
    "| Memoria (MiB) | Media inicial | Media final | Máximo |"
    "|---|---:|---:|---:|"
    foreach ($field in 'managed_bytes','private_bytes','working_bytes') {
        $firstMean = ($rows | Select-Object -First $window | Measure-Object $field -Average).Average
        $lastMean = ($rows | Select-Object -Last $window | Measure-Object $field -Average).Average
        $peak = ($rows | Measure-Object $field -Maximum).Maximum
        '| {0} | {1:F2} | {2:F2} | {3:F2} |' -f $field, ($firstMean / 1MB), ($lastMean / 1MB), ($peak / 1MB)
    }
    ''
    "Cada media usa $window muestras. El estado OK verifica la duración y las comprobaciones de la línea."
    'La evolución de memoria debe revisarse por separado. Esta prueba no incluye la interfaz WPF.'
)
$report
if (!$valid) { exit 1 }
