param(
    [ValidateRange(1, 20)][int]$Repetitions = 5,
    [ValidateSet('calendar', 'line', 'bounded', 'indicators')][string]$Scenario = 'calendar'
)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'Get-Dotnet.ps1')
$dotnetExecutable = Get-SimuladorDotnet
Push-Location (Join-Path $PSScriptRoot '..')
try {
    & $dotnetExecutable build benchmarks/Simulador.Benchmarks -c Release --verbosity quiet
    if ($LASTEXITCODE -ne 0) { throw 'Falló la compilación del benchmark.' }
    $results = @()
    for ($i = 0; $i -lt $Repetitions; $i++) {
        $benchmarkArguments = @()
        if ($Scenario -eq 'indicators') { $benchmarkArguments = @('--indicators') }
        if ($Scenario -eq 'line') { $benchmarkArguments = @('--line') }
        if ($Scenario -eq 'bounded') { $benchmarkArguments = @('--bounded') }
        $json = & $dotnetExecutable benchmarks/Simulador.Benchmarks/bin/Release/net10.0/Simulador.Benchmarks.dll @benchmarkArguments
        if ($LASTEXITCODE -ne 0) { throw 'Falló el benchmark.' }
        $results += (($json -join "`n") | ConvertFrom-Json)
    }
    $hardware = [ordered]@{
        CPU = (Get-CimInstance Win32_Processor | Select-Object -ExpandProperty Name)
        PhysicalMemoryBytes = (Get-CimInstance Win32_ComputerSystem).TotalPhysicalMemory
        SDK = (& $dotnetExecutable --version)
        BinarySHA256 = (Get-FileHash benchmarks/Simulador.Benchmarks/bin/Release/net10.0/Simulador.Benchmarks.dll).Hash
        ApplicationSHA256 = (Get-FileHash benchmarks/Simulador.Benchmarks/bin/Release/net10.0/Simulador.Application.dll).Hash
        EngineSHA256 = (Get-FileHash benchmarks/Simulador.Benchmarks/bin/Release/net10.0/Simulador.Engine.dll).Hash
        ModelSHA256 = (Get-FileHash benchmarks/Simulador.Benchmarks/bin/Release/net10.0/Simulador.Model.dll).Hash
        Runs = $results
    }
    New-Item -ItemType Directory -Force artifacts | Out-Null
    $reportPath = Join-Path 'artifacts' ('benchmark-' + $Scenario + '-' + [DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss') + '.json')
    $hardware | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath $reportPath -Encoding utf8
    if ($Scenario -eq 'indicators') {
        $results | Format-Table Nodes,Iterations,Completed,Checksum,ElapsedMilliseconds,AllocatedBytes
    } else {
        $results | Format-Table ProcessedEvents,PendingEvents,ElapsedMilliseconds,EventsPerSecond,FinalPrivateBytes,ProcessLifetimePeakWorkingSetBytes
    }
    Write-Output "Resultados: $reportPath"
} finally { Pop-Location }
