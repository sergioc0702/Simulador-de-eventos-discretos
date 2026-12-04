param(
    [ValidateSet('2D', '3D', 'SinVentana')][string]$Vista = '2D',
    [ValidateRange(1, 20)][int]$Repeticiones = 3,
    [ValidateSet('completo', 'lista', 'inspector', 'plano', 'escena')][string]$Perfil = 'completo'
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'Get-Dotnet.ps1')
$dotnetExecutable = Get-SimuladorDotnet
$testProject = 'tests/Simulador.Desktop.Tests'
$originalView = $env:SIMULADOR_MEDIR_EDICION
$originalProfile = $env:SIMULADOR_PERFIL_EDICION
$originalRefreshCheck = $env:SIMULADOR_COMPROBAR_REFRESCO_3D
Push-Location (Join-Path $PSScriptRoot '..')
try {
    $env:SIMULADOR_MEDIR_EDICION = if ($Vista -eq 'SinVentana') { $null } else { $Vista }
    $env:SIMULADOR_PERFIL_EDICION = $Perfil
    $env:SIMULADOR_COMPROBAR_REFRESCO_3D = $null
    & $dotnetExecutable build $testProject -c Release
    if ($LASTEXITCODE -ne 0) { throw 'Falló la compilación de la medición de escritorio.' }

    $culture = [Globalization.CultureInfo]::InvariantCulture
    $times = for ($sample = 1; $sample -le $Repeticiones; $sample++) {
        $result = & $dotnetExecutable test $testProject -c Release --no-build `
            --filter 'FullyQualifiedName~PlantEditingMeasurementTests' --logger 'console;verbosity=detailed'
        if ($LASTEXITCODE -ne 0) { throw ($result -join [Environment]::NewLine) }
        $measurement = $result | Select-String -Pattern 'Armado \([^)]+\): ([0-9.]+) ms\.' | Select-Object -First 1
        if ($null -eq $measurement) { throw 'La prueba no informó el tiempo de armado.' }
        Write-Host "Repetición $sample de $Repeticiones. $($measurement.Line.Trim())"
        [double]::Parse($measurement.Matches[0].Groups[1].Value, $culture)
    }
    $ordered = @($times | Sort-Object)
    $middle = [int][Math]::Floor($ordered.Count / 2)
    $median = if ($ordered.Count % 2) { $ordered[$middle] } else { ($ordered[$middle - 1] + $ordered[$middle]) / 2 }
    Write-Output ('Mediana de armado ({0}, perfil {1}): {2} ms.' -f $Vista, $Perfil, $median.ToString('F2', $culture))
} finally {
    $env:SIMULADOR_MEDIR_EDICION = $originalView
    $env:SIMULADOR_PERFIL_EDICION = $originalProfile
    $env:SIMULADOR_COMPROBAR_REFRESCO_3D = $originalRefreshCheck
    Pop-Location
}
