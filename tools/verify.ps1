# Verificacion completa del proyecto Orbital Rocket Simulator.
#
# Uso:
#   pwsh -File tools/verify.ps1              # todo: build, suite y autotests de escena
#   pwsh -File tools/verify.ps1 -SoloNucleo  # solo build + suite (iterar rapido)
#   pwsh -File tools/verify.ps1 -SinEscenas  # idem -SoloNucleo, salteo declarado
#   pwsh -File tools/verify.ps1 -RutaGodot 'C:\...\Godot_v4.7.2-stable_mono_win64_console.exe'
#   pwsh -File tools/verify.ps1 -ListarEscenas  # imprime la lista de escenas y sale
#   pwsh -File tools/verify.ps1 -Perfil      # el presupuesto del perfil tambien decide
#   pwsh -File tools/verify.ps1 -AutopruebaCodigos  # prueba los tres codigos y sale
#
# La escena de perfil (--perf-test) se corre siempre y separa dos veredictos. El
# digest del resumen estable no depende de la maquina: decide siempre, y su codigo
# de salida cuenta en la puerta. Los techos de tiempo si dependen de la maquina: una
# pausa del planificador los infla sin que el codigo empeore, asi que solo deciden
# con -Perfil. La escena recibe --perfil para saber que el presupuesto decide. Ver
# el comentario de la seccion 5, con la medicion del 29/11/2026.
#
# Salida: tres codigos, y el resumen los dice con palabras distintas.
#   0  verde: el build, la suite y las escenas pasaron. Una escena que declara
#      NO_MEDIDO -su familia no pudo ejercer la regla en esta corrida, por
#      ejemplo la de pixeles de `--hud-test` sin framebuffer- no impide el 0, pero
#      el resumen no lo cuenta como verde: cierra con "[no-medido] ... NO
#      MEDIDA(S) ... No es un verde completo" (item 615). Por eso `--hud-test` se
#      corre con ventana, serializada y con `APPDATA` propio: es la unica familia
#      que necesita framebuffer para medir (item 649). Las demas siguen en
#      `--headless`, pero TODAS corren con su propio `APPDATA` en un scratch y
#      con la huella de los archivos del jugador comparada antes/despues (item
#      623): una escena que escribe los archivos reales -`--menu-test` escribe
#      `ajustes.json`, `teclas.json` y `sistema.json` y los restituye en su
#      `finally`- deja de depender de que el proceso llegue vivo al `finally`.
#      El veredicto de esa huella distingue contenido de fecha (item 694): un
#      hash distinto es rojo siempre; una fecha distinta con el mismo contenido
#      solo se informa como `[ajeno]` -sin sumar fallo- si hubo un `Godot*` de
#      otra sesion en la ventana, y sin ese proceso es rojo.
#      Un proceso Godot ajeno vivo no decide el codigo: si impide lanzar la
#      corrida con ventana, la escena se publica NO_MEDIDA con la causa y la
#      puerta no se vuelve roja por el trabajo de otra sesion (item 673).
#   1  fallo del codigo: el build, la suite o alguna escena fallo por si misma
#      (codigo distinto de 0, una linea ERROR: en su salida, una fuga de
#      recursos -un WARNING: de "were leaked"-, su propio cierre
#      `...TEST FALLIDO` o una bandera `ok=False`), o un cruce de documentos
#      (MIXEDTEST, README) dejo de coincidir.
#   2  fallo del arnes: la verificacion NO se pudo correr entera. Es el caso de
#      una escena cortada por el tope de tiempo, de Godot ausente o de una ruta
#      explicita que no existe, y del ensamblado Ors.Game.dll que falta. Sin esa
#      distincion, un cuelgue de la maquina y una regresion del juego salian con
#      el mismo numero y no habia forma de saber que reintentar.
# Los dos ultimos son rojos: la distincion agrega informacion y no vuelve verde
# nada que antes fuera rojo. Cuando hay un fallo del codigo y ademas el arnes no
# pudo correr algo, manda el 1: la regresion es lo accionable, y el aviso dice
# las dos cosas. Los demas WARNING: no cambian el veredicto, pero se listan en el
# resumen para que no queden invisibles.
#
# Por que existe: la verificacion completa estaba copiada a mano en TODO.md y
# eso ya costo procesos colgados y cifras desactualizadas. Este script corre
# todos los comandos con timeout y decide por codigo de salida, y no por el
# texto de la ultima linea. Hay dos excepciones. Una es el stderr: el codigo de
# salida de una escena no prueba que la escena no haya fallado, porque Godot
# registra los fallos como lineas ERROR: y la escena puede salir igual con 0.
# La otra es la marca de fallo de la propia escena: por la misma razon, una
# familia cuyo `return` no mira todas las banderas que imprime cierra en verde
# con la linea diciendo FALLIDO (item 557).
#
# No escribe en git: no agrega, no confirma y no hace push. Solo lee el SHA con
# `git rev-parse HEAD` para firmar el registro de evidencias (item 622); si git
# no esta o el directorio no es un repositorio, el registro dice NO_MEDIDO y no
# inventa un hash.
#
# Requisitos:
#   - .NET SDK (dotnet) en el PATH.
#   - Godot 4.7.2 mono (build .NET) para los autotests de escena. El binario se
#     busca en este orden: -RutaGodot, la variable de entorno GODOT, el PATH
#     (godot, godot4, godot-mono) y las carpetas habituales de instalacion de
#     Windows. Si no aparece, el script falla con codigo 1 y enumera las escenas
#     que no se corrieron. Para saltearlas a proposito esta -SinEscenas.
#
# Nota importante sobre el build: los autotests de escena cargan los scripts C#
# de game/. Si Ors.Game no esta compilado, Godot no puede instanciar la escena
# ("Cannot instantiate C# script because the associated class could not be
# found") y el proceso queda vivo sin devolver codigo. Por eso el build corre
# siempre antes de cualquier escena.
#
# Registro de evidencias (item 622, paquete V3.2). Cada corrida deja una carpeta
# en analisis/ejecuciones/ con su SHA, su hora UTC, la duracion y, por cada paso
# -build, suite y cada escena por separado-, el comando completo, su codigo de
# salida y sus dos archivos de salida: <paso>.stdout.txt y <paso>.stderr.txt. El
# cierre agrega el veredicto por escena tal como lo decidio la puerta, incluido
# NO_MEDIDO, que sin registro no se puede auditar despues.
#
# Se escribe siempre: en rojo, cuando una escena queda NO_MEDIDA y cuando el
# script se corta a mitad. Lo que quedo escrito es el dato que sirve para
# diagnosticar; un rojo repetido no pisa al anterior porque cada corrida tiene su
# propia carpeta. Solo texto: no se guardan binarios ni capturas. La carpeta esta
# en .gitignore porque es un artefacto por maquina, no fuente.

[CmdletBinding()]
param(
    # Corre solo la compilacion y la suite del nucleo; no abre ninguna escena.
    [switch]$SoloNucleo,

    # Saltea las escenas a proposito, sin importar si Godot esta instalado.
    # Existe para que el salteo sea una decision y no un accidente de PATH.
    [switch]$SinEscenas,

    # Ruta explicita al ejecutable de Godot. Tiene prioridad sobre la busqueda.
    [string]$RutaGodot,

    # Modo consulta: imprime la lista de banderas de escena, una por linea, y
    # termina sin compilar, sin correr la suite y sin abrir Godot. Existe para
    # que tools/cerrar.ps1 cuente las escenas leyendo la lista en vez de
    # copiarla o parsear este archivo: la lista tiene un solo duenio.
    [switch]$ListarEscenas,

    # Autoprueba de los codigos de salida: forja el verde, el fallo de la escena
    # y el fallo del arnes (timeout, Godot ausente, ensamblado ausente) y
    # comprueba el numero y las palabras del resumen de cada uno. Es la prueba
    # del verificador: no compila, no corre la suite y no abre Godot, asi que no
    # depende de la maquina para demostrar que los tres casos se distinguen.
    [switch]$AutopruebaCodigos,

    # Hace que el presupuesto de tiempos de la escena de perfil (--perf-test)
    # decida el veredicto, como cualquier escena de correccion. Sin esta bandera
    # la escena se corre y se informa igual, pero su presupuesto no cambia el
    # codigo de salida: mide tiempos de la maquina y su rojo no distingue una
    # regresion de una pausa del planificador. El digest del resumen estable si
    # decide siempre, con o sin esta bandera: no depende de la maquina. Un
    # ERROR:, una fuga o un cuelgue de la escena de perfil tambien deciden
    # siempre. Con -SoloNucleo o -SinEscenas no corre ninguna escena, tampoco
    # esta: el salteo manda.
    [switch]$Perfil
)

$ErrorActionPreference = 'Stop'

# El salteo de escenas es siempre explicito: o se pide con una bandera, o el
# script falla. Nunca se saltea porque el binario no aparecio.
$saltearEscenas = $SoloNucleo -or $SinEscenas
$motivoSalteo = if ($SoloNucleo -and $SinEscenas) { '-SoloNucleo y -SinEscenas' }
                 elseif ($SoloNucleo) { '-SoloNucleo' }
                 elseif ($SinEscenas) { '-SinEscenas' }
                 else { '' }

# Orden de busqueda del binario de Godot. Se imprime cuando no aparece, para
# que en otra maquina se sepa que se probo.
$ordenBusqueda = @(
    'parametro -RutaGodot',
    'variable de entorno GODOT',
    'PATH: godot, godot4, godot-mono',
    'carpetas de instalacion: %LOCALAPPDATA%\Programs\Godot, %LOCALAPPDATA%\Programs, C:\Program Files\Godot, C:\Program Files (x86)\Godot, %ProgramData%\chocolatey\bin, %USERPROFILE%\scoop\apps'
)

# Tiempo maximo por autotest. Un proceso colgado se mata y cuenta como fallo
# del arnes -la escena no fallo: no llego a terminar-, no como fallo del codigo.
$limiteSegundos = 120

# Tope del build y de la suite. Los dos se lanzaban sin limite: un `dotnet`
# colgado se comia la plaza entera y no dejaba rastro. Con tope, un cuelgue se
# mata, se informa como fallo del arnes -no llego a terminar, no es una
# regresion- y queda escrito en el registro de evidencias. 600 s es mas de
# veinte veces lo medido el 29/11/2026 (26,5 s la verificacion completa).
$limiteSegundosBuild = 600
$limiteSegundosSuite = 600

# Codigos de salida. Tres y distintos, con el significado del encabezado:
# verde, fallo del codigo y fallo del arnes. Se nombran para que ningun `exit 1`
# suelto vuelva a mezclar los dos ultimos.
$codigoVerde = 0
$codigoFalloCodigo = 1
$codigoFalloArnes = 2

# Prefijo con el que Godot registra un fallo. Las formas que emite el motor son
# ERROR:, USER ERROR: (GD.PushError) y SCRIPT ERROR:, y la linea puede venir
# por stdout o por stderr, asi que se miran las dos. Es sensible a mayusculas a
# proposito: asi no se confunde con el texto de una prueba que hable de errores.
#
# Por que alcanza con mirar el texto y no el codigo de salida: en la unidad 308
# una excepcion de un async void quedo registrada como ERROR: en stderr y la
# escena salio con codigo 0, y el verificador la informo como verde. Una escena
# que registra un ERROR: es un fallo aunque salga con 0.
#
# Hoy una corrida limpia no registra ninguna linea ERROR: en las 31 escenas, asi
# que no hay lista de excepciones. Si alguna aparece por una causa benigna del
# motor, se agrega aca con el motivo escrito al lado y no se ignora en bloque.
$patronLineaError = '^\s*(USER )?(SCRIPT )?ERROR:'

# Fuga de recursos: Godot la registra como WARNING:, no como ERROR:, asi que una
# escena que deja nodos vivos salia en verde. Las dos formas que emite el motor
# son la de RIDs y la de ObjectDB, y ambas cierran con "were leaked":
#
#   WARNING: 3 RIDs of type "Canvas" were leaked.
#   WARNING: 3 ObjectDB instances were leaked at exit (run with `--verbose` ...)
#
# El resto de los WARNING: es ruido del motor y no prueba que la escena haya
# fallado: se lista en el resumen, pero no cambia el veredicto. La comparacion es
# sensible a mayusculas, igual que la de ERROR:, porque la etiqueta la escribe el
# motor en mayusculas y "were leaked" es texto fijo del mensaje.
$patronLineaFuga = '^\s*(USER )?WARNING:.*were leaked'

# Etiqueta de cualquier advertencia del motor. Sirve para inventariar las que no
# son fuga: hoy la corrida limpia de las 31 escenas no emite ninguna, y el
# resumen las lista igual para que la primera que aparezca se vea.
$patronLineaAviso = '^\s*(USER )?WARNING:'

# Marca de fallo que imprime la propia escena, en sus dos formas: el cierre de
# la familia -`PAUSATEST FALLIDO`, con la variante `FALLO` que imprimia la
# pausa- y una bandera publicada en falso, `ok=False`.
#
# Por que existe: el veredicto se decide por codigo de salida, y el texto de la
# ultima linea solo alimenta la columna de detalle. Una familia cuyo `return`
# no miraba todas las banderas que imprime cerraba en verde con la linea
# diciendo FALLIDO: en la unidad 536 `--pause-test` sumo el caso del sandbox a
# la linea de cierre y dejo el `return ok ? 0 : 1` mirando solo el menu de
# pausa (item 557). Con esta guarda, una escena que se declara fallida por
# stdout no puede salir con 0, y el defecto se pone rojo para todas las
# familias a la vez y no solo para la que lo tenia.
$patronMarcaFallo = '^\s*[A-Z][A-Z0-9]*TEST\s+(FALLO|FALLIDO)\b|\bok=False\b'

# Marca de una familia que NO midio en esta corrida: `nave_px=no_medido`,
# `tapada=no_medido` o el cierre `HUDTEST NO_MEDIDO`. No es un fallo -el
# instrumento dice la verdad: no hubo framebuffer que leer- y tampoco es un
# verde. Item 615: la familia de pixeles de `--hud-test` se saltaba a si misma en
# `--headless` y publicaba `tapada=False` sin contar un pixel, asi que la puerta
# sumaba como verificada una regla que no se habia ejercido.
$patronNoMedido = '\bno_medido\b|^\s*[A-Z][A-Z0-9]*TEST\s+NO_MEDIDO\b'

# Lista blanca explicita de WARNING: que no son fuga, con el motivo escrito al
# lado. No cambia el veredicto de nadie: un aviso de esta lista se informa con su
# motivo y uno que no este se informa como "sin motivo declarado", para que
# agregarlo sea una decision y no un silencio. Hoy esta vacia porque la corrida
# limpia no emite ningun WARNING: que no sea de fuga.
$avisosConocidos = @()

# Ancho maximo del detalle en la tabla final. Los mensajes de error completos se
# imprimen enteros aparte, y en la tabla solo va el primero y recortado.
$anchoDetalle = 110

# Banderas de autotest de escena, en el orden en que se corren. Los autotests
# con escena explicita van aparte, en $escenasExplicitas, porque la escena
# principal (Menu.tscn) no los ejecuta ni termina el bucle por si sola; sus
# banderas se agregan a la lista de abajo solo para informarlas cuando falta
# Godot.
#
# --perf-test NO esta aca: es una escena de perfil. Su digest decide siempre,
# desde la lista de abajo, porque el codigo de salida solo mezcla el resumen
# estable con el presupuesto cuando la escena recibe --perfil. Ver $perfiles.
$autotests = @(
    '--autotest',
    '--menu-test',
    '--pause-test',
    '--burn-test',
    '--moon-test',
    '--node-test',
    '--band-test',
    '--transfer-test',
    '--system-test',
    '--design-test',
    '--abort-test',
    '--eva-test',
    '--mixed-test',
    '--hud-test',
    '--revert-test',
    '--teleport-test',
    '--base-test',
    '--save-test',
    '--fleet-test',
    '--mar-test',
    '--career-test'
)

# Escenas de perfil: separan dos veredictos. El digest del resumen estable es un
# invariante que no depende de la maquina y decide siempre. El presupuesto de
# tiempos si depende, asi que la escena solo lo mete en el codigo de salida
# cuando recibe --perfil, y eso es lo que agrega -Perfil. Se corren en todas las
# corridas -para que los numeros no desaparezcan del cierre-, se informan aparte,
# y un presupuesto fuera de rango sin -Perfil se informa como [perfil]. La
# medicion que obligo a separarlos esta en el comentario de la seccion 5.
$perfiles = @(
    '--perf-test'
)

# Autotests que necesitan su propia escena. La principal (Menu.tscn) no los
# ejecuta ni termina el bucle por si sola, asi que lanzarlos sobre ella deja el
# proceso colgado hasta que se lo mata. Cada entrada trae la escena que los
# corre e imprime su linea antes de llamar a Quit.
$escenasExplicitas = @(
    [pscustomobject]@{ Bandera = '--editor-test'; Escena = 'res://Scenes/Editor.tscn' },
    [pscustomobject]@{ Bandera = '--click-test'; Escena = 'res://Scenes/Main.tscn' },
    [pscustomobject]@{ Bandera = '--color-test'; Escena = 'res://Scenes/Main.tscn' },
    [pscustomobject]@{ Bandera = '--world-test'; Escena = 'res://Scenes/Main.tscn' },
    [pscustomobject]@{ Bandera = '--hub-test'; Escena = 'res://Scenes/Hub.tscn' },
    [pscustomobject]@{ Bandera = '--f9-test'; Escena = 'res://Scenes/Main.tscn' },
    [pscustomobject]@{ Bandera = '--c22-test'; Escena = 'res://Scenes/Main.tscn' },
    [pscustomobject]@{ Bandera = '--c22-drop-test'; Escena = 'res://Scenes/Main.tscn' },
    [pscustomobject]@{ Bandera = '--c22-reopen-test'; Escena = 'res://Scenes/Main.tscn' }
)

$banderasEscena = @($autotests) + @($perfiles) + @($escenasExplicitas | ForEach-Object { $_.Bandera })

# Consulta de la lista, antes de cualquier build o escena: la usa el cierre para
# informar cuantas escenas hay sin escribir la cifra a mano. Sale en 0 sin tocar
# nada, asi el conteo del resumen no puede envejecer.
if ($ListarEscenas) {
    foreach ($bandera in $banderasEscena) { Write-Output $bandera }
    exit $codigoVerde
}

# Puntaje de preferencia entre los binarios hallados: la build mono es la que
# necesitan los scripts C# de game/, y el ejecutable de consola es el que mejor
# redirige stdout/stderr al archivo temporal.
function Get-PuntajeGodot {
    param([Parameter(Mandatory = $true)][string]$Ruta)

    $nombre = [System.IO.Path]::GetFileName($Ruta)
    $puntos = 0
    if ($nombre -match '_mono_') { $puntos += 4 }
    if ($nombre -match '_console\.exe$') { $puntos += 2 }
    if ($nombre -match '4\.7') { $puntos += 1 }
    return $puntos
}

# Devuelve los ejecutables de Godot hallados en el PATH y en las carpetas
# habituales de Windows, ordenados por conveniencia (mono, consola, 4.7).
function Get-CandidatosGodot {
    $encontrados = @()

    foreach ($comando in @('godot', 'godot4', 'godot-mono')) {
        $hallado = Get-Command -Name $comando -CommandType Application -ErrorAction SilentlyContinue |
            Select-Object -First 1
        if ($hallado) { $encontrados += $hallado.Source }
    }

    $carpetas = @(
        (Join-Path $env:LOCALAPPDATA 'Programs\Godot'),
        (Join-Path $env:LOCALAPPDATA 'Programs'),
        'C:\Program Files\Godot',
        'C:\Program Files (x86)\Godot',
        (Join-Path $env:ProgramData 'chocolatey\bin'),
        (Join-Path $env:USERPROFILE 'scoop\apps')
    )
    foreach ($carpeta in $carpetas) {
        if ([string]::IsNullOrWhiteSpace($carpeta)) { continue }
        if (-not (Test-Path -LiteralPath $carpeta)) { continue }
        $archivos = Get-ChildItem -LiteralPath $carpeta -Filter 'Godot*.exe' -File -Recurse -Depth 2 `
            -ErrorAction SilentlyContinue
        foreach ($archivo in $archivos) { $encontrados += $archivo.FullName }
    }

    $unicos = @($encontrados | Where-Object { $_ } | Sort-Object -Unique)
    if ($unicos.Count -le 1) { return $unicos }
    return @($unicos | Sort-Object -Property `
            @{ Expression = { Get-PuntajeGodot -Ruta $_ }; Descending = $true }, `
            @{ Expression = { $_ }; Descending = $false })
}

# Resuelve la ruta del binario. Devuelve Ruta vacia si no hay ninguno.
# Si la ruta se indico de forma explicita (-RutaGodot o $env:GODOT) y no
# existe, no se prueba el resto: se informa como error de configuracion.
function Resolve-RutaGodot {
    param([string]$RutaExplicita)

    $forzada = $RutaExplicita
    $origen = 'parametro -RutaGodot'
    if ([string]::IsNullOrWhiteSpace($forzada)) {
        $forzada = $env:GODOT
        $origen = 'variable de entorno GODOT'
    }

    if (-not [string]::IsNullOrWhiteSpace($forzada)) {
        if (Test-Path -LiteralPath $forzada -PathType Leaf) {
            return [pscustomobject]@{
                Ruta   = (Resolve-Path -LiteralPath $forzada).Path
                Origen = $origen
                Error  = ''
            }
        }
        return [pscustomobject]@{
            Ruta   = ''
            Origen = $origen
            Error  = "la ruta indicada en $origen no existe: $forzada"
        }
    }

    $candidato = Get-CandidatosGodot | Select-Object -First 1
    if ($candidato) {
        return [pscustomobject]@{ Ruta = $candidato; Origen = 'busqueda automatica'; Error = '' }
    }

    return [pscustomobject]@{ Ruta = ''; Origen = ''; Error = '' }
}

# --------------------------------------------------------------------------- #
# Registro de evidencias por corrida (item 622, paquete V3.2).
#
# El paquete pide stdout, stderr, codigo y semilla de toda ejecucion, incluidos
# los rojos. Antes la puerta imprimia la salida de `dotnet test` y de cada escena
# y no la guardaba: el fallo intermitente que reporto la unidad 599 no se pudo
# diagnosticar porque no habia linea de salida que leer. Estas funciones escriben
# un archivo por corrida y un par de archivos por paso.
#
# Contrato de estas funciones, en orden de importancia:
#   1. Nunca cambian el veredicto. Un error al escribir se avisa y sigue.
#   2. Escriben lo que haya, cuando lo haya. El paso se escribe al terminar el
#      proceso, antes de que nadie decida el estado; un corte deja lo impreso.
#   3. No inventan valores: lo que no se pudo medir se escribe NO_MEDIDO.
# --------------------------------------------------------------------------- #

$script:evidencia = $null
$script:evidenciaCodigo = $codigoVerde
$script:evidenciaAvisoDado = $false
$script:cultura = [System.Globalization.CultureInfo]::InvariantCulture

# Tope de lineas por archivo de salida. No se trunca nada en la practica (la
# suite deja ~200 lineas y una escena ~50); el tope existe para que un bucle de
# errores del motor no llene el disco. Lo que se recorta se dice con una marca y
# con el total real anotado en el manifiesto, asi que no se pierde en silencio.
$script:topeLineasEvidencia = 40000

# SHA del commit que se esta verificando. Es lectura pura: rev-parse no escribe
# en el repositorio. Si git falta o el directorio no es un repositorio, NO_MEDIDO.
function Get-ShaDeCorrida {
    param([Parameter(Mandatory = $true)][string]$Raiz)

    try {
        $sha = @(& git -C $Raiz rev-parse HEAD 2>$null) | Select-Object -First 1
        if ($LASTEXITCODE -eq 0 -and -not [string]::IsNullOrWhiteSpace("$sha")) {
            return "$sha".Trim()
        }
    }
    catch {
        return 'NO_MEDIDO'
    }
    return 'NO_MEDIDO'
}

# Texto apto para nombre de archivo: la bandera de la escena tal cual, sin `--` y
# sin caracteres que Windows no acepte.
function Get-NombreArchivoEvidencia {
    param([string]$Texto)

    $limpio = "$Texto" -replace '^--', ''
    $limpio = $limpio -replace '\.tscn$', ''
    $limpio = $limpio -replace '[^A-Za-z0-9._-]+', '-'
    $limpio = $limpio -replace '^-+|-+$', ''
    if ([string]::IsNullOrWhiteSpace($limpio)) { return 'paso' }
    return $limpio
}

# Nombre del paso a partir de lo que se lanzo. Se usa la ultima bandera `--x` que
# no sea una opcion del motor, y la escena si la hay: `--hud-test` queda como
# hud-test y `Main.tscn --click-test` como click-test-Main. Es lo que permite que
# el archivo de cada escena se encuentre por su bandera.
function Get-NombrePasoDesdeArgumentos {
    param([string[]]$Argumentos = @(), [string]$Archivo = '')

    $opcionesDelMotor = @('--headless', '--path', '--perfil', '--quit-after', '--verbose')
    $banderas = @($Argumentos | Where-Object {
            "$_" -match '^--[a-z0-9][a-z0-9-]*$' -and $opcionesDelMotor -notcontains "$_"
        })
    $escenas = @($Argumentos | Where-Object { "$_" -match '\.tscn$' })

    $partes = @()
    if ($banderas.Count -gt 0) { $partes += "$($banderas[-1])" }
    if ($escenas.Count -gt 0) {
        $partes += [System.IO.Path]::GetFileNameWithoutExtension("$($escenas[0])")
    }
    if ($partes.Count -eq 0) { $partes += [System.IO.Path]::GetFileNameWithoutExtension("$Archivo") }
    return (Get-NombreArchivoEvidencia -Texto ($partes -join '-'))
}

# Comando completo de la corrida, reconstruido de los parametros que recibio el
# script: es lo que permite repetirla tal cual.
function Get-ComandoDeLaCorrida {
    param([System.Collections.IDictionary]$Parametros = @{})

    $partes = @('pwsh', '-File', $PSCommandPath)
    foreach ($clave in @($Parametros.Keys | Sort-Object)) {
        $valor = $Parametros[$clave]
        if ($valor -is [System.Management.Automation.SwitchParameter]) {
            if ($valor.IsPresent) { $partes += "-$clave" }
        }
        else {
            $partes += "-$clave '$valor'"
        }
    }
    return ($partes -join ' ')
}

# Escritura tolerante del registro: si el archivo no se puede escribir se avisa
# una vez y la verificacion sigue. El registro no decide el veredicto, asi que no
# puede voltear la puerta.
function Write-EvidenciaTexto {
    param(
        [Parameter(Mandatory = $true)][string]$Ruta,
        [string[]]$Lineas = @(),
        [switch]$Agregar
    )

    try {
        if ($Agregar) {
            if (@($Lineas).Count -eq 0) { return $true }
            Add-Content -LiteralPath $Ruta -Value $Lineas -Encoding utf8 -ErrorAction Stop
        }
        else {
            if (@($Lineas).Count -eq 0) { $Lineas = @('') }
            Set-Content -LiteralPath $Ruta -Value $Lineas -Encoding utf8 -ErrorAction Stop
        }
        return $true
    }
    catch {
        if (-not $script:evidenciaAvisoDado) {
            $script:evidenciaAvisoDado = $true
            Write-Host "[aviso] no se pudo escribir el registro de evidencias: $($_.Exception.Message)" -ForegroundColor Yellow
            Write-Host '        La verificacion sigue igual: el registro no decide el veredicto.' -ForegroundColor Yellow
        }
        return $false
    }
}

# Abre la carpeta de la corrida y escribe el manifiesto con lo que ya se sabe.
# Devuelve $null si no se puede crear: en ese caso no se registra nada y la
# puerta funciona como antes.
function New-RegistroEvidencia {
    param(
        [Parameter(Mandatory = $true)][string]$Raiz,
        [Parameter(Mandatory = $true)][string]$ComandoCompleto,
        [string]$LineaInvocada = ''
    )

    $inicio = [DateTime]::UtcNow
    $sha = Get-ShaDeCorrida -Raiz $Raiz
    $corto = if ($sha -match '^[0-9a-fA-F]{8}') { $sha.Substring(0, 8) } else { 'sinsha' }
    $base = Join-Path (Join-Path $Raiz 'analisis\ejecuciones') `
        ('{0}-{1}' -f $inicio.ToString('yyyyMMddTHHmmssZ'), $corto)

    # Cada corrida tiene su carpeta: repetir un rojo no pisa el registro anterior.
    $carpeta = $base
    $intento = 1
    while (Test-Path -LiteralPath $carpeta) {
        $intento++
        $carpeta = "$base-$intento"
    }

    try {
        New-Item -ItemType Directory -Path $carpeta -Force -ErrorAction Stop | Out-Null
    }
    catch {
        Write-Host "[aviso] no se pudo crear la carpeta de evidencias $carpeta : $($_.Exception.Message)" -ForegroundColor Yellow
        Write-Host '        La verificacion sigue igual, pero esta corrida no deja registro.' -ForegroundColor Yellow
        return $null
    }

    $semilla = if ([string]::IsNullOrWhiteSpace($env:ORS_SEMILLA)) {
        'NO_MEDIDO (verify.ps1 no recibe semilla; cada prueba de fuzz genera la suya)'
    }
    else { $env:ORS_SEMILLA }

    $maquina = '{0} hilos logicos; {1}; PowerShell {2}' -f `
        [Environment]::ProcessorCount, [Environment]::OSVersion.VersionString, $PSVersionTable.PSVersion

    if ([string]::IsNullOrWhiteSpace($LineaInvocada)) {
        $LineaInvocada = 'NO_MEDIDO (lanzado por otro script: ver comando)'
    }

    $lineas = @(
        '# Registro de una corrida de tools/verify.ps1 (item 622, paquete V3.2).'
        '# Formato: clave: valor. Cada paso empieza con "--" y trae su comando, su'
        '# codigo de salida, su duracion y los dos archivos de esa ejecucion.'
        '# Se escribe siempre: un rojo o un corte a mitad deja el archivo parcial.'
        ''
        "id: $(Split-Path -Leaf $carpeta)"
        "sha: $sha"
        'sha_origen: git -C <directorio> rev-parse HEAD'
        "inicio_utc: $($inicio.ToString('yyyy-MM-ddTHH:mm:ssZ'))"
        "comando: $ComandoCompleto"
        "linea_invocada: $LineaInvocada"
        "directorio: $Raiz"
        "semilla: $semilla"
        "maquina: $maquina"
    )
    Write-EvidenciaTexto -Ruta (Join-Path $carpeta 'ejecucion.txt') -Lineas $lineas | Out-Null

    return [pscustomobject]@{
        Carpeta  = $carpeta
        Id       = (Split-Path -Leaf $carpeta)
        Sha      = $sha
        Inicio   = $inicio
        Contador = 0
        Pasos    = @()
    }
}

# Agrega un dato al manifiesto ya abierto (por ejemplo la ruta de Godot, que se
# resuelve despues de crear la carpeta).
function Set-DatoEvidencia {
    param([Parameter(Mandatory = $true)][string]$Clave, [string]$Valor = '')

    if ($null -eq $script:evidencia) { return }
    if ([string]::IsNullOrWhiteSpace($Valor)) { $Valor = 'NO_MEDIDO' }
    Write-EvidenciaTexto -Ruta (Join-Path $script:evidencia.Carpeta 'ejecucion.txt') `
        -Lineas @("${Clave}: $Valor") -Agregar | Out-Null
}

# Escribe un paso: los dos archivos de salida de ESE proceso y su bloque en el
# manifiesto. Se llama apenas termina el proceso, con el estado todavia sin
# decidir: el codigo y la salida son el dato crudo que hace falta para auditar.
function Add-PasoEvidencia {
    param(
        [Parameter(Mandatory = $true)][string]$Nombre,
        [Parameter(Mandatory = $true)][string]$Comando,
        [int]$Codigo = -1,
        [bool]$Termino = $true,
        [double]$Duracion = 0,
        [string[]]$Salida = @(),
        [string[]]$Errores = @(),
        [string]$Estado = '',
        [string]$Detalle = ''
    )

    if ($null -eq $script:evidencia) { return $null }

    $script:evidencia.Contador = [int]$script:evidencia.Contador + 1
    $base = '{0:D2}-{1}' -f $script:evidencia.Contador, (Get-NombreArchivoEvidencia -Texto $Nombre)
    $carpeta = $script:evidencia.Carpeta
    $archivoSalida = "$base.stdout.txt"
    $archivoError = "$base.stderr.txt"

    $textoSalida = @($Salida | ForEach-Object { "$_" })
    $textoError = @($Errores | ForEach-Object { "$_" })
    $totalSalida = $textoSalida.Count
    $totalError = $textoError.Count
    if ($totalSalida -gt $script:topeLineasEvidencia) {
        $textoSalida = @($textoSalida[0..($script:topeLineasEvidencia - 1)]) +
            @("... [recortado: $($totalSalida - $script:topeLineasEvidencia) de $totalSalida lineas omitidas]")
    }
    if ($totalError -gt $script:topeLineasEvidencia) {
        $textoError = @($textoError[0..($script:topeLineasEvidencia - 1)]) +
            @("... [recortado: $($totalError - $script:topeLineasEvidencia) de $totalError lineas omitidas]")
    }

    Write-EvidenciaTexto -Ruta (Join-Path $carpeta $archivoSalida) -Lineas $textoSalida | Out-Null
    Write-EvidenciaTexto -Ruta (Join-Path $carpeta $archivoError) -Lineas $textoError | Out-Null

    $lineas = @(
        ''
        '--'
        "paso: $base"
        "comando: $Comando"
        "codigo: $Codigo"
        "termino: $(if ($Termino) { 'si' } else { 'no' })"
        "duracion_s: $($Duracion.ToString('0.0', $script:cultura))"
        "stdout: $archivoSalida ($totalSalida lineas)"
        "stderr: $archivoError ($totalError lineas)"
    )
    if ($Estado -ne '') { $lineas += "estado: $Estado" }
    if ($Detalle -ne '') { $lineas += "detalle: $Detalle" }
    Write-EvidenciaTexto -Ruta (Join-Path $carpeta 'ejecucion.txt') -Lineas $lineas -Agregar | Out-Null

    $paso = [pscustomobject]@{
        Nombre = $base
        Codigo = $Codigo
        Termino = $Termino
        Estado = $Estado
        Salida = $totalSalida
        Errores = $totalError
    }
    $script:evidencia.Pasos += $paso
    return $paso
}

# Cierra el manifiesto: hora de fin, duracion total, codigo de la puerta y el
# veredicto por escena tal como quedo en la tabla. Es idempotente: el finally lo
# llama siempre y un cierre explicito previo gana.
function Close-Evidencia {
    param([int]$Codigo = -1, [string]$Nota = '')

    if ($null -eq $script:evidencia) { return }

    $fin = [DateTime]::UtcNow
    $duracion = ($fin - $script:evidencia.Inicio).TotalSeconds
    $pasos = @($script:evidencia.Pasos)
    $codigoPuerta = if ($Codigo -ge 0) { $Codigo } else { $script:evidenciaCodigo }

    $lineas = @(
        ''
        '--'
        '# cierre de la corrida'
        "fin_utc: $($fin.ToString('yyyy-MM-ddTHH:mm:ssZ'))"
        "duracion_total_s: $($duracion.ToString('0.0', $script:cultura))"
        "codigo_puerta: $codigoPuerta"
        "pasos: $($pasos.Count)"
    )

    # El veredicto por escena se copia de la tabla, no se recalcula: la puerta es
    # el unico lugar que decide, y NO_MEDIDO es un estado suyo que hay que poder
    # auditar despues con su detalle.
    $veredictos = @()
    if (Get-Variable -Name resultados -Scope Script -ErrorAction SilentlyContinue) {
        $veredictos = @($script:resultados)
    }
    if ($veredictos.Count -gt 0) {
        $lineas += '--'
        $lineas += '# veredicto por escena, segun la puerta'
        foreach ($veredicto in $veredictos) {
            $detalleEscena = "$($veredicto.Detalle)"
            if ($detalleEscena.Length -gt 400) { $detalleEscena = $detalleEscena.Substring(0, 400) + '...' }
            $lineas += ("veredicto: {0} = {1} (codigo {2}) {3}" -f `
                    $veredicto.Autotest, $veredicto.Resultado, $veredicto.Codigo, $detalleEscena).Trim()
        }
        $cuenta = @($veredictos | Group-Object -Property Resultado | Sort-Object -Property Name |
            ForEach-Object { "$($_.Name): $($_.Count)" }) -join ', '
        $lineas += "cuenta_escenas: $cuenta"
    }

    if ($Nota -ne '') { $lineas += "nota: $Nota" }
    $lineas += "archivo: $(Split-Path -Leaf $script:evidencia.Carpeta)"

    Write-EvidenciaTexto -Ruta (Join-Path $script:evidencia.Carpeta 'ejecucion.txt') `
        -Lineas $lineas -Agregar | Out-Null

    # Idempotente: si ya cerro, el finally no vuelve a escribir.
    $script:evidencia = $null
}

$raiz = Split-Path -Parent $PSScriptRoot
$resultados = @()
# C22 cierra sin F5 y reabre en otro proceso: ambas escenas comparten este
# APPDATA. La primera lo conserva y la segunda lo borra; el finally final cubre
# cualquier corte entre las dos.
$scratchReaperturaC22 = ''
# Escenas que dejaron lineas ERROR:, con el texto completo, para imprimirlas
# enteras en el resumen: en la tabla el detalle va recortado.
$erroresEscena = @()
# Escenas que dejaron una fuga de recursos. Se informa aparte de los ERROR:
# porque no lo son: el motor las escribe como WARNING: y no tocan el codigo de
# salida de la escena.
$fugasEscena = @()
# Advertencias que no son fuga. No cambian el veredicto, pero se listan en el
# resumen para que no queden invisibles.
$avisosEscena = @()
$fallos = 0
# Escenas que el arnes no pudo correr: timeout, o una escena que nunca llego a
# abrirse porque falta el ensamblado o el binario. Se cuentan aparte porque el
# codigo de salida es otro (2): no son una regresion del juego.
$fallosArnes = 0
# Escenas de perfil que salieron con el presupuesto fuera de rango sin -Perfil:
# no son fallo de la puerta, pero el cierre lo dice para que el numero no quede
# escondido.
$perfilEnRojo = 0

# Registro de evidencias de esta corrida. Se abre antes de compilar: si el script
# se corta en el build, la carpeta ya existe con su SHA y su hora, y ese archivo
# parcial es justo el que sirve. La linea invocada se guarda tal cual para poder
# repetir la corrida sin adivinar las banderas.
$script:evidencia = New-RegistroEvidencia -Raiz $raiz `
    -ComandoCompleto (Get-ComandoDeLaCorrida -Parametros $PSBoundParameters) `
    -LineaInvocada "$($MyInvocation.Line)"

function Escribir-Titulo {
    param([string]$Texto)
    Write-Host ''
    Write-Host "=== $Texto ===" -ForegroundColor Cyan
}

function Escribir-Aviso {
    param([string]$Texto)
    Write-Host "[aviso] $Texto" -ForegroundColor Yellow
}

# Informa por que no hay Godot, que escenas quedaron sin correr y como indicar
# el binario. Se usa solo cuando el salteo no fue pedido.
function Write-FalloGodot {
    param([string]$Motivo)

    Write-Host ''
    Write-Host '[rojo] no se encontro el binario de Godot 4.7.2 mono.' -ForegroundColor Red
    if (-not [string]::IsNullOrWhiteSpace($Motivo)) {
        Write-Host "       $Motivo" -ForegroundColor Red
    }
    Write-Host '       Se probo, en este orden:'
    foreach ($paso in $ordenBusqueda) { Write-Host "         - $paso" }
    Write-Host ''
    Write-Host "       NO se ejecutaron estas $($banderasEscena.Count) verificaciones de escena:"
    Write-Host "         $($banderasEscena -join ' ')"
    Write-Host ''
    Write-Host '       Para indicar el binario (cualquiera de las dos alcanza):'
    Write-Host "         `$env:GODOT = 'C:\ruta\Godot_v4.7.2-stable_mono_win64_console.exe'"
    Write-Host "         pwsh -File tools/verify.ps1 -RutaGodot 'C:\ruta\Godot_v4.7.2-stable_mono_win64_console.exe'"
    Write-Host '       Hace falta la build .NET (mono); la version estandar no carga game/.'
    Write-Host ''
    Write-Host '       Si el salteo es intencional, hay que declararlo: -SinEscenas.'
    Write-Host "[arnes] verificacion NO CONCLUYENTE (codigo 2): el nucleo pudo estar en verde, pero las escenas no se corrieron." -ForegroundColor Red
}

# Ejecuta un proceso con limite de tiempo y devuelve su codigo y su salida.
# stdout y stderr se capturan por separado: el codigo de salida no distingue una
# escena que registro un ERROR: de una que no lo hizo, y el stderr es donde el
# motor deja ese registro. SalidaCompleta conserva el orden que se informaba
# antes (stdout y despues stderr) para la linea de detalle.
# Si el proceso no termina dentro del limite, se mata el arbol completo
# (taskkill /T) y se informa Termino = $false.
function Invoke-ProcesoConLimite {
    param(
        [Parameter(Mandatory = $true)][string]$Archivo,
        [string[]]$Argumentos = @(),
        [int]$Segundos = 120,
        [string]$Nombre = '',

        # Variables de entorno solo para este hijo, por nombre. Se fijan en el
        # proceso de PowerShell antes de lanzarlo y se restituyen en el finally,
        # asi el hijo las hereda sin depender de `Start-Process -Environment`,
        # que no existe en PowerShell 5.1. Lo usa la corrida con ventana del item
        # 649 para darle a Godot un `APPDATA` propio.
        [hashtable]$Entorno = @{},

        # PIDs que lanzo esta corrida (item 673). Se registran aca, en el unico
        # lugar donde se lanza un proceso, para que el cierre de la escena pueda
        # distinguir una fuga propia de un Godot ajeno. La lista la pasa el
        # llamador y se modifica en el lugar: no se devuelve una copia.
        [System.Collections.ArrayList]$PidsPropios = $null
    )

    $archivoSalida = [System.IO.Path]::GetTempFileName()
    $archivoError = [System.IO.Path]::GetTempFileName()
    $inicio = Get-Date
    $resultado = $null
    $previos = @{}
    foreach ($clave in @($Entorno.Keys)) {
        $previos[$clave] = [System.Environment]::GetEnvironmentVariable($clave, 'Process')
        [System.Environment]::SetEnvironmentVariable($clave, "$($Entorno[$clave])", 'Process')
    }

    try {
        $parametros = @{
            FilePath               = $Archivo
            ArgumentList           = $Argumentos
            NoNewWindow            = $true
            PassThru               = $true
            RedirectStandardOutput = $archivoSalida
            RedirectStandardError  = $archivoError
        }
        # El hijo hereda la ubicacion de PowerShell, pero se fija explicita: en
        # este entorno [Environment]::CurrentDirectory puede apuntar a otro
        # arbol, y `--path game` y `dotnet test` resolverian contra el repositorio
        # principal. Paso una vez y el verde era de la copia equivocada.
        if (-not [string]::IsNullOrWhiteSpace($raiz)) { $parametros['WorkingDirectory'] = $raiz }

        $proceso = Start-Process @parametros
        if ($null -ne $PidsPropios) { [void]$PidsPropios.Add([int]$proceso.Id) }

        $termino = $proceso.WaitForExit($Segundos * 1000)

        if (-not $termino) {
            # El arbol de procesos se mata entero: el ejecutable de consola
            # lanza el proceso real de Godot como hijo.
            & taskkill /T /F /PID $proceso.Id 2>&1 | Out-Null
            $proceso.WaitForExit(15000) | Out-Null
        }

        $codigo = -1
        if ($termino) {
            $codigo = $proceso.ExitCode
        }

        $lineas = @()
        $errores = @()
        if (Test-Path $archivoSalida) { $lineas = @(Get-Content -Path $archivoSalida) }
        if (Test-Path $archivoError) { $errores = @(Get-Content -Path $archivoError) }

        $resultado = [pscustomobject]@{
            Termino        = $termino
            Codigo         = $codigo
            Salida         = $lineas
            Errores        = $errores
            SalidaCompleta = @($lineas) + @($errores)
        }
    }
    catch {
        # Un proceso que ni arranca es un fallo del arnes, no del juego. Antes
        # mataba el script sin decir cual habia sido ni dejar rastro.
        $mensaje = "no se pudo lanzar el proceso: $($_.Exception.Message)"
        $resultado = [pscustomobject]@{
            Termino        = $false
            Codigo         = -1
            Salida         = @()
            Errores        = @($mensaje)
            SalidaCompleta = @($mensaje)
        }
    }
    finally {
        Remove-Item -Path $archivoSalida, $archivoError -Force -ErrorAction SilentlyContinue
        # El entorno se restituye pase lo que pase: una corrida con `APPDATA`
        # redirigido no puede dejar el resto de la puerta mirando el scratch.
        foreach ($clave in @($Entorno.Keys)) {
            [System.Environment]::SetEnvironmentVariable($clave, $previos[$clave], 'Process')
        }
    }

    # La evidencia se escribe aca, antes de que nadie decida el estado: si el
    # proceso se corto, el archivo del paso queda con lo que alcanzo a imprimir y
    # eso es lo que despues permite distinguir un cuelgue de una regresion.
    $duracion = ((Get-Date) - $inicio).TotalSeconds
    $nombrePaso = $Nombre
    if ([string]::IsNullOrWhiteSpace($nombrePaso)) {
        $nombrePaso = Get-NombrePasoDesdeArgumentos -Argumentos $Argumentos -Archivo $Archivo
    }
    $paso = Add-PasoEvidencia -Nombre $nombrePaso `
        -Comando ((@($Archivo) + @($Argumentos)) -join ' ') `
        -Codigo $resultado.Codigo -Termino $resultado.Termino -Duracion $duracion `
        -Salida $resultado.Salida -Errores $resultado.Errores

    return ($resultado | Add-Member -NotePropertyName Paso -NotePropertyValue $paso -Force -PassThru)
}

# Comprueba si una bandera de autotest existe en el codigo de game/Scripts.
# Una bandera listada pero todavia no implementada se saltea con aviso.
function Test-BanderaImplementada {
    param([Parameter(Mandatory = $true)][string]$Bandera)

    $patron = Join-Path $raiz 'game\Scripts\*.cs'
    return [bool](Select-String -Path $patron -Pattern $Bandera -SimpleMatch -Quiet)
}

# Ruta del ensamblado que las escenas cargan. Godot lo busca en
# game/.godot/mono/temp/bin/Debug/Ors.Game.dll: sin el no instancia la escena y
# el proceso queda vivo sin devolver codigo, que es un cuelgue de trece a
# diecinueve minutos y se lee como si la escena hubiera fallado. Se comprueba
# antes de lanzar la primera: es un fallo del arnes, no del juego.
function Test-EnsambladoJuego {
    param([Parameter(Mandatory = $true)][string]$Ruta)

    return Test-Path -LiteralPath $Ruta -PathType Leaf
}

# Cuenta un fallo en la columna que le corresponde: una escena que el arnes no
# pudo correr no es una regresion del juego. El unico lugar donde se cuenta, para
# que las tres familias de escena no se separen.
function Add-Fallo {
    param([Parameter(Mandatory = $true)][string]$Estado)

    if ($Estado -eq 'ARNES') { $script:fallosArnes++ } else { $script:fallos++ }
}

# Devuelve la ultima linea no vacia de una salida.
function Get-UltimaLinea {
    param([string[]]$Lineas)

    if ($null -eq $Lineas -or $Lineas.Count -eq 0) { return '' }
    $noVacias = @($Lineas | Where-Object { "$_".Trim() -ne '' })
    if ($noVacias.Count -eq 0) { return '' }
    return "$($noVacias[-1])".Trim()
}

# Devuelve las lineas que el motor registro como fallo. Mira stdout y stderr:
# la mayoria viaja por stderr, pero no todas las rutas del motor lo respetan.
function Get-LineasDeError {
    param([string[]]$Lineas)

    if ($null -eq $Lineas -or $Lineas.Count -eq 0) { return @() }
    return @($Lineas | Where-Object { "$_" -cmatch $patronLineaError } |
            ForEach-Object { "$_".Trim() })
}

# Devuelve las lineas de fuga de recursos (RIDs u ObjectDB). Cuenta como fallo:
# una escena que deja nodos vivos no puede informarse en verde aunque su codigo
# de salida sea 0 y no haya registrado ningun ERROR:.
function Get-LineasDeFuga {
    param([string[]]$Lineas)

    if ($null -eq $Lineas -or $Lineas.Count -eq 0) { return @() }
    return @($Lineas | Where-Object { "$_" -cmatch $patronLineaFuga } |
            ForEach-Object { "$_".Trim() })
}

# Devuelve las advertencias que no son fuga. No cambian el veredicto: se listan
# para que un sintoma que hoy no falla no pase inadvertido.
function Get-LineasDeAviso {
    param([string[]]$Lineas)

    if ($null -eq $Lineas -or $Lineas.Count -eq 0) { return @() }
    return @($Lineas | Where-Object { "$_" -cmatch $patronLineaAviso } |
            Where-Object { "$_" -cnotmatch $patronLineaFuga } |
            ForEach-Object { "$_".Trim() })
}

# Devuelve las lineas donde la escena se declara fallida: su marca de cierre o
# una bandera publicada en falso. El codigo de salida sigue siendo el veredicto;
# estas lineas son lo que lo contradice cuando la familia imprime un fallo que
# su `return` no mira.
function Get-LineasDeMarcaFallo {
    param([string[]]$Lineas)

    if ($null -eq $Lineas -or $Lineas.Count -eq 0) { return @() }
    return @($Lineas | Where-Object { "$_" -cmatch $patronMarcaFallo } |
            ForEach-Object { "$_".Trim() })
}

# Devuelve las lineas donde la escena declara que no midio. Se informan como
# NO_MEDIDO: ni verde ni rojo. La linea de cierre `...TEST NO_MEDIDO` y las
# banderas `no_medido` de una familia cuentan igual, para que una familia que se
# salta sin cambiar el cierre tampoco pase inadvertida.
function Get-LineasDeNoMedido {
    param([string[]]$Lineas)

    if ($null -eq $Lineas -or $Lineas.Count -eq 0) { return @() }
    return @($Lineas | Where-Object { "$_" -cmatch $patronNoMedido } |
            ForEach-Object { "$_".Trim() })
}

# Motivo de una advertencia segun la lista blanca. Una advertencia fuera de la
# lista no se ignora: se informa como "sin motivo declarado".
function Get-MotivoAviso {
    param([Parameter(Mandatory = $true)][string]$Linea)

    foreach ($entrada in $avisosConocidos) {
        if ($Linea -match $entrada.Patron) { return $entrada.Motivo }
    }
    return 'sin motivo declarado: revisar si es ruido del motor o un sintoma'
}

# Primera linea de error, recortada para que la tabla siga siendo legible. El
# texto completo se imprime aparte, antes del veredicto.
function Get-ResumenError {
    param([string[]]$Lineas)

    $primera = "$($Lineas[0])"
    if ($primera.Length -gt $anchoDetalle) { $primera = $primera.Substring(0, $anchoDetalle) + '...' }
    if ($Lineas.Count -gt 1) { return "$primera (+$($Lineas.Count - 1) mas)" }
    return $primera
}

# Decide el estado de una corrida de escena. Es el unico lugar donde se decide
# que una escena esta en verde, para que los dos caminos (banderas de la lista y
# editor) no se separen: codigo 0 no alcanza si el motor registro un ERROR: ni
# si dejo una fuga de recursos. El orden es deliberado: un timeout es la causa
# mas grave, y una escena cortada por tiempo no puede ademas haber salido en
# verde. Una fuga gana al codigo de salida: es el fallo que el codigo no cuenta.
function Get-EstadoCorrida {
    param(
        [Parameter(Mandatory = $true)]$Corrida,
        [Parameter(Mandatory = $true)][int]$Limite
    )

    $todas = @($Corrida.Salida) + @($Corrida.Errores)
    $errores = @(Get-LineasDeError $todas)
    $fugas = @(Get-LineasDeFuga $todas)
    $avisos = @(Get-LineasDeAviso $todas)

    if (-not $Corrida.Termino) {
        return [pscustomobject]@{
            Estado  = 'ARNES'
            Detalle = "timeout de ${Limite}s: proceso matado, el arnes no lo pudo correr"
            Errores = $errores
            Fugas   = $fugas
            Avisos  = $avisos
        }
    }

    if ($errores.Count -gt 0) {
        return [pscustomobject]@{
            Estado  = 'FALLIDO'
            Detalle = Get-ResumenError $errores
            Errores = $errores
            Fugas   = $fugas
            Avisos  = $avisos
        }
    }

    if ($fugas.Count -gt 0) {
        return [pscustomobject]@{
            Estado  = 'FALLIDO'
            Detalle = Get-ResumenError $fugas
            Errores = @()
            Fugas   = $fugas
            Avisos  = $avisos
        }
    }

    # Una escena que imprime su marca de fallo no puede salir en verde. El
    # codigo de salida sigue decidiendo; esta guarda solo mira lo que lo
    # contradice: el cierre de la familia diciendo FALLIDO o una bandera
    # publicada en falso. Sin esto, el texto se leia como informacion y la
    # puerta contaba verde un caso que la propia escena daba por fallido
    # (item 557).
    $marcas = @(Get-LineasDeMarcaFallo $todas)
    if ($marcas.Count -gt 0) {
        return [pscustomobject]@{
            Estado  = 'FALLIDO'
            Detalle = Get-ResumenError $marcas
            Errores = @()
            Fugas   = @()
            Avisos  = $avisos
        }
    }

    $estado = if ($Corrida.Codigo -eq 0) { 'OK' } else { 'FALLIDO' }

    # Una corrida que declara no haber medido alguna regla y aun asi salio con 0
    # no es un verde completo: se informa NO_MEDIDO. El codigo distinto de 0 manda
    # sobre esto -un rojo real no se vuelve "no medido"-, y por eso la rama exige
    # codigo 0. Item 615.
    $sinMedir = @(Get-LineasDeNoMedido $todas)
    if ($estado -eq 'OK' -and $sinMedir.Count -gt 0) {
        return [pscustomobject]@{
            Estado  = 'NO_MEDIDO'
            Detalle = Get-ResumenError $sinMedir
            Errores = @()
            Fugas   = @()
            Avisos  = $avisos
        }
    }

    return [pscustomobject]@{
        Estado  = $estado
        Detalle = Get-UltimaLinea $Corrida.SalidaCompleta
        Errores = @()
        Fugas   = @()
        Avisos  = $avisos
    }
}

# Codigo de salida de la puerta. Un solo lugar decide el numero, para que las
# seis salidas del script no puedan separarse. Manda el fallo del codigo: si una
# escena fallo por si misma, el 1 es lo accionable aunque ademas el arnes no
# haya podido correr otra. El 2 queda para cuando lo unico que impidio el verde
# fue el arnes.
function Get-CodigoDeSalida {
    param([int]$FallosCodigo = 0, [int]$FallosArnes = 0)

    $codigo = if ($FallosCodigo -gt 0) { $codigoFalloCodigo }
              elseif ($FallosArnes -gt 0) { $codigoFalloArnes }
              else { $codigoVerde }

    # El cierre del registro de evidencias corre en el finally y no ve el `exit`:
    # se lleva el numero de aca, que es el unico lugar donde se decide.
    $script:evidenciaCodigo = $codigo
    return $codigo
}

# Palabras del veredicto. Los dos rojos no comparten ni una palabra clave: el 1
# dice que fallo el codigo y nombra la causa; el 2 dice que el arnes no pudo
# correr la verificacion y que eso no es un verde. Antes los dos eran "verificacion
# FALLIDA" con el mismo numero, y el resumen no distinguia un cuelgue de una
# regresion.
function Get-PalabrasDelVeredicto {
    param([int]$FallosCodigo = 0, [int]$FallosArnes = 0, [int]$NoMedidas = 0)

    if ($FallosCodigo -gt 0) {
        $texto = "[rojo] verificacion FALLIDA (codigo $codigoFalloCodigo): " +
            "$FallosCodigo fallo(s) del build, la suite, una escena o un cruce de documentos."
        if ($FallosArnes -gt 0) {
            $texto += " Ademas el arnes no pudo correr $FallosArnes verificacion(es) de escena (ver arriba)."
        }
        return $texto
    }

    if ($FallosArnes -gt 0) {
        return "[arnes] verificacion NO CONCLUYENTE (codigo $codigoFalloArnes): " +
            "el arnes no pudo correr $FallosArnes verificacion(es) de escena " +
            '(timeout, Godot ausente o sin Ors.Game.dll). No es un verde.'
    }

    # Una escena que declara NO_MEDIDO no fallo: no hubo con que medir su regla.
    # Tampoco es un verde completo, y el resumen lo dice con estas palabras en vez
    # de cerrar con "COMPLETA en verde" (item 615).
    if ($NoMedidas -gt 0) {
        return "[no-medido] verificacion con $NoMedidas verificacion(es) de escena NO MEDIDA(S): " +
            'la regla de esas familias no se ejercio en esta corrida (sin ventana o sin framebuffer). ' +
            'No es un verde completo.'
    }

    return ''
}

# Imprime el veredicto con el color de su codigo. El texto sale de
# Get-PalabrasDelVeredicto para que la autoprueba mida exactamente lo que el
# jugador ve.
function Write-Veredicto {
    param([int]$FallosCodigo = 0, [int]$FallosArnes = 0, [int]$NoMedidas = 0)

    $palabras = Get-PalabrasDelVeredicto -FallosCodigo $FallosCodigo -FallosArnes $FallosArnes -NoMedidas $NoMedidas
    if ($palabras -eq '') { return }
    $color = if ($FallosCodigo -gt 0 -or $FallosArnes -gt 0) { 'Red' } else { 'Yellow' }
    Write-Host $palabras -ForegroundColor $color
}

# --------------------------------------------------------------------------- #
# Escena con ventana (item 649): solo `--hud-test`.
#
# Por que existe: la familia `franja_pixeles` mide leyendo el framebuffer, asi
# que en `--headless` publica `nave_px=no_medido` y la escena cierra
# `HUDTEST NO_MEDIDO` (item 615). El 645 midio que con ventana la familia mide
# de verdad -`nave_px=32 banda=10,6 622x445 centro=640,360 tapada=False ok=True`
# y `HUDTEST OK`- de forma estable en dos corridas identicas, con codigo de
# salida 0 en los dos casos. Por eso la puerta corre las demas escenas como
# estaban y solo esta con ventana.
#
# Lo que exige una corrida con ventana, y por que cada pieza esta aca:
#   1. Serializacion: todas las copias comparten
#      %APPDATA%\Godot\app_userdata\Orbital Rocket Simulator, y dos escenas a la
#      vez se pisan `ajustes.json`, `partida.json`, `desafios.json` y
#      `carrera.json` (contrato de handoff). Antes de lanzar se espera a que no
#      quede ningun `Godot*` vivo y despues se comprueba que no quedo ninguno de
#      los que lanzo esta corrida. Si no se desocupa, la escena se publica
#      NO_MEDIDA con la causa -no se lanzo, no es una escena que fallo- y no se
#      suma un fallo del arnes: un proceso de otro worktree no puede decidir el
#      codigo de esta puerta (item 673).
#   2. `APPDATA` propio: las escenas escriben archivos del jugador -`--menu-test`
#      escribe `ajustes.json`, `teclas.json` y `sistema.json` y los restituye en
#      su `finally` (`SelfTest.Screens.cs:40-42`, `:690-692`, `:1899-1901`)- y la
#      puerta las corria sin redireccion. Con la variable apuntando a un scratch,
#      los archivos reales no se tocan. No se confia en eso: se hashean el
#      contenido y la fecha de los archivos del jugador antes y despues y una
#      diferencia es rojo, porque la puerta no puede ensuciar la partida de quien
#      la corre. La fecha importa: una restitucion byte a byte deja el hash igual
#      y cambia el mtime (item 623). La fecha sola no culpa a esta corrida: si
#      hubo un `Godot*` ajeno en la ventana se informa como `[ajeno]` y no suma
#      fallo; si no lo hubo, alguien reescribio el archivo y es rojo (item 694).
#   3. Tope y cierre garantizado: `--quit-after 200000` acota el bucle del motor
#      y `Invoke-ProcesoConLimite` acota el tiempo del proceso, matando el arbol
#      entero (taskkill /T) si se pasa. El scratch se borra siempre.
#   4. El veredicto sigue saliendo del texto: el codigo de salida es 0 con
#      ventana y sin ella (`analisis/615-HUD-VENTANA.md`), asi que lo que
#      distingue medido de no medido es `HUDTEST OK` contra `HUDTEST NO_MEDIDO`,
#      y eso ya lo lee `Get-EstadoCorrida`. Si el framebuffer no aparece, la
#      corrida cae en NO_MEDIDO y no se cuenta como verde.
# --------------------------------------------------------------------------- #

# Variables de entorno del proceso antes de tocar nada: la huella del jugador se
# toma siempre contra el APPDATA real, no contra el scratch de la corrida.
$appdataReal = $env:APPDATA

# Tope propio de la corrida con ventana: crear el contexto de OpenGL tarda mas
# que una corrida headless -el 645 midio segundos, no decimas- y el tope de 120 s
# de las escenas sin ventana queda justo.
$segundosEscenaConVentana = 180

# Espera maxima a que no quede ningun Godot vivo antes de lanzar la escena con
# ventana. Es una espera, no un reintento: pasado el tope, la escena se publica
# NO_MEDIDA con la causa y la corrida no se vuelve roja por un proceso ajeno
# (item 673).
$segundosEsperaGodot = 120

# Gracia para los procesos Godot que no lanzo esta corrida y que siguen vivos al
# cerrar una escena. Puede ser otra sesion terminando; pasado el tope se informan
# con su PID y su nombre y no suman un fallo.
$segundosEsperaAjenos = 10

# Prefijo del scratch. El borrado se limita a carpetas con este prefijo para que
# un error de armado no pueda apuntar a otra cosa.
$prefijoScratchVentana = 'ors-verify-ventana-'

# Scratch de las escenas aisladas sin ventana (item 623). Va con prefijo propio
# para que el registro y el borrado distingan cual dejo cada familia.
$prefijoScratchAislado = 'ors-verify-escena-'

# Las escenas que se corren con ventana. Hoy es una sola: el resto mide igual sin
# framebuffer y no necesita una ventana ocupando la maquina. Todas -tambien
# esta- se lanzan con un `APPDATA` propio y con la huella del jugador comparada.
$escenasConVentana = @('--hud-test')

# Carpeta de datos del jugador. Godot guarda `user://` en
# %APPDATA%\Godot\app_userdata\<nombre del proyecto>.
function Get-RutaDatosJugador {
    if ([string]::IsNullOrWhiteSpace($appdataReal)) { return '' }
    return (Join-Path $appdataReal 'Godot\app_userdata\Orbital Rocket Simulator')
}

# Huella de los archivos que una escena puede escribir. Se miran los nueve
# archivos de estado del jugador y sus `.bak`, existan o no: "ausente" tambien es
# un dato, y un archivo que aparece donde no habia es un cambio. La lista salio
# de los caminos vivos: `--menu-test` escribe `ajustes.json` (`GameFlow.cs:80`),
# `teclas.json` (`GameFlow.cs:104`) y `sistema.json` (`GameFlow.cs:77`);
# `--hub-test` ya aisla `carrera.json`, `mejoras.json` y `desafios.json` con
# `GameFlow.UseUserDataDir` (`SelfTest.Hub.cs:66-73`); el resto se cubre igual
# porque la lista es barata y una escena nueva no tiene que acordarse de sumar su
# archivo.
#
# La huella lleva el hash Y la fecha de modificacion (item 623). El hash solo no
# alcanza: `--menu-test` restituye el contenido byte a byte, asi que su corrida
# real deja los mismos hashes y cambia las fechas (medido: `ajustes.json`
# D364B66D... antes y despues, mtime de 23:56:31 a 23:56:39). Informar
# "intactos" con la fecha movida seria mentir sobre una escritura que existio. La
# fecha se informa en UTC y con `o` para que dos lecturas sin escritura den el
# mismo texto en cualquier idioma. Quien decide si esa fecha culpa a la corrida
# es `Get-VeredictoHuellaJugador` (item 694).
function Get-HuellaArchivosJugador {
    param([string]$Carpeta)

    $nombres = @(
        'ajustes.json', 'ajustes.json.bak'
        'partida.json', 'partida.json.bak'
        'carrera.json', 'carrera.json.bak'
        'desafios.json', 'desafios.json.bak'
        'teclas.json', 'teclas.json.bak'
        'sistema.json', 'sistema.json.bak'
        'mejoras.json', 'mejoras.json.bak'
        'diseno.json', 'diseno.json.bak'
    )
    $huella = @()
    foreach ($nombre in $nombres) {
        $ruta = if ([string]::IsNullOrWhiteSpace($Carpeta)) { '' } else { Join-Path $Carpeta $nombre }
        $existe = (-not [string]::IsNullOrWhiteSpace($ruta)) -and (Test-Path -LiteralPath $ruta -PathType Leaf)
        $hash = if ($existe) { (Get-FileHash -LiteralPath $ruta -Algorithm SHA256).Hash } else { 'AUSENTE' }
        $mtime = if ($existe) {
            (Get-Item -LiteralPath $ruta).LastWriteTimeUtc.ToString('o')
        } else { 'AUSENTE' }
        $huella += [pscustomobject]@{ Archivo = $nombre; Existe = $existe; Hash = $hash; Mtime = $mtime }
    }
    return $huella
}

# Diferencias entre dos huellas, como texto legible. Vacio significa que la
# corrida no toco ningun archivo del jugador: ni el contenido ni la fecha.
function Compare-HuellaArchivosJugador {
    param($Antes = @(), $Despues = @())

    $cambios = @()
    foreach ($previo in @($Antes)) {
        $actual = @($Despues | Where-Object { $_.Archivo -eq $previo.Archivo }) | Select-Object -First 1
        if ($null -eq $actual) { continue }
        if ($previo.Hash -ne $actual.Hash -or $previo.Mtime -ne $actual.Mtime) {
            $cambios += "$($previo.Archivo)=$($previo.Hash)@$($previo.Mtime)->$($actual.Hash)@$($actual.Mtime)"
        }
    }
    return $cambios
}

# Decide si una huella movida culpa a esta corrida (item 694). El hash manda:
# un contenido distinto es rojo siempre, haya o no procesos ajenos. La fecha sola
# no alcanza, porque otra escena de la misma maquina reescribe el archivo con los
# mismos bytes y solo le cambia el mtime; medido por el 623: `--menu-test` en rojo
# por un `ajustes.json` que solo movio su fecha. Por eso la fecha distinta se
# informa como `[ajeno]` -sin sumar fallo- solo si hubo un `Godot*` ajeno en la
# ventana. Sin ese proceso, alguien reescribio el archivo sin cambiar el
# contenido, y eso si es sospechoso: sigue siendo rojo.
#
# Tres estados, nombrados en el informe y en el registro de evidencias:
#   intacto  hash y mtime iguales;
#   ajeno    hash igual, mtime distinto y un Godot ajeno en la ventana;
#   rojo     hash distinto, o mtime distinto sin ningun Godot ajeno.
function Get-VeredictoHuellaJugador {
    param(
        $Antes = @(),
        $Despues = @(),
        $ProcesosAjenos = @(),
        [string]$Carpeta = '',
        [string]$Contexto = 'la corrida'
    )

    $porContenido = @()
    $porFecha = @()
    foreach ($previo in @($Antes)) {
        $actual = @($Despues | Where-Object { $_.Archivo -eq $previo.Archivo }) | Select-Object -First 1
        if ($null -eq $actual) { continue }
        if ($previo.Hash -ne $actual.Hash) {
            $porContenido += "$($previo.Archivo)=$($previo.Hash)@$($previo.Mtime)->$($actual.Hash)@$($actual.Mtime)"
        }
        elseif ($previo.Mtime -ne $actual.Mtime) {
            $porFecha += "$($previo.Archivo)=$($previo.Hash)@$($previo.Mtime)->$($actual.Hash)@$($actual.Mtime)"
        }
    }

    $problemas = @()
    $avisos = @()
    $estado = 'intacto'
    if ($porContenido.Count -gt 0) {
        $estado = 'rojo'
        $problemas += [pscustomobject]@{
            Tipo  = 'CODIGO'
            Texto = "$Contexto cambio el CONTENIDO de los archivos del jugador en ${Carpeta}: " +
                ($porContenido -join '; ')
        }
    }
    elseif ($porFecha.Count -gt 0) {
        $ajenos = @($ProcesosAjenos | Where-Object { $null -ne $_ })
        if ($ajenos.Count -gt 0) {
            $estado = 'ajeno'
            $quienes = ($ajenos | ForEach-Object { "$($_.Nombre):$($_.Id)" }) -join ' '
            $avisos += "$Contexto no cambio el contenido de los archivos del jugador y les movio la fecha " +
                "($($porFecha -join '; ')); hubo Godot ajeno en la ventana ($quienes), " +
                'asi que se informa como ajeno y no suma fallo.'
        }
        else {
            $estado = 'rojo'
            $problemas += [pscustomobject]@{
                Tipo  = 'CODIGO'
                Texto = "$Contexto cambio solo la fecha de los archivos del jugador en ${Carpeta} " +
                    'y no hubo ningun Godot ajeno en la ventana: alguien reescribio el archivo sin cambiar el contenido: ' +
                    ($porFecha -join '; ')
            }
        }
    }

    return [pscustomobject]@{
        Estado           = $estado
        Problemas        = @($problemas)
        Avisos           = @($avisos)
        CambiosContenido = @($porContenido)
        CambiosFecha     = @($porFecha)
    }
}

# Huella en una linea, para el registro de evidencias: nombre=hash@fecha separados
# por coma. Es lo que permite auditar despues que la corrida no toco al jugador.
function Format-HuellaArchivosJugador {
    param($Huella = @())

    return (@($Huella | ForEach-Object { "$($_.Archivo)=$($_.Hash)@$($_.Mtime)" }) -join ', ')
}

# Procesos de Godot vivos, con el PID de su padre. `Get-Process Godot*` es la
# comprobacion que pide el contrato de handoff -una escena por vez en toda la
# maquina-, pero no alcanza para decidir si un proceso es una fuga de esta
# corrida: para eso hace falta el padre, porque el ejecutable de consola lanza el
# Godot real como hijo (item 673).
function Get-ProcesosGodot {
    try {
        return @(Get-CimInstance -ClassName Win32_Process -Filter "Name LIKE 'Godot%'" -ErrorAction Stop |
            ForEach-Object {
                [pscustomobject]@{
                    Id     = [int]$_.ProcessId
                    Nombre = [string]$_.Name
                    Padre  = [int]$_.ParentProcessId
                }
            })
    }
    catch {
        # Sin CIM se pierde el padre, no la lista. Un proceso sin padre conocido
        # cuenta como ajeno: es el lado que no inventa una fuga.
        return @(Get-Process -Name 'Godot*' -ErrorAction SilentlyContinue | ForEach-Object {
                [pscustomobject]@{ Id = [int]$_.Id; Nombre = "$($_.ProcessName).exe"; Padre = 0 }
            })
    }
}

# Separa los procesos de esta corrida de los ajenos (item 673). Es propio el que
# lanzo la puerta -su PID queda registrado- y su descendencia directa, que es como
# aparece el Godot real detras del ejecutable de consola. Todo lo demas es de otro
# worktree o de otra sesion: no se mata y no se cuenta como fallo.
function Split-ProcesosGodot {
    param($Procesos = @(), [int[]]$PidsPropios = @())

    $propios = @()
    $ajenos = @()
    foreach ($proceso in @($Procesos)) {
        if ($null -eq $proceso) { continue }
        $id = [int]$proceso.Id
        $padre = if ($null -ne $proceso.Padre) { [int]$proceso.Padre } else { 0 }
        if ($PidsPropios -contains $id -or ($padre -ne 0 -and $PidsPropios -contains $padre)) {
            $propios += $proceso
        }
        else {
            $ajenos += $proceso
        }
    }
    return [pscustomobject]@{ Propios = @($propios); Ajenos = @($ajenos) }
}

# Que hacer con los procesos que quedaron vivos al cerrar una escena. Una fuga
# propia sigue siendo roja: el cierre no fue completo y el proceso corre contra un
# scratch que ya no existe. Un proceso ajeno se informa y no suma un fallo: antes
# un agente que abria una ventana ajena ponia en rojo -codigo 2- una corrida que
# habia medido todo (item 673).
function Get-VeredictoProcesosSobrantes {
    param($Procesos = @(), [int[]]$PidsPropios = @(), [string]$Bandera = '')

    $separados = Split-ProcesosGodot -Procesos $Procesos -PidsPropios $PidsPropios
    $problemas = @()
    $avisos = @()
    if (@($separados.Propios).Count -gt 0) {
        $propios = (@($separados.Propios) | ForEach-Object { "$($_.Nombre):$($_.Id)" }) -join ' '
        $problemas += [pscustomobject]@{
            Tipo  = 'ARNES'
            Texto = "quedaron procesos Godot vivos que lanzo esta corrida de $Bandera ($propios): el cierre de la escena no fue completo."
        }
    }
    if (@($separados.Ajenos).Count -gt 0) {
        $ajenos = (@($separados.Ajenos) | ForEach-Object { "$($_.Nombre):$($_.Id)" }) -join ' '
        $avisos += "procesos Godot ajenos vivos ($ajenos): no los lanzo esta corrida, no cuentan como fallo y no se cierran desde aca."
    }
    return [pscustomobject]@{ Problemas = @($problemas); Avisos = @($avisos) }
}

# Espera a que no quede ningun Godot vivo. Devuelve Libre y los que quedaron.
function Wait-DespejeGodot {
    param([int]$Segundos = 120)

    $fin = (Get-Date).AddSeconds($Segundos)
    $vivos = @(Get-ProcesosGodot)
    while ($vivos.Count -gt 0 -and (Get-Date) -lt $fin) {
        Start-Sleep -Milliseconds 500
        $vivos = @(Get-ProcesosGodot)
    }
    return [pscustomobject]@{ Libre = ($vivos.Count -eq 0); Vivos = $vivos }
}

# Corre una escena con ventana, serializada y con `APPDATA` propio. Devuelve la
# corrida -o $null si no se pudo lanzar-, los problemas encontrados, cada uno con
# su columna: ARNES cuando una fuga de esta corrida dejo el cierre incompleto,
# CODIGO cuando la corrida toco los datos del jugador-, los avisos de procesos
# ajenos y, si no se lanzo por una causa que no es de esta corrida, `NoMedido` con
# esa causa (item 673).
function Invoke-EscenaConVentana {
    param(
        [Parameter(Mandatory = $true)][string]$Bandera,
        [Parameter(Mandatory = $true)][string]$ArchivoGodot,
        [int]$Segundos = 180,
        [int]$SegundosEspera = 120
    )

    $problemas = @()
    $avisos = @()
    # PIDs que lanzo esta corrida: lo unico que puede ser una fuga propia.
    $pidsPropios = New-Object System.Collections.ArrayList

    # 1. Una escena por vez en toda la maquina: si hay un Godot vivo, se espera.
    #    Dos escenas a la vez comparten los archivos del jugador y una ve el
    #    IOException de la otra. Antes de lanzar no hay PIDs propios, asi que todo
    #    lo que siga vivo es ajeno: no se lanza -pisaria los datos que el otro
    #    proceso puede estar escribiendo- y se publica NO_MEDIDO con la causa, no
    #    un fallo del arnes (item 673).
    $despeje = Wait-DespejeGodot -Segundos $SegundosEspera
    if (-not $despeje.Libre) {
        $vivos = (@($despeje.Vivos) | ForEach-Object { "$($_.Nombre):$($_.Id)" }) -join ' '
        $motivo = "no se lanzo $Bandera con ventana: hay procesos Godot ajenos vivos ($vivos) " +
            "despues de esperar ${SegundosEspera}s, y dos escenas a la vez pisan los datos del jugador."
        return [pscustomobject]@{
            Corrida = $null; Problemas = @(); Avisos = @(); NoMedido = $motivo
        }
    }

    # 2. `APPDATA` propio. La escena escribe ajustes.json del jugador; con el
    #    APPDATA apuntando a un scratch, escribe en el scratch.
    $real = Get-RutaDatosJugador
    $huellaAntes = @(Get-HuellaArchivosJugador -Carpeta $real)
    $scratch = Join-Path ([System.IO.Path]::GetTempPath()) `
        ($prefijoScratchVentana + [guid]::NewGuid().ToString('N'))
    try {
        New-Item -ItemType Directory -Path $scratch -Force -ErrorAction Stop | Out-Null
    }
    catch {
        $problemas += [pscustomobject]@{
            Tipo  = 'ARNES'
            Texto = "no se pudo crear el APPDATA de la corrida con ventana ($scratch): $($_.Exception.Message)"
        }
        return [pscustomobject]@{
            Corrida = $null; Problemas = $problemas; Avisos = @(); NoMedido = ''
        }
    }

    Write-Host "  APPDATA de la corrida: $scratch"
    Set-DatoEvidencia -Clave 'ventana_escena' -Valor $Bandera
    Set-DatoEvidencia -Clave 'ventana_scratch' -Valor $scratch
    Set-DatoEvidencia -Clave 'ventana_archivos_jugador_antes' -Valor (Format-HuellaArchivosJugador -Huella $huellaAntes)

    $corrida = $null
    try {
        # 3. Tope de tiempo y cierre: `--quit-after` acota el bucle del motor y el
        #    limite del proceso mata el arbol entero si no termina. Antes de
        #    lanzar se mira quien esta vivo: con el despeje hecho lo normal es que
        #    no haya nadie, pero un Godot ajeno que aparezca en ese hueco es el
        #    dato que despues explica una fecha movida sin contenido movido.
        $ajenosAntes = @((Split-ProcesosGodot -Procesos @(Get-ProcesosGodot)).Ajenos)
        $audio = @()
        if ($env:GITHUB_ACTIONS -eq 'true') {
            # El runner no dispone de un dispositivo WASAPI; la imagen sí es nativa.
            $audio = @('--audio-driver', 'Dummy')
            Write-Host '  Audio de CI: Dummy (solo prueba visual).'
        }
        $argumentosVentana = @('--path', 'game', '--quit-after', '200000') + $audio + @('--', $Bandera)
        $corrida = Invoke-ProcesoConLimite -Archivo $ArchivoGodot `
            -Argumentos $argumentosVentana `
            -Segundos $Segundos `
            -Nombre "$(Get-NombreArchivoEvidencia -Texto $Bandera)-ventana" `
            -Entorno @{ APPDATA = $scratch } `
            -PidsPropios $pidsPropios

        # 4. La huella se toma apenas termina el proceso, antes de cualquier otra
        #    escena: es la prueba de que la redireccion del APPDATA funciono. El
        #    veredicto distingue contenido de fecha (item 694): un hash distinto
        #    es rojo siempre; una fecha distinta sin contenido distinto solo es
        #    ajena si hubo un Godot ajeno en la ventana.
        $huellaDespues = @(Get-HuellaArchivosJugador -Carpeta $real)
        $ajenosDespues = @((Split-ProcesosGodot -Procesos @(Get-ProcesosGodot) `
                    -PidsPropios @($pidsPropios)).Ajenos)
        $ajenosVentana = @(@($ajenosAntes) + @($ajenosDespues) |
                Group-Object -Property Id | ForEach-Object { @($_.Group)[0] })
        $veredictoHuella = Get-VeredictoHuellaJugador -Antes $huellaAntes -Despues $huellaDespues `
            -ProcesosAjenos $ajenosVentana -Carpeta $real `
            -Contexto "la corrida con ventana de $Bandera"
        Set-DatoEvidencia -Clave 'ventana_archivos_jugador_despues' -Valor (Format-HuellaArchivosJugador -Huella $huellaDespues)
        Set-DatoEvidencia -Clave 'ventana_archivos_jugador' -Valor $veredictoHuella.Estado
        if (@($ajenosVentana).Count -gt 0) {
            Set-DatoEvidencia -Clave 'ventana_archivos_jugador_ajenos' `
                -Valor ((@($ajenosVentana) | ForEach-Object { "$($_.Nombre):$($_.Id)" }) -join ' ')
        }
        $problemas += @($veredictoHuella.Problemas)
        $avisos += @($veredictoHuella.Avisos)
    }
    finally {
        # 5. Cierre verificado por proceso propio (item 673). Lo que lanzo esta
        #    corrida y quedo vivo es una fuga: el proceso sigue contra un scratch
        #    que ya no existe, y eso sigue siendo rojo. Un Godot de otro worktree o
        #    de otra sesion no es asunto de esta corrida: se le da una gracia corta
        #    y, si sigue, se informa con su PID y su nombre sin sumar un fallo. No
        #    se mata nada que no se haya lanzado aca.
        $finAjenos = (Get-Date).AddSeconds($segundosEsperaAjenos)
        do {
            $sobrantes = Get-VeredictoProcesosSobrantes -Procesos @(Get-ProcesosGodot) `
                -PidsPropios @($pidsPropios) -Bandera $Bandera
            if (@($sobrantes.Problemas).Count -gt 0 -or
                @($sobrantes.Avisos).Count -eq 0 -or (Get-Date) -ge $finAjenos) {
                break
            }
            Start-Sleep -Milliseconds 500
        } while ($true)
        $problemas += @($sobrantes.Problemas)
        $avisos += @($sobrantes.Avisos)
        # El scratch se borra siempre. Se comprueba el prefijo para que un error
        # de armado del camino no pueda borrar otra carpeta.
        if (-not [string]::IsNullOrWhiteSpace($scratch) -and
            (Split-Path -Leaf $scratch).StartsWith($prefijoScratchVentana)) {
            Remove-Item -LiteralPath $scratch -Recurse -Force -ErrorAction SilentlyContinue
        }
    }

    return [pscustomobject]@{
        Corrida = $corrida; Problemas = $problemas; Avisos = $avisos; NoMedido = ''
    }
}

# Crea el `APPDATA` de una escena y lo siembra con una copia de los archivos del
# jugador. Sembrarlo conserva el entorno que la escena veia cuando la puerta no lo
# aislaba: el idioma elegido, el sistema propio y la partida siguen siendo los
# mismos bytes, solo que las escrituras caen en el scratch. Un archivo bloqueado
# por otro proceso se saltea: la escena arranca con el defecto de ese archivo y la
# huella real de abajo dice si alguien escribio afuera.
function New-ScratchJugador {
    param([Parameter(Mandatory = $true)][string]$Prefijo)

    $scratch = Join-Path ([System.IO.Path]::GetTempPath()) `
        ($Prefijo + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $scratch -Force -ErrorAction Stop | Out-Null

    $real = Get-RutaDatosJugador
    if (-not [string]::IsNullOrWhiteSpace($real) -and (Test-Path -LiteralPath $real)) {
        Get-ChildItem -LiteralPath $real -File -Force -ErrorAction SilentlyContinue | ForEach-Object {
            Copy-Item -LiteralPath $_.FullName -Destination (Join-Path $scratch $_.Name) `
                -Force -ErrorAction SilentlyContinue
        }
    }

    return $scratch
}

# Borra el scratch de una escena. Solo si el nombre lleva el prefijo esperado: asi
# un error de armado del camino no puede borrar otra carpeta.
function Remove-ScratchJugador {
    param([string]$Carpeta, [Parameter(Mandatory = $true)][string]$Prefijo)

    if ([string]::IsNullOrWhiteSpace($Carpeta)) { return }
    if (-not (Split-Path -Leaf $Carpeta).StartsWith($Prefijo)) { return }
    Remove-Item -LiteralPath $Carpeta -Recurse -Force -ErrorAction SilentlyContinue
}

# Corre una escena sin ventana con su propio `APPDATA` y comprueba la huella del
# jugador antes y despues (item 623). Es el mismo blindaje del 649 para
# `--hud-test`, sin la espera de serializacion ni el veredicto de procesos: las
# escenas `--headless` no comparten `APPDATA`, asi que ya no pueden pisarse los
# archivos reales entre worktrees, y bloquear la puerta esperando un Godot ajeno
# la volveria fragil sin ganar aislamiento.
#
# El veredicto de la huella es el del item 694: un hash distinto es rojo siempre;
# una fecha distinta sin contenido distinto solo cuenta como `[ajeno]` cuando
# habia un `Godot*` ajeno vivo en la ventana. Para saberlo se mira la lista antes
# de lanzar y apenas termina el proceso, y se descarta lo que lanzo esta corrida
# con `Split-ProcesosGodot` (item 673).
#
# Devuelve Corrida (o $null si el scratch no se pudo crear), Problemas -cada uno
# con su columna, ARNES para el scratch y CODIGO para una escritura real- y
# Avisos, que son los casos `[ajeno]` que no suman fallo.
function Invoke-EscenaAislada {
    param(
        [Parameter(Mandatory = $true)][string]$Nombre,
        [Parameter(Mandatory = $true)][string]$ArchivoGodot,
        [string[]]$Argumentos = @(),
        [int]$Segundos = 120,

        # Reapertura real en otro proceso: el llamador puede pasar el mismo
        # scratch a dos escenas. La primera pide conservarlo; la ultima lo borra.
        [string]$CarpetaScratch = '',
        [switch]$ConservarScratch
    )

    $problemas = @()
    $avisos = @()
    $pidsPropios = New-Object System.Collections.ArrayList
    $real = Get-RutaDatosJugador
    $huellaAntes = @(Get-HuellaArchivosJugador -Carpeta $real)
    $nombreDato = Get-NombreArchivoEvidencia -Texto $Nombre
    $scratch = $CarpetaScratch

    try {
        if ([string]::IsNullOrWhiteSpace($scratch)) {
            $scratch = New-ScratchJugador -Prefijo $prefijoScratchAislado
        }
        elseif (-not (Test-Path -LiteralPath $scratch -PathType Container)) {
            throw "el APPDATA compartido no existe: $scratch"
        }
    }
    catch {
        $problemas += [pscustomobject]@{
            Tipo  = 'ARNES'
            Texto = "no se pudo crear o reutilizar el APPDATA aislado de $Nombre : $($_.Exception.Message)"
        }
        return [pscustomobject]@{ Corrida = $null; Problemas = $problemas; Avisos = @(); Scratch = $scratch }
    }

    Write-Host "  APPDATA de la corrida: $scratch"
    Set-DatoEvidencia -Clave "escena_${nombreDato}_scratch" -Valor $scratch
    Set-DatoEvidencia -Clave "escena_${nombreDato}_archivos_jugador_antes" `
        -Valor (Format-HuellaArchivosJugador -Huella $huellaAntes)

    $corrida = $null
    try {
        # Godot ajeno vivo antes de lanzar: con la huella sola no se puede culpar
        # a esta corrida de una fecha movida por otro proceso (item 694).
        $ajenosAntes = @((Split-ProcesosGodot -Procesos @(Get-ProcesosGodot)).Ajenos)
        $corrida = Invoke-ProcesoConLimite -Archivo $ArchivoGodot `
            -Argumentos $Argumentos -Segundos $Segundos `
            -Nombre "$nombreDato-aislada" `
            -Entorno @{ APPDATA = $scratch } `
            -PidsPropios $pidsPropios

        # La huella se toma apenas termina el proceso: es la prueba de que la
        # redireccion del APPDATA funciono.
        $huellaDespues = @(Get-HuellaArchivosJugador -Carpeta $real)
        $ajenosDespues = @((Split-ProcesosGodot -Procesos @(Get-ProcesosGodot) `
                    -PidsPropios @($pidsPropios)).Ajenos)
        $ajenosVentana = @(@($ajenosAntes) + @($ajenosDespues) |
                Group-Object -Property Id | ForEach-Object { @($_.Group)[0] })
        $veredictoHuella = Get-VeredictoHuellaJugador -Antes $huellaAntes -Despues $huellaDespues `
            -ProcesosAjenos $ajenosVentana -Carpeta $real `
            -Contexto "la corrida de $Nombre"
        Set-DatoEvidencia -Clave "escena_${nombreDato}_archivos_jugador_despues" `
            -Valor (Format-HuellaArchivosJugador -Huella $huellaDespues)
        Set-DatoEvidencia -Clave "escena_${nombreDato}_archivos_jugador" -Valor $veredictoHuella.Estado
        if (@($ajenosVentana).Count -gt 0) {
            Set-DatoEvidencia -Clave "escena_${nombreDato}_archivos_jugador_ajenos" `
                -Valor ((@($ajenosVentana) | ForEach-Object { "$($_.Nombre):$($_.Id)" }) -join ' ')
        }
        $problemas += @($veredictoHuella.Problemas)
        $avisos += @($veredictoHuella.Avisos)
    }
    finally {
        if (-not $ConservarScratch) {
            Remove-ScratchJugador -Carpeta $scratch -Prefijo $prefijoScratchAislado
        }
    }

    return [pscustomobject]@{
        Corrida = $corrida; Problemas = $problemas; Avisos = @($avisos); Scratch = $scratch
    }
}

# Autoprueba de los codigos de salida (item 606, riesgo R37, tarea T-C16-04).
# Forja cada caso que la puerta tiene que distinguir y comprueba el numero y las
# palabras: no compila, no corre la suite y no abre Godot, asi que demuestra la
# distincion sin depender de la maquina ni de que haya una escena rota a mano.
# Corre antes de todo lo demas y sale.
if ($AutopruebaCodigos) {
    $problemas = @()

    Escribir-Titulo "Autoprueba de codigos de salida"

    if (($codigoVerde -eq $codigoFalloCodigo) -or ($codigoFalloCodigo -eq $codigoFalloArnes) -or
        ($codigoVerde -eq $codigoFalloArnes)) {
        $problemas += "los tres codigos no son distintos: $codigoVerde, $codigoFalloCodigo, $codigoFalloArnes"
    }

    # 1. La decision por causa: verde, codigo roto y arnes roto. Los numeros
    #    esperados se escriben literales y no con las constantes: una prueba que
    #    espera el mismo valor que el codigo produce no prueba nada.
    $decisiones = @(
        [pscustomobject]@{ Caso = 'todo verde'; FallosCodigo = 0; FallosArnes = 0; Codigo = 0 }
        [pscustomobject]@{ Caso = 'una escena fallo por si misma'; FallosCodigo = 1; FallosArnes = 0; Codigo = 1 }
        [pscustomobject]@{ Caso = 'el arnes no pudo correr una escena'; FallosCodigo = 0; FallosArnes = 1; Codigo = 2 }
        [pscustomobject]@{ Caso = 'fallo el codigo y ademas el arnes'; FallosCodigo = 1; FallosArnes = 1; Codigo = 1 }
    )

    foreach ($decision in $decisiones) {
        $codigo = Get-CodigoDeSalida -FallosCodigo $decision.FallosCodigo -FallosArnes $decision.FallosArnes
        $palabras = Get-PalabrasDelVeredicto -FallosCodigo $decision.FallosCodigo -FallosArnes $decision.FallosArnes
        if ($palabras -eq '') { $palabras = '(sin veredicto: es el verde)' }
        Write-Host ("  {0,-38} codigo={1}  {2}" -f $decision.Caso, $codigo, $palabras)
        if ($codigo -ne $decision.Codigo) {
            $problemas += "$($decision.Caso): esperaba codigo $($decision.Codigo) y dio $codigo"
        }
    }

    # 2. La clasificacion de una corrida de escena: lo que la escena hace contra
    #    lo que el arnes no pudo hacer. Se forjan las corridas, no se abren.
    $corridas = @(
        [pscustomobject]@{
            Caso    = 'escena que falla por si misma'
            Corrida = [pscustomobject]@{ Termino = $true; Codigo = 1; Salida = @('HUDTEST FALLIDO'); Errores = @() }
            Espera  = 'FALLIDO'
        }
        [pscustomobject]@{
            Caso    = 'escena con ERROR: y codigo 0'
            Corrida = [pscustomobject]@{ Termino = $true; Codigo = 0; Salida = @(); Errores = @('SCRIPT ERROR: algo se rompio') }
            Espera  = 'FALLIDO'
        }
        [pscustomobject]@{
            Caso    = 'escena colgada (timeout)'
            Corrida = [pscustomobject]@{ Termino = $false; Codigo = -1; Salida = @(); Errores = @() }
            Espera  = 'ARNES'
        }
        [pscustomobject]@{
            Caso    = 'escena en verde'
            Corrida = [pscustomobject]@{ Termino = $true; Codigo = 0; Salida = @('HUDTEST OK'); Errores = @() }
            Espera  = 'OK'
        }
        # Item 615: una familia que se salta a si misma en `--headless` no mide y
        # publica `no_medido`. Eso no es un fallo -el instrumento dice la verdad-
        # pero tampoco es un verde: la puerta lo separa para no contarlo como
        # verificacion hecha.
        [pscustomobject]@{
            Caso    = 'escena que no midio (sin ventana)'
            Corrida = [pscustomobject]@{
                Termino = $true; Codigo = 0; Errores = @()
                Salida  = @(
                    'HUDTEST franja_pixeles imagen=sin_ventana caja=41 nave_px=no_medido banda=0,0 0x0 centro=640,360 tapada=no_medido ok=no_medido'
                    'HUDTEST NO_MEDIDO')
            }
            Espera  = 'NO_MEDIDO'
        }
        # El codigo de salida sigue decidiendo: un rojo real no se vuelve
        # "no medido" porque ademas haya una familia sin medir.
        [pscustomobject]@{
            Caso    = 'NO_MEDIDO con codigo distinto de 0'
            Corrida = [pscustomobject]@{
                Termino = $true; Codigo = 1; Errores = @()
                Salida  = @('HUDTEST franja_pixeles nave_px=no_medido tapada=no_medido')
            }
            Espera  = 'FALLIDO'
        }
    )

    foreach ($caso in $corridas) {
        $veredicto = Get-EstadoCorrida -Corrida $caso.Corrida -Limite $limiteSegundos
        Write-Host ("  {0,-38} estado={1}" -f $caso.Caso, $veredicto.Estado)
        if ($veredicto.Estado -ne $caso.Espera) {
            $problemas += "$($caso.Caso): esperaba $($caso.Espera) y dio $($veredicto.Estado)"
        }
    }

    # 3. Godot ausente: una ruta explicita que no existe es un fallo del arnes.
    $godotAusente = Join-Path ([System.IO.Path]::GetTempPath()) 'godot-que-no-existe-606.exe'
    $resuelto = Resolve-RutaGodot -RutaExplicita $godotAusente
    Write-Host ("  {0,-38} error={1}" -f 'Godot indicado y ausente', $resuelto.Error)
    if (-not [string]::IsNullOrWhiteSpace($resuelto.Ruta) -or
        [string]::IsNullOrWhiteSpace($resuelto.Error)) {
        $problemas += "una ruta de Godot que no existe tiene que dar el error del arnes: Ruta='$($resuelto.Ruta)' Error='$($resuelto.Error)'"
    }

    # 4. Ensamblado ausente: la comprobacion que evita el cuelgue de la escena.
    $ensambladoAusente = Join-Path ([System.IO.Path]::GetTempPath()) 'Ors.Game-que-no-existe-606.dll'
    Write-Host ("  {0,-38} existe={1}" -f 'ensamblado ausente', (Test-EnsambladoJuego -Ruta $ensambladoAusente))
    if (Test-EnsambladoJuego -Ruta $ensambladoAusente) {
        $problemas += "Test-EnsambladoJuego dijo que existe $ensambladoAusente"
    }
    if (-not (Test-EnsambladoJuego -Ruta $PSCommandPath)) {
        $problemas += "Test-EnsambladoJuego no vio este mismo archivo: $PSCommandPath"
    }

    # 5. Las palabras: los dos rojos se leen distinto y nombran su causa.
    $palabrasCodigo = Get-PalabrasDelVeredicto -FallosCodigo 1 -FallosArnes 0
    $palabrasArnes = Get-PalabrasDelVeredicto -FallosCodigo 0 -FallosArnes 1
    Write-Host "  fallo del codigo dice: $palabrasCodigo"
    Write-Host "  fallo del arnes dice:  $palabrasArnes"

    if ($palabrasCodigo -notmatch 'FALLIDA' -or $palabrasCodigo -match 'NO CONCLUYENTE') {
        $problemas += "el veredicto del codigo no se lee como fallo del codigo: $palabrasCodigo"
    }
    if ($palabrasArnes -notmatch 'NO CONCLUYENTE' -or $palabrasArnes -match 'FALLIDA') {
        $problemas += "el veredicto del arnes no se lee como arnes: $palabrasArnes"
    }
    if ($palabrasCodigo -notmatch 'codigo 1') {
        $problemas += "el veredicto del codigo no nombra su numero (1): $palabrasCodigo"
    }
    if ($palabrasArnes -notmatch 'codigo 2') {
        $problemas += "el veredicto del arnes no nombra su numero (2): $palabrasArnes"
    }
    if ($palabrasCodigo -eq $palabrasArnes) {
        $problemas += 'los dos veredictos rojos dicen lo mismo'
    }

    # 5b. Las palabras del caso no medido: no puede leerse como fallo ni como
    #     verde completo, y sin escenas no medidas no tiene que existir.
    $palabrasNoMedido = Get-PalabrasDelVeredicto -NoMedidas 1
    Write-Host "  escena no medida dice:  $palabrasNoMedido"
    if ($palabrasNoMedido -notmatch 'no-medido' -or $palabrasNoMedido -notmatch 'NO MEDIDA' -or
        $palabrasNoMedido -match 'FALLIDA' -or $palabrasNoMedido -match 'COMPLETA en verde') {
        $problemas += "el veredicto de escena no medida no se lee como no medido: $palabrasNoMedido"
    }
    if ((Get-PalabrasDelVeredicto -NoMedidas 0) -ne '') {
        $problemas += 'sin escenas no medidas no tiene que haber veredicto'
    }

    # 5c. La huella de los archivos del jugador (items 649, 623 y 694). Es la
    #     unica parte del aislamiento que se puede probar sin abrir una escena:
    #     se forja una carpeta con los nombres de estado y se comprueba que la
    #     huella los mira todos -tambien sus `.bak`-, que dos lecturas seguidas
    #     no dan cambios, que reescribir uno la delata y que un contenido
    #     identico con otra fecha tambien. El veredicto de esa fecha se prueba en
    #     sus tres formas: intacto, `[ajeno]` con un Godot de otro worktree en la
    #     ventana y rojo cuando no hubo ninguno; un hash cambiado es rojo aun con
    #     un ajeno vivo. Sin esto, la guarda que impide ensuciar la partida del
    #     jugador podria devolver siempre "intactos" y nadie lo notaria.
    $carpetaForjada = Join-Path ([System.IO.Path]::GetTempPath()) `
        ('ors-huella-606-' + [guid]::NewGuid().ToString('N'))
    try {
        New-Item -ItemType Directory -Path $carpetaForjada -Force -ErrorAction Stop | Out-Null
        foreach ($nombre in @('ajustes.json', 'partida.json', 'carrera.json', 'desafios.json')) {
            Set-Content -LiteralPath (Join-Path $carpetaForjada $nombre) -Value '{"forjado":true}' -Encoding utf8
        }

        $huellaUno = @(Get-HuellaArchivosJugador -Carpeta $carpetaForjada)
        $huellaDos = @(Get-HuellaArchivosJugador -Carpeta $carpetaForjada)
        $sinCambios = @(Compare-HuellaArchivosJugador -Antes $huellaUno -Despues $huellaDos)
        Write-Host ("  {0,-38} nombres={1} cambios={2}" -f 'huella del jugador igual',
            $huellaUno.Count, $sinCambios.Count)
        if ($huellaUno.Count -ne 16) {
            $problemas += "la huella del jugador tiene que mirar 16 nombres (8 archivos y sus .bak) y miro $($huellaUno.Count)"
        }
        if (@($huellaUno | Where-Object { -not $_.Existe }).Count -ne 12) {
            $problemas += 'la huella del jugador no vio los cuatro archivos forjados'
        }
        if ($sinCambios.Count -ne 0) {
            $problemas += "dos lecturas iguales dieron cambios: $($sinCambios -join '; ')"
        }

        Set-Content -LiteralPath (Join-Path $carpetaForjada 'ajustes.json') `
            -Value '{"forjado":false}' -Encoding utf8
        $huellaTres = @(Get-HuellaArchivosJugador -Carpeta $carpetaForjada)
        $cambiosForjados = @(Compare-HuellaArchivosJugador -Antes $huellaUno -Despues $huellaTres)
        Write-Host ("  {0,-38} cambios={1}" -f 'huella del jugador cambiada', $cambiosForjados.Count)
        if ($cambiosForjados.Count -ne 1 -or "$($cambiosForjados[0])" -notmatch '^ajustes\.json=') {
            $problemas += "la huella no delato el archivo reescrito: $($cambiosForjados -join '; ')"
        }

        # Item 623: una escritura con el mismo contenido cambia la fecha y tiene
        # que delatarse igual. La fecha se fuerza para no depender de la
        # resolucion del reloj de la prueba.
        $archivoFecha = Get-Item -LiteralPath (Join-Path $carpetaForjada 'partida.json')
        $archivoFecha.LastWriteTimeUtc = $archivoFecha.LastWriteTimeUtc.AddMinutes(10)
        $huellaCuatro = @(Get-HuellaArchivosJugador -Carpeta $carpetaForjada)
        $cambiosFecha = @(Compare-HuellaArchivosJugador -Antes $huellaTres -Despues $huellaCuatro)
        Write-Host ("  {0,-38} cambios={1}" -f 'huella del jugador tocada', $cambiosFecha.Count)
        if ($cambiosFecha.Count -ne 1 -or "$($cambiosFecha[0])" -notmatch '^partida\.json=') {
            $problemas += "la huella no delato el archivo tocado con el mismo contenido: $($cambiosFecha -join '; ')"
        }

        # Item 694: la fecha sola no culpa a la corrida. Los tres casos se
        # nombran -intacto, ajeno y rojo- y el hash sigue mandando siempre: un
        # contenido cambiado no se vuelve ajeno ni con un Godot de otro worktree
        # en la ventana.
        $procesoAjenoHuella = [pscustomobject]@{ Id = 6001; Nombre = 'Godot_ajeno.exe'; Padre = 7000 }

        $huellaIntacta = Get-VeredictoHuellaJugador -Antes $huellaUno -Despues $huellaDos `
            -ProcesosAjenos @() -Carpeta $carpetaForjada -Contexto 'la corrida forjada'
        Write-Host ("  {0,-38} estado={1} fallos={2} avisos={3}" -f 'huella intacta',
            $huellaIntacta.Estado, @($huellaIntacta.Problemas).Count, @($huellaIntacta.Avisos).Count)
        if ($huellaIntacta.Estado -ne 'intacto' -or @($huellaIntacta.Problemas).Count -ne 0 -or
            @($huellaIntacta.Avisos).Count -ne 0) {
            $problemas += "huella intacta: esperaba estado intacto y sin texto, y dio estado=$($huellaIntacta.Estado) fallos=$(@($huellaIntacta.Problemas).Count) avisos=$(@($huellaIntacta.Avisos).Count)"
        }

        $hashSinAjeno = Get-VeredictoHuellaJugador -Antes $huellaUno -Despues $huellaTres `
            -ProcesosAjenos @() -Carpeta $carpetaForjada -Contexto 'la corrida forjada'
        $textoHashSinAjeno = (@(@($hashSinAjeno.Problemas) | ForEach-Object { $_.Texto }) + @($hashSinAjeno.Avisos)) -join ' '
        Write-Host ("  {0,-38} estado={1} fallos={2} avisos={3}" -f 'hash cambiado, sin ajeno',
            $hashSinAjeno.Estado, @($hashSinAjeno.Problemas).Count, @($hashSinAjeno.Avisos).Count)
        if ($hashSinAjeno.Estado -ne 'rojo' -or @($hashSinAjeno.Problemas).Count -ne 1 -or
            @($hashSinAjeno.Avisos).Count -ne 0 -or
            $textoHashSinAjeno -notmatch 'CONTENIDO' -or $textoHashSinAjeno -notmatch 'ajustes\.json') {
            $problemas += "hash cambiado sin ajeno: esperaba rojo por el CONTENIDO de ajustes.json: $textoHashSinAjeno"
        }

        $hashConAjeno = Get-VeredictoHuellaJugador -Antes $huellaUno -Despues $huellaTres `
            -ProcesosAjenos @($procesoAjenoHuella) -Carpeta $carpetaForjada -Contexto 'la corrida forjada'
        $textoHashConAjeno = (@(@($hashConAjeno.Problemas) | ForEach-Object { $_.Texto }) + @($hashConAjeno.Avisos)) -join ' '
        Write-Host ("  {0,-38} estado={1} fallos={2} avisos={3}" -f 'hash cambiado, con ajeno',
            $hashConAjeno.Estado, @($hashConAjeno.Problemas).Count, @($hashConAjeno.Avisos).Count)
        if ($hashConAjeno.Estado -ne 'rojo' -or @($hashConAjeno.Problemas).Count -ne 1) {
            $problemas += "un Godot ajeno en la ventana no puede volver ajeno un contenido cambiado: estado=$($hashConAjeno.Estado) fallos=$(@($hashConAjeno.Problemas).Count)"
        }

        $fechaSinAjeno = Get-VeredictoHuellaJugador -Antes $huellaTres -Despues $huellaCuatro `
            -ProcesosAjenos @() -Carpeta $carpetaForjada -Contexto 'la corrida forjada'
        $textoFechaSinAjeno = (@(@($fechaSinAjeno.Problemas) | ForEach-Object { $_.Texto }) + @($fechaSinAjeno.Avisos)) -join ' '
        Write-Host ("  {0,-38} estado={1} fallos={2} avisos={3}" -f 'fecha cambiada, sin ajeno',
            $fechaSinAjeno.Estado, @($fechaSinAjeno.Problemas).Count, @($fechaSinAjeno.Avisos).Count)
        if ($fechaSinAjeno.Estado -ne 'rojo' -or @($fechaSinAjeno.Problemas).Count -ne 1 -or
            @($fechaSinAjeno.Avisos).Count -ne 0 -or
            $textoFechaSinAjeno -notmatch 'fecha' -or
            $textoFechaSinAjeno -notmatch 'no hubo ningun Godot ajeno' -or
            $textoFechaSinAjeno -notmatch 'partida\.json') {
            $problemas += "fecha cambiada sin ajeno: esperaba rojo por la fecha de partida.json sin ningun Godot ajeno: $textoFechaSinAjeno"
        }

        $fechaConAjeno = Get-VeredictoHuellaJugador -Antes $huellaTres -Despues $huellaCuatro `
            -ProcesosAjenos @($procesoAjenoHuella) -Carpeta $carpetaForjada -Contexto 'la corrida forjada'
        $textoFechaConAjeno = (@(@($fechaConAjeno.Problemas) | ForEach-Object { $_.Texto }) + @($fechaConAjeno.Avisos)) -join ' '
        Write-Host ("  {0,-38} estado={1} fallos={2} avisos={3}" -f 'fecha cambiada, con ajeno',
            $fechaConAjeno.Estado, @($fechaConAjeno.Problemas).Count, @($fechaConAjeno.Avisos).Count)
        if ($fechaConAjeno.Estado -ne 'ajeno' -or @($fechaConAjeno.Problemas).Count -ne 0 -or
            @($fechaConAjeno.Avisos).Count -ne 1) {
            $problemas += "fecha cambiada con un Godot ajeno: esperaba estado ajeno sin fallo y un aviso, y dio estado=$($fechaConAjeno.Estado) fallos=$(@($fechaConAjeno.Problemas).Count) avisos=$(@($fechaConAjeno.Avisos).Count)"
        }
        if ($textoFechaConAjeno -notmatch 'Godot_ajeno\.exe:6001' -or
            $textoFechaConAjeno -notmatch 'no suma fallo') {
            $problemas += "el caso ajeno no nombra el proceso ni dice que no suma fallo: $textoFechaConAjeno"
        }
        $codigoFechaConAjeno = Get-CodigoDeSalida -FallosCodigo @($fechaConAjeno.Problemas).Count -FallosArnes 0
        Write-Host ("  {0,-38} codigo={1}" -f 'fecha ajena en la puerta', $codigoFechaConAjeno)
        if ($codigoFechaConAjeno -ne 0) {
            $problemas += "una fecha movida por un Godot ajeno tiene que dar codigo 0 y dio $codigoFechaConAjeno"
        }
    }
    catch {
        $problemas += "la autoprueba de la huella del jugador no pudo correr: $($_.Exception.Message)"
    }
    finally {
        Remove-Item -LiteralPath $carpetaForjada -Recurse -Force -ErrorAction SilentlyContinue
    }

    # 6. Procesos propios contra ajenos (item 673). La espera y el cierre miraban
    #    cualquier `Godot*` vivo, asi que una ventana de otro worktree ponia en
    #    rojo -codigo 2- una corrida que habia medido todo. Se forjan las listas:
    #    solo lo que lanzo esta corrida es una fuga; lo ajeno se informa y nada
    #    mas. El caso "solo ajenos" es el que tiene que dar codigo 0.
    $pidsPropiosForjados = @(4242)
    $forjados = @(
        [pscustomobject]@{ Id = 4242; Nombre = 'Godot_propio.exe'; Padre = 1000 }
        [pscustomobject]@{ Id = 5000; Nombre = 'Godot_hijo.exe'; Padre = 4242 }
        [pscustomobject]@{ Id = 6000; Nombre = 'Godot_ajeno.exe'; Padre = 7000 }
    )
    $casosSobrantes = @(
        [pscustomobject]@{
            Caso = 'sobran procesos propios'; Procesos = @($forjados[0], $forjados[1])
            Fallos = 1; Avisos = 0; Cita = 'Godot_propio.exe:4242'
        }
        [pscustomobject]@{
            Caso = 'sobran solo procesos ajenos'; Procesos = @($forjados[2])
            Fallos = 0; Avisos = 1; Cita = 'Godot_ajeno.exe:6000'
        }
        [pscustomobject]@{
            Caso = 'sobran propios y ajenos'; Procesos = @($forjados[1], $forjados[2])
            Fallos = 1; Avisos = 1; Cita = 'Godot_ajeno.exe:6000'
        }
        [pscustomobject]@{
            Caso = 'no sobra ninguno'; Procesos = @()
            Fallos = 0; Avisos = 0; Cita = ''
        }
    )
    foreach ($caso in $casosSobrantes) {
        $sobrante = Get-VeredictoProcesosSobrantes -Procesos $caso.Procesos `
            -PidsPropios $pidsPropiosForjados -Bandera '--forjada'
        Write-Host ("  {0,-38} fallos={1} avisos={2}" -f $caso.Caso,
            @($sobrante.Problemas).Count, @($sobrante.Avisos).Count)
        if (@($sobrante.Problemas).Count -ne $caso.Fallos) {
            $problemas += "$($caso.Caso): esperaba $($caso.Fallos) fallo(s) y dio $(@($sobrante.Problemas).Count)"
        }
        if (@($sobrante.Avisos).Count -ne $caso.Avisos) {
            $problemas += "$($caso.Caso): esperaba $($caso.Avisos) aviso(s) y dio $(@($sobrante.Avisos).Count)"
        }
        $textoSobrante = (@(@($sobrante.Problemas) | ForEach-Object { $_.Texto }) + @($sobrante.Avisos)) -join ' '
        if ($caso.Cita -ne '' -and $textoSobrante -notmatch [regex]::Escape($caso.Cita)) {
            $problemas += "$($caso.Caso): el informe no nombra el proceso $($caso.Cita): $textoSobrante"
        }
        if ($caso.Cita -eq '' -and $textoSobrante -ne '') {
            $problemas += "$($caso.Caso): sin procesos vivos no tiene que haber texto: $textoSobrante"
        }
    }
    # Un ajeno vivo no puede sacar la puerta del verde: es la diferencia del 673.
    $soloAjenos = Get-VeredictoProcesosSobrantes -Procesos @($forjados[2]) `
        -PidsPropios $pidsPropiosForjados -Bandera '--forjada'
    $fallosArnesAjenos = @($soloAjenos.Problemas | Where-Object { $_.Tipo -eq 'ARNES' }).Count
    $codigoAjenos = Get-CodigoDeSalida -FallosCodigo 0 -FallosArnes $fallosArnesAjenos
    Write-Host ("  {0,-38} codigo={1}" -f 'proceso ajeno vivo en la puerta', $codigoAjenos)
    if ($codigoAjenos -ne 0) {
        $problemas += "un proceso Godot ajeno vivo tiene que dar codigo 0 y dio $codigoAjenos"
    }

    Write-Host ''
    # La autoprueba no lanza procesos: su evidencia es el veredicto de sus casos
    # y la lista de problemas. Se escribe igual, tambien cuando sale en rojo,
    # porque el paquete pide el registro de toda ejecucion, no solo de las verdes.
    $pasoAutoprueba = Add-PasoEvidencia -Nombre 'autoprueba-codigos' `
        -Comando ((Get-ComandoDeLaCorrida -Parametros $PSBoundParameters)) `
        -Codigo $(if ($problemas.Count -gt 0) { $codigoFalloCodigo } else { $codigoVerde }) `
        -Termino $true -Duracion 0 `
        -Salida @("autoprueba de codigos: $($problemas.Count) problema(s); no lanza procesos") `
        -Errores @($problemas | ForEach-Object { "[rojo] $_" }) `
        -Estado $(if ($problemas.Count -gt 0) { 'FALLIDO' } else { 'OK' }) `
        -Detalle 'forja corridas y mide decisiones: no ejecuta build, suite ni escenas'

    # El registro tiene su propia comprobacion. Se mira el disco y no lo que
    # devolvio la funcion: si la escritura se rompe, la funcion puede devolver
    # null y una comprobacion que dependa de ese valor se saltaria sola. Con la
    # carpeta creada, el manifiesto tiene que tener su SHA y al menos un paso, y
    # tiene que haber el stdout de ese paso. Si la carpeta no se pudo crear, se
    # avisa y no se falla: el registro no decide el veredicto de la puerta.
    if ($null -ne $script:evidencia) {
        $carpetaEvidencia = $script:evidencia.Carpeta
        $manifiestoEvidencia = Join-Path $carpetaEvidencia 'ejecucion.txt'
        $textoManifiesto = if (Test-Path -LiteralPath $manifiestoEvidencia) {
            Get-Content -LiteralPath $manifiestoEvidencia -Raw
        } else { '' }
        $archivosSalida = @(Get-ChildItem -LiteralPath $carpetaEvidencia -Filter '*.stdout.txt' -File `
                -ErrorAction SilentlyContinue)
        $archivosError = @(Get-ChildItem -LiteralPath $carpetaEvidencia -Filter '*.stderr.txt' -File `
                -ErrorAction SilentlyContinue)

        if ($archivosSalida.Count -lt 1 -or $archivosError.Count -lt 1) {
            $problemas += "el registro de evidencias no dejo los dos archivos del paso en $carpetaEvidencia"
        }
        if ($textoManifiesto -notmatch '(?m)^paso: ') {
            $problemas += "el manifiesto de $carpetaEvidencia no tiene ningun paso escrito"
        }
        if ($textoManifiesto -notmatch '(?m)^sha: ') {
            $problemas += "el manifiesto de $carpetaEvidencia no tiene el SHA"
        }
    }
    else {
        Write-Host '  [aviso] esta corrida no deja registro de evidencias: no se pudo crear la carpeta.' -ForegroundColor Yellow
    }

    if ($problemas.Count -gt 0) {
        foreach ($problema in $problemas) { Write-Host "  [rojo] $problema" -ForegroundColor Red }
        Write-Host "[rojo] autoprueba de codigos FALLIDA: $($problemas.Count) problema(s)." -ForegroundColor Red
        Close-Evidencia -Codigo $codigoFalloCodigo -Nota 'autoprueba de codigos fallida'
        exit $codigoFalloCodigo
    }

    Write-Host ("[verde] autoprueba de codigos OK: {0} verde, {1} fallo del codigo, {2} fallo del arnes." -f
        $codigoVerde, $codigoFalloCodigo, $codigoFalloArnes) -ForegroundColor Green
    Close-Evidencia -Codigo $codigoVerde -Nota 'autoprueba de codigos OK'
    exit $codigoVerde
}

Push-Location $raiz
try {
    Escribir-Titulo "Directorio de trabajo"
    Write-Host $raiz

    # 0. Localizacion de Godot. Se resuelve antes del build para poder avisar
    #    temprano, pero el fallo se informa despues de la suite: saber si el
    #    nucleo esta verde sigue siendo util aunque falten las escenas.
    $godot = Resolve-RutaGodot -RutaExplicita $RutaGodot
    Set-DatoEvidencia -Clave 'godot' -Valor $godot.Ruta
    Set-DatoEvidencia -Clave 'godot_origen' -Valor $godot.Origen

    # 1. Compilacion. Si falla, se corta: sin binarios no hay nada que verificar.
    Escribir-Titulo "dotnet build Ors.slnx"
    $dotnet = (Get-Command -Name 'dotnet' -CommandType Application -ErrorAction SilentlyContinue |
        Select-Object -First 1).Source
    if ([string]::IsNullOrWhiteSpace($dotnet)) {
        Write-Host '[arnes] no se encontro dotnet en el PATH: no hay build ni suite.' -ForegroundColor Red
        $fallosArnes++
        Write-Host "[arnes] verificacion NO CONCLUYENTE (codigo $codigoFalloArnes): falta el SDK de .NET." -ForegroundColor Red
        Close-Evidencia -Codigo $codigoFalloArnes -Nota 'no se encontro dotnet en el PATH'
        exit $codigoFalloArnes
    }

    $corridaBuild = Invoke-ProcesoConLimite -Archivo $dotnet -Argumentos @('build', 'Ors.slnx') `
        -Segundos $limiteSegundosBuild -Nombre 'build'
    foreach ($linea in $corridaBuild.SalidaCompleta) { Write-Host $linea }
    $codigoBuild = $corridaBuild.Codigo
    if (-not $corridaBuild.Termino) {
        Write-Host "[arnes] el build no termino en ${limiteSegundosBuild}s: proceso matado." -ForegroundColor Red
        $fallosArnes++
        Write-Host "[arnes] verificacion NO CONCLUYENTE (codigo $codigoFalloArnes): el build no termino." -ForegroundColor Red
        Close-Evidencia -Codigo $codigoFalloArnes -Nota 'build cortado por el tope'
        exit $codigoFalloArnes
    }
    if ($codigoBuild -ne 0) {
        Write-Host "[rojo] build fallido con codigo $codigoBuild. No se ejecuta nada mas." -ForegroundColor Red
        Write-Host "[rojo] verificacion FALLIDA (codigo $codigoFalloCodigo): el codigo no compila." -ForegroundColor Red
        Close-Evidencia -Codigo $codigoFalloCodigo -Nota 'build fallido'
        exit $codigoFalloCodigo
    }
    Write-Host "[verde] build OK (codigo 0)" -ForegroundColor Green

    # 2. Suite del nucleo. La decision se toma por codigo de salida; el texto de
    #    la linea final solo se imprime como informacion (cambia con el idioma).
    #    La suite pasa por el mismo lanzador que las escenas para que su stdout y
    #    su stderr queden separados en el registro: el fallo intermitente del 599
    #    no se pudo diagnosticar justamente porque no se guardaban.
    Escribir-Titulo "dotnet test"
    $corridaSuite = Invoke-ProcesoConLimite -Archivo $dotnet -Argumentos @('test') `
        -Segundos $limiteSegundosSuite -Nombre 'suite'
    $salidaTest = @($corridaSuite.SalidaCompleta)
    foreach ($linea in $salidaTest) { Write-Host $linea }
    $codigoTest = $corridaSuite.Codigo
    Write-Host ''
    Write-Host "linea final: $(Get-UltimaLinea $salidaTest)"
    if ($codigoTest -eq 0) {
        Write-Host "[verde] suite OK (codigo 0)" -ForegroundColor Green
    }
    elseif (-not $corridaSuite.Termino) {
        Write-Host "[arnes] la suite no termino en ${limiteSegundosSuite}s: proceso matado." -ForegroundColor Red
        $fallosArnes++
    }
    else {
        Write-Host "[rojo] suite FALLIDA (codigo $codigoTest)" -ForegroundColor Red
        $fallos++
    }

    if ($saltearEscenas) {
        Escribir-Titulo "Modo sin escenas ($motivoSalteo)"
        Write-Host "Salteo pedido en la linea de comandos. No se ejecutan estas $($banderasEscena.Count) verificaciones de escena:"
        Write-Host "  $($banderasEscena -join ' ')"
        if ($fallos -gt 0) {
            Write-Veredicto -FallosCodigo $fallos -FallosArnes $fallosArnes
            exit (Get-CodigoDeSalida -FallosCodigo $fallos -FallosArnes $fallosArnes)
        }
        Write-Host '[nucleo] verde del NUCLEO unicamente: build y suite OK. Las escenas NO se ejecutaron.' -ForegroundColor Yellow
        exit $codigoVerde
    }

    # 3. Autotests de escena. Sin binario no hay escenas y tampoco hay verde:
    #    el salteo silencioso convertia "no pude probar" en "todo paso". Sin el
    #    ensamblado de Ors.Game, la escena no falla: queda viva hasta que la mata
    #    el tope, asi que tambien es un fallo del arnes y se informa antes de
    #    lanzar la primera.
    if ([string]::IsNullOrWhiteSpace($godot.Ruta)) {
        Write-FalloGodot -Motivo $godot.Error
        $fallosArnes++
        Write-Veredicto -FallosCodigo $fallos -FallosArnes $fallosArnes
        exit (Get-CodigoDeSalida -FallosCodigo $fallos -FallosArnes $fallosArnes)
    }

    Escribir-Titulo "Godot encontrado ($($godot.Origen))"
    Write-Host $godot.Ruta

    $ensamblado = Join-Path $raiz 'game\.godot\mono\temp\bin\Debug\Ors.Game.dll'
    if (-not (Test-EnsambladoJuego -Ruta $ensamblado)) {
        Write-Host ''
        Write-Host "[arnes] falta el ensamblado que cargan las escenas: $ensamblado" -ForegroundColor Red
        Write-Host '        Sin el, Godot no instancia la escena y el proceso queda vivo sin codigo de salida.'
        Write-Host '        Ese cuelgue se lee como un fallo de la escena, y no lo es: es el arnes.'
        Write-Host '        Correr dotnet build Ors.slnx y volver a probar.'
        $fallosArnes++
        Write-Veredicto -FallosCodigo $fallos -FallosArnes $fallosArnes
        exit (Get-CodigoDeSalida -FallosCodigo $fallos -FallosArnes $fallosArnes)
    }

    foreach ($bandera in $autotests) {
        if (-not (Test-BanderaImplementada -Bandera $bandera)) {
            Escribir-Aviso "el autotest $bandera no esta implementado en game/Scripts; se saltea."
            $resultados += [pscustomobject]@{
                Autotest = $bandera
                Resultado = 'SALTEADO'
                Codigo = '-'
                Detalle = 'no implementado en game/Scripts'
            }
            continue
        }

        # Item 649 y 623: todas las escenas corren con un `APPDATA` propio y la
        # huella del jugador comparada antes/despues. Solo las de
        # $escenasConVentana esperan a que no quede ningun Godot vivo; el resto
        # sigue en `--headless`, que es su forma medible, ya sin compartir la
        # carpeta del jugador entre worktrees.
        $limiteDeEstaEscena = $limiteSegundos
        if ($escenasConVentana -contains $bandera) {
            $limiteDeEstaEscena = $segundosEscenaConVentana
            Escribir-Titulo "Godot con ventana $bandera (limite ${limiteDeEstaEscena}s, APPDATA propio)"
            $conVentana = Invoke-EscenaConVentana -Bandera $bandera -ArchivoGodot $godot.Ruta `
                -Segundos $segundosEscenaConVentana -SegundosEspera $segundosEsperaGodot
            foreach ($problema in @($conVentana.Problemas)) {
                Write-Host "  [$($problema.Tipo.ToLower())] $($problema.Texto)" -ForegroundColor Red
                Add-Fallo $problema.Tipo
            }
            # Un proceso Godot ajeno vivo se informa con su PID y su nombre y no
            # suma un fallo: no lo lanzo esta corrida (item 673).
            foreach ($aviso in @($conVentana.Avisos)) {
                Write-Host "  [ajeno] $aviso" -ForegroundColor Yellow
            }
            $corrida = $conVentana.Corrida
            if ($null -eq $corrida) {
                if (-not [string]::IsNullOrWhiteSpace($conVentana.NoMedido)) {
                    # No se lanzo por una causa que no es de esta corrida, como un
                    # Godot ajeno que no se desocupa: se publica NO_MEDIDO con la
                    # causa. No es un verde y tampoco un rojo del arnes.
                    Write-Host "  [no-medido] $($conVentana.NoMedido)" -ForegroundColor Yellow
                    $resultados += [pscustomobject]@{
                        Autotest  = $bandera
                        Resultado = 'NO_MEDIDO'
                        Codigo    = '-'
                        Detalle   = "$($conVentana.NoMedido)"
                    }
                    continue
                }
                # No se lanzo: no hay escena que medir. Se informa como arnes y
                # no se inventa un estado que parezca medido.
                $primerProblema = @($conVentana.Problemas) | Select-Object -First 1
                $resultados += [pscustomobject]@{
                    Autotest  = $bandera
                    Resultado = 'ARNES'
                    Codigo    = '-'
                    Detalle   = $(if ($null -ne $primerProblema) { "$($primerProblema.Texto)" } else { 'no se pudo lanzar' })
                }
                continue
            }
        }
        else {
            Escribir-Titulo "Godot --headless $bandera (limite ${limiteSegundos}s, APPDATA aislado)"
            $aislada = Invoke-EscenaAislada -Nombre $bandera -ArchivoGodot $godot.Ruta `
                -Argumentos @('--headless', '--path', 'game', '--', $bandera) `
                -Segundos $limiteSegundos
            foreach ($problema in @($aislada.Problemas)) {
                Write-Host "  [$($problema.Tipo.ToLower())] $($problema.Texto)" -ForegroundColor Red
                Add-Fallo $problema.Tipo
            }
            # Una fecha movida por un Godot ajeno en la ventana se informa con su
            # PID y su nombre y no suma fallo (item 694).
            foreach ($aviso in @($aislada.Avisos)) {
                Write-Host "  [ajeno] $aviso" -ForegroundColor Yellow
            }
            $corrida = $aislada.Corrida
            if ($null -eq $corrida) {
                # El scratch no se pudo crear: no hay escena que medir. Se informa
                # como arnes y no se inventa un estado que parezca medido.
                $primerProblema = @($aislada.Problemas) | Select-Object -First 1
                $resultados += [pscustomobject]@{
                    Autotest  = $bandera
                    Resultado = 'ARNES'
                    Codigo    = '-'
                    Detalle   = $(if ($null -ne $primerProblema) { "$($primerProblema.Texto)" } else { 'no se pudo lanzar' })
                }
                continue
            }
        }

        $veredicto = Get-EstadoCorrida -Corrida $corrida -Limite $limiteDeEstaEscena
        $estado = $veredicto.Estado
        $detalle = $veredicto.Detalle
        if ($veredicto.Errores.Count -gt 0) {
            $erroresEscena += [pscustomobject]@{ Autotest = $bandera; Lineas = $veredicto.Errores }
            foreach ($linea in $veredicto.Errores) {
                Write-Host "  [error] $linea" -ForegroundColor Red
            }
        }
        if ($veredicto.Fugas.Count -gt 0) {
            $fugasEscena += [pscustomobject]@{ Autotest = $bandera; Lineas = $veredicto.Fugas }
            foreach ($linea in $veredicto.Fugas) {
                Write-Host "  [fuga] $linea" -ForegroundColor Red
            }
        }
        if ($veredicto.Avisos.Count -gt 0) {
            $avisosEscena += [pscustomobject]@{ Autotest = $bandera; Lineas = $veredicto.Avisos }
            foreach ($linea in $veredicto.Avisos) {
                Write-Host "  [aviso] $linea" -ForegroundColor Yellow
            }
        }
        if ($veredicto.Errores.Count -eq 0 -and $veredicto.Fugas.Count -eq 0 -and $detalle -ne '') {
            # Con lineas de fallo el detalle es el mismo mensaje: no se repite.
            Write-Host "  $detalle"
        }
        # NO_MEDIDO no suma al veredicto: la escena salio con 0 y dijo que no pudo
        # medir una regla. Cuenta aparte, y el resumen lo nombra.
        if ($estado -notin @('OK', 'NO_MEDIDO')) { Add-Fallo $estado }

        # Item 615: NO_MEDIDO no es un fallo -la escena salio con 0 y dijo que no
        # pudo medir una regla- y tampoco es un verde. Se cuenta aparte: no suma
        # al veredicto y el resumen lo nombra, para que una familia que se salta
        # a si misma no quede contada como verificada.
        if ($estado -eq 'NO_MEDIDO') {
            foreach ($linea in @(Get-LineasDeNoMedido (@($corrida.Salida) + @($corrida.Errores)))) {
                Write-Host "  [no-medido] $linea" -ForegroundColor Yellow
            }
        }

        $color = if ($estado -eq 'OK') { 'Green' } elseif ($estado -eq 'NO_MEDIDO') { 'Yellow' } else { 'Red' }
        Write-Host "[$($estado.ToLower())] $bandera codigo=$($corrida.Codigo)" -ForegroundColor $color

        $resultados += [pscustomobject]@{
            Autotest = $bandera
            Resultado = $estado
            Codigo = $corrida.Codigo
            Detalle = $detalle
        }
    }

    # 4. Autotests con escena explicita.
    #
    #    Motivo: la escena principal (Menu.tscn) no ejecuta estos autotests ni
    #    termina el bucle por si sola, asi que lanzarlos sobre ella deja el
    #    proceso colgado hasta que se lo mata. Cada uno trae su escena: el
    #    editor corre Editor.RunEditorSelfTest y el clic con Alt corre
    #    Main.StartClickSelfTest; los dos imprimen su linea y llaman a Quit.
    foreach ($explicita in $escenasExplicitas) {
        $banderaExplicita = $explicita.Bandera
        if (-not (Test-BanderaImplementada -Bandera $banderaExplicita)) {
            Escribir-Aviso "el autotest $banderaExplicita no esta implementado en game/Scripts; se saltea."
            $resultados += [pscustomobject]@{
                Autotest = $banderaExplicita
                Resultado = 'SALTEADO'
                Codigo = '-'
                Detalle = 'no implementado en game/Scripts'
            }
            continue
        }

        $conservarScratchExplicita = $banderaExplicita -eq '--c22-drop-test'
        $carpetaScratchExplicita = if ($banderaExplicita -eq '--c22-reopen-test') {
            $scratchReaperturaC22
        }
        else { '' }

        # La reapertura sin el cierre previo no mide otro caso: falta el estado
        # que tenia que escribir la primera escena. Es un fallo del arnes.
        if ($banderaExplicita -eq '--c22-reopen-test' -and
            [string]::IsNullOrWhiteSpace($carpetaScratchExplicita)) {
            $detalleReapertura = 'no hay APPDATA compartido: --c22-drop-test no dejo un scratch para reabrir'
            Write-Host "  [arnes] $detalleReapertura" -ForegroundColor Red
            Add-Fallo 'ARNES'
            $resultados += [pscustomobject]@{
                Autotest = $banderaExplicita
                Resultado = 'ARNES'
                Codigo = '-'
                Detalle = $detalleReapertura
            }
            continue
        }

        Escribir-Titulo "Godot --headless $($explicita.Escena) $banderaExplicita (limite ${limiteSegundos}s, APPDATA aislado)"
        $aisladaExplicita = Invoke-EscenaAislada -Nombre $banderaExplicita -ArchivoGodot $godot.Ruta `
            -Argumentos @('--headless', '--path', 'game', $explicita.Escena, '--', $banderaExplicita) `
            -Segundos $limiteSegundos -CarpetaScratch $carpetaScratchExplicita `
            -ConservarScratch:$conservarScratchExplicita
        if ($conservarScratchExplicita) {
            $scratchReaperturaC22 = $aisladaExplicita.Scratch
        }
        elseif ($banderaExplicita -eq '--c22-reopen-test') {
            $scratchReaperturaC22 = ''
        }
        foreach ($problema in @($aisladaExplicita.Problemas)) {
            Write-Host "  [$($problema.Tipo.ToLower())] $($problema.Texto)" -ForegroundColor Red
            Add-Fallo $problema.Tipo
        }
        # Misma distincion que en las banderas de la lista (item 694).
        foreach ($aviso in @($aisladaExplicita.Avisos)) {
            Write-Host "  [ajeno] $aviso" -ForegroundColor Yellow
        }
        $corridaExplicita = $aisladaExplicita.Corrida
        if ($null -eq $corridaExplicita) {
            $primerProblema = @($aisladaExplicita.Problemas) | Select-Object -First 1
            $resultados += [pscustomobject]@{
                Autotest  = $banderaExplicita
                Resultado = 'ARNES'
                Codigo    = '-'
                Detalle   = $(if ($null -ne $primerProblema) { "$($primerProblema.Texto)" } else { 'no se pudo lanzar' })
            }
            continue
        }

        $veredictoExplicita = Get-EstadoCorrida -Corrida $corridaExplicita -Limite $limiteSegundos
        $estadoExplicita = $veredictoExplicita.Estado
        $detalleExplicita = $veredictoExplicita.Detalle
        if ($veredictoExplicita.Errores.Count -gt 0) {
            $erroresEscena += [pscustomobject]@{ Autotest = $banderaExplicita; Lineas = $veredictoExplicita.Errores }
            foreach ($linea in $veredictoExplicita.Errores) {
                Write-Host "  [error] $linea" -ForegroundColor Red
            }
        }
        if ($veredictoExplicita.Fugas.Count -gt 0) {
            $fugasEscena += [pscustomobject]@{ Autotest = $banderaExplicita; Lineas = $veredictoExplicita.Fugas }
            foreach ($linea in $veredictoExplicita.Fugas) {
                Write-Host "  [fuga] $linea" -ForegroundColor Red
            }
        }
        if ($veredictoExplicita.Avisos.Count -gt 0) {
            $avisosEscena += [pscustomobject]@{ Autotest = $banderaExplicita; Lineas = $veredictoExplicita.Avisos }
            foreach ($linea in $veredictoExplicita.Avisos) {
                Write-Host "  [aviso] $linea" -ForegroundColor Yellow
            }
        }
        if ($veredictoExplicita.Errores.Count -eq 0 -and $veredictoExplicita.Fugas.Count -eq 0 `
                -and $detalleExplicita -ne '') {
            Write-Host "  $detalleExplicita"
        }
        if ($estadoExplicita -notin @('OK', 'NO_MEDIDO')) { Add-Fallo $estadoExplicita }

        if ($estadoExplicita -eq 'NO_MEDIDO') {
            foreach ($linea in @(Get-LineasDeNoMedido (@($corridaExplicita.Salida) + @($corridaExplicita.Errores)))) {
                Write-Host "  [no-medido] $linea" -ForegroundColor Yellow
            }
        }

        $colorExplicita = if ($estadoExplicita -eq 'OK') { 'Green' } `
            elseif ($estadoExplicita -eq 'NO_MEDIDO') { 'Yellow' } else { 'Red' }
        Write-Host "[$($estadoExplicita.ToLower())] $banderaExplicita codigo=$($corridaExplicita.Codigo)" -ForegroundColor $colorExplicita

        $resultados += [pscustomobject]@{
            Autotest = $banderaExplicita
            Resultado = $estadoExplicita
            Codigo = $corridaExplicita.Codigo
            Detalle = $detalleExplicita
        }
    }

    # 5. Escenas de perfil (--perf-test).
    #
    #    La escena trae dos veredictos y aca se aplican los dos, no uno.
    #
    #    El digest del resumen estable no depende de la maquina: sale del
    #    catalogo y de la geometria. Decide siempre, con o sin -Perfil. Si el
    #    resumen deriva -una pieza menos en el catalogo, un paso que no corrio,
    #    otro terreno, el cache que deja de acertar- el codigo de salida es 1 y
    #    la puerta se pone roja. Sacarlo de la puerta junto con el presupuesto,
    #    como paso el 29/11/2026, dejaba el invariante sin diente: el perfil
    #    seguia midiendo, pero nada volvia a morder por defecto.
    #
    #    El presupuesto de tiempos si depende de la maquina: la escena mide
    #    ventanas de 4 a 8 ms -100 tramos de terreno, 8000 consultas de altura-
    #    y las infla una pausa del planificador o del recolector. Medido el
    #    29/11/2026 en esta maquina, con 16 procesos mas saturando los 8 hilos
    #    logicos: 2 de 8 corridas dieron consulta=0,49 us/altura contra un techo
    #    de 0,36 -3,9 ms medidos contra 3,0- sin que se moviera ninguna otra
    #    medicion ni el digest. Con la maquina tranquila la misma corrida da
    #    0,05. Una puerta que se pone roja por eso deja de discriminar. Por eso
    #    la escena solo mete el presupuesto en el codigo de salida cuando recibe
    #    --perfil, que es lo que agrega -Perfil: esa es la corrida que se usa
    #    para medir en serio, a mano, cuando una optimizacion entra.
    #
    #    Que se conserva: la escena se corre en todas las corridas y sus numeros
    #    se imprimen enteros, porque el valor del perfil es el numero. Un
    #    ERROR:, una fuga de recursos o un cuelgue deciden siempre.
    foreach ($bandera in $perfiles) {
        if (-not (Test-BanderaImplementada -Bandera $bandera)) {
            Escribir-Aviso "el autotest $bandera no esta implementado en game/Scripts; se saltea."
            $resultados += [pscustomobject]@{
                Autotest = $bandera
                Resultado = 'SALTEADO'
                Codigo = '-'
                Detalle = 'no implementado en game/Scripts'
            }
            continue
        }

        # -Perfil viaja como --perfil despues del separador, para que la escena
        # sepa que el presupuesto decide. Sin la bandera la invocacion es la de
        # siempre: --headless --path game -- --perf-test.
        $argumentosPerfil = @('--headless', '--path', 'game', '--', $bandera)
        if ($Perfil.IsPresent) { $argumentosPerfil += '--perfil' }

        Escribir-Titulo "Godot --headless $bandera (perfil, limite ${limiteSegundos}s, APPDATA aislado)"
        $aisladaPerfil = Invoke-EscenaAislada -Nombre $bandera -ArchivoGodot $godot.Ruta `
            -Argumentos $argumentosPerfil `
            -Segundos $limiteSegundos
        foreach ($problema in @($aisladaPerfil.Problemas)) {
            Write-Host "  [$($problema.Tipo.ToLower())] $($problema.Texto)" -ForegroundColor Red
            Add-Fallo $problema.Tipo
        }
        # Misma distincion que en las banderas de la lista (item 694).
        foreach ($aviso in @($aisladaPerfil.Avisos)) {
            Write-Host "  [ajeno] $aviso" -ForegroundColor Yellow
        }
        $corridaPerfil = $aisladaPerfil.Corrida
        if ($null -eq $corridaPerfil) {
            $primerProblema = @($aisladaPerfil.Problemas) | Select-Object -First 1
            $resultados += [pscustomobject]@{
                Autotest  = $bandera
                Resultado = 'ARNES'
                Codigo    = '-'
                Detalle   = $(if ($null -ne $primerProblema) { "$($primerProblema.Texto)" } else { 'no se pudo lanzar' })
            }
            continue
        }

        $veredictoPerfil = Get-EstadoCorrida -Corrida $corridaPerfil -Limite $limiteSegundos

        # Los numeros del perfil se imprimen enteros: son la razon de ser de la
        # escena y no caben en la columna de detalle del resumen. La linea
        # PERFTEST veredicto dice cual de los dos veredictos fallo.
        foreach ($linea in $corridaPerfil.Salida) {
            if ("$linea" -match '^PERFTEST') { Write-Host "  $linea" }
        }

        if ($veredictoPerfil.Errores.Count -gt 0) {
            $erroresEscena += [pscustomobject]@{ Autotest = $bandera; Lineas = $veredictoPerfil.Errores }
            foreach ($linea in $veredictoPerfil.Errores) {
                Write-Host "  [error] $linea" -ForegroundColor Red
            }
        }
        if ($veredictoPerfil.Fugas.Count -gt 0) {
            $fugasEscena += [pscustomobject]@{ Autotest = $bandera; Lineas = $veredictoPerfil.Fugas }
            foreach ($linea in $veredictoPerfil.Fugas) {
                Write-Host "  [fuga] $linea" -ForegroundColor Red
            }
        }
        if ($veredictoPerfil.Avisos.Count -gt 0) {
            $avisosEscena += [pscustomobject]@{ Autotest = $bandera; Lineas = $veredictoPerfil.Avisos }
            foreach ($linea in $veredictoPerfil.Avisos) {
                Write-Host "  [aviso] $linea" -ForegroundColor Yellow
            }
        }

        # El codigo de salida ya distingue los dos casos, porque la escena los
        # separa: sin --perfil solo puede salir distinto de 0 por el digest o
        # por la medicion, y entonces decide; con --perfil tambien por el
        # presupuesto, y entonces tambien decide. El presupuesto se lee de la
        # linea PERFTEST veredicto para informarlo como [perfil] cuando salio
        # fuera de rango sin decidir. El estado de la tabla dice cual de los dos
        # criterios se aplico: PERFIL es "presupuesto fuera y no cuenta",
        # FALLIDO es "cuenta para el veredicto".
        $estadoPerfil = $veredictoPerfil.Estado
        $fueraDePresupuesto = @($corridaPerfil.Salida |
                Where-Object { "$_" -match '^PERFTEST veredicto .*presupuesto=fuera' }).Count -gt 0

        $resultadoPerfil = $estadoPerfil
        if ($estadoPerfil -eq 'OK' -and $fueraDePresupuesto) {
            $resultadoPerfil = 'PERFIL'
            $perfilEnRojo++
            Write-Host '  [perfil] presupuesto fuera de rango: no decide esta puerta. Correr con -Perfil para decidir con el.' -ForegroundColor Yellow
        }
        if ($resultadoPerfil -ne 'OK' -and $resultadoPerfil -ne 'PERFIL') { Add-Fallo $resultadoPerfil }

        $colorPerfil = if ($resultadoPerfil -eq 'OK') { 'Green' } elseif ($resultadoPerfil -eq 'PERFIL') { 'Yellow' } else { 'Red' }
        Write-Host "[$($resultadoPerfil.ToLower())] $bandera codigo=$($corridaPerfil.Codigo)" -ForegroundColor $colorPerfil

        $resultados += [pscustomobject]@{
            Autotest = $bandera
            Resultado = $resultadoPerfil
            Codigo = $corridaPerfil.Codigo
            Detalle = $veredictoPerfil.Detalle
        }
    }

    # 6. Tabla final.
    Escribir-Titulo "Resumen: autotest | resultado"
    $resultados | Format-Table -Property Autotest, Resultado, Codigo, Detalle -AutoSize | Out-String -Width 200 | Write-Host

    # 6b. Lineas ERROR: enteras. La tabla recorta el detalle, y el mensaje es lo
    #     unico que dice que fallo: se imprime completo por escena.
    if ($erroresEscena.Count -gt 0) {
        Escribir-Titulo "Errores registrados por las escenas (cuentan como fallo)"
        foreach ($entrada in $erroresEscena) {
            foreach ($linea in $entrada.Lineas) {
                Write-Host "  $($entrada.Autotest): $linea" -ForegroundColor Red
            }
        }
    }

    # 6c. Fugas enteras. Van aparte de los ERROR: porque no lo son: el motor las
    #     escribe como WARNING: y la escena sale con codigo 0. Antes de este
    #     arreglo eran invisibles, y por eso una escena que dejaba nodos vivos
    #     se informaba en verde.
    if ($fugasEscena.Count -gt 0) {
        Escribir-Titulo "Fugas registradas por las escenas (cuentan como fallo)"
        foreach ($entrada in $fugasEscena) {
            foreach ($linea in $entrada.Lineas) {
                Write-Host "  $($entrada.Autotest): $linea" -ForegroundColor Red
            }
        }
    }

    # 6d. Advertencias que no son fuga: no cambian el veredicto, pero se listan
    #     con su motivo para que un sintoma nuevo no pase inadvertido.
    if ($avisosEscena.Count -gt 0) {
        Escribir-Titulo "Advertencias que no cambian el veredicto"
        foreach ($entrada in $avisosEscena) {
            foreach ($linea in $entrada.Lineas) {
                $motivo = Get-MotivoAviso -Linea $linea
                Write-Host "  $($entrada.Autotest): $linea" -ForegroundColor Yellow
                Write-Host "      motivo: $motivo"
            }
        }
    }

    # Cuando una escena salio con codigo 0 y aun asi se declaro fallida —un
    # ERROR:, una fuga o su propia marca de fallo—, el veredicto lo dice: el
    # codigo de salida solo no explica ese fallo.
    $codigoCeroConFallo = @($resultados | Where-Object { $_.Resultado -eq 'FALLIDO' -and $_.Codigo -eq 0 })
    if ($codigoCeroConFallo.Count -gt 0) {
        $nombres = ($codigoCeroConFallo | ForEach-Object { $_.Autotest }) -join ' '
        Write-Host ("[rojo] salieron con codigo 0 y se declararon fallidas (ERROR:, fuga o marca propia): " +
            $nombres) -ForegroundColor Red
    }

    # Un documento puede listar una seccion que el codigo ya no imprime: paso el
    # 29/11/2026 con las tablas de nodo y paracaidas, y nadie lo vio porque la
    # prueba se fue junto con el codigo. Se cruzan las secciones MIXEDTEST que
    # PRUEBAS.md promete contra los GD.Print de las escenas. Es estatico: no
    # corre Godot y no depende de que la escena acierte a imprimir.
    $textoPruebas = Get-Content (Join-Path $raiz 'PRUEBAS.md') -Raw
    $prometidas = @([regex]::Matches($textoPruebas, 'MIXEDTEST\s+([0-9]+[a-z]?)') |
        ForEach-Object { $_.Groups[1].Value } | Sort-Object -Unique)
    $fuenteEscenas = ((Get-ChildItem (Join-Path $raiz 'game/Scripts') -Filter 'SelfTest*.cs' |
        ForEach-Object { Get-Content $_.FullName -Raw }) -join "`n")
    $impresas = @([regex]::Matches($fuenteEscenas, 'MIXEDTEST\s+([0-9]+[a-z]?)') |
        ForEach-Object { $_.Groups[1].Value } | Sort-Object -Unique)
    $sinImprimir = @($prometidas | Where-Object { $impresas -notcontains $_ })
    if ($sinImprimir.Count -gt 0) {
        Write-Host ("[rojo] PRUEBAS.md promete secciones MIXEDTEST que el codigo no imprime: " +
            ($sinImprimir -join ', ')) -ForegroundColor Red
        $fallos++
    }
    else {
        Write-Host ("  mixedtest: {0} secciones prometidas y todas impresas" -f $prometidas.Count)
    }

    # El README no lo regenera cerrar.ps1, y su cifra de verificaciones de escena
    # se quedo en diecisiete cuando el gate ya corria veinticuatro. Se cruza contra
    # las escenas que lista verify.ps1, que es la fuente viva.
    $textoReadme = Get-Content (Join-Path $raiz 'README.md') -Raw
    $cifraReadme = [regex]::Match($textoReadme, '(\d+)\s+verificaciones de escena')
    if ($cifraReadme.Success -and $banderasEscena.Count -gt 0 -and
        [int]$cifraReadme.Groups[1].Value -ne $banderasEscena.Count) {
        Write-Host ("[rojo] README.md dice {0} verificaciones de escena y hay {1} escenas" -f
            $cifraReadme.Groups[1].Value, $banderasEscena.Count) -ForegroundColor Red
        $fallos++
    }
    elseif ($cifraReadme.Success) {
        Write-Host ("  readme: {0} verificaciones de escena, coincide con las escenas" -f
            $cifraReadme.Groups[1].Value)
    }

    if ((Get-CodigoDeSalida -FallosCodigo $fallos -FallosArnes $fallosArnes) -ne $codigoVerde) {
        Write-Veredicto -FallosCodigo $fallos -FallosArnes $fallosArnes
        exit (Get-CodigoDeSalida -FallosCodigo $fallos -FallosArnes $fallosArnes)
    }

    # El presupuesto del perfil no decide la puerta sin -Perfil, pero su rojo no
    # se esconde: se dice con el comando que lo hace decidir, para que la
    # decision sea explicita. El digest ya decidio arriba y no aparece aca.
    if ($perfilEnRojo -gt 0) {
        Write-Host "[perfil] $perfilEnRojo corrida(s) con el presupuesto fuera de rango." -ForegroundColor Yellow
        Write-Host '         No cuentan como fallo: miden tiempos de la maquina. Para decidir con ellas:' -ForegroundColor Yellow
        Write-Host '         pwsh -File tools/verify.ps1 -Perfil' -ForegroundColor Yellow
    }

    # El resumen distingue tres estados: completo, parcial (alguna bandera no
    # existe en el codigo) y nucleo solo (escenas salteadas a proposito). El
    # presupuesto del perfil cuenta como verificacion corrida cuando salio en
    # verde, y no suma cuando salio fuera de rango sin decidir: ahi informa la
    # linea [perfil] de arriba.
    $corridas = @($resultados | Where-Object { $_.Resultado -notin @('SALTEADO', 'PERFIL') }).Count
    $sinCorrer = @($resultados | Where-Object { $_.Resultado -eq 'SALTEADO' }).Count
    $sinMedir = @($resultados | Where-Object { $_.Resultado -eq 'NO_MEDIDO' }).Count
    if ($sinCorrer -gt 0) {
        Write-Host ("[parcial] verde PARCIAL: build, suite y $($corridas - $sinMedir) verificaciones de escena OK; $sinCorrer no se ejecutaron.") -ForegroundColor Yellow
        if ($sinMedir -gt 0) { Write-Veredicto -NoMedidas $sinMedir }
        exit $codigoVerde
    }

    # Con una escena NO_MEDIDA el resumen no puede decir "COMPLETA en verde":
    # nombra el no medido y cuenta aparte las que si midieron (item 615).
    if ($sinMedir -gt 0) {
        Write-Host ("[verde] build, suite y $($corridas - $sinMedir) verificaciones de escena en verde.") -ForegroundColor Green
        Write-Veredicto -NoMedidas $sinMedir
        exit $codigoVerde
    }

    Write-Host ("[verde] verificacion COMPLETA en verde: build, suite y $corridas verificaciones de escena.") -ForegroundColor Green
    exit $codigoVerde
}
finally {
    # Un corte entre el cierre y la reapertura de C22 no deja el scratch vivo.
    Remove-ScratchJugador -Carpeta $scratchReaperturaC22 -Prefijo $prefijoScratchAislado
    # El cierre del registro corre en el finally, asi el `exit` de cualquier
    # camino -verde, rojo o corte a mitad- deja el manifiesto cerrado con su hora
    # y su duracion. Si un cierre explicito ya lo escribio, este no hace nada.
    Close-Evidencia
    Pop-Location
}

