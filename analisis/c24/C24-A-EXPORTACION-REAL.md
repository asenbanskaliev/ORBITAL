# C24-A — Exportación real de la distribución completa

**Naturaleza:** ejecución real. Congela el candidato, instala las plantillas de la
versión exacta, escribe el preset y **produce un binario exportado que arranca**.
No califica C24 (eso es C24-B/C24-C), pero deja el artefacto y su inventario medidos.

**Árbol:** `<repo>-worktrees\ors-c24-a`, 02/12/2026, primer plano.
**Autorización:** `DECISIONES-APROBADAS-02DIC.md:13-14` (bloque D: Windows x64, una
sola plataforma, un preset, una plantilla; plantillas de `4.7.2.stable.mono`).
**No se usó `git`. No se instaló ni actualizó Godot. No se publicó nada.**

---

## 1. Versión exacta del motor

`text
Godot_v4.7.2-stable_mono_win64_console.exe --version
4.7.2.stable.mono.official.ed1daf0bf
EXITCODE=0
`

Coincide con la medida exigida (`4.7.2.stable.mono.official.ed1daf0bf`).
SHA256 del lanzador usado: `2445D009A5E0474FC7064B9767100E9D2C09521890AC5625476BFB81CF03F2D4`.

## 2. Plantillas oficiales de esa misma versión

| campo | valor literal |
|---|---|
| URL | `https://github.com/godotengine/godot/releases/download/4.7.2-stable/Godot_v4.7.2-stable_mono_export_templates.tpz` |
| HTTP | `200` |
| bytes descargados | `1202598411` (coincide con `assets[].size` de la API de la release) |
| SHA256 del.tpz | `92F8681E349EF1F90891B792DA95E3B2B0BD1ED610B78018C58FEB2D87E15A9D` |
| SHA512 del.tpz | `bb5c41d72370ed743660361f6228006f808ab04ca33abdc545d740b044f3fe057f32ae8cb7873a1bc86ddcd82ae683b9f6dfdfe4179852f2c0f1acde2ff6bd5a` |
| SHA512 oficial (`SHA512-SUMS.txt`) | `bb5c41d72370ed743660361f6228006f808ab04ca33abdc545d740b044f3fe057f32ae8cb7873a1bc86ddcd82ae683b9f6dfdfe4179852f2c0f1acde2ff6bd5a` |
| **coincidencia** | `MATCH=True` |

Destino: `%APPDATA%\Godot\export_templates\4.7.2.stable.mono\` (extraído con
`--strip-components=1` desde `templates/`).

`text
version.txt=[4.7.2.stable.mono]
FILE_COUNT=27
TOTAL_BYTES=1994885129
`

Los 1.994.885.129 bytes expandidos coinciden exactamente con la suma de los 27
miembros del archivo. El editor busca la carpeta por su propia cadena de versión:
`version.txt` dice `4.7.2.stable.mono` y la carpeta se llama igual.

## 3. Preset: `game/export_presets.cfg`

`ini
[preset.0]

name="Windows Desktop"
platform="Windows Desktop"
runnable=true
advanced_options=false
dedicated_server=false
custom_features=""
export_filter="all_resources"
include_filter=""
exclude_filter=""
export_path="export/OrbitalRocketSimulator.exe"
patches=PackedStringArray
encryption_include_filters=""
encryption_exclude_filters=""
seed=0
encrypt_pck=false
encrypt_directory=false
script_export_mode=2

[preset.0.options]

custom_template/debug=""
custom_template/release=""
debug/export_console_wrapper=1
binary_format/embed_pck=false
texture_format/s3tc_bptc=true
texture_format/etc2_astc=false
binary_format/architecture="x86_64"
codesign/enable=false
application/modify_resources=true
application/icon=""
application/console_wrapper_icon=""
application/product_name=""
application/file_description=""
application/company_name=""
application/product_version=""
application/file_version=""
application/copyright=""
application/trademarks=""
`

Notas medidas:

- Un solo preset, `name="Windows Desktop"`, `binary_format/architecture="x86_64"`.
- **El renderer no vive en el preset**: lo fija `game/project.godot:32`
  (`renderer/rendering_method="gl_compatibility"`), que el export copia al
  `project.binary` del PCK. El preset no tiene clave de renderer que ajustar.
- Nombre del binario **sin etiqueta de versión** (`OrbitalRocketSimulator.exe`),
  como exige 173 (`TODO.md:307`). `config/version="0.1.0"` queda intacto.
- Godot aceptó el archivo **sin una sola advertencia** de clave desconocida
  (§4.1): la lista de claves es la que este exportador entiende.

## 4. Exportación real

### 4.1 Requisito que el diseño no anticipaba: hace falta una solución DENTRO de `game/`

Primer intento, con el preset ya escrito:

`text
ERROR: Export.NET Project: This project contains C# files but no solution file was found at the following path: <repo>-worktrees\ors-c24-a\game\Ors.Game.sln
A solution file is required for projects with C# files....
`

**Ese intento terminó con código de salida 0** y produjo un artefacto inválido:
solo `OrbitalRocketSimulator.exe` (109.372.928 B) y `OrbitalRocketSimulator.pck`
(1.449.620 B), **sin DLL ni runtime**. Conclusión que C24 debe registrar:

> **`--export-release` devolver 0 no significa que el artefacto esté completo.**
> Un export de C# sin ensamblado sale con 0 y con `completed with warnings`.

`GodotTools.dll` busca soluciones con los patrones `*.sln` y `*.slnx` en el
directorio del proyecto (cadenas literales en el ensamblado del editor:
`*.sln`, `*.slnx`). El árbol solo tenía `Ors.slnx` en la raíz, fuera de `game/`.
Se agregó `game/Ors.Game.slnx` (formato que ya usa el repositorio):

`xml
<Solution>
  <Project Path="Ors.Game.csproj" />
</Solution>
`

`dotnet build game\Ors.Game.slnx` → `Compilación correcta. 0 Advertencia(s) 0 Errores`.

### 4.2 Comando y salida

`powershell
& "%LOCALAPPDATA%\Programs\Godot\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe" `
  --headless `
  --path "<repo>-worktrees\ors-c24-a\game" `
  --export-release "Windows Desktop" `
  "<repo>-worktrees\ors-c24-a\export\OrbitalRocketSimulator.exe"
`

`text
EXIT_CODE=0
[ DONE ] first_scan_filesystem
dotnet_publish_project | Started Publishing.NET project... (1 steps)
dotnet_publish_project | Running dotnet publish
[ DONE ] dotnet_publish_project
[ DONE ] savepack
TOTAL_LINES=66
`

Sin `WARNING`, sin `ERROR`, sin claves desconocidas (`Select-String` sobre
`Unknown|Invalid|unrecognized|WARNING|No export template` → `NONE`).

### 4.3 Inventario producido

`text
FILES=191
TOTAL_BYTES=190514495
`

| archivo | bytes | SHA256 |
|---|---|---|
| `OrbitalRocketSimulator.exe` | 109372928 | `63DB4EE8E19394EADE326137A9EBEF249AE6EB06EA3A82C9DB0575A45CE587AD` |
| `OrbitalRocketSimulator.pck` | 9764 | `566C64A991D4DAB7C371911DF4648ADA94189B82464F39A5C180AF3E53A8DE05` |
| `data_Ors.Game_windows_x86_64\Ors.Game.dll` | 607744 | `A46623018EE59B3340E924564D32C006DA724190D2934EC7931840C0018CB3CE` |
| `data_Ors.Game_windows_x86_64\Ors.Core.dll` | 449536 | `528F6BCA7AE95973151F2A0F78F9E2A16581C083DDC4D86AACB7FF84408ED59B` |
| `data_Ors.Game_windows_x86_64\GodotSharp.dll` | 5928960 | `2AFE2686AACFEFAC36DA6601B59AEB05E560F06E4970CD5036100ACD2CA4249D` |
| `data_Ors.Game_windows_x86_64\coreclr.dll` | 4995880 | `817A9A5E0EA19EC205E3E0792320B8E03B77955A17953F3AB787DB1426B0D930` |

Correspondencia con el inventario que exige `C24.md:9`:

| pieza | presente | dónde |
|---|---|---|
| ejecutable | sí | `OrbitalRocketSimulator.exe` |
| PCK | sí | `OrbitalRocketSimulator.pck` (`embed_pck=false`) |
| DLL | sí | `Ors.Game.dll` + `Ors.Core.dll` |
| runtime.NET | sí | `coreclr.dll`, `hostfxr.dll`, `hostpolicy.dll`, `clrjit.dll` |
| dependencias | sí | 167 ensamblados `System.*` / `Microsoft.*` + `Ors.Game.deps.json` (189 archivos en `data_Ors.Game_windows_x86_64\`) |
| licencias | **no** | el exportador no emite ningún archivo de licencias |

Arquitectura verificada en la cabecera PE, no en el nombre del preset:

`text
PE_SIGNATURE=0x00004550
MACHINE=0x8664
ARCH=x86_64 (AMD64)
`

## 5. Ejecución del binario exportado

Una sola corrida, con tope y con `%APPDATA%` redirigido a un scratch para no
tocar los datos del jugador (`app_userdata` es compartido por todos los worktrees):

`powershell
$env:APPDATA = "%LOCALAPPDATA%\Temp\opencode\ors-c24-a\appdata-run"
Start-Process -FilePath "<repo>-worktrees\ors-c24-a\export\OrbitalRocketSimulator.exe" `
  -ArgumentList '--headless','--quit-after','300' -PassThru -Wait `
  -RedirectStandardOutput run.out.txt -RedirectStandardError run.err.txt
`

`text
GODOT_RUNNING=0
EXIT_CODE=0
SECONDS=2.5
--- STDOUT ---
Godot Engine v4.7.2.stable.mono.official.ed1daf0bf - https://godotengine.org

--- STDERR ---
`

`godot.log` del perfil redirigido contiene solo el banner del motor. Sin errores.

**Qué prueba y qué no.** La escena principal es `Menu.tscn`
(`game/project.godot:16`), y esa escena adjunta un script C#
(`game/Scenes/Menu.tscn:3,9`: `[ext_resource type="Script"
path="res://Scripts/Menu.cs"]`). Un ensamblado ausente o ilegible haría fallar
esa carga con error en stderr; no hubo ninguno y el proceso salió con 0. Por eso
el arranque con el ensamblado cargado está probado. **No** está probado todavía
arranque → navegación → misión → guardado → recarga → cierre: esa es la lista de
`C24.md:9` que ejecuta C24-B en perfil limpio.

## 6. Huecos declarados (no bloquean la generación)

| # | falta | consecuencia |
|---|---|---|
| 1 | **icono**: no hay `icon.svg` ni `config/icon` en `game/`; `application/icon=""` | el `.exe` lleva el icono por defecto del motor, visible en Explorador y barra de tareas. Es la opción (a) de D-C24-4 y es cosmético |
| 2 | **archivo de licencias** en el artefacto | `C24.md:9` lo enumera y el exportador de Godot no lo emite; hay que redactarlo aparte para el manifiesto |
| 3 | **firma de código** (`codesign/enable=false`) | aviso de SmartScreen al ejecutar. No impide generar, inventariar ni probar; 173 tiene la publicación congelada |

## 7. Archivos que esta unidad escribió

| archivo | motivo |
|---|---|
| `game/export_presets.cfg` | preset único `Windows Desktop` / x86_64 |
| `game/Ors.Game.slnx` | **agregado**: sin una solución dentro de `game/` el exportador.NET no publica el ensamblado (§4.1). Mismo frente (`game/`), no estaba en la lista de prohibidos |
| `analisis/c24/C24-A-EXPORTACION-REAL.md` | este informe |
| `export/` (190.514.495 B, 191 archivos) | artefacto; ignorado por `.gitignore:11` (`export/`) |

No se tocó `game/Scripts/`, `src/`, `tests/`, `tools/`, `TODO.md`,
`analisis/pre19/` ni `analisis/c19/`.

## Key Learnings

- **El código de salida 0 no certifica un export de C#**: sin solución en el
  directorio del proyecto, Godot sale con 0, avisa «completed with warnings» y
  entrega un `.exe` sin DLL ni runtime. El inventario se verifica contando
  archivos, no leyendo el código de salida.
- **La plantilla es una igualdad de cadena**: `version.txt` del `.tpz` dice
  `4.7.2.stable.mono` y esa cadena exacta es el nombre de la carpeta que el
  editor busca; el SHA512 del `.tpz` publicado coincide con el de
  `SHA512-SUMS.txt`.
- **El renderer no es una opción del preset**: `gl_compatibility` viene de
  `project.godot` y viaja dentro del PCK, así que el preset de Windows no puede
  contradecirlo.
