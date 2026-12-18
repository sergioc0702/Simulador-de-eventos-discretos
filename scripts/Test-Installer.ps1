param([Parameter(Mandatory=$true)][string]$Installer)
$ErrorActionPreference = 'Stop'
$setup = (Resolve-Path -LiteralPath $Installer).Path
$process = Start-Process -FilePath $setup -ArgumentList '--self-test' -PassThru -WindowStyle Hidden -Wait
if ($process.ExitCode -ne 0) { throw "Falló el ensayo del instalador ($($process.ExitCode))." }
Write-Host 'Instalación en carpeta temporal, accesos directos, registro aislado de .simetra y desinstalador, protección de proyectos y retirada correctos.'
