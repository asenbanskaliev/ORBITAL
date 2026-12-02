#Requires -Version 7.0
<#
.SYNOPSIS
Cruza las suites auditadas por mutacion contra las suites del runner de pruebas.

.DESCRIPTION
Lee todos los informes `analisis/PRUEBAS-DIENTES*.md`. El glob NO lleva guion
antes del asterisco: con guion deja afuera el informe base `PRUEBAS-DIENTES.md`,
y entonces `AbortTests` y `BoosterTests` (auditadas solo ahi, lineas 34 y 35)
aparecen como suites sin auditoria. De cada tabla extrae la suite y la prueba
mutada (tolerando los dos formatos de tabla que usan los informes) y las cruza
contra el inventario de
`dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj --list-tests`, agrupado
por el cuarto segmento del nombre completo (`Ors.Core.Tests.<suite>.<prueba>`).

Imprime, sin escribir nada:
  - suites con auditoria / total de suites;
  - pruebas auditadas / total de pruebas;
  - la lista de suites sin auditar, en orden alfabetico;
  - las filas y tablas que no pudo resolver (con archivo y linea).

Entre las filas que no resuelve cuentan las que traen mas celdas que su cabecera:
un pipe crudo en una celda corta la fila y desplaza la columna de veredicto, asi
que el script la informa en vez de leer un fragmento de la celda vecina como
veredicto. El escape correcto en el informe es `\|`.

Clasifica el veredicto de cada fila con una regla lexica documentada en
`Get-VerdictKind`: `muerde`, `diente corto`, `no muerde` o `sin clasificar`.
Las formas que niegan solo una parte de la regla (`no fija`, `no muerde la
mitad`, `solo detecta`, `solo al alza`, `sigue verde al subir`) cuentan como
diente corto: una fila que muerde la mitad no es una fila que muerde.

Imprime ademas la lista de huecos declarados: las filas de auditoria que NO
muerden (`no muerde`, `diente corto`, `sin clasificar`), con su informe y el
item de `TODO.md` cuando la propia fila lo nombra.

Esa lista se parte en dos: los huecos ABIERTOS y las filas CERRADAS DESPUES. El
criterio lo imprime el script y lo implementa `Get-CierreFila`: una fila se
considera cerrada solo si (1) el informe de la fila tiene una seccion
`Correccion del <fecha>` que nombra la suite o la prueba y no reafirma el
veredicto, o (2) un item `[x]` de `TODO.md` la nombra. Ante la duda, la fila
queda abierta.

La separacion que importa es otra, y va antes: una TABLA DE INDICE no es una
auditoria. Una tabla con columna de prueba y sin ninguna columna de veredicto,
resultado, lectura ni corrida, que ademas nombra el artefacto auditado (`suite`,
`archivo`, `campaña` o `tarjeta`), presenta auditorias que vienen mas abajo o en
otro informe. Sus filas se informan en el "Aviso de formato" y NO cuentan ni
como prueba auditada ni como hueco de cobertura. Motivo: durante tres tandas el
script tomo una tabla de indice por una auditoria, la celda del veredicto quedo
vacia, el veredicto cayo en `sin clasificar` y un error de FORMATO se publico
como DEUDA DE COBERTURA. El criterio y su razon estan comentados en el punto que
lo aplica.

Con `-Actualizar` reescribe unicamente tres bloques del indice
`analisis/AUDITORIAS-POR-MUTACION.md`: el del recuento, entre
`<!-- inicio recuento -->` y `<!-- fin recuento -->`; el de los huecos abiertos,
entre `<!-- inicio huecos abiertos -->` y `<!-- fin huecos abiertos -->`; y el de
las filas cerradas despues, entre `<!-- inicio huecos cerrados -->` y
`<!-- fin huecos cerrados -->`. El resto del documento no se toca. Si el indice
todavia tiene el bloque unico viejo (`<!-- inicio huecos -->`), lo reemplaza por
los dos nuevos en la misma pasada.

.PARAMETER Actualizar
Reescribe los bloques de recuento y de huecos declarados del indice entre sus
marcadores.

.PARAMETER Raiz
Raiz del repositorio. Por defecto, el directorio padre de `tools/`.

.PARAMETER ListaTests
Archivo con una salida ya capturada de `--list-tests`. Evita volver a compilar.

.EXAMPLE
pwsh tools/cobertura-mutacion.ps1

.EXAMPLE
pwsh tools/cobertura-mutacion.ps1 -Actualizar
#>
[CmdletBinding()]
param(
    [switch]$Actualizar,
    [string]$Raiz = (Split-Path -Parent $PSScriptRoot),
    [string]$ListaTests
)

$ErrorActionPreference = 'Stop'
try { [Console]::OutputEncoding = New-Object System.Text.UTF8Encoding($false) } catch { }

# --------------------------------------------------------------------------
# Utilidades de texto
# --------------------------------------------------------------------------

function Remove-Diacritics {
    param([string]$Texto)
    if ([string]::IsNullOrEmpty($Texto)) { return '' }
    $descompuesto = $Texto.Normalize([System.Text.NormalizationForm]::FormD)
    $sb = New-Object System.Text.StringBuilder
    foreach ($ch in $descompuesto.ToCharArray()) {
        $categoria = [System.Globalization.CharUnicodeInfo]::GetUnicodeCategory($ch)
        if ($categoria -eq [System.Globalization.UnicodeCategory]::NonSpacingMark) { continue }
        [void]$sb.Append($ch)
    }
    return $sb.ToString()
}

# Para consola: deja solo ASCII imprimible. Los nombres de prueba del runner
# llevan acentos (por ejemplo `...Varía...`) y la consola no siempre es UTF-8.
function ConvertTo-Ascii {
    param([string]$Texto)
    if ([string]::IsNullOrEmpty($Texto)) { return '' }
    $sinAcentos = Remove-Diacritics $Texto
    $sb = New-Object System.Text.StringBuilder
    foreach ($ch in $sinAcentos.ToCharArray()) {
        if ([int]$ch -ge 32 -and [int]$ch -le 126) { [void]$sb.Append($ch) }
        else { [void]$sb.Append('?') }
    }
    return $sb.ToString()
}

function Split-TableRow {
    param([string]$Linea)
    $s = $Linea.Trim()
    if ($s.StartsWith('|')) { $s = $s.Substring(1) }
    if ($s.EndsWith('|')) { $s = $s.Substring(0, $s.Length - 1) }
    # Protege los pipes escapados (\|) para que no corten la fila.
    $s = $s -replace '\\\|', [string][char]1
    $celdas = $s.Split('|')
    for ($i = 0; $i -lt $celdas.Count; $i++) {
        $celdas[$i] = ($celdas[$i].Replace([string][char]1, '|')).Trim()
    }
    return , $celdas
}

function Get-HeaderKey {
    param([string]$Celda)
    $k = Remove-Diacritics $Celda
    $k = $k.ToLowerInvariant()
    $k = $k -replace '[`*_]', ''
    $k = $k -replace '\s+', ' '
    return $k.Trim()
}

function Get-CellText {
    param([string]$Celda)
    $x = $Celda -replace '`', ''
    $x = $x -replace '\*\*', ''
    return $x.Trim()
}

# --------------------------------------------------------------------------
# Regla lexica del veredicto
#
# Los informes declaran el veredicto de cada mutacion en una celda de texto
# libre. El script la reduce a cuatro clases y cuenta FILAS, no tests:
#
#   muerde           la mutacion puso la prueba en rojo y la prueba lo fija
#   diente corto     la prueba muerde una parte, una direccion o un sintoma
#   no muerde        la mutacion dejo la prueba en verde
#   sin clasificar   la celda no dice nada reconocible
#
# El orden de las formas ES la regla: de arriba abajo, gana la primera que
# coincide. Dos decisiones lo justifican:
#
#   a. La fila suele empezar afirmando el muerde y negar el resto de la regla:
#      «**Muerde** por el dano por pieza; **no fija** el umbral catastrofico».
#      Por eso las negaciones parciales se evaluan antes que `muerde`; si no,
#      el `muerde` se las come y el hueco desaparece del recuento.
#   b. La negacion total se evalua antes que las parciales, salvo `no muerde la
#      mitad`, que nombra la parte que queda sin cubrir. Asi una celda que dice
#      «no muerde» a secas no se degrada por tener complementos libres.
#
# Formas reconocidas, en el orden en que se evaluan:
#
#   1. `diente corto`                la fila ya se clasifica sola
#   2. `no muerde la mitad`          parcial: muerde la otra mitad
#      `no muerde una mitad`
#   3. `no muerde`                   total
#   4. `sigue verde al subir`        parcial: detecta la baja y deja pasar el alta
#   5. `siguio verde` / `sigue verde`  total
#   6. `no fija` / `no fijan`        parcial: acota la existencia, no la magnitud
#   7. `solo detecta`                parcial: un sintoma, no la regla
#      `solo al alza`                parcial: una sola direccion
#   8. `muerde`                      total
#   9. `fallo`                       total
#
# Criterio para agregar una forma: la celda tiene que nombrar que parte, que
# direccion o que sintoma queda sin cubrir. Un complemento libre despues de
# `no muerde` no alcanza. Lo que no coincide con ninguna forma queda
# `sin clasificar`: una celda ambigua nunca se cuenta como muerde. El texto se
# normaliza sin acentos y en minusculas antes de comparar, asi que `siguió` y
# `siguio` son la misma forma.
# --------------------------------------------------------------------------
function Get-VerdictKind {
    param([string]$Texto)
    $n = (Remove-Diacritics $Texto).ToLowerInvariant()
    if ($n -match 'diente corto') { return 'diente corto' }
    if ($n -match 'no muerde (la|una) mitad') { return 'diente corto' }
    if ($n -match 'no muerde') { return 'no muerde' }
    if ($n -match 'sigue verde al subir') { return 'diente corto' }
    if ($n -match 'siguio verde') { return 'no muerde' }
    if ($n -match 'sigue verde') { return 'no muerde' }
    if ($n -match 'no fij') { return 'diente corto' }
    if ($n -match 'solo detecta') { return 'diente corto' }
    if ($n -match 'solo al alza') { return 'diente corto' }
    if ($n -match 'muerde') { return 'muerde' }
    if ($n -match 'fallo') { return 'muerde' }
    return 'sin clasificar'
}

# El item de TODO.md sale solo de la celda de veredicto de la fila. Si la fila
# no lo nombra, no se adivina: la columna queda vacia.
function Get-TodoItem {
    param([string]$Texto)
    if ([string]::IsNullOrEmpty($Texto)) { return , @() }
    $n = Remove-Diacritics $Texto
    $numeros = @([regex]::Matches($n, '(?i)\bitem\s+#?(\d+)') |
            ForEach-Object { $_.Groups[1].Value } |
            Sort-Object -Unique)
    return , $numeros
}

function Format-Pct {
    param([double]$Valor)
    $s = $Valor.ToString('0.0', [System.Globalization.CultureInfo]::InvariantCulture)
    return ($s -replace '\.', ',')
}

# --------------------------------------------------------------------------
# TODO.md e informes: la evidencia del cierre posterior
#
# Una fila de auditoria es vieja por definicion: describe el codigo del dia en
# que se muto. Despues de esa fecha el hueco se puede haber cerrado, y el
# indice no lo sabia. La evidencia del cierre vive en dos lugares:
#
#   - `TODO.md`, que numera cada trabajo y lo marca `[x]` al cerrarlo. Sus items
#     citan la fila de tres maneras: el nombre `Suite.Prueba`, el archivo del
#     informe (`analisis/<informe>.md`, a veces con `:<linea>`) o el archivo de
#     la suite en `ARCHIVOS:` (`<Suite>.cs`).
#   - el propio informe, que puede tener una seccion `Correccion del <fecha>`
#     agregada despues de la auditoria.
#
# Las tres funciones de abajo no deciden: solo extraen esa evidencia. La
# decision, con su regla y su orden, vive en `Get-CierreFila`.
# --------------------------------------------------------------------------

$palabrasIgnoradas = @(
    'prueba', 'pruebas', 'sigue', 'siguen', 'deja', 'dejan', 'verde', 'valor',
    'valores', 'tiene', 'tienen', 'todo', 'todos', 'toda', 'todas', 'para',
    'como', 'cuando', 'donde', 'desde', 'entre', 'sobre', 'cada', 'otro',
    'otra', 'mismo', 'misma', 'menos', 'mayor', 'menor', 'parte', 'paso',
    'pasos', 'antes', 'despues', 'ahora', 'hoy', 'caso', 'casos', 'tipo',
    'forma', 'nivel', 'niveles', 'numero', 'numeros', 'tabla', 'fila', 'filas',
    'alza', 'baja', 'solo', 'mitad', 'total', 'hacia', 'abajo', 'arriba'
)

function Test-Nombra {
    param([string]$Texto, [string]$Palabra)
    if ([string]::IsNullOrEmpty($Texto) -or [string]::IsNullOrEmpty($Palabra)) { return $false }
    return [regex]::IsMatch($Texto, '(?<![A-Za-z0-9_])' + [regex]::Escape($Palabra) + '(?![A-Za-z0-9_])')
}

# Items numerados de TODO.md con su estado. Los `**P1**` no llevan numero y no
# se usan: nunca citan una fila de auditoria.
function Get-TodoItems {
    param([string[]]$Lineas)
    $items = New-Object System.Collections.Generic.List[object]
    foreach ($l in $Lineas) {
        $m = [regex]::Match($l, '^\s*-\s*\[([ xX])\]\s*(\d+)\.')
        if (-not $m.Success) { continue }
        $sinAcentos = Remove-Diacritics $l
        $items.Add([pscustomobject]@{
                Numero = $m.Groups[2].Value
                Hecho  = ($m.Groups[1].Value -ne ' ')
                Texto  = $sinAcentos
                Clave  = $sinAcentos.ToLowerInvariant()
            })
    }
    return , $items
}

# Secciones `Correccion del <fecha>` de un informe, con sus parrafos. La seccion
# termina en el siguiente encabezado de nivel igual o mayor.
function Get-Correcciones {
    param([string[]]$Lineas)
    $secciones = New-Object System.Collections.Generic.List[object]
    for ($i = 0; $i -lt $Lineas.Count; $i++) {
        $m = [regex]::Match($Lineas[$i], '^(#{1,6})\s*Correcci[oó]n del\s+(\d{1,2}/\d{1,2}/\d{4})')
        if (-not $m.Success) { continue }
        $nivel = $m.Groups[1].Value.Length
        $cuerpo = New-Object System.Collections.Generic.List[string]
        $j = $i + 1
        while ($j -lt $Lineas.Count) {
            $h = [regex]::Match($Lineas[$j], '^(#{1,6})\s')
            if ($h.Success -and $h.Groups[1].Value.Length -le $nivel) { break }
            $cuerpo.Add($Lineas[$j])
            $j++
        }
        $texto = Remove-Diacritics ($cuerpo -join "`n")
        $parrafos = New-Object System.Collections.Generic.List[string]
        $actual = New-Object System.Collections.Generic.List[string]
        foreach ($c in $cuerpo) {
            if ([string]::IsNullOrWhiteSpace($c)) {
                if ($actual.Count -gt 0) {
                    $parrafos.Add((Remove-Diacritics ($actual -join ' ')))
                    $actual.Clear()
                }
            }
            else { $actual.Add($c) }
        }
        if ($actual.Count -gt 0) { $parrafos.Add((Remove-Diacritics ($actual -join ' '))) }
        $secciones.Add([pscustomobject]@{
                Linea    = $i + 1
                Fecha    = $m.Groups[2].Value
                Texto    = $texto
                Clave    = $texto.ToLowerInvariant()
                Parrafos = $parrafos
            })
    }
    return , $secciones
}

# Palabras propias del nombre de la prueba, sin las que aporta la suite y sin
# las genericas (una prueba que dice `Sigue` no se nombra con `sigue`). Se usan
# solo para el ultimo criterio de cierre, el mas debil.
function Get-PalabrasPrueba {
    param([string]$Prueba, [string]$Suite)
    $salida = New-Object System.Collections.Generic.List[string]
    $deSuite = New-Object 'System.Collections.Generic.HashSet[string]'
    foreach ($w in [regex]::Matches((Remove-Diacritics $Suite).ToLowerInvariant(), '[a-z0-9]+')) {
        [void]$deSuite.Add($w.Value)
    }
    $sinAcentos = Remove-Diacritics $Prueba
    foreach ($m in [regex]::Matches($sinAcentos, '[A-Z]?[a-z0-9]{4,}|[A-Z]{2,}')) {
        $w = $m.Value.ToLowerInvariant()
        if ($w.Length -lt 6) { continue }
        if ($deSuite.Contains($w)) { continue }
        if ($palabrasIgnoradas -contains $w) { continue }
        if (-not $salida.Contains($w)) { $salida.Add($w) }
    }
    return , $salida
}

# --------------------------------------------------------------------------
# Rutas
# --------------------------------------------------------------------------

$raizCompleta = $null
try { $raizCompleta = (Resolve-Path -LiteralPath $Raiz -ErrorAction Stop).Path }
catch {
    Write-Host ("ERROR: no existe la raiz del repositorio: " + (ConvertTo-Ascii $Raiz)) -ForegroundColor Red
    exit 2
}
$analisis = Join-Path $raizCompleta 'analisis'
$indice = Join-Path $analisis 'AUDITORIAS-POR-MUTACION.md'
$csproj = Join-Path $raizCompleta 'tests/Ors.Core.Tests/Ors.Core.Tests.csproj'

if (-not (Test-Path -LiteralPath $analisis)) {
    Write-Host "ERROR: no existe el directorio de analisis: $analisis" -ForegroundColor Red
    exit 2
}
if (-not (Test-Path -LiteralPath $csproj)) {
    Write-Host "ERROR: no existe el proyecto de pruebas: $csproj" -ForegroundColor Red
    exit 2
}

# --------------------------------------------------------------------------
# Inventario del runner
# --------------------------------------------------------------------------

if ($ListaTests) {
    if (-not (Test-Path -LiteralPath $ListaTests)) {
        Write-Host ("ERROR: no existe el archivo de --list-tests: " + (ConvertTo-Ascii $ListaTests)) -ForegroundColor Red
        exit 2
    }
    $salida = Get-Content -LiteralPath $ListaTests -Encoding UTF8
}
else {
    $dotnet = Get-Command dotnet -ErrorAction SilentlyContinue
    if (-not $dotnet) {
        Write-Host 'ERROR: dotnet no esta en PATH.' -ForegroundColor Red
        exit 2
    }
    $lineasCrudas = & dotnet test $csproj --list-tests -v q 2>&1
    $codigo = $LASTEXITCODE
    $salida = @($lineasCrudas | ForEach-Object { "$_" })
    if ($codigo -ne 0) {
        Write-Host ("AVISO: dotnet test --list-tests termino con codigo $codigo; se usa lo que imprimio.") -ForegroundColor Yellow
    }
}

$filas = New-Object System.Collections.Generic.List[object]
foreach ($linea in $salida) {
    $l = "$linea"
    if ($l -notmatch '^\s+Ors\.Core\.Tests\.') { continue }
    $resto = ($l.Trim() -replace '^Ors\.Core\.Tests\.', '')
    $partes = $resto.Split('.')
    if ($partes.Count -lt 2) { continue }
    $suite = $partes[0]
    $prueba = ($partes[1] -split '\(')[0]
    if (-not $suite -or -not $prueba) { continue }
    $filas.Add([pscustomobject]@{ Suite = $suite; Prueba = $prueba })
}

if ($filas.Count -eq 0) {
    Write-Host 'ERROR: el inventario del runner quedo vacio. Revisar que dotnet test --list-tests imprima la lista.' -ForegroundColor Red
    exit 2
}

$suiteSet = @{}
$suiteFilas = @{}
$suiteMetodos = @{}
$metodoSuites = @{}
foreach ($f in $filas) {
    $suiteSet[$f.Suite] = $true
    if (-not $suiteFilas.ContainsKey($f.Suite)) { $suiteFilas[$f.Suite] = 0 }
    $suiteFilas[$f.Suite] = $suiteFilas[$f.Suite] + 1
    if (-not $suiteMetodos.ContainsKey($f.Suite)) {
        $suiteMetodos[$f.Suite] = New-Object 'System.Collections.Generic.HashSet[string]'
    }
    [void]$suiteMetodos[$f.Suite].Add($f.Prueba)
    if (-not $metodoSuites.ContainsKey($f.Prueba)) {
        $metodoSuites[$f.Prueba] = New-Object 'System.Collections.Generic.List[string]'
    }
    if (-not $metodoSuites[$f.Prueba].Contains($f.Suite)) {
        $metodoSuites[$f.Prueba].Add($f.Suite)
    }
}

$totalSuites = $suiteSet.Count
$totalFilas = $filas.Count

# --------------------------------------------------------------------------
# Lectura de los informes
# --------------------------------------------------------------------------

$informes = @(Get-ChildItem -LiteralPath $analisis -Filter 'PRUEBAS-DIENTES*.md' -File | Sort-Object Name)
if ($informes.Count -eq 0) {
    Write-Host 'ERROR: no hay informes PRUEBAS-DIENTES*.md en analisis/.' -ForegroundColor Red
    exit 2
}

$auditorias = [ordered]@{}          # "Suite.Prueba" -> objeto
$noResueltas = New-Object System.Collections.Generic.List[object]
$tablasEscena = New-Object System.Collections.Generic.List[object]
$tablasIgnoradas = New-Object System.Collections.Generic.List[object]
$tablasSinVeredicto = New-Object System.Collections.Generic.List[object]   # tablas de indice
$filasSinPrueba = New-Object System.Collections.Generic.List[object]
$filasAuditoria = New-Object System.Collections.Generic.List[object]   # una entrada por fila resuelta
$informesConFilas = @{}
$totalTablasAuditoria = 0

function Resolve-BareTest {
    param([string]$Nombre)
    if ($metodoSuites.ContainsKey($Nombre)) {
        $candidatas = $metodoSuites[$Nombre]
        if ($candidatas.Count -eq 1) {
            return [pscustomobject]@{ Ok = $true; Suite = $candidatas[0]; Prueba = $Nombre; Motivo = '' }
        }
        $lista = ($candidatas | Sort-Object) -join ', '
        return [pscustomobject]@{
            Ok = $false; Suite = ''; Prueba = $Nombre
            Motivo = "nombre de prueba ambiguo: aparece en [$lista]"
        }
    }
    return [pscustomobject]@{
        Ok = $false; Suite = ''; Prueba = $Nombre
        Motivo = 'prueba no encontrada en --list-tests'
    }
}

foreach ($informe in $informes) {
    $nombreInforme = $informe.Name
    $lineas = @(Get-Content -LiteralPath $informe.FullName -Encoding UTF8)
    $enTabla = New-Object 'System.Collections.Generic.HashSet[int]'
    $filasPorNumero = @{}
    $i = 0
    while ($i -lt $lineas.Count) {
        $linea = $lineas[$i]
        $esEncabezado = ($linea -match '^\s*\|') -and
                        ($i + 1 -lt $lineas.Count) -and
                        ($lineas[$i + 1] -match '^\s*\|[\s:\-|]+\s*$')
        if (-not $esEncabezado) { $i++; continue }

        $numeroCabecera = $i + 1
        $encabezado = Split-TableRow $linea
        $claves = @($encabezado | ForEach-Object { Get-HeaderKey $_ })

        $idxSuite = -1; $idxPrueba = -1; $idxVeredicto = -1
        $idxBandera = -1; $idxLinea = -1; $idxLectura = -1; $idxResultado = -1
        $idxCorrida = -1
        $idxArchivo = -1; $idxCampana = -1; $idxTarjeta = -1
        for ($k = 0; $k -lt $claves.Count; $k++) {
            $clave = $claves[$k]
            if ($clave -eq 'suite') { $idxSuite = $k }
            elseif ($clave -match '^(prueba|test)(\b| )') { $idxPrueba = $k }
            elseif ($clave -eq 'veredicto') { $idxVeredicto = $k }
            elseif ($clave -eq 'lectura') { $idxLectura = $k }
            elseif ($clave -eq 'resultado') { $idxResultado = $k }
            elseif ($clave -eq 'corrida') { $idxCorrida = $k }
            elseif ($clave -eq 'bandera') { $idxBandera = $k }
            elseif ($clave -eq 'linea') { $idxLinea = $k }
            elseif ($clave -eq 'archivo') { $idxArchivo = $k }
            elseif ($clave -eq 'campana') { $idxCampana = $k }
            elseif ($clave -eq 'tarjeta') { $idxTarjeta = $k }
        }

        if ($idxVeredicto -lt 0 -and $idxResultado -ge 0) { $idxVeredicto = $idxResultado }
        if ($idxVeredicto -lt 0 -and $idxLectura -ge 0) { $idxVeredicto = $idxLectura }
        # Algunas tablas no tienen columna de veredicto y solo traen la corrida
        # (`## Muerden 5 de 5`, con `FALLO en ...` o `SIGUIO VERDE`). La corrida
        # ES el veredicto de esas filas; sin esta caida quedaban `sin clasificar`
        # y entraban al indice como huecos que el propio informe desmiente.
        if ($idxVeredicto -lt 0 -and $idxCorrida -ge 0) { $idxVeredicto = $idxCorrida }

        $esAuditoria = ($idxSuite -ge 0) -or ($idxPrueba -ge 0)
        $esEscena = ($idxBandera -ge 0) -or
                    (($idxLinea -ge 0) -and -not $esAuditoria)

        $i += 1
        [void]$enTabla.Add($i + 1)
        if ($i -lt $lineas.Count -and $lineas[$i] -match '^\s*\|') {
            # Fila separadora de la cabecera: no es un dato.
            [void]$enTabla.Add($i + 1)
            $i += 1
        }

        if ($esEscena -and -not $esAuditoria) {
            $tablasEscena.Add([pscustomobject]@{ Informe = $nombreInforme; Linea = $i })
            while ($i -lt $lineas.Count -and $lineas[$i] -match '^\s*\|') { [void]$enTabla.Add($i + 1); $i++ }
            continue
        }
        if (-not $esAuditoria) {
            $tablasIgnoradas.Add([pscustomobject]@{ Informe = $nombreInforme; Linea = $i; Columnas = ($claves -join ' | ') })
            while ($i -lt $lineas.Count -and $lineas[$i] -match '^\s*\|') { [void]$enTabla.Add($i + 1); $i++ }
            continue
        }

        # ------------------------------------------------------------------
        # Tabla de INDICE frente a tabla de AUDITORIA.
        #
        # Hasta el item 675 el script trataba cualquier tabla con columna de
        # prueba como tabla de auditoria. Si esa tabla no tenia columna de
        # veredicto, la celda del veredicto quedaba vacia, `Get-VerdictKind`
        # devolvia `sin clasificar` y la fila entraba al recuento como hueco
        # ABIERTO: un error de FORMATO se publicaba como DEUDA DE COBERTURA.
        # Reincidio cuatro veces (items 671, 672 y 675, y la cuarta tanda C19-B)
        # porque el sintoma -una prueba auditada que "no muerde"- se leia como
        # falta de cobertura y se respondia con otra tabla en vez de completar
        # la primera.
        #
        # La distincion: una tabla sin columna de veredicto (ni `resultado`,
        # `lectura` ni `corrida`) que ademas nombra el artefacto auditado
        # (`suite`, `archivo`, `campaña` o `tarjeta`) es un INDICE: presenta las
        # auditorias que vienen mas abajo. Sus filas se informan en el
        # "Aviso de formato" y NO se cuentan, ni como prueba auditada ni como
        # hueco de cobertura. La consecuencia es deliberada: si un informe solo
        # declara la prueba en el indice, la suite queda SIN auditoria y la
        # cifra delata el formato roto. El script no tapa el agujero: lo muestra
        # como lo que es.
        #
        # Una tabla de documentacion que solo enumera pruebas ("que afirma cada
        # una") tampoco declara veredicto, pero no nombra el artefacto auditado y
        # queda fuera de esta regla: sus filas siguen como estaban para no mover
        # cifras publicadas de otras tandas.
        # ------------------------------------------------------------------
        $esIndice = ($idxVeredicto -lt 0) -and
                    (($idxSuite -ge 0) -or ($idxArchivo -ge 0) -or
                     ($idxCampana -ge 0) -or ($idxTarjeta -ge 0))
        if ($esIndice) {
            $tablaIndice = [pscustomobject]@{
                Informe  = $nombreInforme
                Linea    = $numeroCabecera
                Columnas = ($claves -join ' | ')
                Filas    = New-Object System.Collections.Generic.List[string]
            }
            while ($i -lt $lineas.Count -and $lineas[$i] -match '^\s*\|') {
                [void]$enTabla.Add($i + 1)
                $celdasFila = Split-TableRow $lineas[$i]
                $i++
                $celdaPrueba = if ($idxPrueba -ge 0 -and $idxPrueba -lt $celdasFila.Count) { Get-CellText $celdasFila[$idxPrueba] } else { '' }
                if (-not $celdaPrueba) {
                    $celdaPrueba = Get-CellText (($celdasFila | Select-Object -First 3) -join ' / ')
                }
                $tablaIndice.Filas.Add(("{0}:{1}  {2}" -f $nombreInforme, $i, $celdaPrueba))
            }
            $tablasSinVeredicto.Add($tablaIndice)
            continue
        }

        $totalTablasAuditoria++
        $suitePrevia = ''; $pruebaPrevia = ''
        while ($i -lt $lineas.Count -and $lineas[$i] -match '^\s*\|') {
            $numeroLinea = $i + 1
            [void]$enTabla.Add($numeroLinea)
            $celdas = Split-TableRow $lineas[$i]
            $i++

            # Un pipe crudo en una celda corta la fila y corre las columnas: la
            # celda que ocupa el lugar del veredicto pasa a ser un fragmento de
            # la mutacion, y ese fragmento terminaba escrito en el indice con un
            # backtick suelto (markdown partido, caso PowerTests del item 252).
            # No se adivina cual celda sobra: la fila se informa y no cuenta.
            if ($celdas.Count -gt $claves.Count) {
                $noResueltas.Add([pscustomobject]@{
                        Informe = $nombreInforme; Linea = $numeroLinea
                        Motivo  = "fila desalineada: $($celdas.Count) celdas contra $($claves.Count) de la cabecera (pipe sin escapar)"
                        Texto   = (Get-CellText (($celdas | Select-Object -First 3) -join ' / '))
                    })
                continue
            }

            $textoPrueba = if ($idxPrueba -ge 0 -and $idxPrueba -lt $celdas.Count) { Get-CellText $celdas[$idxPrueba] } else { '' }
            $textoSuite = if ($idxSuite -ge 0 -and $idxSuite -lt $celdas.Count) { Get-CellText $celdas[$idxSuite] } else { '' }
            $textoVeredicto = if ($idxVeredicto -ge 0 -and $idxVeredicto -lt $celdas.Count) { Get-CellText $celdas[$idxVeredicto] } else { '' }
            $crudoVeredicto = if ($idxVeredicto -ge 0 -and $idxVeredicto -lt $celdas.Count) { $celdas[$idxVeredicto] } else { '' }

            $suite = ''; $prueba = ''; $resuelta = $false
            $motivoFalla = 'la celda no nombra una prueba concreta'
            $celdaCero = if ($celdas.Count -gt 0) { Get-CellText $celdas[0] } else { '' }
            $numero = $null
            if ($textoPrueba -match '^\d+[a-z]?$') { $numero = $textoPrueba }
            elseif ($celdaCero -match '^\d+[a-z]?$') { $numero = $celdaCero }

            if ($textoPrueba -match '^([A-Za-z0-9_]+Tests)\.([A-Za-z0-9_]+)') {
                $suite = $Matches[1]; $prueba = $Matches[2]; $resuelta = $true
            }
            elseif ($textoPrueba -match '(?i)^idem\b') {
                $suite = $suitePrevia; $prueba = $pruebaPrevia
                $resuelta = [bool]($suite -and $prueba)
                if (-not $resuelta) { $motivoFalla = 'fila "idem" sin fila previa' }
            }
            elseif ($textoSuite -and $textoPrueba -and $numero -ne $textoPrueba) {
                $suite = $textoSuite; $prueba = $textoPrueba; $resuelta = $true
            }
            elseif ($numero -and $filasPorNumero.ContainsKey($numero)) {
                # Tabla de mutaciones finas: la fila se numera igual que la tabla
                # principal del mismo informe y hereda su prueba.
                $suite = $filasPorNumero[$numero].Suite
                $prueba = $filasPorNumero[$numero].Prueba
                $resuelta = $true
            }
            elseif ($textoPrueba -and $numero -ne $textoPrueba) {
                $r = Resolve-BareTest -Nombre $textoPrueba
                if ($r.Ok) { $suite = $r.Suite; $prueba = $r.Prueba; $resuelta = $true }
                else { $prueba = $textoPrueba; $motivoFalla = $r.Motivo }
            }

            if (-not $resuelta) {
                $filasSinPrueba.Add([pscustomobject]@{
                        Informe = $nombreInforme; Linea = $numeroLinea
                        Motivo  = $motivoFalla
                        Texto   = (Get-CellText (($celdas | Select-Object -First 3) -join ' / '))
                    })
                continue
            }

            if (-not $suiteSet.ContainsKey($suite)) {
                $noResueltas.Add([pscustomobject]@{
                        Informe = $nombreInforme; Linea = $numeroLinea
                        Motivo  = 'suite no encontrada en --list-tests'
                        Texto   = "$suite.$prueba"
                    })
                continue
            }
            if (-not $suiteMetodos[$suite].Contains($prueba)) {
                $noResueltas.Add([pscustomobject]@{
                        Informe = $nombreInforme; Linea = $numeroLinea
                        Motivo  = "la prueba no existe en la suite $suite"
                        Texto   = "$suite.$prueba"
                    })
                continue
            }

            $clave = "$suite.$prueba"
            if (-not $auditorias.Contains($clave)) {
                $auditorias[$clave] = [pscustomobject]@{
                    Suite    = $suite
                    Prueba   = $prueba
                    Veredictos = New-Object 'System.Collections.Generic.HashSet[string]'
                    Fuentes  = New-Object 'System.Collections.Generic.List[string]'
                    EnProsa  = $false
                }
            }
            $tipoVeredicto = Get-VerdictKind $textoVeredicto
            [void]$auditorias[$clave].Veredictos.Add($tipoVeredicto)
            $filasAuditoria.Add([pscustomobject]@{
                    Suite       = $suite
                    Prueba      = $prueba
                    Tipo        = $tipoVeredicto
                    Veredicto   = $textoVeredicto
                    VeredictoMd = $crudoVeredicto
                    Informe     = $nombreInforme
                    Linea       = $numeroLinea
                    Items       = (Get-TodoItem $crudoVeredicto)
                })
            if (-not $auditorias[$clave].Fuentes.Contains($nombreInforme)) {
                $auditorias[$clave].Fuentes.Add($nombreInforme)
            }
            $informesConFilas[$nombreInforme] = $true
            if ($numero) {
                $filasPorNumero[$numero] = [pscustomobject]@{ Suite = $suite; Prueba = $prueba }
            }
            if ($textoPrueba -notmatch '(?i)^idem\b') { $suitePrevia = $suite; $pruebaPrevia = $prueba }
        }
    }

    # Menciones en prosa: `Suite.Prueba` fuera de las tablas. Un informe puede
    # documentar una mutacion en el texto y no en una fila (paso en AGUA con
    # PartCatalogDataTests). Se cuentan, marcadas como tales.
    for ($j = 0; $j -lt $lineas.Count; $j++) {
        if ($enTabla.Contains($j + 1)) { continue }
        foreach ($m in [regex]::Matches($lineas[$j], '`([A-Za-z0-9_]+Tests)\.([A-Za-z0-9_]+)`')) {
            $suite = $m.Groups[1].Value
            $prueba = $m.Groups[2].Value
            if (-not $suiteSet.ContainsKey($suite)) { continue }
            if (-not $suiteMetodos[$suite].Contains($prueba)) { continue }
            $clave = "$suite.$prueba"
            if (-not $auditorias.Contains($clave)) {
                $auditorias[$clave] = [pscustomobject]@{
                    Suite    = $suite
                    Prueba   = $prueba
                    Veredictos = New-Object 'System.Collections.Generic.HashSet[string]'
                    Fuentes  = New-Object 'System.Collections.Generic.List[string]'
                    EnProsa  = $true
                }
                [void]$auditorias[$clave].Veredictos.Add('prosa')
                $auditorias[$clave].Fuentes.Add($nombreInforme)
            }
        }
    }
}

# --------------------------------------------------------------------------
# Agregados
# --------------------------------------------------------------------------

$clavesAuditadas = @($auditorias.Keys | Sort-Object)
$suitesAuditadas = @($auditorias.Values | ForEach-Object { $_.Suite } | Sort-Object -Unique)
$pruebasAuditadas = $clavesAuditadas.Count
$suitesSinAuditar = @($suiteSet.Keys | Where-Object { $suitesAuditadas -notcontains $_ } | Sort-Object)

$filasEnSuitesAuditadas = 0
foreach ($s in $suitesAuditadas) { $filasEnSuitesAuditadas += $suiteFilas[$s] }
$sinAuditarEnSuitesAuditadas = $filasEnSuitesAuditadas - $pruebasAuditadas
$enSuitesSinAuditar = $totalFilas - $filasEnSuitesAuditadas
$cierra = ($pruebasAuditadas + $sinAuditarEnSuitesAuditadas + $enSuitesSinAuditar) -eq $totalFilas

# El recuento por veredicto cuenta FILAS, no claves: un mismo test puede tener
# dos mutaciones auditadas en el mismo informe (AGUA, filas 66 y 67 sobre
# `AVelocidadExcesiva_NoDespliega`) y las dos se ven. Agregar por clave con un
# HashSet las colapsaba en una y dejaba la tabla corta.
$veredictoFilas = [ordered]@{ 'muerde' = 0; 'diente corto' = 0; 'no muerde' = 0; 'sin clasificar' = 0 }
foreach ($f in $filasAuditoria) { $veredictoFilas[$f.Tipo] = $veredictoFilas[$f.Tipo] + 1 }

$filasHuecos = @($filasAuditoria | Where-Object { $_.Tipo -ne 'muerde' })

$huecosPorTipo = [ordered]@{ 'diente corto' = 0; 'no muerde' = 0; 'sin clasificar' = 0 }
foreach ($h in $filasHuecos) { $huecosPorTipo[$h.Tipo] = $huecosPorTipo[$h.Tipo] + 1 }

# Las dos cuentas tienen que decir lo mismo: el bloque de huecos declara una
# linea por fila floja y la tabla de veredictos declara cuantas filas flojas hay.
$huecosEsperados = $veredictoFilas['diente corto'] + $veredictoFilas['no muerde'] + $veredictoFilas['sin clasificar']
$huecosCoinciden = ($filasHuecos.Count -eq $huecosEsperados)

# Control cruzado: toda clave que el punto de vista por test marcó floja tiene
# que aparecer al menos una vez en la lista por fila.
$clavesDebiles = @($auditorias.Keys | Where-Object {
        $v = $auditorias[$_].Veredictos
        $v.Contains('diente corto') -or $v.Contains('no muerde') -or $v.Contains('sin clasificar')
    } | Sort-Object)
$clavesHuecos = @($filasHuecos | ForEach-Object { "$($_.Suite).$($_.Prueba)" } | Sort-Object -Unique)
$clavesCoinciden = (@(Compare-Object -ReferenceObject $clavesDebiles -DifferenceObject $clavesHuecos).Count -eq 0)

$ordenTipo = @{ 'diente corto' = 0; 'no muerde' = 1; 'sin clasificar' = 2 }

# --------------------------------------------------------------------------
# Cierre posterior: la regla
#
# Una fila con veredicto flojo NO es necesariamente un hueco abierto: puede
# describir codigo que ya se corrigio despues de la auditoria. La regla es
# explicita y conservadora; ante la duda, la fila queda ABIERTA.
#
# Se evalua en este orden y gana la primera que aplica:
#
#   0. `reafirma`  el informe tiene una seccion `Correccion del <fecha>` y un
#                  parrafo de esa seccion dice que el veredicto no cambio
#                  (`sigue siendo cierto`, `no cambia`, `siguen intactas`,
#                  `queda igual`) nombrando la suite o la prueba. No cierra
#                  nada: veta el cierre por cualquier otra via.
#   1. `correccion` el informe tiene una seccion `Correccion del <fecha>` y esa
#                  seccion nombra `Suite.Prueba`, el nombre de la prueba o la
#                  suite.
#   2. `item-nombre` un item `[x]` de `TODO.md` nombra `Suite.Prueba`.
#   3. `item-linea` un item `[x]` cita `analisis/<informe de la fila>:<linea>`.
#   4. `item-informe` un item `[x]` cita `analisis/<informe de la fila>` y
#                  nombra `<Suite>.cs` en su lista de ARCHIVOS.
#   5. `item-archivo` un item `[x]` nombra `<Suite>.cs` y una palabra propia del
#                  nombre de la prueba (>= 6 letras, sin las que aporta la
#                  suite, sin genericas como `sigue` o `verde`).
#
# Los criterios 2 a 5 son formas de decir «la fila cita un item [x]», que es la
# regla del indice: `TODO.md` no tiene columna de fila, asi que la cita se
# reconoce por el nombre de la prueba, el del informe o el del archivo.
# El criterio 5 es el mas debil y por eso exige las dos cosas juntas; si un
# parrafo de correccion reafirma el veredicto, el veto del paso 0 lo anula.
# --------------------------------------------------------------------------
function Get-CierreFila {
    param(
        $Fila,
        $Correcciones,
        $Items,
        [string]$Informe
    )

    $clave = "$($Fila.Suite).$($Fila.Prueba)"
    $claveMin = (Remove-Diacritics $clave).ToLowerInvariant()
    $pruebaMin = (Remove-Diacritics $Fila.Prueba).ToLowerInvariant()
    $suiteSinAcentos = Remove-Diacritics $Fila.Suite

    # 0. Veto: la correccion reafirma el veredicto de esta fila.
    foreach ($c in $Correcciones) {
        foreach ($p in $c.Parrafos) {
            $pl = $p.ToLowerInvariant()
            $reafirma = ($pl -match 'sigue siendo cierto') -or
                        ($pl -match 'siguen siendo ciertas') -or
                        ($pl -match 'no cambia') -or
                        ($pl -match 'no cambian') -or
                        ($pl -match 'siguen intactas') -or
                        ($pl -match 'queda igual')
            if (-not $reafirma) { continue }
            $nombra = $pl.Contains($claveMin) -or $pl.Contains($pruebaMin) -or
                      (Test-Nombra $p $suiteSinAcentos)
            if ($nombra) {
                return [pscustomobject]@{
                    Cerrado = $false
                    Senal   = 'reafirma'
                    Motivo  = "la corrección del $($c.Fecha) reafirma el veredicto (línea $($c.Linea))"
                }
            }
        }
    }

    # 1. Correccion del informe que nombra la fila.
    foreach ($c in $Correcciones) {
        $nombra = $c.Clave.Contains($claveMin) -or $c.Clave.Contains($pruebaMin) -or
                  (Test-Nombra $c.Texto $suiteSinAcentos)
        if ($nombra) {
            return [pscustomobject]@{
                Cerrado = $true
                Senal   = 'correccion'
                Motivo  = "corrección del $($c.Fecha), línea $($c.Linea)"
            }
        }
    }

    $reporte = [regex]::Escape($Informe)
    $palabras = Get-PalabrasPrueba -Prueba $Fila.Prueba -Suite $Fila.Suite
    $hechos = @($Items | Where-Object { $_.Hecho })

    # 2. Nombra la prueba completa. Es la evidencia mas fuerte y por eso se
    #    busca primero: si un item nombra la fila, no hace falta interpretar
    #    nada mas. Los criterios se recorren por fuerza, no en el orden del
    #    archivo, para que el motivo que se publica sea el mejor disponible.
    foreach ($it in $hechos) {
        if ($it.Clave.Contains($claveMin)) {
            return [pscustomobject]@{
                Cerrado = $true
                Senal   = 'item-nombre'
                Motivo  = "ítem $($it.Numero) nombra la prueba"
            }
        }
    }

    # 3. Cita la linea exacta de la fila.
    foreach ($it in $hechos) {
        if ([regex]::IsMatch($it.Texto, '(?<![A-Za-z0-9-])' + $reporte + ':' + $Fila.Linea + '(?![0-9])')) {
            return [pscustomobject]@{
                Cerrado = $true
                Senal   = 'item-linea'
                Motivo  = "ítem $($it.Numero) cita $Informe`:$($Fila.Linea)"
            }
        }
    }

    # 4. Cita el informe y nombra el archivo de la suite.
    foreach ($it in $hechos) {
        $citaInforme = [regex]::IsMatch($it.Texto, '(?<![A-Za-z0-9-])' + $reporte + '(?![A-Za-z0-9-])')
        if ($citaInforme -and (Test-Nombra $it.Texto "$($Fila.Suite).cs")) {
            return [pscustomobject]@{
                Cerrado = $true
                Senal   = 'item-informe'
                Motivo  = "ítem $($it.Numero) cita $Informe y $($Fila.Suite).cs"
            }
        }
    }

    # 5. Nombra el archivo de la suite y una palabra propia de la prueba. El
    #    nombre del archivo se compara con borde de palabra: `RailsWaterTests.cs`
    #    termina en `WaterTests.cs` y no es la suite de la fila.
    foreach ($it in $hechos) {
        if (-not (Test-Nombra $it.Texto "$($Fila.Suite).cs")) { continue }
        foreach ($w in $palabras) {
            if (Test-Nombra $it.Texto $w) {
                return [pscustomobject]@{
                    Cerrado = $true
                    Senal   = 'item-archivo'
                    Motivo  = "ítem $($it.Numero) nombra $($Fila.Suite).cs y '$w'"
                }
            }
        }
    }

    return [pscustomobject]@{
        Cerrado = $false
        Senal   = 'abierto'
        Motivo  = 'sin correccion posterior ni item [x] que la cierre'
    }
}

$todoPath = Join-Path $raizCompleta 'TODO.md'
$todoItems = New-Object System.Collections.Generic.List[object]
$todoLeido = $false
if (Test-Path -LiteralPath $todoPath) {
    $todoItems = Get-TodoItems -Lineas (Get-Content -LiteralPath $todoPath -Encoding UTF8)
    $todoLeido = $true
}

$correccionesPorInforme = @{}
foreach ($f in $filasHuecos) {
    if ($correccionesPorInforme.ContainsKey($f.Informe)) { continue }
    $ruta = Join-Path $analisis $f.Informe
    if (Test-Path -LiteralPath $ruta) {
        $correccionesPorInforme[$f.Informe] = Get-Correcciones -Lineas (Get-Content -LiteralPath $ruta -Encoding UTF8)
    }
    else {
        $correccionesPorInforme[$f.Informe] = New-Object System.Collections.Generic.List[object]
    }
}

$cierres = @{}
foreach ($f in $filasHuecos) {
    $clave = "$($f.Suite).$($f.Prueba)"
    $llave = "$clave|$($f.Informe)|$($f.Linea)"
    $correcciones = if ($correccionesPorInforme.ContainsKey($f.Informe)) {
        $correccionesPorInforme[$f.Informe]
    }
    else { New-Object System.Collections.Generic.List[object] }
    $cierres[$llave] = Get-CierreFila -Fila $f -Correcciones $correcciones -Items $todoItems -Informe $f.Informe
}

$filasCerradas = @($filasHuecos | Where-Object {
        $cierres["$($_.Suite).$($_.Prueba)|$($_.Informe)|$($_.Linea)"].Cerrado
    })
$filasAbiertas = @($filasHuecos | Where-Object {
        -not $cierres["$($_.Suite).$($_.Prueba)|$($_.Informe)|$($_.Linea)"].Cerrado
    })

$abiertasPorTipo = [ordered]@{ 'diente corto' = 0; 'no muerde' = 0; 'sin clasificar' = 0 }
foreach ($a in $filasAbiertas) { $abiertasPorTipo[$a.Tipo] = $abiertasPorTipo[$a.Tipo] + 1 }
$cerradasPorSenal = [ordered]@{}
foreach ($c in $filasCerradas) {
    $s = $cierres["$($c.Suite).$($c.Prueba)|$($c.Informe)|$($c.Linea)"].Senal
    if (-not $cerradasPorSenal.Contains($s)) { $cerradasPorSenal[$s] = 0 }
    $cerradasPorSenal[$s] = $cerradasPorSenal[$s] + 1
}

$abiertasOrdenadas = @($filasAbiertas |
        Sort-Object @{ Expression = { $ordenTipo[$_.Tipo] } }, Suite, Prueba, Informe, Linea)
$cerradasOrdenadas = @($filasCerradas | Sort-Object Suite, Prueba, Informe, Linea)

$enProsa = @($auditorias.Values | Where-Object { $_.EnProsa } | Sort-Object Suite, Prueba)
$informesCitados = @($informesConFilas.Keys | Sort-Object)
$informesSinFilas = @($informes | Where-Object { -not $informesConFilas.ContainsKey($_.Name) } | ForEach-Object { $_.Name })
$filasIndice = 0
foreach ($t in $tablasSinVeredicto) { $filasIndice += $t.Filas.Count }
$pct = Format-Pct (100.0 * $pruebasAuditadas / $totalFilas)

# --------------------------------------------------------------------------
# Salida por consola (ASCII)
# --------------------------------------------------------------------------

function Out-Linea { param([string]$Texto) Write-Host (ConvertTo-Ascii $Texto) }

Out-Linea ''
Out-Linea '== Inventario del runner'
Out-Linea ("   suites:  {0}" -f $totalSuites)
Out-Linea ("   pruebas (filas de --list-tests): {0}" -f $totalFilas)
Out-Linea '   comando: dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj --list-tests'
Out-Linea ''
Out-Linea ("== Informes leidos: {0}" -f $informes.Count)
Out-Linea ("   tablas de auditoria: {0}" -f $totalTablasAuditoria)
Out-Linea ("   tablas de escena (banderas fuera del runner, no cuentan): {0} en {1} informes" -f `
        $tablasEscena.Count, (@($tablasEscena | ForEach-Object { $_.Informe } | Sort-Object -Unique).Count))
foreach ($t in ($tablasEscena | Sort-Object Informe, Linea)) {
    Out-Linea ("     {0}:{1}" -f $t.Informe, $t.Linea)
}
Out-Linea ("   tablas ignoradas (no son de auditoria): {0}" -f $tablasIgnoradas.Count)
foreach ($t in ($tablasIgnoradas | Sort-Object Informe, Linea)) {
    Out-Linea ("     {0}:{1}  columnas: {2}" -f $t.Informe, $t.Linea, $t.Columnas)
}
Out-Linea ''
Out-Linea '== Auditoria'
Out-Linea ("   suites con auditoria: {0} / {1}" -f $suitesAuditadas.Count, $totalSuites)
Out-Linea ("   suites sin auditoria: {0}" -f $suitesSinAuditar.Count)
Out-Linea ("   pruebas auditadas: {0} de {1} ({2} %)" -f $pruebasAuditadas, $totalFilas, $pct)
Out-Linea ("   de esas, citadas solo en prosa (sin fila de tabla): {0}" -f $enProsa.Count)
foreach ($a in $enProsa) { Out-Linea ("     {0}.{1}" -f $a.Suite, $a.Prueba) }
Out-Linea ("   veredictos (filas): muerde {0} | diente corto {1} | no muerde {2} | sin clasificar {3}" -f `
        $veredictoFilas['muerde'], $veredictoFilas['diente corto'], $veredictoFilas['no muerde'], $veredictoFilas['sin clasificar'])
Out-Linea ('')
Out-Linea ("== Huecos declarados (filas con veredicto distinto de 'muerde'): {0}" -f $filasHuecos.Count)
Out-Linea ("   diente corto {0} | no muerde {1} | sin clasificar {2}" -f `
        $huecosPorTipo['diente corto'], $huecosPorTipo['no muerde'], $huecosPorTipo['sin clasificar'])
$estadoHuecos = if ($huecosCoinciden) { 'SI' } else { 'NO' }
Out-Linea ("   coincide con las filas de veredicto flojo de la tabla: {0} ({1} esperadas)" -f `
        $estadoHuecos, $huecosEsperados)
$estadoClaves = if ($clavesCoinciden) { 'SI' } else { 'NO' }
Out-Linea ("   cubre las claves que la tabla marca flojas: {0} ({1} claves)" -f `
        $estadoClaves, $clavesDebiles.Count)
Out-Linea ''
Out-Linea ("== Aviso de formato: tablas de indice sin veredicto ({0} tablas, {1} filas, no cuentan)" -f `
        $tablasSinVeredicto.Count, $filasIndice)
Out-Linea '   Una tabla con columna de prueba y sin veredicto no es una tabla de auditoria:'
Out-Linea '   es un indice. Sus filas no cuentan como prueba auditada ni como hueco de'
Out-Linea '   cobertura; se informan aca. El formato completo pide suite, prueba, mutacion,'
Out-Linea '   rojo observado, restitucion y veredicto.'
if ($tablasSinVeredicto.Count -eq 0) {
    Out-Linea '   Ninguna: toda tabla con columna de prueba declara veredicto.'
}
else {
    foreach ($t in ($tablasSinVeredicto | Sort-Object Informe, Linea)) {
        Out-Linea ("   {0}:{1}  columnas: {2}" -f $t.Informe, $t.Linea, $t.Columnas)
        Out-Linea '      esta tabla parece de auditoria y no lo es: no declara veredicto.'
        foreach ($f in $t.Filas) { Out-Linea ("      {0}" -f $f) }
    }
}
Out-Linea ''
Out-Linea '== Criterio de cierre posterior (una fila cerrada deja de ser un hueco abierto)'
Out-Linea '   Se evalua en orden y gana la primera que aplica. Ante la duda, ABIERTA.'
Out-Linea '   0. veto: el informe tiene una seccion "Correccion del <fecha>" y un parrafo de'
Out-Linea '      esa seccion dice que el veredicto no cambio ("sigue siendo cierto",'
Out-Linea '      "no cambia", "siguen intactas", "queda igual") nombrando la fila. Veta todo.'
Out-Linea '   1. correccion: el informe tiene una seccion "Correccion del <fecha>" y esa'
Out-Linea '      seccion nombra Suite.Prueba, el nombre de la prueba o la suite.'
Out-Linea '   2. item-nombre: un item [x] de TODO.md nombra Suite.Prueba.'
Out-Linea '   3. item-linea: un item [x] cita analisis/<informe de la fila>:<linea>.'
Out-Linea '   4. item-informe: un item [x] cita analisis/<informe de la fila> y nombra'
Out-Linea '      <Suite>.cs en sus ARCHIVOS.'
Out-Linea '   5. item-archivo: un item [x] nombra <Suite>.cs y una palabra propia del nombre'
Out-Linea '      de la prueba (6 letras o mas, sin las de la suite ni genericas).'
if (-not $todoLeido) {
    Out-Linea '   AVISO: no existe TODO.md; sin items no hay cierre por esa via.'
}
Out-Linea ("   filas de hueco: {0}  ->  abiertas {1} | cerradas despues {2}" -f `
        $filasHuecos.Count, $filasAbiertas.Count, $filasCerradas.Count)
Out-Linea ("   abiertas por veredicto: diente corto {0} | no muerde {1} | sin clasificar {2}" -f `
        $abiertasPorTipo['diente corto'], $abiertasPorTipo['no muerde'], $abiertasPorTipo['sin clasificar'])
$senalTexto = @()
foreach ($k in (@($cerradasPorSenal.Keys | Sort-Object))) {
    $senalTexto += ("{0} {1}" -f $k, $cerradasPorSenal[$k])
}
if ($senalTexto.Count -gt 0) {
    Out-Linea ("   cerradas por senal: {0}" -f ($senalTexto -join ' | '))
}
Out-Linea ''
Out-Linea ("== Huecos abiertos ({0})" -f $filasAbiertas.Count)
foreach ($h in $abiertasOrdenadas) {
    $c = $cierres["$($h.Suite).$($h.Prueba)|$($h.Informe)|$($h.Linea)"]
    $itemTexto = if ($h.Items.Count -gt 0) { 'item ' + ($h.Items -join ', ') } else { 'item --' }
    Out-Linea ("   [ABIERTO: {0}] {1}.{2}  {3}:{4}  {5}" -f $h.Tipo, $h.Suite, $h.Prueba, $h.Informe, $h.Linea, $itemTexto)
    Out-Linea ("      {0}" -f $c.Motivo)
}
Out-Linea ''
Out-Linea ("== Filas cerradas despues ({0})" -f $filasCerradas.Count)
foreach ($h in $cerradasOrdenadas) {
    $c = $cierres["$($h.Suite).$($h.Prueba)|$($h.Informe)|$($h.Linea)"]
    Out-Linea ("   [CERRADA: {0}] {1}.{2}  {3}:{4}" -f $h.Tipo, $h.Suite, $h.Prueba, $h.Informe, $h.Linea)
    Out-Linea ("      {0}: {1}" -f $c.Senal, $c.Motivo)
}
Out-Linea ''
Out-Linea '== Cierre del recuento'
$estadoCierre = if ($cierra) { 'OK' } else { 'NO CIERRA' }
Out-Linea ("   {0} auditadas + {1} en suites auditadas sin auditar + {2} en suites sin auditar = {3}   [{4}]" -f `
        $pruebasAuditadas, $sinAuditarEnSuitesAuditadas, $enSuitesSinAuditar, $totalFilas, $estadoCierre)
Out-Linea ''
Out-Linea ("== Suites sin auditoria ({0}), orden alfabetico" -f $suitesSinAuditar.Count)
Out-Linea '   cifra viva: la calcula este script; comando: pwsh tools/cobertura-mutacion.ps1'
$n = 0
foreach ($s in $suitesSinAuditar) {
    $n++
    Out-Linea ("   {0,3}. {1} ({2})" -f $n, $s, $suiteFilas[$s])
}
Out-Linea ''
if ($noResueltas.Count -gt 0) {
    Out-Linea ("== Filas no resueltas: {0}" -f $noResueltas.Count)
    foreach ($r in ($noResueltas | Sort-Object Informe, Linea)) {
        Out-Linea ("   {0}:{1}  {2}: {3}" -f $r.Informe, $r.Linea, $r.Motivo, (ConvertTo-Ascii $r.Texto))
    }
    Out-Linea ''
}
if ($filasSinPrueba.Count -gt 0) {
    Out-Linea ("== Filas sin prueba concreta (no cuentan): {0}" -f $filasSinPrueba.Count)
    foreach ($r in ($filasSinPrueba | Sort-Object Informe, Linea)) {
        Out-Linea ("   {0}:{1}  {2}: {3}" -f $r.Informe, $r.Linea, $r.Motivo, (ConvertTo-Ascii $r.Texto))
    }
    Out-Linea ''
}

# --------------------------------------------------------------------------
# Bloque del indice (con acentos, es documento)
# --------------------------------------------------------------------------

$bloque = New-Object System.Collections.Generic.List[string]
$bloque.Add('<!-- inicio recuento -->')
$bloque.Add('> Generado por `tools/cobertura-mutacion.ps1 -Actualizar`. No editar a mano:')
$bloque.Add('> el script reescribe este bloque desde los informes y desde `--list-tests`.')
$bloque.Add('')
$bloque.Add('| métrica | valor |')
$bloque.Add('|---|---|')
$bloque.Add("| suites del runner | $totalSuites |")
$bloque.Add("| pruebas del runner (filas de ``--list-tests``) | $totalFilas |")
$bloque.Add("| informes leídos | $($informes.Count) |")
$bloque.Add("| suites con al menos una auditoría de mutación | **$($suitesAuditadas.Count)** |")
$bloque.Add("| suites sin ninguna auditoría | **$($suitesSinAuditar.Count)** |")
$bloque.Add("| pruebas con una mutación observada | **$pruebasAuditadas** de $totalFilas ($pct %) |")
$bloque.Add("| pruebas que viven en una suite ya auditada pero no fueron auditadas | $sinAuditarEnSuitesAuditadas |")
$bloque.Add("| pruebas en suites sin ninguna auditoría | $enSuitesSinAuditar |")
$bloque.Add('')
$bloque.Add("Las tres cifras de pruebas cierran entre sí: $pruebasAuditadas auditadas +")
$bloque.Add("$sinAuditarEnSuitesAuditadas en suites auditadas sin auditar + $enSuitesSinAuditar en suites sin")
$bloque.Add("auditar = $totalFilas.")
$bloque.Add('')
if ($enProsa.Count -gt 0) {
    $verboProsa = if ($enProsa.Count -eq 1) { 'está citada' } else { 'están citadas' }
    $bloque.Add("De las $pruebasAuditadas auditadas, $($enProsa.Count) $verboProsa sólo en prosa, sin fila de tabla:")
    foreach ($a in $enProsa) {
        $bloque.Add("``$($a.Suite).$($a.Prueba)`` ($(($a.Fuentes | Sort-Object) -join ', ')).")
    }
    $bloque.Add('')
}
$bloque.Add("Filas de auditoría: $($filasAuditoria.Count) sobre $pruebasAuditadas pruebas auditadas. Un mismo")
$bloque.Add('test puede aportar varias filas cuando el informe aplica varias mutaciones.')
$bloque.Add('')
$bloque.Add('Auditorías por veredicto, según las palabras de cada fila (`muerde`,')
$bloque.Add('`no muerde`, `diente corto`, `siguió verde`): muerde ' +
    $veredictoFilas['muerde'] + ', diente corto ' + $veredictoFilas['diente corto'] + ',')
$bloque.Add('no muerde ' + $veredictoFilas['no muerde'] + ', sin clasificar ' + $veredictoFilas['sin clasificar'] + '. Las formas que niegan una parte')
$bloque.Add('(`no fija`, `no muerde la mitad`, `sólo detecta`, `sólo al alza`, `sigue verde')
$bloque.Add('al subir`) cuentan como diente corto; la regla y su orden viven en')
$bloque.Add('`Get-VerdictKind`, en `tools/cobertura-mutacion.ps1`.')
$bloque.Add('')
$bloque.Add("Informes que aportaron al menos una fila: $($informesCitados.Count) de $($informes.Count).")
if ($informesSinFilas.Count -gt 0) {
    $bloque.Add('Sin filas de tabla:')
    $bloque.Add((($informesSinFilas | ForEach-Object { "``$_``" }) -join ', ') + '.')
}
else {
    $bloque.Add('Todos aportaron al menos una fila.')
}
$bloque.Add('')
$bloque.Add("Tablas de escena leídas y excluidas (banderas de ``--headless``, fuera de ``--list-tests``):")
$bloque.Add("$($tablasEscena.Count) en $(@($tablasEscena | ForEach-Object { $_.Informe } | Sort-Object -Unique).Count) informes.")
if ($noResueltas.Count -gt 0 -or $filasSinPrueba.Count -gt 0) {
    $bloque.Add('')
    $bloque.Add("Filas que el script no pudo atribuir: $($noResueltas.Count + $filasSinPrueba.Count) (ver la salida del script).")
}
$bloque.Add('')
$bloque.Add("Cifra viva, y la única: suites sin auditoría = $($suitesSinAuditar.Count) de $totalSuites.")
$bloque.Add('La calcula y la imprime `pwsh tools/cobertura-mutacion.ps1`, no se copia a mano:')
$bloque.Add('cuenta las suites del runner sin ninguna fila de auditoría en')
$bloque.Add('`analisis/PRUEBAS-DIENTES*.md` (el glob incluye el informe base). La sección del')
$bloque.Add('registro histórico por riesgo que sigue es una foto con fecha; no describe el')
$bloque.Add('estado de hoy y no compite con esta cifra.')
$bloque.Add('<!-- fin recuento -->')

# --------------------------------------------------------------------------
# Bloques de huecos (con acentos, es documento)
#
# Dos bloques con marcadores propios y distintos: el viejo bloque unico mezclaba
# huecos abiertos con filas que se corrigieron despues. Los marcadores de
# `abiertos` y `cerrados` no son prefijo uno del otro, asi que reescribir uno
# nunca puede comerse el otro.
# --------------------------------------------------------------------------

$veredictoMd = {
    param($h)
    ($h.VeredictoMd -replace '\|', '\|')
}

$bloqueAbiertos = New-Object System.Collections.Generic.List[string]
$bloqueAbiertos.Add('<!-- inicio huecos abiertos -->')
$bloqueAbiertos.Add('> Generado por `tools/cobertura-mutacion.ps1 -Actualizar`. No editar a mano:')
$bloqueAbiertos.Add('> sale de las filas de `analisis/PRUEBAS-DIENTES*.md` cuyo veredicto no es')
$bloqueAbiertos.Add('> `muerde` y que no tienen cierre posterior. El criterio lo imprime el script.')
$bloqueAbiertos.Add('')
if ($filasHuecos.Count -eq 0) {
    $bloqueAbiertos.Add('Ninguna fila de auditoría quedó con veredicto flojo.')
}
elseif ($filasAbiertas.Count -eq 0) {
    $bloqueAbiertos.Add("Ninguna de las $($filasHuecos.Count) filas flojas quedó abierta: todas tienen")
    $bloqueAbiertos.Add('corrección posterior o ítem cerrado. Ver el bloque siguiente.')
}
else {
    $bloqueAbiertos.Add("$($filasAbiertas.Count) de $($filasHuecos.Count) filas flojas: " +
        "diente corto $($abiertasPorTipo['diente corto']), " +
        "no muerde $($abiertasPorTipo['no muerde']), sin clasificar $($abiertasPorTipo['sin clasificar']).")
    $bloqueAbiertos.Add('')
    $hayItems = (@($abiertasOrdenadas | Where-Object { $_.Items.Count -gt 0 }).Count -gt 0)
    if ($hayItems) {
        $bloqueAbiertos.Add('| suite y prueba | veredicto | informe | ítem de `TODO.md` |')
        $bloqueAbiertos.Add('|---|---|---|---|')
    }
    else {
        $bloqueAbiertos.Add('| suite y prueba | veredicto | informe |')
        $bloqueAbiertos.Add('|---|---|---|')
    }
    foreach ($h in $abiertasOrdenadas) {
        $informeMd = "``$($h.Informe):$($h.Linea)``"
        $textoVeredicto = & $veredictoMd $h
        if ($hayItems) {
            $itemTextoFila = if ($h.Items.Count -gt 0) { ($h.Items -join ', ') } else { '—' }
            $bloqueAbiertos.Add("| ``$($h.Suite).$($h.Prueba)`` | $textoVeredicto | $informeMd | $itemTextoFila |")
        }
        else {
            $bloqueAbiertos.Add("| ``$($h.Suite).$($h.Prueba)`` | $textoVeredicto | $informeMd |")
        }
    }
}
$bloqueAbiertos.Add('<!-- fin huecos abiertos -->')

$bloqueCerrados = New-Object System.Collections.Generic.List[string]
$bloqueCerrados.Add('<!-- inicio huecos cerrados -->')
$bloqueCerrados.Add('> Generado por `tools/cobertura-mutacion.ps1 -Actualizar`. No editar a mano:')
$bloqueCerrados.Add('> son las filas flojas que ya no describen el código de hoy. Se cierran por')
$bloqueCerrados.Add('> una sección `Corrección del <fecha>` del propio informe que nombra la prueba,')
$bloqueCerrados.Add('> o por un ítem `[x]` de `TODO.md` que la nombra. Ante la duda, la fila sigue')
$bloqueCerrados.Add('> en el bloque de abiertos.')
$bloqueCerrados.Add('')
if ($filasCerradas.Count -eq 0) {
    $bloqueCerrados.Add('Ninguna fila floja tiene todavía un cierre posterior.')
}
else {
    $bloqueCerrados.Add("$($filasCerradas.Count) de $($filasHuecos.Count) filas flojas tienen cierre posterior y")
    $bloqueCerrados.Add('salen de la lista de abiertos. La tabla conserva el veredicto original de la fila:')
    $bloqueCerrados.Add('es el registro de la auditoría, no el estado de hoy.')
    $bloqueCerrados.Add('')
    $bloqueCerrados.Add('| suite y prueba | veredicto original | informe | cierre |')
    $bloqueCerrados.Add('|---|---|---|---|')
    foreach ($h in $cerradasOrdenadas) {
        $informeMd = "``$($h.Informe):$($h.Linea)``"
        $c = $cierres["$($h.Suite).$($h.Prueba)|$($h.Informe)|$($h.Linea)"]
        $cierreMd = ($c.Motivo -replace '\|', '\|')
        $textoVeredicto = & $veredictoMd $h
        $bloqueCerrados.Add("| ``$($h.Suite).$($h.Prueba)`` | $textoVeredicto | $informeMd | $cierreMd |")
    }
}
$bloqueCerrados.Add('<!-- fin huecos cerrados -->')

$textoBloque = ($bloque -join "`n")
$textoBloqueAbiertos = ($bloqueAbiertos -join "`n")
$textoBloqueCerrados = ($bloqueCerrados -join "`n")

if (-not $huecosCoinciden -or -not $clavesCoinciden) {
    Write-Host ("ERROR: {0} filas de hueco contra {1} filas de veredicto flojo; claves cubiertas: {2}. El indice no se escribe." -f `
            $filasHuecos.Count, $huecosEsperados, $estadoClaves) -ForegroundColor Red
    exit 4
}

if (-not $Actualizar) {
    Write-Host ''
    Write-Host '== Bloque de recuento listo para pegar (entre los marcadores del indice)'
    Write-Host '----------------------------------------'
    Write-Host $textoBloque
    Write-Host '----------------------------------------'
    Write-Host ''
    Write-Host '== Bloque de huecos ABIERTOS listo para pegar (entre sus marcadores)'
    Write-Host '----------------------------------------'
    Write-Host $textoBloqueAbiertos
    Write-Host '----------------------------------------'
    Write-Host ''
    Write-Host '== Bloque de huecos CERRADOS listo para pegar (entre sus marcadores)'
    Write-Host '----------------------------------------'
    Write-Host $textoBloqueCerrados
    Write-Host '----------------------------------------'
    Write-Host 'Para escribirlos: pwsh tools/cobertura-mutacion.ps1 -Actualizar'
    exit 0
}

# --------------------------------------------------------------------------
# -Actualizar: reescribe sólo los bloques entre marcadores
# --------------------------------------------------------------------------

if (-not (Test-Path -LiteralPath $indice)) {
    Write-Host ("ERROR: no existe el indice: " + (ConvertTo-Ascii $indice)) -ForegroundColor Red
    exit 3
}

$bytes = [System.IO.File]::ReadAllBytes($indice)
$tieneBom = ($bytes.Length -ge 3 -and $bytes[0] -eq 0xEF -and $bytes[1] -eq 0xBB -and $bytes[2] -eq 0xBF)
$texto = [System.IO.File]::ReadAllText($indice)
$salto = if ($texto.Contains("`r`n")) { "`r`n" } else { "`n" }

function Set-BloqueMarcadores {
    param([string]$Texto, [string]$Inicio, [string]$Fin, [string]$Cuerpo)
    $pi = $Texto.IndexOf($Inicio)
    $pf = $Texto.IndexOf($Fin)
    if ($pi -lt 0 -or $pf -lt 0 -or $pf -lt $pi) { return $null }
    return $Texto.Substring(0, $pi) + $Cuerpo + $Texto.Substring($pf + $Fin.Length)
}

$bloques = @(
    [pscustomobject]@{
        Nombre = 'recuento'
        Inicio = '<!-- inicio recuento -->'
        Fin    = '<!-- fin recuento -->'
        Cuerpo = ($bloque -join $salto)
    }
    [pscustomobject]@{
        Nombre = 'huecos-abiertos'
        Inicio = '<!-- inicio huecos abiertos -->'
        Fin    = '<!-- fin huecos abiertos -->'
        Cuerpo = ($bloqueAbiertos -join $salto)
    }
    [pscustomobject]@{
        Nombre = 'huecos-cerrados'
        Inicio = '<!-- inicio huecos cerrados -->'
        Fin    = '<!-- fin huecos cerrados -->'
        Cuerpo = ($bloqueCerrados -join $salto)
    }
)

$actual = $texto
$reescritos = New-Object System.Collections.Generic.List[string]

# Migracion desde el bloque unico viejo: se reemplaza una sola vez por los dos
# bloques nuevos, en ese orden y con marcadores propios. Si el indice tuviera
# los viejos y los nuevos a la vez, el script no adivina: avisa y no escribe,
# porque duplicaria la lista de huecos.
$viejoInicio = '<!-- inicio huecos -->'
$viejoFin = '<!-- fin huecos -->'
$tieneViejo = $texto.Contains($viejoInicio) -and $texto.Contains($viejoFin)
$tieneNuevo = $texto.Contains('<!-- inicio huecos abiertos -->') -and $texto.Contains('<!-- inicio huecos cerrados -->')
if ($tieneViejo -and $tieneNuevo) {
    Write-Host ("ERROR: el indice tiene el bloque viejo '{0}' y ademas los dos nuevos. Quitar el viejo a mano antes de correr -Actualizar." -f $viejoInicio) -ForegroundColor Red
    exit 3
}
if ($tieneViejo) {
    $combinado = ($bloqueAbiertos -join $salto) + $salto + $salto + ($bloqueCerrados -join $salto)
    $migrado = Set-BloqueMarcadores -Texto $actual -Inicio $viejoInicio -Fin $viejoFin -Cuerpo $combinado
    if ($null -eq $migrado) {
        Write-Host ("ERROR: el bloque viejo '{0}' no tiene su cierre '{1}'." -f $viejoInicio, $viejoFin) -ForegroundColor Red
        exit 3
    }
    $reescritos.Add('huecos (migrado a abiertos + cerrados)')
    $actual = $migrado
}

foreach ($b in $bloques) {
    $resultado = Set-BloqueMarcadores -Texto $actual -Inicio $b.Inicio -Fin $b.Fin -Cuerpo $b.Cuerpo
    if ($null -eq $resultado) {
        Write-Host ("ERROR: el indice no tiene los marcadores '{0}' y '{1}' (bloque {2})." -f `
                $b.Inicio, $b.Fin, $b.Nombre) -ForegroundColor Red
        exit 3
    }
    if ($resultado -cne $actual) { $reescritos.Add($b.Nombre) }
    $actual = $resultado
}

if ($actual -ceq $texto) {
    Write-Host ("Sin cambios: los bloques 'recuento', 'huecos-abiertos' y 'huecos-cerrados' de {0} ya estaban al dia." -f `
        (ConvertTo-Ascii (Split-Path -Leaf $indice)))
    exit 0
}

$codificacion = New-Object System.Text.UTF8Encoding($tieneBom)
[System.IO.File]::WriteAllText($indice, $actual, $codificacion)

Write-Host ("Indice actualizado: {0}" -f (ConvertTo-Ascii $indice))
Write-Host ("  bloques reescritos: {0}" -f ($reescritos -join ', '))
Write-Host ("  bloque recuento: {0} lineas" -f $bloque.Count)
Write-Host ("  bloque huecos abiertos: {0} lineas, {1} filas" -f $bloqueAbiertos.Count, $filasAbiertas.Count)
Write-Host ("  bloque huecos cerrados: {0} lineas, {1} filas" -f $bloqueCerrados.Count, $filasCerradas.Count)
Out-Linea ("  suites con auditoria: {0} / {1}" -f $suitesAuditadas.Count, $totalSuites)
Out-Linea ("  pruebas auditadas: {0} de {1} ({2} %)" -f $pruebasAuditadas, $totalFilas, $pct)
exit 0
