#Requires -Version 7
<#
.SYNOPSIS
    Aplica en una sola pasada los fragmentos de documentacion de analisis/cambios/.

.DESCRIPTION
    Cada fragmento trae bloques con este formato:

        archivo: PRUEBAS.md
        donde: fila de `--hud-test` en la tabla de banderas
        antes: <texto exacto tal como esta hoy, o "falta la fila">
        despues: <texto exacto que debe quedar>
        comando: <el que produce la cifra, si hay cifra>

    Reglas:
      - `antes` es LITERAL. Si no aparece en el documento, el bloque NO se aplica:
        se informa y el script sale con 1. Nada se aplica a medias ni por parecido.
      - `archivo` se resuelve primero contra la raiz del repositorio y despues
        contra `analisis/`: el fragmento puede escribir `HUD-TEXTO.md` por el
        archivo `analisis/HUD-TEXTO.md`. Si no existe en ninguna de las dos, se
        informa [falta_archivo] con las rutas probadas, se cuenta APARTE de
        `salteados` (que junta los bloques que no se aplican) y el script sale
        con 1.
      - Un bloque empieza en una linea `archivo:` y cada campo termina donde
        empieza el campo siguiente (`archivo`, `donde`, `antes`, `despues`,
        `comando`, `nota`). Un texto de varias lineas va como lineas de
        continuacion debajo de su marcador, sin repetir el marcador: si un
        bloque repite `antes:` o `despues:`, el bloque queda [raro] y no se
        toca el documento, porque no hay forma de saber donde termina el texto
        y el marcador terminaria insertado tal cual.
      - Si `despues` YA esta presente una sola vez en el documento, el bloque se
        informa como [ya aplicado] y el documento NO se toca. Sin esta comprobacion
        previa, un bloque cuyo `despues` contiene su propio `antes` (una vineta que
        se agrega) se duplica en la segunda corrida sobre el mismo fragmento.
      - Si `despues` aparece mas de una vez, el bloque queda [ambiguo]: no se toca
        el documento y se informa cuantas apariciones se encontraron.
      - Si `despues` aparece una sola vez pero `antes` sigue presente y `despues` no
        lo contiene, el bloque queda [revisar]: puede ser una coincidencia con texto
        preexistente y la unidad necesita decision humana.
      - `antes: falta la fila` no se adivina: se informa para que el padre decida
        donde insertar. El script no inventa ubicaciones.
      - Los fragmentos cuyos bloques estan todos resueltos (aplicados o ya
        presentes) se borran; los que dejaron algun bloque pendiente se conservan
        enteros.

.PARAMETER Repo
    Raiz del repositorio. Por defecto, la raiz del repositorio

.PARAMETER Simular
    No escribe nada: solo informa que aplicaria.

.EXAMPLE
    pwsh tools/aplicar-cambios.ps1
#>
param(
    [string]$Repo = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path,
    [switch]$Simular
)

$ErrorActionPreference = 'Stop'

# Cuenta apariciones literales, sin solapamiento. Devuelve 0 si la aguja es vacia.
function Get-CantidadApariciones {
    param([string]$Texto, [string]$Aguja)
    if ([string]::IsNullOrEmpty($Aguja) -or [string]::IsNullOrEmpty($Texto)) { return 0 }
    $veces = 0
    $i = $Texto.IndexOf($Aguja, [StringComparison]::Ordinal)
    while ($i -ge 0) {
        $veces++
        $i = $Texto.IndexOf($Aguja, $i + $Aguja.Length, [StringComparison]::Ordinal)
    }
    return $veces
}

$campos = 'archivo|donde|antes|despues|comando|nota'
# Un valor de campo termina donde empieza el campo siguiente (o el bloque).
$finCampo = '(?=^(?:' + $campos + '):|\z)'
$lineaCampo = '(?m)^(?:' + $campos + '):'

$carpeta = Join-Path $Repo 'analisis\cambios'
if (-not (Test-Path $carpeta)) { Write-Host "no existe $carpeta"; exit 0 }

$fragmentos = Get-ChildItem $carpeta -File -Filter '*.md' | Where-Object { $_.Name -ne 'README.md' }
if ($fragmentos.Count -eq 0) { Write-Host 'sin fragmentos pendientes.'; exit 0 }

$aplicados = 0
$yaAplicados = 0
$faltaArchivo = 0
$salteados = 0
$manuales = 0

foreach ($f in $fragmentos) {
    $texto = Get-Content $f.FullName -Raw -Encoding utf8
    $bloques = [regex]::Split($texto, '(?m)^(?=archivo:)') | Where-Object { $_ -match '(?m)^archivo:' }
    $pendientesDelArchivo = 0
    Write-Host ("== " + $f.Name) -ForegroundColor Cyan

    foreach ($b in $bloques) {
        $destino = [regex]::Match($b, '(?m)^archivo:[ \t]*(\S+)').Groups[1].Value
        $antes = [regex]::Match($b, '(?ms)^antes:\s*(.*?)' + $finCampo).Groups[1].Value.Trim()
        $despues = [regex]::Match($b, '(?ms)^despues:\s*(.*?)' + $finCampo).Groups[1].Value.Trim()

        if ([string]::IsNullOrWhiteSpace($destino)) { Write-Host '  [raro] bloque sin archivo'; $salteados++; $pendientesDelArchivo++; continue }

        # `archivo` se resuelve contra la raiz y despues contra analisis/.
        $candidatas = @(Join-Path $Repo $destino)
        if ($destino -notmatch '^\.?[\\/]?analisis[\\/]') { $candidatas += Join-Path (Join-Path $Repo 'analisis') $destino }
        $ruta = $candidatas | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
        if ([string]::IsNullOrEmpty($ruta)) {
            Write-Host ("  [falta_archivo] {0}: no existe. Buscado en: {1}" -f $destino, ($candidatas -join ' , ')) -ForegroundColor Yellow
            $faltaArchivo++; $pendientesDelArchivo++; continue
        }
        $nombreRuta = $destino
        if (-not ($candidatas[0] -eq $ruta)) { $nombreRuta = 'analisis/' + $destino }

        # Un marcador repetido no tiene fin deducible, y el texto siguiente terminaria
        # insertado con el marcador adentro.
        $marcadoresAntes = [regex]::Matches($b, '(?m)^antes:').Count
        $marcadoresDespues = [regex]::Matches($b, '(?m)^despues:').Count
        if ($marcadoresAntes -gt 1 -or $marcadoresDespues -gt 1) {
            Write-Host ("  [raro] {0}: el bloque repite el marcador (antes: x{1}, despues: x{2}); el texto de varias lineas va debajo del marcador, sin repetirlo" -f $nombreRuta, $marcadoresAntes, $marcadoresDespues) -ForegroundColor Yellow
            $salteados++; $pendientesDelArchivo++; continue
        }

        if ([string]::IsNullOrWhiteSpace($antes)) { Write-Host ("  [raro] {0}: bloque sin 'antes'" -f $nombreRuta); $salteados++; $pendientesDelArchivo++; continue }
        if ([string]::IsNullOrWhiteSpace($despues)) { Write-Host ("  [raro] {0}: bloque sin 'despues'" -f $nombreRuta); $salteados++; $pendientesDelArchivo++; continue }

        # Postcondicion: el texto a insertar nunca lleva una linea de campo.
        if ($despues -match $lineaCampo) {
            Write-Host ("  [raro] {0}: el texto a insertar empieza una linea con un campo; el documento no se toca" -f $nombreRuta) -ForegroundColor Yellow
            $salteados++; $pendientesDelArchivo++; continue
        }

        $contenido = Get-Content -LiteralPath $ruta -Raw -Encoding utf8
        if ([string]::IsNullOrEmpty($contenido)) { $contenido = '' }

        # Un bloque ya aplicado no se vuelve a aplicar: el documento no se toca.
        $vecesDespues = Get-CantidadApariciones -Texto $contenido -Aguja $despues
        if ($vecesDespues -eq 1) {
            if ($contenido.Contains($antes) -and -not $despues.Contains($antes)) {
                Write-Host ("  [revisar] {0}: 'despues' aparece 1 vez pero 'antes' sigue presente; puede ser coincidencia, no se toca el documento" -f $nombreRuta) -ForegroundColor Yellow
                $salteados++; $pendientesDelArchivo++; continue
            }
            Write-Host ("  [ya aplicado] {0}: 'despues' aparece 1 vez, no se toca el documento" -f $nombreRuta) -ForegroundColor DarkGray
            $yaAplicados++
            continue
        }
        if ($vecesDespues -gt 1) {
            Write-Host ("  [ambiguo] {0}: 'despues' aparece {1} veces, revisar a mano; no se toca el documento" -f $nombreRuta, $vecesDespues) -ForegroundColor Yellow
            $salteados++; $pendientesDelArchivo++; continue
        }

        if ($antes -eq 'falta la fila' -or $antes -eq '"(falta la fila)"') {
            Write-Host ("  [manual] {0}: dice 'falta la fila', insertar a mano" -f $nombreRuta) -ForegroundColor Yellow
            $manuales++; $pendientesDelArchivo++; continue
        }

        if (-not $contenido.Contains($antes)) {
            Write-Host ("  [no aplica] {0}: el texto 'antes' no aparece literal" -f $nombreRuta) -ForegroundColor Red
            $salteados++; $pendientesDelArchivo++; continue
        }

        $vecesAntes = Get-CantidadApariciones -Texto $contenido -Aguja $antes
        if (-not $Simular) {
            $nuevo = $contenido.Replace($antes, $despues)
            Set-Content $ruta -Value $nuevo -NoNewline -Encoding utf8
        }
        Write-Host ("  [aplica] {0}: 'antes' reemplazado {1} vez/veces ({2} caracteres)" -f $nombreRuta, $vecesAntes, $antes.Length) -ForegroundColor Green
        $aplicados++
    }

    if (-not $Simular) {
        if ($pendientesDelArchivo -eq 0) { Remove-Item $f.FullName -Force; Write-Host '  [borrado] fragmento completo' }
        else { Write-Host '  [conservado] quedan bloques pendientes' -ForegroundColor Yellow }
    }
}

Write-Host ''
Write-Host ("=== resumen === aplicados={0} ya_aplicados={1} falta_archivo={2} salteados={3} manuales={4} simulacion={5}" -f $aplicados, $yaAplicados, $faltaArchivo, $salteados, $manuales, $Simular)
if ($faltaArchivo -gt 0 -or $salteados -gt 0 -or $manuales -gt 0) { exit 1 }
exit 0
