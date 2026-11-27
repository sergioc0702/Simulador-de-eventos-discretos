$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'Get-Dotnet.ps1')
$dotnetExecutable = Get-SimuladorDotnet
Push-Location (Join-Path $PSScriptRoot '..')
try {
    & $dotnetExecutable build Simulador.slnx -c Release
    if ($LASTEXITCODE -ne 0) { throw 'Falló la compilación.' }
    & $dotnetExecutable test tests/Simulador.Engine.Tests -c Release --no-build --logger 'console;verbosity=minimal'
    if ($LASTEXITCODE -ne 0) { throw 'Fallaron las pruebas.' }
} finally { Pop-Location }
