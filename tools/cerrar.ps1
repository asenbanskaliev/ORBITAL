# Cierra una tanda: compila, prueba, recalcula cifras y el indice de auditorias.
#
#   pwsh -File tools/cerrar.ps1              # build + suite + cifras + indice + escenas
#   pwsh -File tools/cerrar.ps1 -SinEscenas  # idem, sin las escenas de tools/verify.ps1
#
# Cuantas escenas hay NO se escribe aca: la lista vive en tools/verify.ps1 y el
# resumen imprime escenas=N contando esa lista. Un numero fijo en un comentario
# ya envejecio una vez y nadie lo noto.
#
# Motivo: despues de cada merge habia que repetir a mano cinco pasos (build, suite,
# contar casos por suite, corregir las cifras en ocho documentos y recalcular el
# indice de auditorias). Medido el 29/11/2026: la verificacion completa son 26 s y
# el ritual manual costaba entre cuatro y seis llamadas del padre por tanda.

param(
    [switch]$SinEscenas
)

$ErrorActionPreference = 'Stop'
$raiz = Split-Path -Parent $PSScriptRoot
Set-Location $raiz

$fallos = 0

# Las escenas no se cuentan aca ni se copia la lista: tools/verify.ps1 la imprime
# con -ListarEscenas y es el unico lugar donde se declara que escenas existen.
# Sin linea de comando propia (parsing del .ps1) la lista se rompe al reformatear
# el archivo y el conteo quedaria leyendo texto ajeno en vez de una respuesta.
function Get-BanderasEscena {
    $lineas = & pwsh -NoProfile -File 'tools/verify.ps1' -ListarEscenas 2>$null
    if ($LASTEXITCODE -ne 0) { return @() }
    return @($lineas | ForEach-Object { "$_".Trim() } | Where-Object { $_ -ne '' })
}

$banderasEscena = @(Get-BanderasEscena)
$escenas = $banderasEscena.Count
if ($escenas -eq 0) {
    Write-Host '  [aviso] no se pudo leer la lista de escenas de tools/verify.ps1.' -ForegroundColor Yellow
    $fallos++
}

function Titulo([string]$texto) {
    Write-Host ''
    Write-Host "=== $texto ===" -ForegroundColor Cyan
}

# Envuelve un parrafo a 80 columnas sin partir los tramos en negrita, los
# nombres entre backticks ni las citas entre comillas angulares: un
# `**92 de 93 suites**` cortado sigue siendo negrita en markdown, pero se lee
# mal, y una cifra citada partida en dos lineas no se encuentra con Ctrl+F.
function Wrap-Parrafo {
    param([string]$Texto, [int]$Ancho = 80)
    $tokens = @([regex]::Matches($Texto, '(?:\*\*[^*]+\*\*|`[^`]+`|«[^»]+»|\S)+') | ForEach-Object { $_.Value })
    $lineas = New-Object System.Collections.Generic.List[string]
    $actual = ''
    foreach ($t in $tokens) {
        $candidata = if ($actual) { $actual + ' ' + $t } else { $t }
        if ($actual -and $candidata.Length -gt $Ancho) {
            $lineas.Add($actual)
            $actual = $t
        }
        else {
            $actual = $candidata
        }
    }
    if ($actual) { $lineas.Add($actual) }
    return , $lineas
}

# El parrafo de auditorias de ESTADO.md se reescribe entero entre sus marcadores:
# su texto depende de cuantas suites quedan sin auditar y de como se llaman, asi
# que parchear numeros sueltos no alcanza (fue lo que lo dejo en "92 de 92" con
# una suite sin auditar). Sin las cifras del indice el parrafo se deja como
# estaba y se avisa: mejor viejo y avisado que inventado.
function Set-ParrafoAuditorias {
    param(
        [string]$Texto,
        [int]$SuitesCon = -1,
        [int]$SuitesTotal = -1,
        [int]$PruebasCon = -1,
        [int]$PruebasTotal = -1,
        [string]$Pct = '',
        [string]$Cierre = '',
        $SinAuditar = @()
    )
    $inicio = '<!-- inicio cifras de auditoria -->'
    $fin = '<!-- fin cifras de auditoria -->'
    $i = $Texto.IndexOf($inicio, [System.StringComparison]::Ordinal)
    if ($i -lt 0) { return $Texto }
    $j = $Texto.IndexOf($fin, $i, [System.StringComparison]::Ordinal)
    if ($j -lt 0) { return $Texto }
    if ($SuitesCon -lt 0 -or $SuitesTotal -lt 0 -or $PruebasCon -lt 0 -or $PruebasTotal -lt 0 -or
        -not $Pct -or -not $Cierre) {
        # El parrafo se queda como estaba, pero la tanda cierra con aviso: una
        # cifra que no se pudo leer no puede pasar por documento al dia.
        Write-Host '  [aviso] faltan cifras del indice; el parrafo de auditorias no se toca.' -ForegroundColor Yellow
        $script:fallos++
        return $Texto
    }

    $trozos = @($SinAuditar | ForEach-Object { '`' + $_.Nombre + '` (' + $_.Pruebas + ' pruebas)' })
    $sinAuditarTexto = if ($trozos.Count -eq 0) {
        'No queda ninguna suite sin auditar.'
    }
    elseif ($trozos.Count -eq 1) {
        'Queda **1 suite sin auditar**: ' + $trozos[0] + '.'
    }
    else {
        $lista = (($trozos[0..($trozos.Count - 2)]) -join ', ') + ' y ' + $trozos[-1]
        'Quedan **' + $trozos.Count + ' suites sin auditar**: ' + $lista + '.'
    }

    $parrafo = '**' + $SuitesCon + ' de ' + $SuitesTotal + ' suites** tienen al menos una ' +
    'mutación observada, y **' + $PruebasCon + ' de ' + $PruebasTotal + ' pruebas** (' +
    $Pct + ' %) tienen un mutante que las pone en rojo. ' + $sinAuditarTexto +
    ' El índice, el recuento y el comando que lo regenera están en ' +
    '`analisis/AUDITORIAS-POR-MUTACION.md`; el script cierra en «' + $Cierre + '».'

    $nl = if ($Texto.Contains("`r`n")) { "`r`n" } else { "`n" }
    $cuerpo = (Wrap-Parrafo -Texto $parrafo) -join $nl
    return $Texto.Substring(0, $i + $inicio.Length) + $nl + $cuerpo + $nl + $Texto.Substring($j)
}

# Lee de la salida del script del indice las cinco cifras del parrafo de
# ESTADO.md y la lista de suites sin auditar. Lo que no aparece queda en su
# valor imposible (-1 o ''), asi Set-ParrafoAuditorias no inventa nada.
#
# La lista se cierra con OTRO encabezado ("^== "), no con cualquier linea no
# vacia: entre el encabezado y las entradas viene una linea suelta
# ("cifra viva: la calcula este script...", que agrego el item 248). Cerrar ahi
# dejaba la lista vacia y el parrafo terminaba afirmando "No queda ninguna suite
# sin auditar" con una suite sin auditar en la misma salida.
function Get-CifrasDelIndice {
    param([string[]]$Salida = @())
    $cifras = [pscustomobject]@{
        SuitesCon    = -1
        SuitesTotal  = -1
        PruebasCon   = -1
        Pct          = ''
        Cierre       = ''
        SinAuditar   = New-Object System.Collections.Generic.List[object]
    }
    $enLista = $false
    foreach ($linea in $Salida) {
        $l = "$linea"
        if ($l -match '^== ') {
            $enLista = [bool]($l -match '^== Suites sin auditoria \(\d+\)')
        }
        elseif ($enLista -and $l -match '^\s+\d+\.\s+(\S+)\s+\((\d+)\)\s*$') {
            $cifras.SinAuditar.Add([pscustomobject]@{ Nombre = $Matches[1]; Pruebas = [int]$Matches[2] })
        }
        elseif ($l -match 'suites con auditoria:\s*(\d+)\s*/\s*(\d+)') {
            $cifras.SuitesCon = [int]$Matches[1]
            $cifras.SuitesTotal = [int]$Matches[2]
        }
        elseif ($l -match 'pruebas auditadas:\s*(\d+)\s+de\s+(\d+)\s+\((\d+,\d)\s*%\)') {
            $cifras.PruebasCon = [int]$Matches[1]
            $cifras.Pct = $Matches[3]
        }
        elseif ($l -match '(\d+) auditadas \+ (\d+) en suites auditadas sin auditar \+ (\d+) en suites sin auditar = (\d+)\s+\[(\w+)\]') {
            $cifras.Cierre = $Matches[1] + ' + ' + $Matches[2] + ' + ' + $Matches[3] +
            ' = ' + $Matches[4] + ' [' + $Matches[5] + ']'
        }
    }
    return $cifras
}

# 1. Build y suite.
Titulo 'build y suite'
& dotnet build Ors.slnx -v q --nologo | Out-Null
if ($LASTEXITCODE -ne 0) {
    Write-Host '[rojo] el build fallo; no se toca ningun documento.' -ForegroundColor Red
    exit 1
}
$salidaTest = & dotnet test --no-build 2>&1
$ultima = ($salidaTest | Where-Object { $_ -match 'Superado|Con error' } | Select-Object -Last 1)
Write-Host "  $ultima"
if ($LASTEXITCODE -ne 0) {
    Write-Host '[rojo] la suite fallo; no se toca ningun documento.' -ForegroundColor Red
    exit 1
}

# 2. Cifras del runner, por clase (cuarto segmento del nombre completo).
$casos = & dotnet test --list-tests 2>$null |
    Select-String '^\s{4}Ors\.Core\.Tests\.' |
    ForEach-Object { $_.Line.Trim() }
$porSuite = @{}
foreach ($caso in $casos) {
    $clase = ($caso -split '\.')[3]
    $porSuite[$clase] = 1 + [int]$porSuite[$clase]
}
$total = $casos.Count
$suites = $porSuite.Count
Write-Host "  casos=$total suites=$suites"

# 3. Indice de auditorias por mutacion (antes que los documentos: sus cifras
#    tambien se citan en prosa y hay que tenerlas a mano).
Titulo 'indice de auditorias'
$auditadas = -1
$pruebasAuditadas = -1
$suitesDelRunner = -1
$pctAuditoria = ''
$cierreAuditoria = ''
$suitesSinAuditar = New-Object System.Collections.Generic.List[object]
if (Test-Path 'tools/cobertura-mutacion.ps1') {
    $salidaIndice = & pwsh -NoProfile -File 'tools/cobertura-mutacion.ps1' -Actualizar 2>&1
    $salidaIndice | Select-Object -Last 4 | ForEach-Object { Write-Host "  $_" }
    # Las cinco cifras del parrafo de ESTADO.md salen de esta salida, no se
    # recalculan aca: si el script cambia de formato, el parrafo se deja quieto.
    $cifras = Get-CifrasDelIndice -Salida @($salidaIndice | ForEach-Object { "$_" })
    $auditadas = $cifras.SuitesCon
    $suitesDelRunner = $cifras.SuitesTotal
    $pruebasAuditadas = $cifras.PruebasCon
    $pctAuditoria = $cifras.Pct
    $cierreAuditoria = $cifras.Cierre
    $suitesSinAuditar = $cifras.SinAuditar
    if ($LASTEXITCODE -ne 0) {
        Write-Host '[aviso] el indice no se pudo actualizar.' -ForegroundColor Yellow
        $fallos++
    }
} else {
    Write-Host '  no existe tools/cobertura-mutacion.ps1; se saltea.' -ForegroundColor Yellow
}

# 4. Documentos que declaran el estado de hoy (los historicos no se tocan).
$corrientes = @(
    'PRUEBAS.md',
    'ESTADO.md',
    'README.md',
    'PLAN.md',
    'ARQUITECTURA.md',
    'ESTADO.md',
    'TODO.md',
    'analisis/AUDITORIA-FINAL.md',
    'analisis/DECISIONES-PENDIENTES.md',
    'analisis/DISENO-BASES.md',
    'analisis/PROCEDENCIA.md'
)

# Formas en que un documento declara el total de casos. Cada forma se reescribe
# en UNA sola pasada y con limites de palabra: reemplazar en bucle encadena las
# cifras ("563 de 92" -> "563 de 663" -> ...). Aprendido a golpes.
#
#   640 casos            640 pruebas          640 casos en 92 suites
#   640 en 92 suites     640 de 92 suites     640/640
#   | Casos de prueba | 640 | ...             | Suites | 92 | ...
#   92 filas que dan 640                       cierra en 640 sobre 92 filas
#
# El numero solo se toca si cae cerca del total. El margen descarta fechas,
# numeros de linea, cifras de auditoria (0..92 suites) y medidas de las piezas.
$totalTexto = [string]$total
$suitesTexto = [string]$suites
$piso = [math]::Max(100, $total - 100)
$techo = $total + 100
# Sin capturar: si $alt captura, corre los numeros de grupo de cada forma.
$cifrasViejas = @($piso..$techo |
    Where-Object { $_ -ne $total } |
    ForEach-Object { [string]$_ } |
    Sort-Object -Property Length -Descending)
# Si no hay candidatas (total 0), el patron no debe enganchar nada.
$alt = if ($cifrasViejas.Count -gt 0) { '(?:' + ($cifrasViejas -join '|') + ')' } else { '(?!)' }

# Los grupos se citan como ${1} y no como $1: pegado a un digito ("$1646") el
# motor lo lee como un numero de grupo inexistente.
$reemplazoSuites = $totalTexto + '${1}' + $suitesTexto + '${2}'
$formas = @(
    @{ patron = "\b$alt(?i:(\s+(?:casos|pruebas)\s+en\s+))\d+(?i:(\s+suites))\b"; reemplazo = $reemplazoSuites },
    @{ patron = "\b$alt(?i:(\s+en\s+))\d+(?i:(\s+suites))\b"; reemplazo = $reemplazoSuites },
    @{ patron = "\b$alt(?i:(\s+de\s+))\d+(?i:(\s+suites))\b"; reemplazo = $reemplazoSuites },
    @{ patron = "\b$alt(?i:(\s+(?:casos|pruebas)))\b"; reemplazo = ($totalTexto + '${1}') },
    @{ patron = "(?m)^(\|[^|\r\n]*(?i:casos|pruebas)[^|\r\n]*\|[ \t]*)$alt([ \t]*\|)"; reemplazo = ('${1}' + $totalTexto + '${2}') },
    @{ patron = "\b(?<n>$alt)[ \t]*/[ \t]*\k<n>\b"; reemplazo = ($totalTexto + '/' + $totalTexto) },
    # Prosa de PRUEBAS.md: "92 filas que dan 640" y "cierra en 640 sobre 92 filas".
    @{ patron = "(?i)(\bfilas\s+que\s+dan\s+)$alt\b"; reemplazo = ('${1}' + $totalTexto) },
    @{ patron = "(?i)(\bcierra\s+en\s+)$alt(?=\s+sobre\s+\d+\s+filas)"; reemplazo = ('${1}' + $totalTexto) },
    # La fila de suites de ESTADO.md: su valor no es el total de casos. El
    # adelanto descarta el valor correcto, asi el patron solo engancha uno viejo.
    @{ patron = "(?im)^(\|[ \t]*suites[ \t]*\|[ \t]*)(?!$suitesTexto\b)\d+(?=[ \t]*\|)"; reemplazo = ('${1}' + $suitesTexto) }
)

$cambiados = 0
foreach ($archivo in $corrientes) {
    if (-not (Test-Path $archivo)) { continue }
    $texto = Get-Content $archivo -Raw -Encoding utf8
    $antes = $texto
    foreach ($forma in $formas) {
        $texto = [regex]::Replace($texto, $forma.patron, $forma.reemplazo)
    }

    # Las cifras de auditoria son chicas: 0..suites y 0..total. El primer numero
    # se limita a dos digitos para no pisar un total escrito como "646 de 92
    # suites" en la pasada anterior. El segundo ya no es el 92 fijo: lo dicta el
    # runner, que es lo que dejo envejecer el parrafo.
    if ($auditadas -ge 0) {
        if ($suitesDelRunner -gt 0) {
            # La fila de la tabla de cifras afirma lo mismo que el parrafo y no
            # termina en "suites", asi que necesita su propia forma. El valor se
            # corta de forma perezosa para que el espacio antes del pipe quede.
            $texto = [regex]::Replace($texto,
                '(\|\s*Suites con auditor.a por mutaci.n\s*\|\s*)[^|\r\n]*?(\s*\|)',
                ('${1}' + $auditadas + ' de ' + $suitesDelRunner + '${2}'))
        }
        $texto = [regex]::Replace($texto, '\b\d+ de \d{3} pruebas', "$pruebasAuditadas de $total pruebas")
    }

    # El parrafo de auditorias va ultimo: se genera entero, asi que nada de lo
    # anterior lo vuelve a tocar.
    $texto = Set-ParrafoAuditorias -Texto $texto -SuitesCon $auditadas -SuitesTotal $suitesDelRunner `
        -PruebasCon $pruebasAuditadas -PruebasTotal $total -Pct $pctAuditoria `
        -Cierre $cierreAuditoria -SinAuditar $suitesSinAuditar

    if ($texto -ne $antes) {
        Set-Content $archivo -Value $texto -NoNewline -Encoding utf8
        Write-Host "  cifras actualizadas: $archivo"
        $cambiados++
    }
}

# 4b. Verificacion: se buscan las mismas formas con un patron independiente del
#     de reescritura. Si aparece una cifra vieja, la forma quedo sin cubrir o el
#     reemplazo fallo, y se nombra el archivo y la linea.
$vigilante = "\b$alt(?i:(\s+(?:casos|pruebas)|\s+(?:en|de)\s+\d+\s+suites))" +
    "|\b(?i:filas\s+que\s+dan\s+)$alt\b" +
    "|\b(?i:cierra\s+en\s+)$alt(?=\s+sobre\s+\d+\s+filas)" +
    "|\b(?<n>$alt)[ \t]*/[ \t]*\k<n>\b" +
    "|\|\s*(?i:casos|pruebas|suites)[^|]*\|\s*$alt\s*\|"
$sobrevivientes = @()
foreach ($archivo in $corrientes) {
    if (-not (Test-Path $archivo)) { continue }
    $numero = 0
    foreach ($linea in @(Get-Content $archivo -Encoding utf8)) {
        $numero++
        if ($linea -match $vigilante) { $sobrevivientes += "$archivo`:$numero ($($linea.Trim()))" }
    }
}
if ($sobrevivientes.Count -gt 0) {
    Write-Host "  [aviso] cifra vieja sobreviviente: $($sobrevivientes -join ' | ')" -ForegroundColor Yellow
    $fallos++
} else {
    Write-Host '  sin cifras viejas en las formas que declaran el total.'
}

# 4. Tabla de suites de PRUEBAS.md: una fila por suite con su conteo real.
$filas = Select-String -Path 'PRUEBAS.md' -Pattern '^\| `(\w+)Tests` \| (\d+) \|'
$desajustes = 0
foreach ($fila in $filas) {
    $nombre = $fila.Matches[0].Groups[1].Value
    $declarado = [int]$fila.Matches[0].Groups[2].Value
    if ($porSuite.ContainsKey($nombre) -and $porSuite[$nombre] -ne $declarado) {
        Write-Host "  [aviso] PRUEBAS.md fila $nombre dice $declarado y el runner da $($porSuite[$nombre])" -ForegroundColor Yellow
        $desajustes++
    }
}
if ($desajustes -gt 0) {
    Write-Host '  (las filas se corrigen a mano: el conteo por suite no se reescribe solo)' -ForegroundColor Yellow
}

# 5. Indice de auditorias por mutacion.
Titulo 'indice de auditorias'
if (Test-Path 'tools/cobertura-mutacion.ps1') {
    & pwsh -NoProfile -File 'tools/cobertura-mutacion.ps1' -Actualizar
    if ($LASTEXITCODE -ne 0) {
        Write-Host '[aviso] el indice no se pudo actualizar.' -ForegroundColor Yellow
        $fallos++
    }
} else {
    Write-Host '  no existe tools/cobertura-mutacion.ps1; se saltea.' -ForegroundColor Yellow
}

# 6. Escenas, si se pidieron.
if (-not $SinEscenas) {
    Titulo 'escenas'
    & pwsh -NoProfile -File 'tools/verify.ps1'
    if ($LASTEXITCODE -ne 0) { $fallos++ }
} else {
    Write-Host ''
    Write-Host '[nucleo] escenas no ejecutadas (-SinEscenas).' -ForegroundColor Yellow
}

Titulo 'resumen'
# escenas=N se deriva de la lista de tools/verify.ps1; si no se pudo leer, se
# imprime '?' en vez de un 0 que se leeria como una lista vacia.
$cifraEscenas = if ($escenas -gt 0) { [string]$escenas } else { '?' }
Write-Host "  casos=$total suites=$suites escenas=$cifraEscenas documentos tocados=$cambiados avisos=$fallos"
if ($fallos -gt 0) {
    Write-Host '[rojo] la tanda cierra con avisos.' -ForegroundColor Red
    exit 1
}
Write-Host '[verde] tanda cerrada: build, suite, cifras e indice al dia.' -ForegroundColor Green
exit 0
