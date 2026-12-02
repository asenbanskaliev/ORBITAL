# Unidad 413 — selector de idioma

Fragmentos para aplicar en una sola pasada al cerrar la tanda. La cifra nueva de
casos sale de `dotnet test` (`Superado`/`Total`): **871**.

`text
archivo: README.md
donde: seccion "Que esta verificado y que no", primera linea
antes: **Con prueba ejecutable** (`dotnet test`, 868 casos —`dotnet test --list-tests`
despues: **Con prueba ejecutable** (`dotnet test`, 871 casos —`dotnet test --list-tests`
comando: dotnet test
`

`text
archivo: README.md
donde: vineta de la lista de verificado, lineas 118-120
antes: - Rieles seguros, guardado de nave, diseño y flota, ajustes, audio sintetizado,
  telemetría y localización (las dos tablas de texto tienen paridad verificada;
  la interfaz todavía no permite cambiar de idioma).
despues: - Rieles seguros, guardado de nave, diseño y flota, ajustes, audio sintetizado,
  telemetría y localización (las dos tablas de texto tienen paridad verificada y el
  idioma se elige en Ajustes: se guarda, se aplica al instante y al arrancar).
comando: dotnet test; Godot --headless --path game -- --menu-test
`

`text
archivo: README.md
donde: seccion "Decision declarada, aproximacion o pendiente", lineas 141-144
antes: - La interfaz sólo existe en español: la tabla inglesa del núcleo son 22 cadenas
  que ningún menú puede activar, y seis claves (`pause.*`) no se muestran ni en
  español. El detalle está en `docs/MANUAL.md` §6; `Localization.SetLanguage`
  sigue sin llamador.
despues: - El idioma se elige en Ajustes (español o inglés), se guarda en
  `ajustes.json` y se aplica antes de dibujar el menú. El menú principal, sus
  dos líneas de estado, el menú de pausa y el panel de ajustes salen de
  `Localization`; el HUD, el editor, los nombres de las naves de ejemplo, los
  nombres de teclas (`KeyMap.ActionName`/`KeyMap.KeyLabel`) y el selector de
  dificultad siguen escritos en español. Ver `docs/MANUAL.md` §6.
comando: Godot --headless --path game -- --menu-test
`

`text
archivo: docs/MANUAL.md
donde: seccion 6, parrafo "El idioma." (lineas 706-716)
antes: **El idioma.** La interfaz del juego está en español y no hay opción para
  cambiarla: ningún menú ofrece ese cambio. El núcleo sí lleva la tabla inglesa
  completa —22 entradas, exactamente las mismas claves que la española, con una
  prueba que falla si falta cualquier traducción— pero las cadenas inglesas no se
  muestran en ninguna pantalla. El menú de pausa, que abre con `Esc` en vuelo, sí
  pide seis claves de la tabla (`pause.*`: título, continuar, guardar, cargar,
  volver al editor y menú principal), así que el texto de esos botones vive en
  `Localization` y no en `PauseMenu.cs`. Ofrecer el cambio de idioma exige
  traducir antes el HUD y el editor, que todavía escriben sus textos a mano:
  hacerlo sólo en el menú dejaría media interfaz en cada idioma. Por eso la tabla
  queda como preparación verificada, no como función disponible.
despues: **El idioma.** Ajustes tiene un selector de idioma con dos opciones,
  español e inglés. Al elegir una, la pantalla de ajustes y el menú que queda
  detrás se reescriben en el acto, y la elección se guarda en `ajustes.json`
  (`UiLanguage`). En el arranque, el menú principal aplica el idioma guardado
  antes de escribir la primera etiqueta; si el archivo trae un idioma que esta
  versión no conoce, cae en español sin romper la carga. Del menú principal salen
  de la tabla el título, el lema, la línea inferior, los seis botones, el rótulo
  de las naves de ejemplo y el aviso de partida guardada; del menú de pausa, las
  seis claves `pause.*`; de los ajustes, todas sus etiquetas salvo los nombres de
  las teclas. Queda en español el HUD, el editor, los nombres de las naves de
  ejemplo (`ExampleVessels`), los nombres de acción y de tecla (`KeyMap`) y el
  selector de dificultad: son textos escritos a mano que todavía no pasaron a la
  tabla.
comando: Godot --headless --path game -- --menu-test
`

`text
archivo: PRUEBAS.md
donde: bloque "Total contado con el runner"
antes: Total: 868 casos en 111 suites
despues: Total: 871 casos en 111 suites
comando: dotnet test --list-tests
`

`text
archivo: PRUEBAS.md
donde: fila de `GameSettingsTests` en la tabla de suites
antes: | `GameSettingsTests` | 10 | Preferencias del jugador: los valores de fábrica son los literales escritos (cada campo con default propio tiene su valor exacto, no un rango), guardar y cargar conserva y recorta, los valores fuera de rango se recortan, una dificultad inválida cae en Normal y un archivo roto, vacío o inexistente devuelve fábrica. |
despues: | `GameSettingsTests` | 13 | Preferencias del jugador: los valores de fábrica son los literales escritos (cada campo con default propio tiene su valor exacto, no un rango), guardar y cargar conserva y recorta, los valores fuera de rango se recortan, una dificultad inválida cae en Normal y un archivo roto, vacío o inexistente devuelve fábrica; el idioma elegido se guarda y se relee del archivo, y un idioma desconocido (número fuera del enum o texto que no es un idioma) cae en español. |
comando: dotnet test --list-tests
`

`text
archivo: PRUEBAS.md
donde: fila de `--menu-test` en la tabla de banderas
antes: `MENUTEST botones=<n> titulo="<título>" naves=<n>`, `MENUTEST naves_ejemplo=..., `MENUTEST ajustes... guardado=<bool> volumen_ok/calor_ok/warp_ok/silencio_ok/video_ok/alto_ok`, `MENUTEST dificultad..., `MENUTEST pantallas OK`
despues: `MENUTEST botones=<n> titulo="<título>" naves=<n> idioma_arranque=<idioma> lema="<lema>"`, `MENUTEST naves_ejemplo=..., `MENUTEST ajustes... guardado=<bool> volumen_ok/calor_ok/warp_ok/silencio_ok/video_ok/alto_ok`, `MENUTEST idioma antes=<idioma> elegido=<idioma> aplicado=<idioma> texto_antes="<titulo>" texto_despues="<titulo>" cambio=<bool> menu_cambio=<bool> guardado=<idioma>`, `MENUTEST dificultad..., `MENUTEST pantallas OK`
comando: Godot --headless --path game -- --menu-test
`

`text
archivo: PRUEBAS.md
donde: bloque de ejemplo de `--menu-test`
antes: MENUTEST botones=6 titulo="<título>" naves=2
despues: MENUTEST botones=6 titulo="<título>" naves=2 idioma_arranque=<idioma> lema="<lema>"
comando: Godot --headless --path game -- --menu-test
`

`text
archivo: PRUEBAS.md
donde: fila "Casos y suites" del cierre
antes: | Casos y suites | 868 casos en 111 suites |
despues: | Casos y suites | 871 casos en 111 suites |
comando: dotnet test --list-tests
`

Cifras de 868 que también envejecen (mismo reemplazo 868 → 871; ninguna cambia
de sentido, sólo de número): `ESTADO.md:37,39,81,84,109`,
`ARQUITECTURA.md:292`,
`analisis/AUDITORIAS-POR-MUTACION.md:115,119,125`,
suites siguen siendo 111 porque las tres pruebas nuevas entran en
`GameSettingsTests` (`dotnet test --list-tests`).

Además, tres afirmaciones dejan de ser ciertas y no son sólo cifras:

- `PLAN.md:356` (fila P12) y `TODO.md:22` dicen que `SetLanguage` no tiene
  llamador y que las cadenas inglesas no llegan a ninguna pantalla. Ahora el
  selector de Ajustes lo llama y la escena lo verifica
  (`--menu-test`, línea `MENUTEST idioma...`).
- `README.md:120` y `README.md:141-144` decían que la interfaz no permite cambiar
  de idioma (fragmentos de arriba).
- `TODO.md:546` es el ítem 413 de esta unidad; al aplicarse queda cerrado con
  `dotnet test` en 871 y las dos líneas de `--menu-test` de este informe.
