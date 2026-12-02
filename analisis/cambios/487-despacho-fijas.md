# 487 — el despacho de las teclas fijas lee `KeyBindings.Fixed`

## Fragmentos

Aplicar **después** de `475-franja-teclas-fijas.md`: los dos tocan la misma fila.

`text
archivo: PRUEBAS.md
donde: tabla de banderas de «Qué emite --hud-test», fila `faltan`
antes: | `faltan` | 1 | `faltan=<teclas> fijas=<teclas> franja="<texto>"`, con `ninguna` en los dos primeros cuando no falta ninguna tecla y no sobra ninguna de las seis fijas, y si no las teclas ausentes separadas por barras verticales; `franja` es la franja de controles en una linea, con ` / ` en cada salto |
despues: | `faltan` | 1 | `faltan=<teclas> fijas=<teclas> despacho=<teclas> despacho_mapa=<bool> despacho_sistema=<bool> despacho_audio=<bool> viejo_libre=<bool> franja="<texto>"`, con `ninguna` en los tres primeros cuando no falta ninguna tecla de la tabla, no sobra ninguna de las seis fijas y las seis resuelven su rol; si falta alguna, las teclas ausentes separadas por barras verticales. `despacho_mapa` y `despacho_sistema` exigen que `Main.ApplyViewKey` abra el mapa y la vista del sistema con la tecla de la constante; `despacho_audio` enciende y apaga el silencio con la tecla de la constante y exige que el estado vuelva al inicial; `viejo_libre` exige que la tecla de fabrica del piloto (`P`) no despache cuando la lista nombra otra. `franja` es la franja de controles en una linea, con ` / ` en cada salto. `faltan` ya no incluye las seis fijas: su tecla y su frase las exige `fijas` desde la fuente |
comando: Godot... --headless --path game -- --hud-test
`

`text
archivo: PRUEBAS.md
donde: «Qué vigila --hud-test», después de la viñeta «Bitácora de vuelo»
antes: falta la viñeta
despues: - Despacho de las teclas fijas: las seis teclas de `KeyBindings.Fixed` tienen que resolver su rol (`Main.FixedRoleFor`), la vista tiene que abrirse y cerrarse con la tecla de cada constante (`Main.ApplyViewKey`) y el silencio tiene que conmutar y volver a su estado con la suya (`Main.ApplyMuteKey`); con la lista en sus valores de fábrica las teclas son las de siempre (`P`, `M`, `V`, `F2`, `F6`, `F7`). Mover una tecla en la lista deja reservada la nueva y ya no despacha la vieja: `viejo_libre` lo exige.
comando: Godot... --headless --path game -- --hud-test
`

## Lo que cambió y por qué

`KeyBindings.Fixed` se presentaba como dueño único de las seis teclas fijas,
pero el despacho no la leía: `Main` comparaba contra `Key.P`/`Key.F6`/`Key.F7`
en `_UnhandledInput`, contra `Key.M`/`Key.V` en `ApplyViewKey` y contra `Key.F2`
en `ApplyMuteKey`. Con la lista movida, `KeyBindings.Reserved` bloqueaba la tecla
nueva —que nadie atendía— y la vieja quedaba libre para un remapeo: la acción
moría sin que ninguna prueba lo dijera (hallazgo 3 de `REVISION-479.md`).

- `Main.FixedRoleFor` traduce una tecla a rol desde `KeyBindings.Fixed`, una sola
  vez y sin segunda tabla. Las tres puertas del despacho la consultan.
- `SelfTest.Hud` despacha las constantes contra `ApplyViewKey` y `ApplyMuteKey`,
  exige el rol de las seis y que la tecla vieja del piloto no despache.
- `HudKeys` deja de repetir `P ascenso automatico`, `F6 salto a orbita 100 km` y
  `F7 salto a superficie`: son fijas, y el campo `fijas` ya las exige con la
  tecla y la frase derivadas de la fuente. La tabla duplicada obligaba a editar
  la prueba para mover una tecla fija.

Ninguna tecla de fábrica cambia: la franja medida con `--hud-test` es idéntica
carácter por carácter antes y después.
