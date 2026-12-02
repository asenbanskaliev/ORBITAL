# Contrato de entrega de los subagentes

Este archivo existe para que una unidad terminada cueste **menos de leer** que de
hacer. Lo que se pide acá no es burocracia: es el ancho de banda del padre.

## Forma del informe

Máximo **200 palabras** de prosa, y después un bloque de evidencia con líneas
literales. Nada de secciones largas, nada de repetir el encargo, nada de
explicar lo que ya está en el código.

`text
status: completed | partial | blocked | interaction_required
summary: una o dos frases, qué se hizo y con qué evidencia
files_changed:
  - ruta: qué cambió (una línea por archivo)
evidencia:
  - <comando>: <línea literal observada>
  - <archivo:línea>: <qué se ve ahí>
mutation:
  - <mutación aplicada>: <rojo observado con su línea> (o "no aplica")
risks:
  - <riesgo concreto, con archivo:línea si aplica>
`

## Reglas

1. **Las líneas de `dotnet test` y de las escenas se pegan tal cual**, no se
   resumen ni se describen. «Todo verde» no es evidencia.
2. **Una afirmación, una cita.** Si no hay `archivo:línea` ni salida de comando,
   no va.
3. **Lo que no se pudo hacer, se dice en `risks` con la razón**, no se omite.
4. **Nada de historia del razonamiento.** Los `## Key Learnings` van al final y
   con **tres viñetas como máximo**.
5. **Si el trabajo ya estaba hecho**, el informe es de cinco líneas: la prueba,
   la mutación que lo demuestra y el ítem que lo pedía.

## Superficie: no preguntes por el mismo frente

El encargo nombra una superficie, pero **no es una valla para el mismo frente**. Si
para cerrar la unidad hace falta tocar otro archivo **del mismo frente** —`src/`,
`game/Scripts/`, `tests/`, `docs/`, `analisis/`—, **hacelo y decilo en
`files_changed` con el motivo**. No preguntes.

**Preguntá sólo si** el cambio:

- altera la **física o el balance** de una mecánica que el ítem no menciona;
- toca **datos guardados** (formato de archivo, partidas, planetas);
- borra o cambia **API pública** que otro frente consume (`Ors.Core` → `game/`);
- cruza a un **repositorio o herramienta externa**.

El costo medido: cada `interaction_required` cuesta una vuelta completa (~minutos)
y en las últimas tandas hubo **cuatro** que eran ampliaciones obvias del mismo
frente (un puerto en `game/`, una línea del núcleo para el renderer, un aviso en
`Editor.cs`, un `ThenBy`).

## Fragmentos de documentación

Cuando una unidad invalida un documento (**`PRUEBAS.md`**, **`docs/MANUAL.md`**,
cifras de suites o banderas), el agente **no edita el documento**: deja un
fragmento en `analisis/cambios/<unidad>.md` con:

`text
archivo: PRUEBAS.md
donde: fila de `--hud-test` en la tabla de banderas
antes: <texto exacto, o "falta la fila">
despues: <texto exacto nuevo>
comando: <el que produce la cifra, si hay cifra>
`

El padre aplica todos los fragmentos de la tanda en **una sola pasada** al
cerrar. Motivo: un documento con un solo escritor no genera conflictos, y hoy el
mismo documento se editó seis veces en un día porque cada unidad lo invalidaba.

## Por qué

Medido el 29/11/2026: la verificación completa cuesta **26,5 s** y sólo el
núcleo **9,5 s**. Un agente tarda minutos. El costo real de una unidad es leer
su informe, y por eso el informe es lo primero que hay que acortar.
## Antes de lanzar Godot (obligatorio)

1. dotnet build Ors.slnx — compila tambien Ors.Game. **Sin
   `game/.godot/mono/temp/bin/Debug/Ors.Game.dll` la escena NO falla: queda
   viva para siempre** sin codigo de salida (trece a diecinueve minutos de CPU
   en tres unidades de esta sesion).
2. **Siempre con tope**: `--quit-after 200000` (o el `timeout` equivalente).
   Una corrida sin tope que se cuelga cuesta una plaza entera.
3. Si la escena tarda mas de lo normal, **comprobá que el ensamblado existe**
   antes de culpar a tu cambio.
4. **Una escena por vez en toda la maquina.** Todos los worktrees comparten
   `%APPDATA%\Godot\app_userdata\Orbital Rocket Simulator`: dos escenas en
   paralelo **se pisan `ajustes.json`, `partida.json`, `desafios.json` y
   `carrera.json`**, y una de ellas ve el `IOException` de la otra. El 01/12/2026
   se perdieron `partida.json` y `desafios.json` del jugador por esta
   superposicion y hubo que restaurarlos desde el scratch. **Antes de lanzar**,
   `Get-Process Godot*`: si hay alguno vivo que no sea tuyo, **esperá**. **Al
   cerrar**, verificá que no dejaste ninguno: un proceso huerfano de un worktree
   borrado sigue corriendo contra una ruta que ya no existe.
## Rutas de archivo: siempre absolutas

En este entorno, `[System.IO.File]::WriteAllText` (y cualquier API.NET de archivo)
resuelve una **ruta relativa contra el directorio de trabajo del proceso**, no contra
`<repo>` de PowerShell. Un `cd` en el shell **no** la cambia.

- Escribí **siempre** con ruta absoluta: `<repo>-worktrees\<tu-unidad>\...`.
- Una ruta relativa puede escribir en `<repo>` y **corromper un archivo del repo
  principal** (pasó una vez en esta sesión; se restauró byte a byte y se verificó con
  `git hash-object`).
- Si tocás un archivo fuera de tu worktree por error: **pará**, restaurolo desde su
  `HEAD` y **decilo en `risks` con el hash verificado**.
Tambien `dotnet` resuelve una ruta de proyecto **relativa** contra el directorio del
proceso: `dotnet test tests/Ors.Core.Tests` lanzado desde un worktree puede compilar y
probar **la copia principal** y dar verde sin haber tocado tu unidad. Pasó una vez.
- Pasá el `.csproj` **absoluto**: `dotnet test <repo>-worktrees\<unidad>\...csproj`.
- El **hash de la DLL de salida** antes de cada corrida delata la mezcla: si no cambia
  donde esperabas, compilaste otra copia.