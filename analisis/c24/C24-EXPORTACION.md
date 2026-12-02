# C24-EXPORTACION — Qué exige una exportación real (ítem 644)

**Naturaleza:** preparación, **no calificante**. Este documento no acepta nada, no
abre C24, no exporta y no mide el artefacto. Enumerar qué archivos faltan, qué
bloquea a qué y qué decisiones son del propietario es todo su alcance.

**Árbol medido:** `<repo>-worktrees\ors-c24-exportacion`, el 01/12/2026, en
primer plano. **Superficie escrita:** este archivo. No se instaló nada, no se
descargaron plantillas, no se ejecutó ninguna escena ni ninguna exportación y no
se usó `git`. Los datos que el encargo da por medidos (`export_templates` con 0
archivos, 0 `export_presets.cfg`, la versión del motor y las 4 escenas `.tscn`)
se confirman una sola vez en §3 y no se vuelven a medir en el resto del texto.

**Fuentes del paquete:** `C24.md` (ciclo), `ACEPTACION.md` (campos del manifiesto),
`REGLAS.md` (severidad y 173) y `DECISIONES_DEL_INFORME.md` (qué queda sin valor
hasta decisión). Las citas `archivo:línea` de esos cuatro son del paquete en
`%TEMP%\opencode\ORS-V3-2\ORBITAL_C19_C24_V3_2\`.

---

## 1. Qué archivos hacen falta

La exportación por línea de comandos necesita **cuatro piezas acumulativas**. No
son alternativas: falta cualquiera y el comando no produce nada.

| # | pieza | dónde | para qué |
|---|---|---|---|
| 1 | `export_presets.cfg` | raíz del proyecto Godot, `game\` | declara el preset que la CLI nombra |
| 2 | plantillas de exportación.NET | `%APPDATA%\Godot\export_templates\4.7.2.stable.mono\` | contienen el binario base de cada plataforma |
| 3 | ensamblado C# compilado | `game\.godot\mono\...\Ors.Game.dll` (salida de `dotnet build`) | el artefacto debe llevar la DLL (`C24.md:9`) |
| 4 | directorio de salida aislado | fuera del árbol, o `export\` (ignorado) | `C24.md:9` pide exportar a directorio aislado |

### 1.1 `export_presets.cfg`

Es un INI en la raíz del proyecto. La documentación de Godot 4 lo describe como
«`export_presets.cfg`: This file contains the vast majority of the export
configuration and **can be safely committed to version control**»
(`docs.godotengine.org/en/stable/tutorials/export/exporting_projects.html`, §
«Configuration files»). Lo que **no** va al repositorio son las credenciales:
`.godot/export_credentials.cfg` (§ misma página), y `.godot/` ya está ignorado
(`.gitignore:9`).

**Claves mínimas que la CLI exige.** `--help` de la versión instalada dice, literal:
«The preset name should match one defined in "export_presets.cfg"». Entonces:

| clave | por qué es mínima |
|---|---|
| `[preset.N]` con `name` | es el argumento `<preset>` de `--export-release`; se compara literal, espacios incluidos |
| `platform` | selecciona el exportador (Windows Desktop, Linux, macOS, Web…); sin plataforma no hay preset posible |
| `[preset.N.options]` | opciones de esa plataforma (arquitectura, plantilla, firma, filtros) |
| `export_path` | **no** lo exige la CLI cuando el destino va como argumento; sí lo exige «Export All» (misma página de exportación) |

Forma de referencia (Godot 4; **no verificada en este árbol porque no hay ningún
preset** y no debe escribirse a mano: los nombres exactos los fija el editor
4.7.2 al crear el preset):

`ini
[preset.0]

name="Windows Desktop"
platform="Windows Desktop"
runnable=true
export_filter="all_resources"
include_filter=""
exclude_filter=""
export_path=""

[preset.0.options]

binary_format/architecture="x86_64"
custom_template/debug=""
custom_template/release=""
`

### 1.2 Plantillas de exportación

**Dónde van.** En los datos del editor. La documentación de rutas dice que «Editor
data contains export templates and project-specific data» y que en Windows el
editor data path es `%APPDATA%\Godot\`
(`docs.godotengine.org/en/stable/tutorials/io/data_paths.html`, § «Editor data
paths»). Dentro, una carpeta por versión:
`%APPDATA%\Godot\export_templates\<versión>\`. Medido hoy: la carpeta
`export_templates` **existe y está vacía** (§3), y `%APPDATA%\Godot` contiene
`app_userdata`, `export_templates`, `feature_profiles`, `script_templates`,
`text_editor_themes` y `projects.cfg`: **ninguna carpeta de versión**.

**Por qué la versión debe coincidir exactamente con `4.7.2.stable.mono`.** El
editor reporta `4.7.2.stable.mono.official.ed1daf0bf` (§3). La carpeta que busca
se deriva de **su propia** cadena de versión; el sufijo de compilación
`official.ed1daf0bf` no forma parte del nombre de la carpeta, y el segmento
`.mono` sí, porque esta edición es la.NET:

- la versión del binario incluye `.mono` (§3, `--version`);
- el proyecto es C#: `config/features=PackedStringArray("4.7", "C#",...)`
  (`game/project.godot:17`) y `Godot.NET.Sdk/4.7.2` con `net8.0`
  (`game/Ors.Game.csproj:1,4`);
- Godot publica las plantillas.NET como descarga **separada** de las estándar
  (`godotengine.org/download`, edición.NET).

Consecuencia: `4.7.2.stable` (sin `.mono`) no sirve para un proyecto C#, y una
plantilla de 4.7.1 o 4.8 tampoco, porque no es la carpeta que este editor busca
ni está construida contra este motor. La coincidencia es **exacta**, no
«compatible». El nombre literal de la carpeta no se puede observar aquí porque
está vacía; la primera instalación (`Editor > Manage Export Templates`, que la
documentación exige — `exporting_projects.html` § «Export templates» y
`exporting_for_macos.html` § «Requirements») la crea, y **ese** nombre es el que
hay que registrar en el manifiesto.

### 1.3 Ensamblado y SDK

`game/.godot/mono/temp/bin/Debug/Ors.Game.dll` **no existe** (§3): el proyecto no
está compilado en este worktree. `C24.md:9` enumera lo que el artefacto debe
contener e inventariar: «ejecutable, PCK, DLL, runtime, dependencias, licencias»,
así que una exportación sin ensamblado no puede satisfacer el inventario. El
proyecto apunta a `net8.0` (`game/Ors.Game.csproj:4`) y hay SDK 8 instalado
(§3). La solución es `Ors.slnx` en la raíz del árbol.

---

## 2. Qué plataformas se pretenden

**Lo que el paquete pide.** Pide **confirmar**, no nombra:

- `C24.md:6`: «Confirmar plataforma, arquitectura, preset real, templates de la
  misma versión Godot.NET, SDK y dependencias.»
- `C24.md:17`: «Repetir puerta gráfica real obligatoria en **cada plataforma
  aprobada**».
- `ACEPTACION.md:12`: para cada combinación aprobada de **plataforma y
  arquitectura**, un identificador inequívoco en `plataformas_aprobadas` y una
  entrada de `exportaciones` con ese mismo identificador, preset, SHA, archivos
  completos y evidencia de ejecución; y «No representar una sola plataforma como
  validación de todas.»
- `ACEPTACION.md:22`: `validacion_grafica` con «un registro por plataforma
  aprobada».

**Lo que el paquete no dice.** No nombra ninguna plataforma, no fija arquitectura,
no fija política de firma, no fija nombre ni etiqueta del binario. Y lo declara:
«Los presupuestos, tolerancias, **plataformas** y criterios humanos quedan sin
valor hasta decisión documentada» (`DECISIONES_DEL_INFORME.md:14`). La lista de
plataformas es, por tanto, **una decisión del propietario** (§5, D-C24-1), no un
dato que se pueda deducir del árbol.

**Qué implica cada una.** El proyecto declara `renderer/rendering_method=
"gl_compatibility"` (`game/project.godot:32`), lo que condiciona la columna
«renderer».

| plataforma | salida | mono (C#) | renderer | firma | tamaño y notas |
|---|---|---|---|---|---|
| **Windows** | `.exe` (docs: Windows `.exe`); PCK aparte o embebido | sí, con plantillas.NET | `gl_compatibility` sin objeción | opcional; Godot firma en el export con Windows SDK/`osslsigncode` + certificado (`exporting_for_windows.html` § «Code signing»); certificado y contraseña por variables `GODOT_WINDOWS_CODESIGN_*` | el icono del proyecto se convierte a `.ico` automáticamente (§ misma página); el tamaño no está medido |
| **Linux** | cualquier extensión o ninguna; `.x86_64` es lo habitual (docs, § «Exporting from the command line») | sí | `gl_compatibility` sin objeción | el paquete no pide firma (`C24.md:6` no la menciona) y ninguna de las páginas de exportación leídas la exige para Linux | binario + PCK + archivos del runtime.NET; el tamaño no está medido |
| **macOS** | `.app`, `.zip` o `.dmg`; `.dmg` **solo** exportando desde macOS (docs) | sí; en Mono los entitlements JIT quedan activados y no son visibles | `gl_compatibility` sin objeción | **obligatoria en la práctica**: «Projects exported without code signing and notarization will be blocked by Gatekeeper if they are downloaded from unknown sources» (`exporting_for_macos.html` § «Requirements»); requiere Apple Developer ID; desde Windows/Linux se firma con `rcodesign` | binario «Universal 2» con x86_64 y ARM64 en el mismo `.app`; un `.app` exportado desde Windows **no** trae el bit ejecutable: se recomienda `.zip` (§ advertencia) |
| **Web** | `.zip` | **no**: «Projects written in C# using Godot 4 currently cannot be exported to the web» (`exporting_for_web.html`, *Attention*) | exige WebGL 2.0 y el método Compatibility; Forward+/Mobile no están soportados (§ «WebGL version») — `gl_compatibility` encaja | no aplica | añade `.wasm` y `.pck` servidos; con hilos exige cabeceras COOP/COEP (§ «Serving the files») |

Lectura directa: **Web está bloqueada por el lenguaje**, no por las plantillas ni
por el renderer. Windows, Linux y macOS son alcanzables con el estado actual del
proyecto en cuanto existan plantillas y preset.

---

## 3. Estado real medido

Todo en `<repo>-worktrees\ors-c24-exportacion`, primer plano.

| # | comprobación | comando | resultado literal |
|---|---|---|---|
| 1 | preset en la raíz del proyecto | `Test-Path game\export_presets.cfg` | `False` |
| 2 | presets en todo el árbol | `Get-ChildItem -Recurse -Filter export_presets.cfg \| Measure-Object` | `Count: 0` |
| 3 | carpeta de plantillas | `Test-Path "$env:APPDATA\Godot\export_templates"` | `True` |
| 4 | elementos de primer nivel | `Get-ChildItem "$env:APPDATA\Godot\export_templates" -Force \| Measure-Object` | `Count: 0` |
| 5 | elementos recursivos | ídem con `-Recurse` | `Count: 0` |
| 6 | carpetas bajo `%APPDATA%\Godot` | `Get-ChildItem "$env:APPDATA\Godot" -Force` | `app_userdata`, `export_templates`, `feature_profiles`, `script_templates`, `text_editor_themes`, `projects.cfg` |
| 7 | escenas | `Get-ChildItem game -Recurse -Filter *.tscn` | 4: `Scenes\Editor.tscn`, `Scenes\Hub.tscn`, `Scenes\Main.tscn`, `Scenes\Menu.tscn` |
| 8 | ensamblado C# | `Test-Path game\.godot\mono\temp\bin\Debug\Ors.Game.dll` | `False` |
| 9 | contenido de `game\` | `Get-ChildItem game -Force` | `Scenes`, `Scripts`, `Ors.Game.csproj`, `project.godot`: **no hay `.godot\`**, el proyecto no se importó en este worktree |
| 10 | icono | `Get-ChildItem game -Recurse -File -Include *.svg,*.png,*.ico` | sin resultados: **no hay `icon.svg` ni ningún otro icono** |
| 11 | clave de icono en el proyecto | `Select-String game\project.godot -Pattern icon` | 0 coincidencias: **no hay `config/icon`** |
| 12 | solución y SDK | `Test-Path Ors.slnx`; `dotnet --list-sdks` | `True`; `8.0.404`, `10.0.100`, `10.0.301` |
| 13 | directorio de salida | `Test-Path export` | `False` (además `.gitignore:11` lo ignora) |
| 14 | versión del motor | `…_console.exe --version` | `4.7.2.stable.mono.official.ed1daf0bf` |

**Banderas de exportación de esta versión.** Salida literal de
`Godot_v4.7.2-stable_mono_win64_console.exe --help` (se quitaron los códigos ANSI
de color; el texto es el que imprime):

`text
Option legend (this build = editor):
  E  Only available in editor builds.

  --path <directory>                X  Path to a project (<directory> must contain a "project.godot" file).
  --headless                        R  Enable headless mode (--display-driver headless --audio-driver Dummy). Useful for servers and with --script.
  --export-release <preset> <path>  E  Export the project in release mode using the given preset and output path. The preset name should match one defined in "export_presets.cfg".
                                       <path> should be absolute or relative to the project directory, and include the filename for the binary (e.g. "builds/game.exe").
  --export-debug <preset> <path>    E  Export the project in debug mode using the given preset and output path. See --export-release description for other considerations.
  --export-pack <preset> <path>     E  Export the project data only using the given preset and output path. The <path> extension determines whether it will be in PCK or ZIP format.
  --export-patch <preset> <path>    E  Export pack with changed files only. See --export-pack description for other considerations.
`

Tres hechos que se leen de esa salida:

1. Las banderas de exportación son **`E` = «Only available in editor builds»**. Un
   binario de plantilla (el que se distribuye con el juego) **no puede exportar**;
   el que exporta es el editor, que es el instalado.
2. `--export-release` exige **dos** argumentos: el nombre del preset y la ruta de
   salida, con nombre de archivo incluido.
3. `--path` es `X` («only available in editor builds, and export templates
   compiled with `disable_path_overrides=false`»): sirve en este editor.

La documentación añade un detalle que evita un error de ruta: «The output path is
*relative to the project path* or *absolute*; **it does not respect the directory
the command was invoked from**» (`exporting_projects.html`, § «Exporting from the
command line»). Por eso el destino se pasa absoluto.

---

## 4. La cadena de dependencias: qué bloquea qué

Los bloqueos son acumulativos y tienen un orden. El único que ya se cumple es B0.

`text
B0  hoy: 0 plantillas + 0 presets + 0 ensamblado  →  --export-release no puede producir nada
 |
 B1  Decisión: plataforma(s) + arquitectura            (propietario, §5 D-C24-1)
 |        |
 |        +--> B2  Instalar plantillas.NET 4.7.2.stable.mono   (bloquea TODA exportación)
 |        |
 |        +--> B3  Crear preset con nombre en export_presets.cfg (bloquea el argumento <preset>)
 |
 B4  dotnet build del ensamblado C#                     (bloquea el inventario de C24.md:9)
 |
 B5  Decisión: firma                                    (bloquea la validez en Windows/macOS, no la generación)
 B6  Decisión: nombre del binario (+ etiqueta)          (bloquea la ruta de salida y export_path; 173)
 |
 B7  Exportar a directorio aislado                      (C24.md:9)
 |
 B8  Inventariar + SHA256 + arranque en perfil limpio   (C24.md:9; sin esto C24 no puede ser PASS, C24.md:12)
`

Reglas de la cadena, explícitas:

1. **Sin plantillas no hay exportación.** «Export templates must be installed to
   export projects» (`exporting_projects.html`, § «Export templates»). No hay
   preset que sustituya una plantilla.
2. **Sin preset tampoco.** `--help`: «The preset name should match one defined in
   "export_presets.cfg"». No hay plantilla que sustituya un preset.
3. **Sin decisión de plataforma no hay preset.** El campo `platform` del preset
   *es* la plataforma; crearlo obliga a elegir antes.
4. **Sin ensamblado el artefacto queda incompleto.** `C24.md:9` exige DLL y
   runtime en el inventario.
5. **La firma no bloquea la generación, bloquea la entrega.** Solo Windows y
   macOS la necesitan (§2); un artefacto sin firmar se genera igual y se prueba
   igual en un perfil limpio.
6. **El orden no es negociable en un punto:** B1 antes de B2 y B3, porque las
   plantillas que se instalan y la plataforma del preset son la misma decisión
   vista dos veces. Instalar plantillas de todas las plataformas «por las dudas»
   es descargar cientos de MB para una decisión que no se tomó.

---

## 5. Decisiones del propietario

Ninguna se toma aquí. Cada una lleva opciones, consecuencia y recomendación; la
recomendación no es una decisión.

### D-C24-1 — Plataforma(s) objetivo y arquitectura

| opción | consecuencia | recomendación |
|---|---|---|
| (a) solo **Windows x86_64** | 1 plantilla, 1 preset, 1 corrida en perfil limpio, 1 entrada en `plataformas_aprobadas` y `validacion_grafica`. Cierra la puerta de exportación con el mínimo | **recomendada** como primer alcance: es la única plataforma donde el proyecto ya tiene un entorno de ejecución registrado (Windows, `PRE19-I.md:920`) |
| (b) **Windows + Linux x86_64** | 2 plantillas, 2 presets, 2 corridas limpias (una necesita una VM Linux real, no WSL), 2 registros gráficos | razonable si el destino declarado incluye Linux; duplica la evidencia exigida por `C24.md:17` |
| (c) **+ macOS Universal 2** | suma Apple Developer ID, firma y notarización; `rcodesign` desde Windows, o un Mac para `.dmg`; binario más pesado | solo si hay certificado Apple y una máquina macOS disponible; sin eso el artefacto no arranca en destino |
| (d) **Web** | **bloqueada hoy**: C# no exporta a Web en Godot 4 (`exporting_for_web.html`). Salir de ahí exige reescribir en otro lenguaje o cambiar de motor, y `C24.md:6` ordena «No cambiar motor ni presets arbitrariamente» | descartar mientras el proyecto sea C#; si se quiere Web, es una decisión de producto anterior a C24 |

`ACEPTACION.md:12` prohíbe presentar una plataforma como validación de todas, así
que la opción elegida fija **cuántas** entradas tendrá el manifiesto.

### D-C24-2 — Firma de código

| opción | consecuencia | recomendación |
|---|---|---|
| (a) **sin firma** | Windows: aviso de SmartScreen al ejecutar; macOS: Gatekeeper bloquea si se descarga (`exporting_for_macos.html`); Linux: sin efecto. No impide generar, inventariar ni probar en perfil limpio | **recomendada para la puerta técnica**, porque `TODO.md:307` (173) congela la publicación: hoy no hay distribución, hay verificación |
| (b) **firma Windows** | requiere Windows SDK (`signtool`) o `osslsigncode` y un certificado; los secretos van a `.godot/export_credentials.cfg` (ignorado por `.gitignore:9`) o a variables `GODOT_WINDOWS_CODESIGN_*`; hay que declarar cómo se reproduce | solo si el artefacto se va a distribuir; agrega un secreto que el manifiesto no puede contener |
| (c) **firma + notarización macOS** | Apple Developer ID, `rcodesign`/`notarytool`, staple del ticket; entitlement `Debugging` desactivado; sin esto el `.app` no abre en destino | obligatoria si se elige D-C24-1(c); incompatible con (a) para esa plataforma |

La decisión cambia **qué archivos** hay que inventariar (`C24.md:9`) y **cómo** se
prueba el arranque, pero no cambia el comando de exportación: la firma se activa
en el preset, no en la línea de comandos.

### D-C24-3 — Nombre y versión del binario

| opción | consecuencia | recomendación |
|---|---|---|
| (a) **nombre sin etiqueta de versión** (por ejemplo `OrbitalRocketSimulator.exe`), manteniendo `config/version="0.1.0"` (`game/project.godot:18`) | el manifiesto identifica el artefacto por **SHA** (`C24.md:6`), no por etiqueta; no crea ninguna versión publicable | **recomendada**: cumple 173 y no adelanta una decisión de producto |
| (b) **nombre + etiqueta nueva** (por ejemplo `0.2.0`) | crea una versión, que es exactamente lo que `TODO.md:307` prohíbe sin autorización («No se publica nada (codigo, versiones ni archivos)») y `REGLAS.md:5` protege («No reabrir 173 sin autorización») | solo con reapertura autorizada de 173; es una decisión **aparte** de C24 |
| (c) **nombre + sufijo de SHA o fecha** | trazabilidad visible en el nombre, pero el SHA ya va en el manifiesto y el nombre deja de ser estable entre corridas | no recomendada: duplica un dato que el manifiesto ya exige |

`config/version="0.1.0"` existe hoy, pero es metadato del proyecto; **no** es una
etiqueta de publicación y no autoriza a crear una.

### D-C24-4 — `icon.svg` y metadatos

Medido: no hay `icon.svg` ni ningún otro icono en `game/` (§3, filas 10 y 11), y
`project.godot` no declara `config/icon`. Godot convierte el icono del proyecto a
`.ico` en el export de Windows (`exporting_for_windows.html`, § «Changing the
executable icon»).

| opción | consecuencia | recomendación |
|---|---|---|
| (a) **dejarlo como está y declararlo** | el binario sale con el icono por defecto del motor, visible en Explorador y barra de tareas; el manifiesto lo registra como hueco cosmético conocido | **recomendada para la puerta técnica**: no bloquea exportar, ejecutar ni medir |
| (b) **agregar un `icon.svg` original** y `config/icon="res://icon.svg"` | requiere un recurso original (regla 1 de `AGENTS.md`: no se copia arte dla referencia medida) y una decisión de licencia; el archivo vive en `game/`, fuera de la superficie de este informe | preferible si el propietario ya tiene el arte; no se crea aquí |
| (c) **ICO propio por resolución** | control fino en Windows, pero hay que mantener un binario más en el árbol y macOS usa otro formato | solo si (b) resulta insuficiente en la práctica |

Los **metadatos** que el artefacto expone hoy son los de `project.godot`:
`config/name="Orbital Rocket Simulator"` (`:14`) y `config/description` (`:15`).
Cambiarlos es decisión de producto; este informe solo deja constancia de que ya
existen y de que el export los copia al artefacto.

---

## 6. El comando exacto y qué debe imprimir

**Requisito previo** (ensamblado, con ruta absoluta — `CONTRATO-HANDOFF.md:114`):

`powershell
dotnet build <repo>-worktrees\ors-c24-exportacion\Ors.slnx
`

**Exportación** (sustituidos los valores medidos; `<PRESET_REAL>` es el `name` del
preset que se cree, no un placeholder literal — `C24.md:6`):

`powershell
& "%LOCALAPPDATA%\Programs\Godot\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe" `
  --headless `
  --path "<repo>-worktrees\ors-c24-exportacion\game" `
  --export-release "<PRESET_REAL>" `
  "%LOCALAPPDATA%\Temp\ors-export\win64\OrbitalRocketSimulator.exe"
`

Notas de forma, todas verificadas:

- `--path` apunta a la carpeta que **contiene** `project.godot`, que es `game\`
  (`--help`, línea `--path`).
- La salida va **absoluta** porque la ruta relativa se resuelve contra el proyecto
  y no contra el directorio desde el que se invoca (`exporting_projects.html`).
- Se escribe fuera del worktree para no mezclar el artefacto con el árbol y porque
  `C24.md:9` pide «directorio aislado»; si se prefiere dentro, `export\` está
  ignorado (`.gitignore:11`) y `*.pck` también (`.gitignore:13`).
- `--headless` es la forma no interactiva del mismo exportador (`--help`).

**Qué debe observarse.** No se transcribe una salida que no se ejecutó: la regla
del paquete es capturarla, no describirla («Capturar stdout/stderr, código salida,
duración y semilla de toda ejecución», `CIERRE_C18_Y_TRASPASO.md:22`). El criterio
de éxito es este, y nada más:

1. **exit code `0`**;
2. en el directorio de salida aparece el **inventario completo** de `C24.md:9`:
   ejecutable, PCK, DLL, runtime, dependencias y licencias (el nombre exacto de
   cada archivo se registra en la primera corrida real);
3. **SHA256 de cada archivo**, no solo del `.exe` (`C24.md:9`: «No basta hash de
   exe»);
4. el `.exe` arranca **sin editor** en un perfil limpio y completa arranque,
   navegación, misión básica, guardado nuevo/recarga, cierre y logs
   (`C24.md:9`).

**Qué imprime hoy el mismo comando.** No puede completarse: con
`export_templates` vacía (§3) falta la plantilla base. El texto literal de ese
error **no se mide aquí** porque el encargo prohíbe ejecutar exportaciones; es la
primera línea que hay que capturar cuando se instalen las plantillas, y su
ausencia se declara como límite de este informe (§7).

---

## 7. Qué no se verificó

1. **La salida literal de una exportación** (éxito o error): prohibida en este
   encargo. Se declara el criterio, no el texto.
2. **El nombre literal de la carpeta de plantillas**: la carpeta está vacía y no
   se instaló nada; se deriva de `--version` y se confirma en la primera
   instalación.
3. **El tamaño del artefacto** por plataforma: no hay artefacto; `C24.md:9` exige
   medirlo en la corrida real.
4. **El contenido exacto de `export_presets.cfg` para 4.7.2**: no hay preset en el
   árbol y no se escribe a mano; la fuente es el editor.
5. **Que el export de C# compile el ensamblado por sí solo o exija `dotnet build`
   previo**: no se probó; el contrato de esta cadena exige el ensamblado antes
   (`C24.md:9` y `CONTRATO-HANDOFF.md:82-89`).

## Key Learnings

- **La exportación no falla por una pieza, falla por cuatro acumulativas**: sin
  plantillas, sin preset, sin ensamblado y sin decisión de plataforma no hay
  binario; ninguna sustituye a otra.
- **La versión de las plantillas es una igualdad de cadena, no un rango**: el
  editor busca `4.7.2.stable.mono` porque esa es su propia versión, y el `.mono`
  es obligatorio porque el proyecto es C#.
- **Web queda fuera por el lenguaje, no por la configuración**: Godot 4 no exporta
  C# a Web, así que esa plataforma exige una decisión de producto anterior a C24.
