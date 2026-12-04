param(
    [ValidateRange(3, 20)][int]$Repetitions = 9
)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'Get-Dotnet.ps1')
$dotnetExecutable = Get-SimuladorDotnet
Push-Location (Join-Path $PSScriptRoot '..')
try {
    & $dotnetExecutable build src/Simulador.Desktop -c Release --verbosity quiet
    if ($LASTEXITCODE -ne 0) { throw 'Falló la compilación del escritorio.' }
    $desktopPath = (Resolve-Path src/Simulador.Desktop/bin/Release/net10.0-windows/Simulador.Desktop.exe).Path
    $artifactDirectory = [IO.Directory]::CreateDirectory((Join-Path (Get-Location) 'artifacts')).FullName
    $rawPath = Join-Path $artifactDirectory ('live-charts-l1-' + [Guid]::NewGuid().ToString('N') + '.json')
    $launcher = New-Object System.Diagnostics.ProcessStartInfo
    $launcher.FileName = $desktopPath
    $launcher.WorkingDirectory = (Get-Location).Path
    $launcher.Arguments = ('--measure-live-charts "{0}" {1}' -f $rawPath, $Repetitions)
    $launcher.UseShellExecute = $false
    $process = [Diagnostics.Process]::Start($launcher)
    try {
        $process.WaitForExit()
        if ($process.ExitCode -ne 0 -or !(Test-Path -LiteralPath $rawPath)) {
            $errorPath = $rawPath + '.error.txt'
            if (Test-Path -LiteralPath $errorPath) { throw (Get-Content -Raw -LiteralPath $errorPath) }
            throw 'Falló la medición de gráficas.'
        }
    }
    finally { $process.Dispose() }
    $data = Get-Content -Raw -LiteralPath $rawPath | ConvertFrom-Json
    function Get-Median($values) {
        $sorted = @($values | Sort-Object)
        return ($sorted[[Math]::Floor(($sorted.Count - 1) / 2)] + $sorted[[Math]::Floor($sorted.Count / 2)]) / 2
    }
    $folded = Get-Median ($data | Where-Object { !$_.Visible } | Select-Object -ExpandProperty EventsPerSecond)
    $visible = Get-Median ($data | Where-Object { $_.Visible } | Select-Object -ExpandProperty EventsPerSecond)
    [ordered]@{
        Repetitions = $Repetitions
        EventsPerRun = $data[0].Events
        FoldedEventsPerSecond = $folded
        VisibleEventsPerSecond = $visible
        PercentChange = 100 * ($visible / $folded - 1)
        MinimumLiveRefreshes = ($data | Where-Object Visible | Measure-Object -Property Refreshes -Minimum).Minimum
        RawData = $rawPath
    } | ConvertTo-Json
}
finally { Pop-Location }
