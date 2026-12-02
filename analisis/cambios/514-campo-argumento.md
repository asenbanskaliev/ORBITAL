# 514 — la linea campo a argumento de `ApplySettings` tiene diente

El 499 midio la puerta estatica (`Main.ApplySettings(settings, world, fleet,
sim, career, warp)`) y dejo declarado que la sobrecarga sin parametros, la que
lee `_world`, `_fleet`, `_sim` e `_income`, seguia sin lector. `REVISION-509`
#8 lo confirmo. Esta unidad cierra ese tramo.

## La costura

Medir el salto pide una instancia de `Main` con esas fuentes puestas, y ponerlas
desde la prueba sin reflexion pide una entrada. Se agrego, en `Main.cs`:

- `internal void ApplySettings` (era `private`), la misma linea de antes,
  ahora con lectura desde la escena de prueba.
- `internal void InstallSettingsSources(world, fleet, sim, income)`, que asigna
  los cuatro campos que esa linea lee. Nombra los mismos cuatro: si la llamada
  suma una quinta fuente hay que sumarla ahi tambien, o la prueba mediria una
  escena que el juego no arma.

No se toco ningun llamador del juego: los tres (`Main.cs:239`, `:3827`,
`:4173`) siguen entrando por la misma sobrecarga.

`MENUTEST escena_campo` arma un `Main` fuera del arbol —no corre `_Ready`, no
lee ni escribe la partida del jugador—, deja las fuentes por esa costura y llama
a la sobrecarga sin parametros. Mide tres de sus cuatro fuentes: el mundo
(instalado en Dificil contra `WorldSettings.Default`, que es Normal), la flota
(sin ella el perfil iria al simulador y la flota quedaria en fabrica) y la
economia (carrera con el aterrizaje de precision, tolerancia 1,5 contra la
nominal 1,0 de una carrera nula). El simulador es la cuarta y no se mide: con
flota no llega al perfil, solo lo lee `Warp` cuando no hay flota.

Antes de la llamada se comprueba que el perfil de la flota sea otro, para que el
verde no venga de un valor inicial igual al esperado.

## La mutacion

Hoy, con la mutacion y sin esta medicion, la escena entera queda verde:

`text
Main.cs:439  _world -> WorldSettings.Default
  MENUTEST escena_dificultad archivo=Hard sistema=Normal ajustes=Normal flota=x0,80/x0,85 esperado=x0,80/x0,85 normal=x1,00 ok=True
  MENUTEST pantallas OK
  MENUTEST OK
  exit=0
`

Con la medicion, la misma mutacion cae y no mueve ninguna otra linea:

`text
Main.cs:439  _world -> WorldSettings.Default
  MENUTEST escena_dificultad archivo=Hard sistema=Normal ajustes=Normal flota=x0,80/x0,85 esperado=x0,80/x0,85 normal=x1,00 ok=True
  MENUTEST escena_campo instalado=Hard defecto=Normal ajustes=Normal flota=x1,00/x1,00 esperado=x0,80/x0,85 tolerancia=x1,50/x1,50 antes=x1,00/x1,00 ok=False
  MENUTEST pantallas FALLIDO
  MENUTEST FALLIDO
  exit=1
`

Dos mutaciones mas de la misma linea, medidas con el mismo comando:

`text
Main.cs:439  _fleet -> null
  MENUTEST escena_campo instalado=Hard defecto=Normal ajustes=Normal flota=x1,00/x1,00 esperado=x0,80/x0,85 tolerancia=x1,50/x1,50 antes=x1,00/x1,00 ok=False
  MENUTEST pantallas FALLIDO
  MENUTEST FALLIDO
  exit=1

Main.cs:439  _income?.Career -> null
  MENUTEST escena_campo instalado=Hard defecto=Normal ajustes=Normal flota=x0,80/x0,85 esperado=x0,80/x0,85 tolerancia=x1,00/x1,50 antes=x1,00/x1,00 ok=False
  MENUTEST pantallas FALLIDO
  MENUTEST FALLIDO
  exit=1
`

En verde, sin mutacion:

`text
  MENUTEST escena_campo instalado=Hard defecto=Normal ajustes=Normal flota=x0,80/x0,85 esperado=x0,80/x0,85 tolerancia=x1,50/x1,50 antes=x1,00/x1,00 ok=True
  MENUTEST pantallas OK
  MENUTEST OK
  exit=0
`

Diferencial del resto de la bandera: con la medicion desconectada, la salida
completa de `--menu-test` es identica a la de arriba menos la linea
`escena_campo`. Ninguna otra medicion cambia.

## Fragmentos para `analisis/PRUEBAS-DIENTES-DIFICULTAD-PARTIDA.md`

Los cuatro bloques se aplican despues de los del fragmento
`499-applysettings-medido.md`; el `antes` de cada uno es el `despues` de aquel.

`text
archivo: analisis/PRUEBAS-DIENTES-DIFICULTAD-PARTIDA.md
donde: seccion "Medicion de escena del cableado", parrafo de `MENUTEST escena_dificultad`
antes: `MENUTEST escena_dificultad` mide el tramo del arranque de la escena: llama a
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
despues: `MENUTEST escena_dificultad` mide el tramo del arranque de la escena: llama a
  `Main.ApplySettings(settings, world, fleet, sim, career, warp)`, que es la puerta
  que usan el arranque, el revertir y la carga de una partida (`Main.cs:239`,
  `:3827`, `:4173`), con el mundo Dificil que traeria el archivo, los ajustes en
  Normal que dejaria la pantalla, una flota con una nave y el `Warp` de la flota.
  El perfil observado tiene que ser el de Dificil. El sistema del simulador se arma
  Normal a proposito: su dificultad difiere de la del archivo, asi que leer el
  simulador en vez del archivo cae en vez de pasar por casualidad. La medicion
  anterior del 472 queda intacta. Desde el item 483 no hay reflexion sobre nombres
  privados, y desde el 499 la puerta medida es la del juego y no el tramo que esta
  llama.

  `MENUTEST escena_campo` mide el tramo que aquella dejo afuera: la sobrecarga sin
  parametros, la unica que lee `_world`, `_fleet`, `_sim` e `_income`
  (`Main.cs:448-449`). Arma un `Main` fuera del arbol —no corre `_Ready`, no toca la
  partida del jugador—, deja las fuentes por `Main.InstallSettingsSources`
  (`Main.cs:470-480`) y llama a esa sobrecarga, que es la que corre al arrancar, al
  revertir y al cargar una partida. Mide el mundo, la flota y la economia: el mundo
  va en Dificil y el defecto es Normal; sin flota el perfil iria al simulador y la
  flota quedaria en fabrica; y la carrera compro el aterrizaje de precision, asi que
  la tolerancia esperada es 1,5 y no la nominal. El simulador es la cuarta fuente y
  no se mide aparte: con flota no llega al perfil. La costura nombra los mismos
  cuatro campos que la linea: si la llamada suma una quinta, hay que sumarla ahi o
  la prueba mediria una escena que el juego no arma.
comando: godot --headless --path game -- --menu-test
`

`text
archivo: analisis/PRUEBAS-DIENTES-DIFICULTAD-PARTIDA.md
donde: tabla "Medicion de escena del cableado", fila 1 (cita `Main.cs:466`, hoy `:532`)
antes: | 1 | `--menu-test` | `Main.cs:466` `world.Difficulty` → `GameFlow.Settings.Difficulty` (la del 483) | `MENUTEST escena_dificultad archivo=Hard sistema=Normal ajustes=Normal flota=x1,00/x1,00 esperado=x0,80/x0,85 normal=x1,00 ok=False` | `MENUTEST pantallas FALLIDO` / `MENUTEST FALLIDO` / exit 1, con `MENUTEST dificultad_partida... ok=True` en la misma corrida | muerde |
despues: | 1 | `--menu-test` | `Main.cs:532` `world.Difficulty` → `GameFlow.Settings.Difficulty` (la del 483) | `MENUTEST escena_dificultad archivo=Hard sistema=Normal ajustes=Normal flota=x1,00/x1,00 esperado=x0,80/x0,85 normal=x1,00 ok=False` | `MENUTEST pantallas FALLIDO` / `MENUTEST FALLIDO` / exit 1, con `MENUTEST dificultad_partida... ok=True` en la misma corrida | muerde |
`

`text
archivo: analisis/PRUEBAS-DIENTES-DIFICULTAD-PARTIDA.md
donde: tabla "Medicion de escena del cableado", fila nueva despues de la 1
antes: falta la fila
despues: | 2 | `--menu-test` | `Main.cs:449` `_world` → `WorldSettings.Default` en la sobrecarga sin parametros (item 514); las hermanas de la misma linea, `_fleet` → `null` y `_income?.Career` → `null`, caen en la misma linea | `MENUTEST escena_campo instalado=Hard defecto=Normal ajustes=Normal flota=x1,00/x1,00 esperado=x0,80/x0,85 tolerancia=x1,50/x1,50 antes=x1,00/x1,00 ok=False` | `MENUTEST pantallas FALLIDO` / `MENUTEST FALLIDO` / exit 1, con `MENUTEST escena_dificultad... ok=True` en la misma corrida | muerde |
`

`text
archivo: analisis/PRUEBAS-DIENTES-DIFICULTAD-PARTIDA.md
donde: seccion "Lo que estas pruebas no cubren", vineta del salto de campo a parametro
antes: - **El salto de campo a parametro.** La prueba entra por `Main.ApplySettings`,
  que ya es la puerta del juego, pero la sobrecarga sin parametros sigue leyendo
  `_world`, `_fleet`, `_sim`, `_income` y `Warp` (`Main.cs:439`), y esa linea no
  la aprieta ninguna prueba de pantallas: medirla pide una instancia de `Main` con
  su mundo, o sea el arranque completo, no una pantalla. Mutar `_world` por
  `WorldSettings.Default` ahi sigue en verde. Lo que si cae es cualquier cambio
  dentro de la puerta: elegir otro mundo, no pasar el de la partida o no llamar al
  perfil.
despues: - **El simulador entre las cuatro fuentes.** `MENUTEST escena_campo` deja las
  cuatro y mide tres: con flota, `_sim` no llega al perfil, solo lo lee `Warp` y
  solo cuando no hay flota. Esa rama —arranque sin flota— no la aprieta ninguna
  medicion de pantallas. Lo que si cae, desde el item 514, es cambiar el mundo, la
  flota o la economia de esa linea: cada una tiene su caso en rojo.
`

## Citas que este cambio mueve

El diff de `Main.cs` agrega 42 lineas antes de los otros dos llamadores, asi que
las citas de unidades anteriores quedan corridas. Mapeo para la pasada de
documentos:

| cita vieja | cita nueva |
|---|---|
| `Main.cs:439` (linea campo a argumento) | `Main.cs:449` |
| `Main.cs:466` (`world.Difficulty` en `ApplyFlightProfile`) | `Main.cs:532` |
| `Main.cs:3786` (`ApplySettings;` al cargar) | `Main.cs:3827` |
| `Main.cs:4132` (`ApplySettings;` al revertir) | `Main.cs:4173` |

Las secciones de `SelfTest.Screens.cs` tambien se corren una linea desde
`RunScreensTest`: `CheckSceneProfileUsesSaveDifficulty` pasa de `:1659` a
`:1660` y `CheckSceneFieldsReachArguments` queda en `:1749`.
