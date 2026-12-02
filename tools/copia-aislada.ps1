#Requires -Version 7
<#
.SYNOPSIS
    Crea un directorio temporal aislado y, opcionalmente, copia origenes dentro.

.DESCRIPTION
    Reemplaza el `mktemp` + `robocopy` improvisados que el 02/12/2026 copiaron
    dentro del repositorio: aqui el destino se resuelve, se valida antes de
    copiar y nunca se toma de la salida de otro comando.

    Garantias:
      - El destino queda bajo %LOCALAPPDATA%\Temp\opencode y nunca dentro del repo.
      - La ruta se valida antes de crear y antes de copiar; si algo no cuadra, el
        script aborta con codigo 1 y no copia nada.
      - La consola no es una fuente de rutas: la ruta se calcula con literales y
        se escribe en RUTA.txt dentro del propio destino.

.PARAMETER Nombre
    Nombre corto en minusculas, numeros y guiones (por ejemplo `c21-verify`).

.PARAMETER Origen
    Rutas absolutas a copiar dentro del scratch, una por subcarpeta.

.PARAMETER Repo
    Raiz del repositorio que el destino no puede contener.

.EXAMPLE
    pwsh tools/copia-aislada.ps1 -Nombre c21-verify -Origen '<repo>'

.EXAMPLE
    pwsh tools/copia-aislada.ps1 -Nombre scratch-vacio
#>
param(
    [Parameter(Mandatory = $true)][string]$Nombre,
    [string[]]$Origen = @(),
    [string]$Repo = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
)

$ErrorActionPreference = 'Stop'

function Fallar([string]$mensaje) {
    Write-Host ("[fallo] {0}" -f $mensaje) -ForegroundColor Red
    exit 1
}

if ($Nombre -notmatch '^[a-z0-9][a-z0-9-]*$') {
    Fallar "el nombre tiene que ser minusculas, numeros y guiones: $Nombre"
}

if (-not (Test-Path -LiteralPath $Repo -PathType Container)) {
    Fallar "la raiz del repo no existe: $Repo"
}
$repoFull = (Resolve-Path -LiteralPath $Repo).Path.TrimEnd('\')

$base = Join-Path $env:LOCALAPPDATA 'Temp\opencode'
if (-not (Test-Path -LiteralPath $base)) {
    New-Item -ItemType Directory -Path $base -Force | Out-Null
}
$baseFull = (Resolve-Path -LiteralPath $base).Path.TrimEnd('\')

$carpeta = "{0}-{1}-{2}" -f $Nombre, (Get-Date -Format 'yyyyMMdd-HHmmss'), ([System.IO.Path]::GetRandomFileName().Replace('.', ''))
$destino = Join-Path $baseFull $carpeta

# Validaciones antes de crear: el destino tiene que estar bajo la base temporal
# y no puede estar dentro del repositorio.
if (-not $destino.StartsWith($baseFull + '\', [System.StringComparison]::OrdinalIgnoreCase)) {
    Fallar "el destino resuelto no esta bajo la base temporal: $destino"
}
if ($destino -eq $repoFull -or $destino.StartsWith($repoFull + '\', [System.StringComparison]::OrdinalIgnoreCase)) {
    Fallar "el destino resuelto esta dentro del repositorio: $destino"
}
if (Test-Path -LiteralPath $destino) {
    Fallar "el destino ya existe: $destino"
}

Write-Host ("[copia] base:     {0}" -f $baseFull)
Write-Host ("[copia] destino: {0}" -f $destino)

New-Item -ItemType Directory -Path $destino | Out-Null

$excluir = @('.git', '.godot', '.codegraph', 'bin', 'obj')
foreach ($origen in $Origen) {
    if (-not (Test-Path -LiteralPath $origen)) {
        Fallar "el origen no existe: $origen"
    }
    $origenFull = (Resolve-Path -LiteralPath $origen).Path.TrimEnd('\')
    $hoja = Split-Path -Leaf $origenFull
    if ([string]::IsNullOrWhiteSpace($hoja)) { $hoja = 'raiz' }
    $destinoHijo = Join-Path $destino $hoja
    if (-not $destinoHijo.StartsWith($destino + '\', [System.StringComparison]::OrdinalIgnoreCase)) {
        Fallar "el destino hijo se salio del scratch: $destinoHijo"
    }
    Write-Host ("[copia] copiando: {0} -> {1}" -f $origenFull, $destinoHijo)
    & robocopy $origenFull $destinoHijo /E /R:1 /W:1 /NFL /NDL /NJH /NJS /NP /XD $excluir | Out-Null
    $codigo = $LASTEXITCODE
    if ($codigo -ge 8) {
        Fallar ("robocopy fallo con codigo {0} al copiar {1}" -f $codigo, $origenFull)
    }
    Write-Host ("[copia] ok ({0}) {1}" -f $codigo, $hoja)
}

# La ruta queda en un archivo para que quien siga no dependa de la consola.
Set-Content -LiteralPath (Join-Path $destino 'RUTA.txt') -Value $destino -Encoding utf8

Write-Host ''
Write-Host $destino
exit 0
