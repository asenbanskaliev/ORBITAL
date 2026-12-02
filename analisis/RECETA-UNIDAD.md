# Receta de una unidad

Los comandos exactos, para no re-descubrirlos en cada unidad. Copiar y pegar.

## Ciclo

`powershell
cd <repo>-worktrees\ors-<unidad>
dotnet build Ors.slnx -v q --nologo                     # 0 Errores antes de tocar nada
dotnet test --filter "FullyQualifiedName~<Suite>"       # el filtro de tu unidad
`

## Antes de explorar: CodeGraph

El worktree tiene su propio indice (`.codegraph/`, lo crea `tools/nueva-unidad.ps1`).
Antes de encadenar `grep` + lecturas, una sola llamada:

`text
codegraph_explore(query: "<símbolos o la pregunta>", projectPath: "<repo>-worktrees\ors-<unidad>")
`

Devuelve el código **verbatim** de los símbolos relevantes, la ruta de llamadas y el
**blast radius** (quién depende de eso y qué pruebas lo tocan). Si el worktree no
tiene indice y lo necesitás: `gentle-ai codegraph init --cwd <ruta>` (8 s).

Al terminar, **volvé a compilar** y corré el filtro. La suite completa es del padre.

## Mutar y revertir

1. Mutá una sola cosa.
2. `dotnet build Ors.slnx` (**siempre**: `--no-build` reutiliza el binario mutado y el rojo es falso).
3. Corré el filtro y **pegá la línea literal** del fallo.
4. Revertí y **recompilá** otra vez.

## Escenas de Godot

Compilá **antes**: una escena headless sin C# compilado se cuelga sin imprimir nada.

`powershell
$g = "$env:LOCALAPPDATA\Programs\Godot\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64.exe"

# El editor es el único con otra escena y otra sintaxis:
& $g --headless --path game res://Scenes/Editor.tscn -- --editor-test

# El resto:
& $g --headless --path game --quit-after 200000 -- --autotest
& $g --headless --path game --quit-after 200000 -- --hud-test
& $g --headless --path game --quit-after 200000 -- --mixed-test
& $g --headless --path game --quit-after 200000 -- --system-test
& $g --headless --path game --quit-after 200000 -- --design-test
& $g --headless --path game --quit-after 200000 -- --menu-test
& $g --headless --path game --quit-after 200000 -- --fleet-test
`

## Qué escena toca

La dicta **el archivo que tocaste**, no la costumbre:

| si tocaste | corré |
|---|---|
| `Hud*.cs`, `SelfTest.Hud.cs` | `--hud-test` |
| `Editor.cs` | `--editor-test` |
| `Main.cs`, `SelfTest.Flight.cs` | `--mixed-test` y `--autotest` |
| `WorldRenderer.cs`, `SelfTest.World.cs` | `--system-test` |
| `SampleVessel.cs`, `ExampleVessels.cs`, `ExampleShips.cs`, `Menu.cs` | `--autotest`, `--design-test`, `--menu-test`, `--fleet-test` |
| `FlightSimulator`, `ParachuteRules`, `DockedTransfer` | la del ítem, más `--autotest` |

Un cambio en `ExampleShips` dejó `--menu-test` en rojo tres merges porque nadie lo corrió.

## Cifras

Nunca a mano:

`powershell
dotnet test --list-tests | Select-String "^\s{4}Ors\.Core\.Tests\." | Measure-Object -Line
`

El padre corre `pwsh tools/cerrar.ps1` y las regenera.
