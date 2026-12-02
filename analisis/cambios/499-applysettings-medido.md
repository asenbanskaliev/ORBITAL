# 499 — la puerta del arranque se mide donde el juego la usa

`ApplySettings` era privada y sin lector en las pruebas desde el 483, asi que la
asignacion de `_world` en su llamada no la apretaba nadie. Ahora la puerta es
`Main.ApplySettings(settings, world, fleet, sim, career, warp)`, `internal
static`, y la sobrecarga sin parametros —la unica que lee `_world`, `_fleet`,
`_sim`, `_income` y `Warp`— es una linea que la reenvia. Los tres llamadores del
juego (`_Ready`, revertir y cargar partida) no cambiaron.

`MENUTEST escena_dificultad` entra por esa puerta con `fleet.Warp`, que es lo que
resuelve la sobrecarga cuando hay flota (`Main.cs:91`).

Los tres bloques de abajo reemplazan a los del fragmento `483-sin-reflexion.md`
para las mismas dos secciones: si el 483 ya se aplico, el `antes` es su
`despues`.

`text
archivo: analisis/PRUEBAS-DIENTES-DIFICULTAD-PARTIDA.md
donde: seccion "Medicion de escena del cableado", parrafo de `MENUTEST escena_dificultad`
antes: `MENUTEST escena_dificultad` mide el tramo del arranque de la escena: monta un
  `Main` fuera del arbol, le deja el mundo Dificil que traeria el archivo, los
  ajustes en Normal que dejaria la pantalla y una flota con una nave, y llama al
  mismo metodo privado que llama `_Ready` (`ApplySettings`). El perfil observado
  tiene que ser el de Dificil. Se entra por reflexion porque el metodo y el campo
  son privados y esta unidad no puede tocar `Main.cs`; el camino medido es el de la
  escena, no una copia de la cuenta. La medicion anterior del 472 queda intacta.
despues: `MENUTEST escena_dificultad` mide el tramo del arranque de la escena: llama a
  `Main.ApplySettings(settings, world, fleet, sim, career, warp)`, que es la puerta
  que usan el arranque, el revertir y la carga de una partida (`Main.cs:239`,
  `:3695`, `:4041`), con el mundo Dificil que traeria el archivo, los ajustes en
  Normal que dejaria la pantalla, una flota con una nave y el `Warp` de la flota.
  El perfil observado tiene que ser el de Dificil. El sistema del simulador se arma
  Normal a proposito: su dificultad difiere de la del archivo, asi que leer el
  simulador en vez del archivo cae en vez de pasar por casualidad. La medicion
  anterior del 472 queda intacta. Desde el item 483 no hay reflexion sobre nombres
  privados, y desde el 499 la puerta medida es la del juego y no el tramo que esta
  llama.
comando: godot --headless --path game -- --menu-test
`

`text
archivo: analisis/PRUEBAS-DIENTES-DIFICULTAD-PARTIDA.md
donde: tabla "Medicion de escena del cableado", fila 1
antes: | 1 | `--menu-test` | `Main.cs:466` `world.Difficulty` → `GameFlow.Settings.Difficulty` (antes `Main.cs:433` `_world.Difficulty`; el 483 lo paso a `ApplyFlightProfile`) | `MENUTEST escena_dificultad archivo=Hard ajustes=Normal flota=x1,00/x1,00 esperado=x0,80/x0,85 normal=x1,00 ok=False` | `MENUTEST pantallas FALLIDO` / `MENUTEST FALLIDO` / exit 1, con `MENUTEST dificultad_partida... ok=True` en la misma corrida | muerde |
despues: | 1 | `--menu-test` | `Main.cs:466` `world` → `WorldSettings.Default` en la llamada de `ApplySettings` (la mutacion del 499; antes `Main.cs:441` `_world`, que el 483 dejo sin apretar) y `Main.cs:491` `world.Difficulty` → `GameFlow.Settings.Difficulty` (la del 483) | `MENUTEST escena_dificultad archivo=Hard sistema=Normal ajustes=Normal flota=x1,00/x1,00 esperado=x0,80/x0,85 normal=x1,00 ok=False` | `MENUTEST pantallas FALLIDO` / `MENUTEST FALLIDO` / exit 1, con `MENUTEST dificultad_partida... ok=True` en la misma corrida | muerde |
`

`text
archivo: analisis/PRUEBAS-DIENTES-DIFICULTAD-PARTIDA.md
donde: seccion "Lo que estas pruebas no cubren", vineta de la reflexion
antes: - **La reflexion sobre nombres privados.** La medicion depende de que
  `Main.ApplySettings`, `_world`, `_sim` y `_fleet` conserven el nombre. Si se
  renombran, la prueba falla al invocar y hay que ajustarla. La alternativa sin
  reflexion es extraer un ayudante estatico en `Main.cs`, que esta unidad no
  puede tocar.
despues: - **El salto de campo a parametro.** La prueba entra por `Main.ApplySettings`,
  que ya es la puerta del juego, pero la sobrecarga sin parametros sigue leyendo
  `_world`, `_fleet`, `_sim`, `_income` y `Warp` (`Main.cs:439`), y esa linea no
  la aprieta ninguna prueba de pantallas: medirla pide una instancia de `Main` con
  su mundo, o sea el arranque completo, no una pantalla. Mutar `_world` por
  `WorldSettings.Default` ahi sigue en verde. Lo que si cae es cualquier cambio
  dentro de la puerta: elegir otro mundo, no pasar el de la partida o no llamar al
  perfil.
`

`text
archivo: analisis/PRUEBAS-DIENTES-DIFICULTAD-PARTIDA.md
donde: bloque "Evidencia literal" de la mutacion de cableado (el que cita `Main.cs:433`)
antes: Con `Main.cs:433` mutado (`_world.Difficulty` → `GameFlow.Settings.Difficulty`):
despues: Con `Main.cs:466` mutado (`world` → `WorldSettings.Default` en la llamada de
  `ApplySettings`), con el codigo del 499:

  `text
  Godot --headless --path game -- --menu-test
    MENUTEST escena_dificultad archivo=Hard sistema=Normal ajustes=Normal flota=x1,00/x1,00 esperado=x0,80/x0,85 normal=x1,00 ok=False
    MENUTEST pantallas FALLIDO
    MENUTEST FALLIDO
    exit=1
  `
comando: godot --headless --path game -- --menu-test
`
