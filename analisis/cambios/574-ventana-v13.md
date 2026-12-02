# 574 — cuarta pasada de C08 en ventana: V13

Ítem 574, 01/12/2026, sobre `<repo>-worktrees\ors-ventana-v13`. Esta unidad
**no cambió código**: midió en ventana las tres cadenas que el ítem 572 cableó y
actualizó `analisis/C08-VENTANA-RESULTADO.md`. V13 era la única fila de C08 que
seguía fallida y ahora **aprueba**.

## Los cuatro puntos, con el literal leído en pantalla

| Punto | Veredicto | Literal | Captura |
|---|---|---|---|
| 1. Botón `Carrera` en inglés | **aprobado** | `Career` (menú: `Build a rocket`, `Quick start`, `Continue game`, `Career`, `Settings`, `Difficulty`, `Quit`) | `v13-menu-en.png` |
| 2. Bitácora en inglés | **aprobado** (encabezado y renglón); vacío no ejecutado | `Log: 7 of 7 samples`, `t 6 s   altitude 100,00 km   speed 1531 m/s   fuel 18,00 t`, `events: 3`, `event 0 s landed`, `event 0 s orbit reached` | `v13-bita-f3.png` |
| 3. Editor con la nave vacía | **aprobado** | `STRUCTURE INVALID: The ship has no parts.` | `v13-editor-vacio-en.png` |
| 4. Español intacto | **aprobado** | `Carrera`; `Bitacora: 8 de 9 muestras` con `t 1 s   altura 100,00 km   vel 1531 m/s   comb 54,00 t`; `ESTRUCTURA INVALIDA: La nave no tiene piezas.` | `v13-menu-es.png`, `v13-bitacora-es.png`, `v13-editor-vacio-es.png` |

## Evidencia

`text
build: Compilación correcta.  0 Errores  1 Advertencia(s)
dll: <repo>-worktrees\ors-ventana-v13\game\.godot\mono\temp\bin\Debug\Ors.Game.dll
               613888 bytes  SHA256 AA99ABD0C15B6F826BE3541C9DD3070660D80576AD9407558490BC396CDEDAFA
ventana: cliente=1280x720 origen=320,150  (sin --headless, --quit-after 200000, una sola escena)
procesos: Get-Process Godot* antes=0  al cerrar=0  (cierre por `Salir` del menú)
ajustes.json: escrito por la sesión con `Fullscreen false 1280x720` y `UiLanguage 0`;
               restaurado con SHA256 1209D06B3CD60F79D28E43F02CDE490CB1FB8513EBBF374454690F2104184C91
               (idéntico al original y al respaldo)
resto: partida.json CBA20AFB…C997, desafios.json 3735EEF0…F099,
               carrera.json C9EEEFA5…8450, sistema.json 094A45BF…B72A — los cuatro idénticos
dotnet test: Correctas! - Con error: 0, Superado: 1080, Omitido: 0, Total: 1080
`

## Por qué el vacío de la bitácora no se pudo ver

`Main.cs:920` llama `_telemetry.TryRecord(_sim)` en cada `_Process` y
`TelemetryRecorder.TryRecord` (`src/Ors.Core/Telemetry/TelemetryRecorder.cs:197-204`)
registra la primera muestra cuando `Samples.Count == 0`. La primera muestra existe
en el primer fotograma, así que `Log: no samples` no llega a dibujarse: la ventana
mostró `Log: 1 of 1 samples` al abrir `F1` en un vuelo recién empezado. La cadena
en inglés está en `src/Ors.Core/Text/Localization.cs:752` y el `HUDTEST
ingles_vuelo` del 572 la mide en headless; este informe **no** la da por vista.

## Fragmento para los documentos

Reemplaza al fragmento que dejó el ítem 570 para la misma viñeta: el padre aplica
éste y descarta aquél.

`text
archivo: analisis/C08-VERIFICACION-VISUAL.md
donde: sección 5 "Recuento", última viñeta
antes: - **0 filas verificadas en ventana**: no existe todavía la corrida que produce la tabla de §3.4.
despues: - **16 filas verificadas en ventana** el 01/12/2026, en cuatro pasadas (ítems 534, 550, 570 y 574): 16 aprobadas (V1 a V16). V13 cerró en la cuarta pasada: `Career` en el menú, `Log: N of M samples` con el renglón en inglés y `STRUCTURE INVALID: The ship has no parts.`, y con la interfaz en castellano los cuatro literales quedaron intactos. El único texto que la ventana no puede mostrar es el vacío `Log: no samples`, porque la primera muestra se registra en el primer fotograma. El detalle está en `analisis/C08-VENTANA-RESULTADO.md`.
comando: godot --path game --quit-after 200000 (ventana, sin --headless)
`

## Capturas

`%TEMP%\opencode\v13\shots\` (fuera del árbol, no se commitean):
`v13-menu-en.png`, `v13-menu-en-2.png`, `v13-menu-en-3.png`, `v13-menu-en-4.png`,
`v13-vuelo-en.png`, `v13-bitacora-en.png`, `v13-bitacora-en-b.png`,
`v13-bitacora-en-c.png`, `v13-bita-f1.png`, `v13-bita-f2.png`, `v13-bita-f3.png`,
`v13-bitacora-vacia-intento1.png`, `v13-bitacora-vacia-intento1b.png`,
`v13-pausa-en.png`, `v13-pausa-en-2.png`, `v13-editor-vacio-en.png`,
`v13-ajustes-en.png`, `v13-idioma-popup.png`, `v13-ajustes-es.png`,
`v13-menu-es.png`, `v13-menu-es-volvio.png`, `v13-bitacora-es.png`,
`v13-pausa-es.png`, `v13-editor-vacio-es.png`, `v13-full.png`.

## Riesgos

- `%TEMP%\opencode\v13\` (capturas, respaldos y `helpers.ps1`) queda fuera del
  árbol: no lo commitea nadie y el padre puede borrarlo.
- Nada nuevo quedó roto: R8 (la lista de teclas corta una fila), el doble valor de
  altura de la pausa y los acentos inconsistentes siguen abiertos y no eran de
  este encargo. Los defectos 2, 3 y 4 de la tercera pasada quedan cerrados.
- El estado `Log: no samples` no tiene camino de jugador: si se quiere vigilar en
  ventana haría falta una tecla o escena que lo fuerce, y eso es código, no
  medición.
