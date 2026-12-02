# 492 — El aviso de la fila movida y la particion de fabrica

Estado: **hecho; suite 995/995, `--menu-test` y `--mixed-test` en verde.** El
padre aplica los fragmentos de abajo en una sola pasada.

## La decision (canal del aviso)

El canal es **un campo del resultado de la carga que la pantalla muestra**, con
esta forma concreta: `KeyBindings.Moved` lo llena `Clamped`, `KeyMap` lo
conserva de la ultima carga y `SettingsPanel` lo escribe en su linea de estado.

Razon en una linea: **el archivo se lee al arrancar, mucho antes de que exista
una pantalla**, asi que el aviso tiene que sobrevivir en `KeyMap` hasta que el
jugador abre Ajustes; y la linea de estado es el unico texto libre que el panel
tiene, porque no hay ventana modal que reutilizar.

## Que cuenta como "fila movida"

Solo lo que el archivo declaraba **legal** (tecla presente, no vacia, no
reservada) y que la carga no conservo. Con `{"Transfer":"Shift","Save":"G"}` el
aviso nombra **`Save`**, no `Transfer`: la tecla de `Transfer` nunca fue legal y
el jugador no declaro un remapeo ahi. La politica del 482 no cambia; el aviso
describe lo que ya pasaba.

La lista tampoco se escribe en el archivo: `Moved` lleva `[JsonIgnore]`, asi que
el formato guardado queda byte por byte como estaba (`ToJson` sigue escribiendo
`Version` y `Bindings` y nada mas).

## Texto de pantalla

| idioma | clave | valor |
| --- | --- | --- |
| español | `settings.keyMoved` | `Al cargar las teclas se movio {0}.` |
| español | `settings.keyMovedMany` | `Al cargar las teclas se movieron {0} teclas.` |
| inglés | `settings.keyMoved` | `Loading the keys moved {0}.` |
| inglés | `settings.keyMovedMany` | `Loading the keys moved {0} keys.` |

Una sola fila se nombra con su tecla nueva —`Guardar partida (F5)`—; varias se
cuentan, porque la linea es una sola y la lista de abajo ya muestra cada tecla.

## Las pruebas

- `KeyBindingsTests.LasTeclasDeFabrica_SonUnaParticion` (nueva): 30 acciones, 30
  valores, 30 distintos y `Gimbal` en `Q`. `LasTeclasDeFabrica_SonLasEscritas`
  gana el literal numero 30 (`Q`), que era el que faltaba.
- `KeyBindingsTests.UnaFilaDesplazada_SeInformaEnLaCarga`,
  `UnArchivoQueVuelveALaFabrica_InformaTodasLasFilasQueCambiaron`,
  `UnaCargaQueConservaTodo_NoInformaNingunaFila`,
  `LasFrasesDelAviso_SalenDeLaTablaYSinAcentos` y
  `ElAviso_NoSeEscribeEnElArchivo`.
- Escena: `SelfTest.Screens.CheckKeyMovedNotice`, linea
  `MENUTEST teclas_aviso movidas=<n> mapa=<bool> aviso=<bool> limpio=<bool> ok=<bool>`.
  Carga un archivo con `Transfer=Shift` y `Save=G`, monta el panel y exige el
  texto literal; despues carga un mapa sin filas movidas y exige que la linea
  vuelva a `Los cambios se guardan solos.`.

## Rojo observado

Prueba de la particion, mutacion `[KeyAction.Gimbal] = "Q"` borrado de la tabla:

`text
[xUnit.net 00:00:00.37]     Ors.Core.Tests.KeyBindingsTests.LasTeclasDeFabrica_SonUnaParticion [FAIL]
   Assert.Equal Failure: Values differ
Expected: 30
Actual:   29
Con error! - Con error:     3, Superado:     2, Omitido:     0, Total:     5
`

Segunda mutacion, `[KeyAction.Gimbal] = "E"` (misma cuenta, tecla repetida):

`text
[xUnit.net 00:00:00.46]     Ors.Core.Tests.KeyBindingsTests.LasTeclasDeFabrica_SonUnaParticion [FAIL]
   Assert.Equal Failure: Values differ
Expected: 30
Actual:   29
`

Aviso de la escena, mutacion `ShowLoadNotice;` comentado en `SettingsPanel`:

`text
MENUTEST teclas_aviso movidas=1 mapa=True aviso=False limpio=True ok=False
MENUTEST pantallas FALLIDO
MENUTEST FALLIDO
`

Las tres mutaciones se revirtieron y la corrida final quedo en verde.

## Las lineas (cierre)

`text
dotnet test: Correctas! - Con error:     0, Superado:   995, Omitido:     0, Total:   995
--menu-test: MENUTEST teclas_aviso movidas=1 mapa=True aviso=True limpio=True ok=True
--menu-test: MENUTEST OK
--mixed-test: MIXEDTEST 17 remapeo fabrica=True ata=True fabrica_muda=True nueva_hace=True escala=1->2 conflicto=True conflicto_intacto=True reservada=True reservada_intacto=True guardado=True restaurado=True ok=True
--mixed-test: MIXEDTEST OK
Test-Path game\.godot\mono\temp\bin\Debug\Ors.Game.dll: True
`

## Fragmentos

`text
archivo: PRUEBAS.md
donde: fila de `--menu-test` en la tabla de banderas (linea 292)
antes:... `MENUTEST geometria ancho=<n>/<viewport> alto=<n>/<viewport> margen=<px> entra=<bool>`, `MENUTEST dificultad medida ancho=<n>/<viewport> alto=<n>/<viewport> margen=<px> entra=<bool>`, `MENUTEST pantallas OK` |
despues:... `MENUTEST geometria ancho=<n>/<viewport> alto=<n>/<viewport> margen=<px> entra=<bool>`, `MENUTEST dificultad medida ancho=<n>/<viewport> alto=<n>/<viewport> margen=<px> entra=<bool>`, `MENUTEST teclas shift=<bool> reservada="<frase>" p=<bool> q=<bool> conflicto="<frase>" mapa_intacto=<bool> atada=<bool> guardada=<bool> estado=<bool> ok=<bool>`, `MENUTEST teclas_aviso movidas=<n> mapa=<bool> aviso=<bool> limpio=<bool> ok=<bool>`, `MENUTEST pantallas OK` |
comando: Godot --headless --path game -- --menu-test
`

Nota: la fila no traia `MENUTEST teclas` (la linea del 485 nunca se documento);
el `despues` de arriba la agrega junto con la nueva.

`text
archivo: PRUEBAS.md
donde: cifra de casos (linea 23) y fila «Casos y suites» de la tabla de cifras (linea 539)
antes: Total: 986 casos en 122 suites
despues: Total: 995 casos en 122 suites
comando: dotnet test; dotnet test --list-tests (agrupando por clase)
`

`text
archivo: PRUEBAS.md
donde: fila «Casos y suites» de la tabla de cifras (linea 539)
antes: | Casos y suites | 986 casos en 122 suites |
despues: | Casos y suites | 995 casos en 122 suites |
comando: dotnet test --list-tests, agrupando por la clase del nombre completo
`

`text
archivo: docs/MANUAL.md
donde: seccion 2 «Controles», parrafo de arriba de la tabla de fabrica (linea 333)
antes: pueden reasignar en **Ajustes > Teclas**; el HUD y el despacho usan el mapa guardado, así que la tabla cambia con la reasignación.
despues: pueden reasignar en **Ajustes > Teclas**; el HUD y el despacho usan el mapa guardado, así que la tabla cambia con la reasignación. Si el archivo de teclas trae una fila que no se puede usar (una tecla reservada, por ejemplo), la pantalla de Ajustes lo informa al abrirse: esa fila vuelve a su tecla de fábrica y, si esa tecla estaba tomada por otra acción, la acción desplazada también vuelve a la suya, y la línea de estado dice cuál se movió.
comando: —
`

`text
archivo: TODO.md
donde: item 492 (linea 624)
antes: - [ ] 492. **Una fila invalida mueve una fila valida sin aviso y la particion de fabrica no tiene prueba** (REVISION-488 #3 y #6): con `{"Transfer":"Shift","Save":"G"}` la reparada toma G y desplaza a `Save` a `F5`, y `ToJson` lo persiste **sin decir nada**; ademas el algoritmo depende de que la tabla de fabrica no repita teclas y **ninguna prueba lo verifica** (la lista fija 29 literales y deja afuera `Gimbal a Q`). Avisar que fila se movio y fijar la particion de las 30, con las dos pruebas. ARCHIVOS: `src/Ors.Core/Settings/KeyBindings.cs`, `KeyMap.cs`, `SettingsPanel.cs`, `Localization.cs`, `tests/`. PRUEBAS: 2.
despues: - [x] 492. **El aviso de la fila movida y la particion de fabrica** (REVISION-488 #3 y #6): `Clamped` publica en `KeyBindings.Moved` las filas que el archivo declaraba validas y la carga no conservo (con `{"Transfer":"Shift","Save":"G"}` es `Save`, no `Transfer`, cuya tecla nunca fue legal), `KeyMap` la conserva de la ultima carga y la linea de estado de Ajustes la muestra con `settings.keyMoved` / `settings.keyMovedMany`: una fila se nombra con su tecla nueva, varias se cuentan. La politica del 482 no cambio y la lista no se escribe en el archivo (`[JsonIgnore]`, `ToJson` identico). La particion de fabrica quedo fijada por `LasTeclasDeFabrica_SonUnaParticion` (30 acciones, 30 valores, 30 distintos, `Gimbal` en `Q`) y por el literal 30 en `LasTeclasDeFabrica_SonLasEscritas`; mutaciones: borrar `Gimbal` de la tabla da 29, ponerle `E` da 29 distintos, y comentar el aviso de la escena da `aviso=False`. ARCHIVOS: `src/Ors.Core/Settings/KeyBindings.cs`, `src/Ors.Core/Text/Localization.cs`, `game/Scripts/KeyMap.cs`, `game/Scripts/SettingsPanel.cs`, `game/Scripts/SelfTest.Screens.cs`, `tests/Ors.Core.Tests/KeyBindingsTests.cs`. PRUEBAS: `dotnet test` 995, `--menu-test`, `--mixed-test`.
comando: dotnet test; Godot --headless --path game -- --menu-test; Godot --headless --path game -- --mixed-test
`
