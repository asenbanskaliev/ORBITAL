# Unidad 417 — nombres de acción, de tecla, naves de ejemplo y dificultad en la tabla

Fragmentos para aplicar en una sola pasada al cerrar la tanda. Las cifras de casos
(871 → 875) las regenera `tools/cerrar.ps1`; quedan acá las filas de `PRUEBAS.md`
que traen texto, no sólo número.

`text
archivo: README.md
donde: sección «Decisión declarada, aproximación o pendiente», viñeta del idioma (líneas 141-146)
antes: - El idioma se elige en Ajustes (español o inglés), se guarda en
  `ajustes.json` y se aplica antes de dibujar el menú. El menú principal, sus
  dos líneas de estado, el menú de pausa y el panel de ajustes salen de
  `Localization`; el HUD, el editor, los nombres de las naves de ejemplo, los
  nombres de teclas (`KeyMap.ActionName`/`KeyMap.KeyLabel`) y el selector de
  dificultad siguen escritos en español. Ver `docs/MANUAL.md` §6.
despues: - El idioma se elige en Ajustes (español o inglés), se guarda en
  `ajustes.json` y se aplica antes de dibujar el menú. Salen de `Localization` el
  menú principal, sus dos líneas de estado, el menú de pausa, el panel de ajustes,
  los 29 nombres de acción y las 9 etiquetas de tecla (`KeyMap.ActionName`,
  `KeyMap.KeyLabel`), los botones de las naves de ejemplo y el selector de
  dificultad entero. Siguen escritos en español, como deuda declarada, el HUD
  (con sus frases alrededor de las teclas) y el editor. Ver `docs/MANUAL.md` §6.
comando: Godot --headless --path game -- --menu-test
`

`text
archivo: docs/MANUAL.md
donde: sección 6, párrafo «El idioma.»
antes: <el `despues` del fragmento de `413-idioma-ui.md`; este reemplazo va después de aquél>
despues: **El idioma.** Ajustes tiene un selector de idioma con dos opciones,
  español e inglés. Al elegir una, la pantalla de ajustes y el menú que queda
  detrás se reescriben en el acto, y la elección se guarda en `ajustes.json`
  (`UiLanguage`). En el arranque, el menú principal aplica el idioma guardado
  antes de escribir la primera etiqueta; si el archivo trae un idioma que esta
  versión no conoce, cae en español sin romper la carga. Del menú principal salen
  de la tabla el título, el lema, la línea inferior, los seis botones, el rótulo y
  los dos botones de las naves de ejemplo y el aviso de partida guardada; del menú
  de pausa, las seis claves `pause.*`; de los ajustes, todas sus etiquetas; del
  mapa de teclas, los 29 nombres de acción y las 9 etiquetas de tecla que escribe
  la franja de controles; del selector de dificultad, el título, la ayuda, los
  cuatro niveles y sus líneas de qué cambia. El nivel `Normal` se llama `Medium`
  en inglés para no dejar una palabra idéntica en las dos tablas. Queda en español
  el texto escrito a mano del HUD —las frases que rodean a las teclas, que por eso
  aparecen mezcladas en inglés— y el del editor: son la deuda que sigue abierta.
comando: Godot --headless --path game -- --menu-test
`

`text
archivo: PRUEBAS.md
donde: fila de `--menu-test` en la tabla de banderas (línea 292)
antes: `MENUTEST botones=<n> titulo="<título>" naves=<n> idioma_arranque=<idioma> lema="<lema>"`, `MENUTEST naves_ejemplo=<id>=<piezas>/<valida> esperadas=<n> piezas_ok=<bool>,..., `MENUTEST ajustes..., `MENUTEST idioma..., `MENUTEST dificultad..., `MENUTEST pantallas OK`
despues: `MENUTEST botones=<n> titulo="<título>" naves=<n> idioma_arranque=<idioma> lema="<lema>"`, `MENUTEST naves_ejemplo=<id>=<piezas>/<valida> esperadas=<n> piezas_ok=<bool>,..., `MENUTEST ingles franja=<n> dificultad=<n> naves=<bool> tabla=<bool> halladas="<literales>" ok=<bool>`, `MENUTEST ajustes..., `MENUTEST idioma..., `MENUTEST dificultad..., `MENUTEST pantallas OK`
comando: Godot --headless --path game -- --menu-test
`

`text
archivo: PRUEBAS.md
donde: fila de `LocalizationTests` en la tabla de suites (línea 128)
antes: | `LocalizationTests` | 6 | Textos en dos idiomas: ambos tienen exactamente las mismas claves, ninguna traducción está vacía, el eslogan cambia con el idioma y el nombre del juego no, y una clave inexistente se muestra como la clave. |
despues: | `LocalizationTests` | 12 | Textos en dos idiomas: ambos tienen exactamente las mismas claves, ninguna traducción está vacía, el eslogan cambia con el idioma y el nombre del juego no, una clave inexistente se muestra como la clave y el menú de pausa toma sus etiquetas de la tabla; además, las 56 claves de los nombres de acción, etiquetas de tecla, naves de ejemplo y selector de dificultad existen en las dos tablas y cambian de idioma, salvo las que se justifican iguales (una sigla y seis nombres de tecla o símbolos), y el texto español de esos cuatro bloques es letra por letra el que ya mostraba la pantalla. |
comando: dotnet test --list-tests
`

`LocalizationTests` ya tenía 8 casos y la fila decía 6: esta pasada la corrige a 12
y suma la descripción de lo nuevo.

`text
archivo: TODO.md
donde: ítem 417
antes: - [ ] 417. **En ingles la interfaz queda a medias** (deuda declarada por el 413):...
despues: - [x] 417. **En ingles la interfaz queda a medias** (deuda declarada por el 413): los 29 nombres de accion y las 9 etiquetas de tecla de `KeyMap`, los botones de las naves de ejemplo y el `DifficultySelector` pasaron a la tabla en las dos lenguas, con el espanol letra por letra igual. En ingles no queda ninguno de los literales `Coma`, `Espacio`, `Retroceso`, `Normal`, `Realista`, `Dificil`, `Naves` en la franja de controles ni en el selector (`--menu-test`, linea `MENUTEST ingles... ok=True`). Sigue en espanol, como deuda aparte, el texto escrito a mano del HUD y del editor. PRUEBAS: `dotnet test` 875, `--menu-test` con las dos lineas nuevas.
comando: dotnet test; Godot --headless --path game -- --menu-test
`

