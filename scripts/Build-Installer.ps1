$ErrorActionPreference = 'Stop'
Push-Location (Join-Path $PSScriptRoot '..')
try {
    $artifacts = (New-Item -ItemType Directory -Force artifacts).FullName
    $stage = Join-Path $artifacts ('setup-' + [guid]::NewGuid().ToString('N'))
    $app = Join-Path $stage 'app'
    $zip = Join-Path $stage 'Payload.zip'
    $exe = Join-Path $artifacts 'Simetra-Setup-RC1.5.2.exe'
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    if (!(Test-Path -LiteralPath $compiler)) { throw 'Se necesita el compilador de .NET Framework 4.x para Windows x64.' }
    & "$PSScriptRoot/Publish-Desktop.ps1" -OutputDirectory $app
    $samples = New-Item -ItemType Directory -Path "$app/Ejercicios"
    Copy-Item samples/projects/rc12-*.sim.json, samples/projects/rc151-*.sim.json, samples/projects/fluidos.sim.json -Destination $samples.FullName
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    [IO.Compression.ZipFile]::CreateFromDirectory($app, $zip)
    & $compiler /nologo /target:winexe /platform:x64 /optimize+ "/out:$exe" "/resource:$zip,Payload" /resource:docs\brand\Installer.png,Artwork /win32icon:src\Simulador.Desktop\Brand\Simetra.ico /reference:System.IO.Compression.dll /reference:System.IO.Compression.FileSystem.dll packaging\Setup.cs
    if ($LASTEXITCODE -ne 0) { throw 'No se pudo compilar el instalador.' }
    & "$PSScriptRoot/Test-Installer.ps1" -Installer $exe
    Write-Host "Instalador: $exe"
    Write-Host "Versión portátil: $app"
} finally { Pop-Location }
