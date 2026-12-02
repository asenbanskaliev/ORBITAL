#Requires -Version 7
<#
.SYNOPSIS
    Prepara una unidad: worktree, rama e indice de CodeGraph listos para el subagente.

.DESCRIPTION
    Evita los dos pasos manuales que se repiten en cada unidad y deja el indice de
    simbolos del worktree creado, para que el agente consulte con codegraph_explore
    en vez de encadenar grep y lecturas.

    No toca nada del repo principal salvo `git worktree add` y la rama nueva.

.PARAMETER Nombre
    Nombre corto de la unidad, sin espacios (por ejemplo `rieles-largos`).

.PARAMETER Item
    Numero de item de TODO.md, solo para imprimirlo en el resumen.

.PARAMETER SinCodeGraph
    No crea el indice (util si la unidad no necesita exploracion).

.EXAMPLE
    pwsh tools/nueva-unidad.ps1 rieles-largos -Item 300
#>
param(
    [Parameter(Mandatory = $true)][string]$Nombre,
    [int]$Item = 0,
    [switch]$SinCodeGraph,
    [string]$Repo = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
)

$ErrorActionPreference = 'Stop'
$base = Split-Path -Parent (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
    $ruta = Join-Path $base ("ors-" + $Nombre)
$rama = "feat/$Nombre"

if ($Nombre -notmatch '^[a-z0-9][a-z0-9-]*$') {
    Write-Host "[fallo] el nombre tiene que ser minusculas, numeros y guiones: $Nombre" -ForegroundColor Red
    exit 1
}

Write-Host ("== unidad: {0}{1}" -f $Nombre, $(if ($Item -gt 0) { " (item $Item)" } else { '' })) -ForegroundColor Cyan

if (Test-Path $ruta) {
    # Un directorio puede existir sin estar registrado: un `worktree add` que
    # fallo a medias deja el arbol copiado, `.git` apuntando a un gitdir que no
    # existe y ninguna rama. Lanzar un agente ahi lo hace trabajar sobre una
    # base vieja sin que nadie lo note, asi que se comprueba la inscripcion en
    # vez de confiar en que el directorio exista.
    $registrado = (& git -C $Repo worktree list --porcelain) -join "`n"
    if ($registrado -notmatch [regex]::Escape(($ruta -replace '\\', '/'))) {
        Write-Host ("[fallo] el directorio existe pero NO esta registrado como worktree: {0}" -f $ruta) -ForegroundColor Red
        Write-Host '        Borralo (no figura en `git worktree list`) y volve a correr el script.' -ForegroundColor Red
        exit 1
    }
    Write-Host ("[aviso] el worktree ya existe: {0}" -f $ruta) -ForegroundColor Yellow
}
else {
    & git -C $Repo worktree add $ruta -b $rama 2>&1 | Select-Object -Last 1
    if ($LASTEXITCODE -ne 0) { Write-Host '[fallo] no se pudo crear el worktree' -ForegroundColor Red; exit 1 }
    $registrado = (& git -C $Repo worktree list --porcelain) -join "`n"
    if ($registrado -notmatch [regex]::Escape(($ruta -replace '\\', '/'))) {
        Write-Host ("[fallo] se creo el directorio pero no quedo registrado: {0}" -f $ruta) -ForegroundColor Red
        exit 1
    }
    Write-Host ("  worktree: {0}" -f $ruta)
    Write-Host ("  rama:     {0}" -f $rama)
}

if (-not $SinCodeGraph) {
    if (Test-Path (Join-Path $ruta '.codegraph')) {
        Write-Host '  codegraph: ya indexado'
    }
    else {
        $reloj = Measure-Command { gentle-ai codegraph init --cwd $ruta 2>&1 | Out-Null }
        Write-Host ("  codegraph: indexado en {0:0.0} s" -f $reloj.TotalSeconds)
    }
}

$escenas = (& pwsh -NoProfile -File (Join-Path $Repo 'tools\verify.ps1') -ListarEscenas 2>$null | Measure-Object -Line).Lines
$casos = (& dotnet test (Join-Path $Repo 'tests\Ors.Core.Tests\Ors.Core.Tests.csproj') --list-tests 2>$null |
    Select-String '^\s{4}Ors\.Core\.Tests\.' | Measure-Object -Line).Lines

Write-Host ''
Write-Host '=== resumen ==='
Write-Host ("  ruta:      {0}" -f $ruta)
Write-Host ("  rama:      {0}" -f $rama)
Write-Host ("  escenas:   {0}" -f $escenas)
Write-Host ("  casos:     {0}" -f $casos)
Write-Host ''
Write-Host '  Receta para el subagente:'
Write-Host ("    - trabaja SOLO en {0}" -f $ruta)
Write-Host '    - consulta simbolos con codegraph_explore (projectPath = la ruta de arriba) antes de grep'
Write-Host '    - no usa git; el padre integra con tools/integrar.ps1'
exit 0
