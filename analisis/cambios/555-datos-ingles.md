# Item 555 — los datos del desafío y del tutorial con la interfaz en inglés

Estado: **cerrado**. Los datos que la fila V13 de
`analisis/C08-VENTANA-RESULTADO.md` mostró en castellano con la interfaz en
inglés ya salen de la tabla. Suite **1068/1068** (1065 + 3 pruebas nuevas) y
`--hud-test`, `--career-test`, `--editor-test` y `--mixed-test` en verde.

## Qué se cableó

| Línea observada con EN | Sitio | Autor ahora |
| --- | --- | --- |
| `Challenge Alcanzar 10 km: Ascender a 5 km sobre el terreno.` | `ChallengeCatalog` → `Hud.ChallengeLine` | `Challenge.Name` y `ChallengeStep.Description` resuelven la clave |
| `Tutorial 2/4: Ascenso - Asciende por encima de los 1000 m de altura.` | `FlightTutorial` → `Hud.TutorialLine` | `TutorialStep.Title` y `.Hint` resuelven la clave |
| `Tutorial 1 de 5: Módulo de mando - …` (barra del editor) | `BuildTutorial` → `Editor.StatusText` | ídem |
| `Despegue — ready.` | `FlightTutorial` → `Hud.StepDoneNotice` | `TutorialStep.Title` |

No se tocó ningún sitio de composición: `Hud.Format.cs`, `Main.cs` y `Editor.cs`
siguen leyendo `.Name`, `.Title` y `.Hint`. Lo que cambió es que esas
propiedades ya no devuelven un literal guardado, sino `Localization.Get(clave)`
evaluado al leerlas. Así un cambio de idioma se ve en el renglón siguiente y el
mismo desafío no puede mostrar dos redacciones.

## Las claves

El esquema se **deriva de los identificadores**, no se escribe a mano:

- `challenge.<id>.name`, `challenge.<id>.description`,
  `challenge.<id>.<paso>` — `ChallengeCatalog` lo arma con un `Key(suffix)` local.
- `tutorial.<tutorial>.<paso>.title` y `.help` — `TutorialStep.For` es el único
  sitio que lo arma.

Son **32 claves** (3 desafíos × nombre y resumen, 8 pasos de desafío, 9 pasos de
tutorial × título y ayuda) en las dos tablas. El español es **byte a byte** el que
había, con sus acentos: el editor muestra el título y la ayuda del tutorial sin el
filtro de acentos del HUD, así que no se podía normalizar.

## Pruebas

Tres pruebas nuevas, todas en el núcleo:

1. `LocalizationTests.LosDatosDelDesafioYDelTutorial_ConservanElTextoEnEspanolYCambianEnIngles`
   — fija las 32 filas en español y exige en inglés otro texto, sin acentos.
2. `LocalizationTests.CadaDesafioYCadaPasoDelTutorial_TieneSuClaveEnLasDosTablas`
   — deriva la clave de cada desafío, paso y tutorial reales y exige que exista en
   las dos tablas: un paso nuevo sin sus dos filas cae acá.
3. `TextosConUnSoloDuenoTests.LosDatosDelDesafioYDelTutorial_NoSeEscribenAMano`
   — prohíbe que cualquiera de los seis archivos del núcleo tenga entre comillas
   un valor de las familias `challenge.*`/`tutorial.*`, y exige que la clave se
   derive. La lista de textos prohibidos sale de la tabla, no está escrita acá.

En la escena, `ingles_vuelo` cambió de sentido: antes exigía que los datos fueran
**iguales** en los dos idiomas (`datos_iguales`), que es exactamente el defecto;
ahora cada línea declara sus datos con una función que los lee en el idioma
puesto, y se exige que en español estén en la foto y que en inglés aparezcan
traducidos y no quede su versión castellana (`datos_cambian`).

## Evidencia

`text
suite base: Correctas! - Con error: 0, Superado: 1065, Omitido: 0, Total: 1065, Duración: 2 s
rojo nucleo: Con error! - Con error: 2, Superado: 0, Omitido: 0, Total: 2
                falta challenge.challenge_10km.name en alguna de las dos tablas
                Assert.NotEmpty Failure: Collection was empty
rojo escena: HUDTEST ingles_vuelo lineas=11 restan_espanol=desafio=Alcanzar 10 km |
                desafio=Ascender a 5 km sobre el terreno. | tutorial=Ascenso |
                tutorial=Asciende por encima de los 1000 m de altura. | paso_listo=Despegue
                faltan_ingles=ninguna datos_cambian=False espanol_igual=foto ok=False
                HUDTEST FALLIDO / exit=1
verde nucleo: Correctas! - Con error: 0, Superado: 1068, Omitido: 0, Total: 1068, Duración: 1 s
verde escena: HUDTEST ingles_vuelo lineas=11 restan_espanol=ninguna faltan_ingles=ninguna
                datos_cambian=True espanol_igual=foto ok=True
                HUDTEST OK / exit=0
career: CAREERTEST desafios camino=True linea="Desafio Poner una nave en orbita: Salir de la atmosfera: ascender a 40 km."
                CAREERTEST OK / exit=0
editor: EDITORTEST ingles_editor medidas=7 restan_espanol=ninguna faltan_ingles=ninguna
                restaurado_espanol=True ok=True
                EDITORTEST OK / exit=0
mixed: MIXEDTEST OK / exit=0  (39 líneas MIXEDTEST)
casos/suites: casos=1068 suites=127   (dotnet test --list-tests)
ensamblado: Test-Path game/.godot/mono/temp/bin/Debug/Ors.Game.dll = True (597504 bytes)
`

La foto en español de las once líneas (`texto_es=`) sigue siendo la que mostró la
ventana, incluidos `Desafio Alcanzar 10 km: Ascender a 5 km sobre el terreno.` y
`Tutorial 2/4: Ascenso - Asciende por encima de los 1000 m de altura.`. La foto en
inglés (`texto=`) es ahora
`Challenge Reach 10 km: Climb 5 km above the ground.` y
`Tutorial 2/4: Ascent - Climb above 1000 m of altitude.`

## Mutación

Se devolvió el nombre del primer desafío al literal (`"Alcanzar 10 km"` en lugar de
`Key("name")`) y se restituyó con `dotnet build Ors.slnx -t:Rebuild`:

`text
falta Alcanzar 10 km en alguna de las dos tablas
  Ors.Core.Tests.LocalizationTests.CadaDesafioYCadaPasoDelTutorial_TieneSuClaveEnLasDosTablas [FAIL]
Assert.DoesNotContain Failure: Sub-string found
  Ors.Core.Tests.TextosConUnSoloDuenoTests.LosDatosDelDesafioYDelTutorial_NoSeEscribenAMano [FAIL]
`

La prueba que fija el texto **no** cae con esa mutación, y es correcto: el literal
dice lo mismo que la tabla. Por eso hacen falta las otras dos — la que exige que la
clave exista y la que prohíbe la copia.

## Fragmentos para los documentos

Se aplican **después** de los del ítem 543, que agregan la fila `ingles_vuelo` y la
viñeta de las líneas de vuelo.

`text
archivo: PRUEBAS.md
donde: «Fuentes de verdad», fila «Casos y suites»
antes: | Casos y suites | 1065 casos en 127 suites | `dotnet test --list-tests`, agrupando por la clase del nombre completo (el comando de «Suites existentes»); la tabla se regenera, no se edita a mano |
despues: | Casos y suites | 1068 casos en 127 suites | `dotnet test --list-tests`, agrupando por la clase del nombre completo (el comando de «Suites existentes»); la tabla se regenera, no se edita a mano |
comando: dotnet test --list-tests
estado: superado (ítem 571, 1/12/2026): la cifra de la tanda es `1078 casos en 129 suites`, aplicada en `PRUEBAS.md:599` desde los fragmentos del 562 y del 568
`

`text
archivo: ESTADO.md
donde: tabla «Cifras al día», filas «Casos de prueba» y «Suite en verde»
antes: | Casos de prueba | 1065 | `dotnet test --list-tests` |
       | Suite en verde | 1065/1065, 0 omitidas | `dotnet test` |
despues: | Casos de prueba | 1068 | `dotnet test --list-tests` |
         | Suite en verde | 1068/1068, 0 omitidas | `dotnet test` |
comando: dotnet test
estado: superado (ítem 571, 1/12/2026): `ESTADO.md:37-39` quedó en 1078 casos y 1078/1078, desde los fragmentos del 562 y del 568
`

`text
archivo: PRUEBAS.md
donde: tabla «Qué emite --hud-test», fila `ingles_vuelo`
antes: | `ingles_vuelo` | 2 | `lineas=<n> restan_espanol=<literales> faltan_ingles=<claves> datos_iguales=<bool> espanol_igual=<foto\|nombres> ok=<bool>`; y `texto="<texto>" texto_es="<texto>"` |
despues: | `ingles_vuelo` | 2 | `lineas=<n> restan_espanol=<literales> faltan_ingles=<claves> datos_cambian=<bool> espanol_igual=<foto\|nombres> ok=<bool>`; y `texto="<texto>" texto_es="<texto>"` |
comando: Select-String -Path game/Scripts/SelfTest.Hud.cs -Pattern 'HUDTEST ingles_vuelo'
estado: consumido antes de esta pasada; `PRUEBAS.md:541` ya publica `datos_cambian=<bool>` y la fila existe con `espanol_igual=<foto\|literales>`
`

`text
archivo: PRUEBAS.md
donde: «Qué vigila --hud-test», última frase de la viñeta «Líneas de vuelo»
antes: y el nombre y el paso del desafío y el título y la ayuda del tutorial —datos de `ChallengeCatalog` y `FlightTutorial`— tienen que estar iguales en los dos idiomas.
despues: y el nombre y el paso del desafío y el título y la ayuda del tutorial —datos de `ChallengeCatalog`, `FlightTutorial` y `BuildTutorial`— salen desde el ítem 555 de la tabla: en inglés tienen que aparecer traducidos y su versión castellana no puede quedar (`datos_cambian`). Las 53 líneas de familia y las treinta y una familias no cambian.
estado: no aplicable (ítem 571, 1/12/2026): el `antes:` de esta frase ya no existe en `PRUEBAS.md`; la viñeta vigente es «Líneas de vuelo en inglés» (`PRUEBAS.md:509`) y sus cuentas son las del 566 (55 líneas y 33 familias), no las de este fragmento
`

## Comentarios de código que quedaron vencidos

Están fuera de la superficie de este ítem (`Hud*.cs` salvo `SelfTest.Hud.cs`, y
`Main.cs`, `Editor.cs`). Dicen que el nombre del desafío y los textos del tutorial
no pasan por la tabla, y desde este ítem sí pasan.

| Archivo:línea | Dice | Debería decir |
| --- | --- | --- |
| `game/Scripts/Hud.Format.cs:198-199` | `El nombre y el paso son datos de <see cref="ChallengeCatalog"/> y viajan tal cual en los dos idiomas; lo que cambia con el idioma es la palabra que arma la frase.` | `El nombre y el paso vienen del catálogo y ya están en el idioma activo (ítem 555): la frase que los arma sale de la tabla y el dato también.` |
| `game/Scripts/Hud.Format.cs:217-218` | `El titulo y la ayuda son datos de <see cref="Ors.Core.Tutorials.FlightTutorial"/> y no se traducen aca.` | `El titulo y la ayuda los entrega <see cref="Ors.Core.Tutorials.FlightTutorial"/> ya en el idioma activo (ítem 555).` |
| `game/Scripts/Main.cs:1797-1799` | `El nombre y el paso son datos del catalogo; la palabra que los rodea vive en la tabla, asi que con la interfaz en ingles la linea ya no empieza con "Desafio" (item 543).` | `El nombre y el paso los entrega el catalogo en el idioma activo y la palabra que los rodea vive en la tabla: con la interfaz en ingles la linea entera esta en ingles (items 543 y 555).` |
| `game/Scripts/Editor.cs:1430-1431` | `No estan los nombres de las piezas ni los pasos del tutorial: son datos del catalogo y del nucleo, y se escriben igual en los dos idiomas.` | `No estan los nombres de las piezas: son datos del catalogo y se escriben igual en los dos idiomas. Los pasos del tutorial ya se traducen (item 555) y no hace falta vigilarlos.` |
| `game/Scripts/Editor.cs:1556-1557` | `No entran los nombres de las piezas ni los pasos del tutorial: son datos del catalogo y del nucleo.` | `No entran los nombres de las piezas: son datos del catalogo. Los pasos del tutorial si entran desde el item 555, porque ahora siguen al idioma.` |

## Riesgos

- **`--career-test` depende del orden de despacho**: `SelfTest.World.cs:1351-1355`
  y `1394-1395` comparan la línea del desafío contra literales castellanos, y pasan
  porque `SelfTest.cs:105` despacha la bandera antes de que la escena aplique el
  idioma guardado. Se verificó con `UiLanguage: 1` (inglés) en `ajustes.json` y la
  línea salió en castellano. Si alguien mueve el despacho detrás de la aplicación
  del idioma, esa prueba cae sin que el juego tenga un defecto.
- **`--hub-test` y `--menu-test`** no se corrieron en esta unidad; no tocan los
  datos del catálogo salvo `Hub.cs:166,176`, que muestra `challenge.Name` y por
  eso sigue al idioma igual que las demás pantallas.
- **Estado compartido de Godot**: `--editor-test` escribió en
  `%APPDATA%\Godot\app_userdata\Orbital Rocket Simulator` (`ajustes.json`,
  `carrera.json`, `desafios.json`, `partida.json`, `sistema.json`) con hora
  11:27. Es el mismo directorio que usa otra unidad en paralelo; no se restauró
  desde acá porque está fuera de la superficie.

## Key Learnings

- El formato y el dato son dos deudas distintas: el 543 dejó la frase en la tabla y
  la prueba exigía que el dato fuera **igual** en los dos idiomas, así que medía el
  defecto como si fuera el contrato. Cambiar la prueba de «igual» a «traducido y
  distinto» fue el paso que abrió el trabajo.
- Resolver `Localization.Get(clave)` **al leer** y no al construir deja intactos
  los sitios de composición: tres archivos fuera de la superficie (`Main.cs`,
  `Editor.cs`, `Hud.Format.cs`) siguen leyendo `.Name`, `.Title` y `.Hint` sin
  cambiar una línea.
- La prueba que fija el texto no sirve contra una copia: el literal dice lo mismo
  que la tabla. Contra la copia hace falta la guarda que lee la fuente, y su lista
  de textos prohibidos tiene que salir de la tabla para no envejecer.
