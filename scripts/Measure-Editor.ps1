param([ValidateRange(1, 20)][int]$Repetitions = 5)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'Get-Dotnet.ps1')
$dotnetExecutable = Get-SimuladorDotnet
Push-Location (Join-Path $PSScriptRoot '..')
try {
    & $dotnetExecutable build benchmarks/Simulador.Editor.Benchmarks -c Release
    if ($LASTEXITCODE -ne 0) { throw 'Falló la compilación del benchmark de edición.' }
    $benchmarkPath = 'benchmarks/Simulador.Editor.Benchmarks/bin/Release/net10.0/Simulador.Editor.Benchmarks.dll'
    $samples = @()
    for ($iteration = 0; $iteration -lt $Repetitions; $iteration++) {
        $result = & $dotnetExecutable $benchmarkPath
        if ($LASTEXITCODE -ne 0) { throw 'Falló el escenario de edición.' }
        $samples += ($result | ConvertFrom-Json)
    }
    $orderedTimes = @($samples.ElapsedMilliseconds | Sort-Object)
    $median = if ($orderedTimes.Count % 2) { $orderedTimes[[int][Math]::Floor($orderedTimes.Count / 2)] } else { ($orderedTimes[$orderedTimes.Count / 2 - 1] + $orderedTimes[$orderedTimes.Count / 2]) / 2 }
    $report = [ordered]@{
        CapturedAt = [DateTimeOffset]::UtcNow.ToString('O')
        Cpu = (Get-CimInstance Win32_Processor | Select-Object -First 1 -ExpandProperty Name)
        ApplicationSha256 = (Get-FileHash benchmarks/Simulador.Editor.Benchmarks/bin/Release/net10.0/Simulador.Application.dll -Algorithm SHA256).Hash
        BenchmarkSha256 = (Get-FileHash $benchmarkPath -Algorithm SHA256).Hash
        MedianMilliseconds = $median
        Samples = $samples
    }
    New-Item -ItemType Directory -Path artifacts -Force | Out-Null
    $resultPath = Join-Path 'artifacts' ('editor-benchmark-' + [DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss') + '.json')
    $report | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $resultPath
    Write-Output "Mediana G1: $median ms; $resultPath"
} finally { Pop-Location }
