# 490 — cargar una partida no reescribe su mundo

## Problema

`SaveGameService.Capture` (`SaveGame.cs:587-591`) escribe la dificultad del mundo en
cada guardado, pero el unico lector era `Main.WorldForStart` en `_Ready`
(`Main.cs:161`). `F9` construia las naves con
`FleetSaveService.LoadFile(path, _system)` —el sistema de la sesion— y despues
`ApplySettings` componia el perfil con `_world`, que nadie reasignaba
(`Main.cs:441`). Una partida Dificil abierta en una sesion Normal dejaba planetas
Normal y el siguiente `F5` reescribia el archivo en Normal (`SAVETEST 8` antes del
arreglo: `cargado=Normal/0... reescrito=Normal/0`).

## Decision: la carga reconstruye el sistema del archivo

`F9` lee el mundo con el mismo lector que el arranque (`WorldForStart`, que ya
acepta la partida individual y el sobre de flota migrado del 447/449) y, cuando
difiere del de la sesion, reconstruye el sistema con `LoadSolarSystem` antes de
construir las naves. La escena instala ese mundo y ese sistema (`_world`, `_system`)
antes de `ApplySettings`, asi que planetas, perfil y siguiente guardado salen de la
partida.

Razon de una linea: **reconstruir no pierde nada que `F9` no reemplace, porque la
carga ya descarta la flota en vuelo entera, y avisar en vez de reconstruir dejaria
las naves sobre planetas que no son los suyos y el archivo degradado por el `F5`
siguiente.**

Descartado: conservar el sistema de la sesion y solo avisar. El dato del mundo no
esta corrupto, esta ignorado por una de las dos puertas; avisar dejaria al jugador
con un vuelo que no corresponde a su partida y con el archivo a un `F5` de perder
su dificultad.

Cuando el mundo cambia, la escena tambien descarta lo que apuntaba al sistema
anterior: el destino y el plan de transferencia (`Main.cs`, `ApplyLoadedFlight`), la
fabrica de anillos y nubes del renderer (`WorldRenderer.cs`, el setter de `Sim`
invalida el cache porque la deriva del sistema en vuelo) y el punto de retorno de
`F4`, que pasa a ser el instante cargado porque la foto anterior estaba expresada
en el mundo que se deja. La flota se rearma con el sistema nuevo —su `_system` solo
sirve para crear naves, tecla de sonda— y conserva la marcha de tiempo acelerado,
que es del jugador y no del mundo.

El aviso lo compone la tabla: `Partida cargada. Se abrio el mundo de la partida.`
(cuando el mundo difiere) y el texto del arranque si el sistema propio no se pudo
leer. Un archivo ilegible cae en el mundo de la sesion, igual que antes.

## Mediciones

Rojo de la escena (codigo base, con el caso 8 ya escrito):

`text
SAVETEST 8 f9 mundo_sesion=Normal archivo=Hard/4242 cargado=Normal/0 tierra_cargada=314970 archivo=629940 sesion=314970 perfil=1,200/0,960/1,200 reescrito=Normal/0 borrado=True aviso="Partida cargada." ok=False
SAVETEST FALLIDO
`

Verde:

`text
SAVETEST 8 f9 mundo_sesion=Normal archivo=Hard/4242 cargado=Hard/4242 sistema=Hard/4242 tierra_cargada=629940 tierra_archivo=629940 tierra_sesion=314970 perfil=0,960/0,960/1,200 reescrito=Hard/4242 borrado=True aviso="Partida cargada. Se abrio el mundo de la partida." ok=True
SAVETEST OK
`

Mutacion del codigo nuevo, `LoadedSave` con `system.Settings` en vez de
`loadSystem.Settings` (el mundo que ve el perfil seria el de la sesion aunque las
naves ya sean del archivo):

`text
SAVETEST 8 f9 mundo_sesion=Normal archivo=Hard/4242 cargado=Normal/0 sistema=Hard/4242 tierra_cargada=629940 tierra_archivo=629940 tierra_sesion=314970 perfil=1,200/0,960/1,200 reescrito=Hard/4242 borrado=True aviso="Partida cargada. Se abrio el mundo de la partida." ok=False
SAVETEST FALLIDO
`

La sonda mide las dos mitades del recorrido del jugador: el radio de la Tierra
cargada es el de Dificil (629940 m) y no el de la sesion (314970 m), el perfil que
compone el mundo cargado es el de Dificil (0,960) y no el de la sesion (1,200), y el
`F5` siguiente deja el archivo en `Hard/4242`.

## Fragmentos

`text
archivo: PRUEBAS.md
donde: fila de `--save-test` en la tabla de banderas (linea 309)
antes: `SAVETEST 6 tutorial nuevo/guardado/releido/sin_bloque/ok`, y el cierre `SAVETEST OK`/`SAVETEST FALLIDO` |
despues: `SAVETEST 6 tutorial nuevo/guardado/releido/sin_bloque/ok`, `SAVETEST 7 arranque nueva/continuar/tutorial_nueva/tutorial_continuar/ok`, `SAVETEST 8 f9 mundo_sesion/archivo/cargado/sistema/tierra_cargada/tierra_archivo/tierra_sesion/perfil/reescrito/borrado/aviso/ok`, y el cierre `SAVETEST OK`/`SAVETEST FALLIDO` |
`

El mismo fragmento agrega `SAVETEST 7`, que existia desde el 438 y la fila no
listaba.

`text
archivo: PRUEBAS.md
donde: lista «No quedan filas», entrada «Guardado de partida en vuelo» (linea 518)
antes: - **Guardado de partida en vuelo** — `F5`/`F9`: `SAVETEST 3` y `4` (ítem 298).
despues: - **Guardado de partida en vuelo** — `F5`/`F9`: `SAVETEST 3`, `4` y `8` (ítems 298 y 490).
`

## Limites

- La asignacion `_world = loaded.World` dentro de `ApplyLoadedFlight` es privada y la
  prueba de escena no la aprieta: mide la puerta (`ApplySaveKey`), que es la que
  entrega el mundo, y el perfil por `ApplyFlightProfile`. Es el mismo tipo de hueco
  que el 483 cerro en `ApplySettings`.
- El caso 8 no cubre un sistema propio en disco: el archivo de sistema de la prueba
  no existe y la reconstruccion cae en `DefaultSolarSystem`, que es la rama que
  escala los planetas.
