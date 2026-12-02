#Requires -Version 7
<#
.SYNOPSIS
    Ceremonia de integracion de una unidad: commit con rutas explicitas, merge,
    borrado de worktree y rama. Todo lo que el padre hace a mano entre tandas.

.DESCRIPTION
    Solo la llama el padre. La unidad ya debe estar terminada en su worktree.

    Pasos:
      1. Exige que Ruta figure en `git worktree list` del repo principal: un
         directorio suelto existe igual y el commit caeria en otro repo.
      2. Exige que el worktree tenga chequeada Rama y que Rama exista: si no
         coinciden, el commit va a una rama y el merge integra otra, sin avisar.
      3. Lista lo modificado y hace commit con las rutas EXPLICITAS (nunca -A).
      4. Exige que despues del commit la rama tenga commits sobre master: sin eso
         el merge no integra nada y la limpieza borraria worktree y rama igual.
      5. Vuelve al repo principal, exige el arbol limpio y hace merge --no-ff.
      6. Si el merge deja conflicto, PARA y deja el arbol en conflicto para el padre:
         nunca resuelve solo (un checkout --theirs ya revirtio dos arreglos).
      7. Borra el worktree y la rama.

    Salida: tres categorias, que no suman en el mismo contador.
      [ok]     el paso se hizo. No suma nada.
      [aviso]  algo no se pudo hacer pero la integracion quedo completa (por
               ejemplo, Windows no dejo borrar el worktree por un handle vivo:
               git responde 255 aunque el merge ya esta en master). No suma.
      [fallo]  la integracion NO se hizo. Suma y el codigo de salida es 1.

    La ultima linea es un veredicto explicito, para que el padre no tenga que
    mirar el contador ni `git log`:
      INTEGRACION OK: <rama>        -> codigo de salida 0
      INTEGRACION FALLIDA: <razon>  -> codigo de salida 1

.PARAMETER Ruta
    Ruta del worktree, por ejemplo '<worktree>'

.PARAMETER Rama
    Rama de la unidad, por ejemplo feat/algo

.PARAMETER Mensaje
    Asunto del commit (imperativo, en espanol).

.PARAMETER Cuerpo
    Cuerpo opcional del commit: el porque, no el que.

.PARAMETER Archivos
    Rutas explicitas, relativas al worktree. Una o varias.

.PARAMETER Repo
    Repo principal. Por defecto, la raiz del repositorio

.EXAMPLE
    pwsh tools/integrar.ps1 -Ruta '<worktree>' -Rama feat/x `
        -Mensaje "feat(x): algo" -Archivos src/Ors.Core/X.cs,tests/Ors.Core.Tests/XTests.cs
#>
param(
    [Parameter(Mandatory = $true)][string]$Ruta,
    [Parameter(Mandatory = $true)][string]$Rama,
    [Parameter(Mandatory = $true)][string]$Mensaje,
    [string]$Cuerpo = '',
    [Parameter(Mandatory = $true)][string[]]$Archivos,
    [string]$Repo = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
)

$ErrorActionPreference = 'Stop'

# Un solo objeto mutable: los contadores no se pisan entre ambitos y `Motivos`
# guarda la razon de cada fallo para el veredicto final.
$estado = [pscustomobject]@{
    Fallos  = 0
    Avisos  = 0
    Motivos = [System.Collections.Generic.List[string]]::new()
}

function Paso([string]$texto) { Write-Host "== $texto" -ForegroundColor Cyan }
function Bien([string]$texto) { Write-Host "[ok] $texto" -ForegroundColor Green }
function Aviso([string]$texto) {
    Write-Host "[aviso] $texto" -ForegroundColor Yellow
    $estado.Avisos++
}
function Malo([string]$texto) {
    Write-Host "[fallo] $texto" -ForegroundColor Red
    $estado.Fallos++
    $estado.Motivos.Add($texto)
}
# Veredicto y codigo de salida en un solo lugar: todo camino de salida pasa por aca.
function Cerrar {
    Paso 'resultado'
    if ($estado.Fallos -eq 0) {
        if ($estado.Avisos -gt 0) {
            Write-Host ("  {0} aviso(s): la integracion quedo completa" -f $estado.Avisos) -ForegroundColor Yellow
        }
        Write-Host ("INTEGRACION OK: {0}" -f $script:Rama) -ForegroundColor Green
        exit 0
    }
    Write-Host ("INTEGRACION FALLIDA: {0}" -f ($estado.Motivos -join ' | ')) -ForegroundColor Red
    exit 1
}

if (-not (Test-Path $Ruta)) { Malo "el worktree no existe: $Ruta"; Cerrar }

# Con -File, PowerShell no parte la lista por comas: se aceptan las dos formas.
$Archivos = @($Archivos | ForEach-Object { $_ -split ',' } | ForEach-Object { $_.Trim() } | Where-Object { $_ -ne '' })

# Un directorio puede existir sin ser el worktree que se cree: un `worktree add`
# que fallo a medias, o una copia suelta del repo. Commitear ahi escribe en el
# lugar equivocado y el merge integra lo que haya en `$Rama`, no lo de la unidad.
# Se comprueba la inscripcion (igual que en nueva-unidad.ps1), no la existencia.
$rutaGit = ($Ruta -replace '\\', '/').TrimEnd('/')
$registrados = (& git -C $Repo worktree list --porcelain 2>$null) -join "`n"
if ($registrados -notmatch [regex]::Escape($rutaGit)) {
    Malo ("el directorio existe pero NO esta registrado como worktree de {0}: {1}" -f $Repo, $Ruta)
    Write-Host '    Comparar con `git worktree list` en el repo principal: la ruta no figura ahi.' -ForegroundColor Yellow
    Cerrar
}

# El worktree tiene una rama chequeada y el merge usa otra: con un nombre
# equivocado se commitea en una rama y se integra otra, y el resumen dice ok.
$ramaRepo = (& git -C $Repo branch --list --format='%(refname:short)' $Rama 2>$null) -join ''
if ($ramaRepo -ne $Rama) {
    Malo ("la rama no existe en el repo principal: {0}" -f $Rama)
    Write-Host '    Revisar el nombre: `git branch --list` no la encuentra.' -ForegroundColor Yellow
    Cerrar
}
$ramaWorktree = (& git -C $Ruta rev-parse --abbrev-ref HEAD 2>$null) -join ''
if ($ramaWorktree -ne $Rama) {
    Malo ("el worktree tiene chequeada otra rama: {0} (no {1})" -f $ramaWorktree, $Rama)
    Write-Host '    Pasar la rama que el worktree tiene chequeada, o cambiar de worktree.' -ForegroundColor Yellow
    Cerrar
}

Paso "estado del worktree"
$commits = & git -C $Ruta log --oneline "master..HEAD" 2>$null
$cambios = & git -C $Ruta status --porcelain 2>$null
Write-Host ("  commits sobre master: {0}" -f @($commits).Count)
if (@($cambios).Count -gt 0) {
    Write-Host '  modificados:' -ForegroundColor Yellow
    $cambios | ForEach-Object { Write-Host ("    " + $_) }
}

Paso 'commit con rutas explicitas'
Push-Location $Ruta
try {
    & git add -- @Archivos
    if ($LASTEXITCODE -ne 0) { Malo 'git add fallo: revisar que las rutas existan en el worktree'; Pop-Location; Cerrar }
    $pendientes = & git diff --cached --name-only
    if (@($pendientes).Count -eq 0) {
        Write-Host '  nada para commitear: la unidad ya estaba commiteada.'
    }
    else {
        if ([string]::IsNullOrWhiteSpace($Cuerpo)) { & git commit -q -m $Mensaje }
        else { & git commit -q -m $Mensaje -m $Cuerpo }
        if ($LASTEXITCODE -ne 0) { Malo 'git commit fallo'; Pop-Location; Cerrar }
        $pendientes | ForEach-Object { Write-Host ("    + " + $_) }
    }
}
finally { Pop-Location }

# Una rama que no adelanta nada sobre master no integra nada: el merge responde
# "Already up to date", y la limpieza de abajo borra worktree y rama como si
# hubiera funcionado. Se corta antes de tocar el repo principal.
$adelante = (& git -C $Repo rev-list --count ("master.." + $Rama) 2>$null) -join ''
if ([int]$adelante -eq 0) {
    Malo ("la rama no tiene commits sobre master: {0}" -f $Rama)
    Write-Host '    No hay nada que integrar: revisar que el commit de la unidad quedo en esa rama.' -ForegroundColor Yellow
    Cerrar
}

Paso 'merge en el repo principal'
Push-Location $Repo
try {
    $sucio = & git status --porcelain
    if (@($sucio).Count -gt 0) {
        Malo 'el repo principal tiene cambios sin commitear: commitear o guardar antes de integrar'
        $sucio | ForEach-Object { Write-Host ("    " + $_) -ForegroundColor Yellow }
        Pop-Location; Cerrar
    }
    & git merge --no-ff $Rama -m ("merge: integrar " + $Rama)
    if ($LASTEXITCODE -ne 0) {
        Write-Host '[conflicto] el merge dejo conflictos. NO se resuelven solos.' -ForegroundColor Red
        & git diff --name-only --diff-filter=U | ForEach-Object { Write-Host ("    en conflicto: " + $_) -ForegroundColor Yellow }
        Write-Host '  Resolver a mano, commitear el merge y despues borrar worktree y rama.' -ForegroundColor Yellow
        Malo ("el merge dejo conflictos sin resolver: el arbol de {0} quedo en conflicto" -f $Repo)
        Pop-Location; Cerrar
    }
}
finally { Pop-Location }

# A partir de aca la integracion YA esta hecha: si la limpieza falla, es aviso.
Paso 'limpieza'
& git -C $Repo worktree remove $Ruta --force 2>$null
if ($LASTEXITCODE -ne 0) {
    Aviso ("no se pudo borrar el worktree (el merge si quedo en master): {0}" -f $Ruta)
}
else { Bien ("worktree borrado: {0}" -f $Ruta) }
& git -C $Repo branch -d $Rama 2>$null
if ($LASTEXITCODE -ne 0) {
    Aviso ("no se pudo borrar la rama (el merge si quedo en master): {0}" -f $Rama)
}
else { Bien ("rama borrada: {0}" -f $Rama) }

Cerrar
