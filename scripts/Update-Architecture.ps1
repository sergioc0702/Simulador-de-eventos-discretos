# Refresh the self-contained offline viewer. Run from a Git checkout.
$ErrorActionPreference = 'Stop'
Push-Location (Join-Path $PSScriptRoot '..')
try {
    $root = (Get-Location).Path
    $files = @(git -c core.quotepath=false ls-files -- '*.cs' '*.xaml')
    if ($LASTEXITCODE -ne 0) { throw 'No se pudo leer el índice de Git.' }
    function Get-RelativeSourcePath($folder, $entry) {
        $full = [IO.Path]::GetFullPath((Join-Path $folder $entry))
        if (!$full.StartsWith($root + [IO.Path]::DirectorySeparatorChar)) { throw $full }
        $full.Substring($root.Length + 1).Replace('\','/')
    }
    $solution = [xml](Get-Content -Raw Simulador.slnx)
    $paths = @($solution.SelectNodes('//Project') | ForEach-Object { $_.Path.Replace('\','/') })
    $nodes = foreach ($path in $paths) {
        $xml = [xml](Get-Content -Raw $path)
        $folder = Split-Path (Resolve-Path $path).Path
        $prefix = $path.Substring(0,$path.LastIndexOf('/') + 1)
        $sources = @($files | Where-Object { $_.StartsWith($prefix) })
        foreach ($item in $xml.SelectNodes('//Compile[@Include]')) {
            $sources += Get-RelativeSourcePath $folder $item.Include
        }
        $refs = foreach ($ref in $xml.SelectNodes('//ProjectReference')) {
            $target = Get-RelativeSourcePath $folder $ref.Include
            if ($target -notin $paths) { throw "Referencia externa a la solución $target" }
            $target
        }
        [ordered]@{ path=$path; refs=@($refs); files=@($sources | Sort-Object -Unique) }
    }
    $json = ConvertTo-Json -InputObject @($nodes) -Compress -Depth 5
    $file = (Resolve-Path docs/arquitectura.html).Path
    $html = [IO.File]::ReadAllText($file)
    $opening = '<script type="application/json" id="graph">'
    $start = $html.IndexOf($opening)
    if ($start -lt 0) { throw 'Falta el bloque de datos del diagrama.' }
    $start += $opening.Length
    $end = $html.IndexOf('</script>', $start)
    $html = $html.Substring(0,$start) + $json.Replace('<','\u003c') + $html.Substring($end)
    [IO.File]::WriteAllText($file,$html,[Text.UTF8Encoding]::new($false))
    Write-Host "Diagrama actualizado con $($paths.Count) proyectos."
} finally { Pop-Location }
