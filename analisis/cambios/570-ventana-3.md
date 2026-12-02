# 570 — tercera pasada de C08 en ventana

Ítem 570, 01/12/2026, sobre `<repo>-worktrees\ors-ventana-c08-3`. Esta unidad
no cambió código: midió en ventana real lo que la segunda pasada (ítem 550) había
dejado arreglado a ciegas y actualizó `analisis/C08-VENTANA-RESULTADO.md`.

## Qué se confirmó

| Comprobación | Arreglo que la respalda | Veredicto |
|---|---|---|
| V8, el disco del mapa bajo la telemetría | 563, banda opaca de la telemetría | **aprobado** |
| V3, el rótulo `Aplicado:` vencido | 544, rótulo que sigue al video | **aprobado** |
| V4, `Estructura 1x4` tapada por la barra de la paleta | 544, paleta sin barra horizontal | **aprobado** (criterio de la fila) |
| V13, cadenas en castellano con la interfaz en inglés | 543 y 555 | **fallido**: las siete de 543 y los datos de 555 están en inglés; quedan `Carrera`, la bitácora y un motivo del editor |
| Aterrizaje, el impacto contra la superficie | 562, velocidad relativa a la superficie | **aprobado** |

El literal de cada fila y su captura están en la «Tercera pasada» de
`analisis/C08-VENTANA-RESULTADO.md`. Los tres literales que importan:

`text
Applied: Windowed 1920x1080        (elegido 1920x1080, sin reabrir el panel; cliente medido 1920x1080)
Mode landed   Fuel 4,50 t   mass 9,40 t   [damage: Tanque 1×2 19%]   (antes: IMPACTO A 47 m/s: la nave se destruyo)
Part color: #3A6EBE.`nPart: Cápsula pequeña  rotation 0°  symmetry on  unlocked …
`

## Defectos con línea

1. `Editor.cs:2212` — `_notice + "`n"`: el escape de PowerShell en código C#
   imprime el separador literal entre el aviso y la primera línea de estado. Es
   el defecto 3 de la segunda pasada, que ya no se superpone pero se imprime.
2. `Hud.Log.cs:51` (`LogHeader = "Bitacora: "`), `:61-62` (renglón de muestras),
   `:103` (`sin muestras`) y `:107` (`de N muestras`) — la bitácora no pasa por la
   tabla de textos; en inglés sólo se traducen los eventos.
3. `src/Ors.Core/Parts/PartStructure.cs:90` con `Editor.cs:2193` — el motivo
   `La nave no tiene piezas.` viaja del núcleo sin traducir, mientras
   `editor.launch.missing` sí está en la tabla.
4. `Carrera` del menú principal sigue en castellano (defecto 14 de la segunda
   pasada).

Siguen abiertos, sin cambios, R8 (la lista de teclas corta una fila) y el doble
valor de altura entre la pausa y la telemetría.

## Método y datos del entorno

- `dotnet build <repo>-worktrees\ors-ventana-c08-3\Ors.slnx` → `Compilación
  correcta`, `0 Errores`; `Ors.Game.dll` 607232 bytes, SHA256
  `83D34EE8284989841B0CC7098F11C4F88A5ED65EA402C56CEEC62449E141E647`.
- Ventana real, sin `--headless`, `--quit-after 200000`, tres sesiones (una
  escena por vez): flota sembrada, descenso con paracaídas y aviso del editor.
  `Get-Process Godot*` dio 0 antes de cada lanzamiento y 0 al cerrar; cierres por
  `Quit` del menú.
- Carpeta de usuario `%APPDATA%\Godot\app_userdata\Orbital Rocket Simulator\`:
  - `ajustes.json` estaba en `Fullscreen true 1920x1080`, `UiLanguage 1`. Se pasó
    a `Fullscreen false 1280x720` conservando idioma y dificultad y se restauró
    con hash idéntico: `1209D06B3CD60F79D28E43F02CDE490CB1FB8513EBBF374454690F2104184C91`.
  - `partida.json`, `desafios.json`, `carrera.json` y `sistema.json` se apartaron
    a `%TEMP%\opencode\c08-3\respaldo\` y se devolvieron con hash idéntico:
    `CBA20AFB…C997`, `3735EEF0…F099`, `C9EEEFA5…8450`, `094A45BF…B72A`.
  - El sembrado para V8 fue la flota de tres naves apoyadas (ángulos −3,05, 0,52
    y 2,22) con los tres desafíos cumplidos. El del aterrizaje, una nave con
    `engine_kolibri`, `tank_1x2`, `capsule_small` y `parachute_2x1` **ya
    desplegado** a 300 m del terreno seco en el ángulo 0,463 (`radio_seco
    316476,899`, `agua=False`), en `Mode Physics`.
- `dotnet test <repo>-worktrees\ors-ventana-c08-3\tests\Ors.Core.Tests\Ors.Core.Tests.csproj`
  → `Correctas! - Con error: 0, Superado: 1078, Omitido: 0, Total: 1078`.

## Capturas

`%TEMP%\opencode\c08-3\shots\` (fuera del árbol, no se commitean):
`r1-menu.png`, `r1-ajustes.png`, `r1-resolucion-popup.png`,
`r1-aplicado-1920.png`, `r1-popup-1920.png`, `r1-aplicado-1280-b.png`,
`r1-ajustes-rueda.png`, `r1-editor.png`, `r1-paleta-abajo.png`, `r1-vuelo.png`,
`r1-mapa.png`, `r1-mapa-zoomout.png`, `r1-mapa-zoomout2.png`,
`crop-mapa.png`, `r1-f2.png`, `r1-vista.png`, `r1-despegue.png`,
`r1-tras-caida.png`, `r1-pausa.png`, `r1-menu-volvio.png`,
`r2-descenso-inicio.png`, `r2-descenso-mitad.png`, `r2-bitacora.png`,
`r3-aviso-color.png`, `crop-aviso.png`, `crop-parts.png`.

## Fragmento para `C08-VERIFICACION-VISUAL.md`

Reemplaza al fragmento que dejó el ítem 550 para la misma viñeta.

`text
archivo: analisis/C08-VERIFICACION-VISUAL.md
donde: sección 5 "Recuento", última viñeta
antes: - **0 filas verificadas en ventana**: no existe todavía la corrida que produce la tabla de §3.4.
despues: - **16 filas verificadas en ventana** el 01/12/2026, en tres pasadas (ítems 534, 550 y 570): 15 aprobadas (V1, V2, V3, V4, V5, V6, V7, V8, V9, V10, V11, V12, V14, V15, V16) y 1 fallida (V13, que conserva `Carrera` en el menú, la bitácora y el motivo de naves vacía en castellano). La tercera pasada confirmó en ventana los arreglos de 543, 544, 555, 562 y 563: la banda opaca de la telemetría tapa el disco del mapa, `Applied:` coincide con el tamaño real sin reabrir el panel, la paleta no tiene barra horizontal y un descenso de 9 m/s (45 m/s inerciales sobre la Tierra) aterriza sin destruir la nave. El detalle está en `analisis/C08-VENTANA-RESULTADO.md`.
comando: godot --path game --quit-after 200000 (ventana, sin --headless)
`
