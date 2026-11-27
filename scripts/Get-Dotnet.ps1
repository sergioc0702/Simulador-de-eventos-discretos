function Get-SimuladorDotnet {
    $localSdk = Join-Path $PSScriptRoot '../../../work/dotnet/dotnet.exe'
    if (Test-Path -LiteralPath $localSdk) { return (Resolve-Path -LiteralPath $localSdk).Path }
    $installedSdk = Get-Command dotnet -ErrorAction SilentlyContinue
    if ($null -eq $installedSdk) { throw 'Instala el SDK .NET 10 especificado en global.json.' }
    return $installedSdk.Source
}
