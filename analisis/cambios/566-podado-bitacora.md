# 566 — la bitácora podada tiene sonda

Ítem 566, hallazgo #8 de `analisis/REVISION-535.md`. El HUD recorta la bitácora
y ninguna prueba medía el recorte con el tope escrito aparte: `logCapped`
(`SelfTest.Hud.cs:2377-2383`) decide contra `Hud.LogRowLimit`, así que bajar el
tope del código mueve la aserción que lo vigila, y los eventos no tenían ninguna
—`bitacora` cuenta renglones `t ` (`:2350-2351`, `:2374-2375`) y `bitacora_ancho`
mide el ancho—.

`Hud.Log.cs` **no cambió**: el podado está y funciona. Lo que faltaba era
medirlo.

## Lo medido

Tope del panel, leído del árbol el 01/12/2026: `Hud.LogRowLimit = 8`
(`Hud.Log.cs:37`) y `Hud.LogEventLimit = 4` (`Hud.Log.cs:45`). Ningún documento
declara el número: `PRUEBAS.md:505` nombra la constante, no el valor. La escena
publica los dos números y los exige como literales propios
(`SelfTest.Hud.cs`, `LogRowsTope`/`LogEventsTope`), así que mover el tope del
código ahora es rojo.

## La sonda

`LogTrim` (nueva, en `SelfTest.Hud.cs`) arma un vuelo en caída libre sobre la
Luna desde 50 km, sin atmósfera: doce muestras (`8 + 4`) y seis acoples
(`4 + 2`), cada uno con nombre propio. Mide el texto del panel
(`Hud.MeasureLog`), cuenta renglones y líneas de evento, y comprueba que la
muestra y el evento más viejos se descartaron y que los más nuevos sobrevivieron.

| mutación aplicada | línea observada |
|---|---|
| ninguna (verde) | `HUDTEST bitacora_podado muestras=12 quedan=8 tope=8 eventos=6 quedan_eventos=4 tope_eventos=4 vieja_fuera=True nueva_dentro=True evento_viejo_fuera=True evento_nuevo_dentro=True ok=True` |
| `Hud.Log.cs:106` y `:117` piden todo (`Math.Max(1, count)`) | `quedan=12 tope=8... quedan_eventos=6 tope_eventos=4 vieja_fuera=False... evento_viejo_fuera=False... ok=False` |
| sólo `:117` pide todo (eventos) | `quedan=8 tope=8 eventos=6 quedan_eventos=6 tope_eventos=4 evento_viejo_fuera=False ok=False` |
| `LogRowLimit = 6` (tope movido) | `quedan=6 tope=8... ok=False`, mientras `bitacora` publica `tope=6/6` |

La tercera fila es la que cierra el hallazgo: sin esta sonda, quitar el recorte
de eventos deja la corrida entera en verde.

## Fragmentos para el padre

`text
archivo: PRUEBAS.md
donde: fila de `--hud-test` en la tabla de banderas (hoy línea 336), lista de familias
estado: ancla corta a propósito: el mismo renglón lo escriben 526, 528, 530 y 537 y el conteo del documento ya está atrasado
antes: `bitacora`, `bitacora_ancho`, `redaccion`
despues: `bitacora`, `bitacora_ancho`, `bitacora_podado`, `redaccion`
comando: Select-String -Path game\Scripts\SelfTest.Hud.cs -Pattern 'GD.Print\(\$"HUDTEST (\w+)'
estado: consumido (ítem 571, 1/12/2026); aplicado en `PRUEBAS.md:338`, dentro de la fila de `--hud-test`
`

`text
archivo: PRUEBAS.md
donde: «Qué emite `--hud-test`», párrafo del conteo (hoy líneas 515-521)
antes: Las 51 líneas de familia con prefijo `HUDTEST ` que declara el archivo se reparten en treinta familias, más la línea final `HUDTEST OK`/`HUDTEST FALLIDO`. Se comprueba con `Select-String -Path game/Scripts/SelfTest.Hud.cs -Pattern 'GD.Print\(\$"HUDTEST'`, que devuelve 51 líneas; repetido con `-Pattern 'GD.Print\(\$"HUDTEST (\w+)'` y agrupando la captura por primer token, devuelve treinta familias: <lista de la línea 521>
despues: Las 55 líneas de familia con prefijo `HUDTEST ` que declara el archivo se reparten en treinta y tres familias, más la línea final `HUDTEST OK`/`HUDTEST FALLIDO`. Se comprueba con `Select-String -Path game/Scripts/SelfTest.Hud.cs -Pattern 'GD.Print\(\$"HUDTEST'`, que devuelve 55 líneas; repetido con `-Pattern 'GD.Print\(\$"HUDTEST (\w+)'` y agrupando la captura por primer token, devuelve treinta y tres familias: `acople=6, ancho=3, anclaje=1, aviso=2, bitacora=1, bitacora_ancho=1, bitacora_podado=1, booster=1, carenado=1, dano=1, dificultad_paracaidas=1, energia=1, faltan=1, ingles=1, ingles_avisos=2, ingles_marcas=2, ingles_nucleo=2, ingles_telemetria=2, ingles_vuelo=2, mapa=1, mapa_ancla=1, mapa_banda=1, mapa_solape=1, nombres=1, paracaidas=1, piezas=1, piloto=1, redaccion=2, renglones=1, ruedas=1, telemetria=9, texto=1, torre=1`.
comando: Select-String -Path game\Scripts\SelfTest.Hud.cs -Pattern 'GD.Print\(\$"HUDTEST (\w+)'
estado: consumido (ítem 571, 1/12/2026); aplicado en `PRUEBAS.md:520-530`, con la misma medición de 55 líneas y 33 familias; también se corrigió el párrafo de `acople` (la escena emite 54 líneas de familia, la tabla suma 55)
`

La cifra 55/33 es la medida en el árbol, no la del documento más uno: el
documento dice 51/30 y el árbol ya emitía **54 líneas en 32 familias** antes de
esta unidad (`ingles_vuelo=2` y `mapa_banda=1` son de otras unidades de la
tanda). Esta unidad suma **1 línea y 1 familia**. Si otra unidad de la misma
tanda suma o quita familias, aplica el delta, no el total.

`text
archivo: PRUEBAS.md
donde: tabla «Qué emite `--hud-test`», después de la fila `bitacora` (hoy línea 558)
antes: falta la fila de `bitacora_podado`
despues: | `bitacora_podado` | 1 | `muestras=<n> quedan=<n> tope=<n> eventos=<n> quedan_eventos=<n> tope_eventos=<n> vieja_fuera=<bool> nueva_dentro=<bool> evento_viejo_fuera=<bool> evento_nuevo_dentro=<bool> ok=<bool>` |
comando: Godot... --headless --path game -- --hud-test
estado: consumido (ítem 571, 1/12/2026); la fila quedó en `PRUEBAS.md:566`, después de `bitacora` y antes de `redaccion`
`

`text
archivo: PRUEBAS.md
donde: «Qué vigila `--hud-test`», después de la viñeta «Bitácora de vuelo» (hoy línea 505)
antes: falta la viñeta de la bitácora podada
despues: - Bitácora podada: el panel recorta el historial con dos topes, `Hud.LogRowLimit` para las muestras y `Hud.LogEventLimit` para los eventos, y hasta el 566 ninguna prueba medía el recorte con el número escrito aparte —`logCapped` decide contra la misma constante que vigila, y los eventos no tenían sonda—. Sobre un vuelo de doce muestras y seis acoples, el texto del panel tiene que mostrar `quedan` igual a 8 y `quedan_eventos` igual a 4, los topes son literales de la escena (`LogRowsTope`/`LogEventsTope`) para que mover el tope del código sea rojo, y tiene que sobrevivir la muestra y el evento más nuevos y haberse descartado los más viejos (`vieja_fuera`, `nueva_dentro`, `evento_viejo_fuera`, `evento_nuevo_dentro`).
comando: Godot... --headless --path game -- --hud-test
estado: consumido (ítem 571, 1/12/2026); la viñeta quedó en `PRUEBAS.md:508`, después de «Bitácora de vuelo»
`

## Lo que no se tocó

- `Hud.Log.cs`: se mutó y se restauró tres veces para medir el rojo; el archivo
  quedó en su estado original (tope 8 y 4, las dos consultas al núcleo con su
  tope).
- `PRUEBAS.md`, `docs/` y `C08-VERIFICACION-VISUAL.md`: los aplica el padre en
  una sola pasada.

## El otro podado del hallazgo #8

El hallazgo #8 nombra dos recortes. El de esta unidad es el del panel
(`Hud.LogRowLimit`/`Hud.LogEventLimit`), que es el que la escena puede medir sin
tocar el juego. El otro —`Main.ForgetLogsOutsideFleet`, `Main.cs:3817-3833`,
llamado en `Main.cs:3785`— descarta el historial de la nave que sale de la flota
y **sigue sin sonda**: `_logs` es privado de `Main` y `SelfTest` no tiene acceso,
así que una prueba del podado de la flota necesita un lector en `Main.cs`, que es
de otra unidad (hallazgo #7, los pilotos). Queda declarado, no cubierto.

