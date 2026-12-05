param(
    [Parameter(Mandatory = $true)]
    [string] $CarpetaExportacion
)
$ErrorActionPreference = 'Stop'
$proyecto = Join-Path (Split-Path -Parent $PSScriptRoot) 'game'
$paquete = (Resolve-Path -LiteralPath $CarpetaExportacion).Path
$raiz = Join-Path $paquete 'CREDITOS-MAPA'
$manifiesto = 'Assets/PlanetMaps/CREDITOS-MAPA.json'
$datos = Get-Content -LiteralPath (Join-Path $proyecto $manifiesto) -Raw -Encoding utf8 | ConvertFrom-Json
if ($datos.version -ne 1 -or @($datos.registros).Count -lt 1) {
    throw 'El manifiesto de créditos de mapa no es utilizable'
}

$avisos = @($manifiesto)
$vistos = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::OrdinalIgnoreCase)
$recursosVistos = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::OrdinalIgnoreCase)
foreach ($registro in $datos.registros) {
    if (!$registro.id -or !$registro.es -or !$registro.en) {
        throw 'Hay un grupo de mapas sin identificar'
    }
    foreach ($recurso in $registro.recursos) {
        if ($recurso -notmatch '^Assets/PlanetMaps/(?:[A-Za-z0-9_-]+/)*[A-Za-z0-9_-]+\.(?:png|jpe?g|webp)$' -or
            !(Test-Path -LiteralPath (Join-Path $proyecto $recurso) -PathType Leaf) -or
            !$recursosVistos.Add($recurso)) {
            throw "Recurso sin comprobar: $recurso"
        }
    }
    if ($registro.aviso) {
        if ($registro.aviso -notmatch '^Assets/PlanetMaps/(?:[A-Za-z0-9_-]+/)*[A-Za-z0-9_-]+\.md$' -or
            !$vistos.Add($registro.aviso)) {
            throw "Ruta inválida o repetida en los créditos: $($registro.aviso)"
        }
        $avisos += $registro.aviso
    } elseif (!$registro.resumenEs -or !$registro.resumenEn -or !$registro.referencia) {
        throw "Falta la referencia publicada de $($registro.id)"
    }
}

$raizMapas = Join-Path $proyecto 'Assets/PlanetMaps'
foreach ($mapa in (Get-ChildItem -LiteralPath $raizMapas -File -Recurse)) {
    if ($mapa.Extension -notmatch '^\.(?:png|jpe?g|webp)$') { continue }
    $relativa = [System.IO.Path]::GetRelativePath($proyecto, $mapa.FullName).Replace('\', '/')
    if (!$recursosVistos.Contains($relativa)) { throw "Mapa sin crédito en el índice: $relativa" }
}

$archivos = foreach ($relativa in $avisos) {
    $origen = Join-Path $proyecto $relativa
    $destino = Join-Path $raiz $relativa
    $null = New-Item -ItemType Directory -Force -Path (Split-Path -Parent $destino)
    Copy-Item -LiteralPath $origen -Destination $destino
    $sha = (Get-FileHash -LiteralPath $origen).Hash
    if ($sha -ne (Get-FileHash -LiteralPath $destino).Hash) {
        throw "No se conservó el crédito $relativa"
    }
    "$sha  $relativa"
}
$archivos | Set-Content -LiteralPath (Join-Path $raiz 'SHA256SUMS.txt') -Encoding utf8
$lectura = @('ORBITAL · Créditos del mapa / Map credits', '',
    'Los mismos créditos están dentro del juego: menú principal, Créditos del mapa.',
    'These credits are also available in game: main menu, Map credits.', '')
$lectura += foreach ($registro in $datos.registros) {
    $ruta = if ($registro.aviso) { $registro.aviso } else { $registro.referencia }
    "$($registro.es) / $($registro.en) : $ruta"
}
$lectura | Set-Content -LiteralPath (Join-Path $raiz 'LEEME.txt') -Encoding utf8
