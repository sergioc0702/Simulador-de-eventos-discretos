@echo off
pushd "%~dp0"
if not exist "artifacts\desktop-history\Simulador.Desktop.exe" (
    echo Publica primero con scripts\Publish-Desktop.ps1 o usa scripts\Run-Desktop.ps1.
    pause
    popd
    exit /b 1
)
start "" "artifacts\desktop-history\Simulador.Desktop.exe"
popd
