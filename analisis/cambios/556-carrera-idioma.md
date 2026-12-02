# Item 556 — la prueba de carrera y el idioma

Estado: **cerrado**. La prueba del camino de desafíos ya no depende de que
`SelfTest.TryRun` se despache antes de `_Ready`: fija el idioma, lo mide en
castellano y en inglés y lo devuelve. `--career-test` verde en los dos idiomas,
suite 1065/1065, `--hud-test` y `--mixed-test` en verde.

## Que se cableo

`SelfTest.World.cs` — `ReportChallengePath` pasa a ser el envoltorio que fija el
idioma; el recorrido vive en `ChallengePathIn`. Las tres líneas que comparaba
contra literales castellanos se comparan ahora contra el molde de la tabla
(`hud.telemetry.challenge` y `hud.telemetry.challenge.done`) con los datos
escritos en la prueba (`ExpectedChallengeLine`), en el idioma activo. La foto
castellana queda escrita a mano y se conserva igual, porque es la línea que
mostró la ventana real. El aviso de rotación se arma con el mismo molde.

## Rojo

Sintético, porque el orden de despacho lo tapa: con
`Localization.SetLanguage(Language.English)` al entrar a la prueba —lo que deja
la escena que ya aplicó `ajustes.json`— el literal castellano falla.

`text
CAREERTEST desafios activo=challenge_10km,challenge_orbit,challenge_return,challenge_return sembrado=4 nombra=False
CAREERTEST desafios rotacion=False siguiente=challenge_orbit aviso="Challenge Alcanzar 10 km: complete Challenge Poner una nave en orbita: Salir de la atmosfera: ascender a 40 km."
CAREERTEST desafios camino=False linea="Challenge Poner una nave en orbita: Salir de la atmosfera: ascender a 40 km."
CAREERTEST FALLIDO
exit=1
`

## Verde

`text
CAREERTEST desafios activo=challenge_10km,challenge_orbit,challenge_return,challenge_return sembrado=4 nombra=True idioma=Spanish
CAREERTEST desafios rotacion=True siguiente=challenge_orbit aviso="Desafio Alcanzar 10 km: completado Desafio Poner una nave en orbita: Salir de la atmosfera: ascender a 40 km." idioma=Spanish
CAREERTEST hud liberado=True idioma=Spanish
CAREERTEST desafios activo=challenge_10km,challenge_orbit,challenge_return,challenge_return sembrado=4 nombra=True idioma=English
CAREERTEST desafios rotacion=True siguiente=challenge_orbit aviso="Challenge Alcanzar 10 km: complete Challenge Poner una nave en orbita: Salir de la atmosfera: ascender a 40 km." idioma=English
CAREERTEST hud liberado=True idioma=English
CAREERTEST desafios idioma es=True linea_es="Desafio Poner una nave en orbita: Salir de la atmosfera: ascender a 40 km." en=True linea_en="Challenge Poner una nave en orbita: Salir de la atmosfera: ascender a 40 km." foto=True restaurado=True idioma=Spanish
CAREERTEST OK
exit=0
`

Con `Localization.SetLanguage(Language.English)` al entrar (la escena que ya
aplicó el guardado) el verde se mantiene y el idioma vuelve al de entrada:

`text
CAREERTEST desafios idioma es=True linea_es="Desafio Poner una nave en orbita: Salir de la atmosfera: ascender a 40 km." en=True linea_en="Challenge Poner una nave en orbita: Salir de la atmosfera: ascender a 40 km." foto=True restaurado=True idioma=English
CAREERTEST OK
exit=0
`

## Mutacion

Se devolvió el literal castellano en la comparación de la línea activa: el
castellano sigue en verde y el inglés cae. Restituido y recompilado con
`-t:Rebuild`; el hash de `Ors.Game.dll` vuelve al de antes de la mutación.

`text
CAREERTEST desafios activo=... sembrado=4 nombra=False idioma=English
CAREERTEST desafios idioma es=True linea_es="Desafio Poner una nave en orbita: Salir de la atmosfera: ascender a 40 km." en=False linea_en="Challenge Poner una nave en orbita: Salir de la atmosfera: ascender a 40 km." foto=True restaurado=True idioma=Spanish
CAREERTEST desafios camino=False linea="Desafio Poner una nave en orbita: Salir de la atmosfera: ascender a 40 km."
CAREERTEST FALLIDO
exit=1
`

## Fragmentos para los documentos

`text
archivo: PRUEBAS.md
donde: tabla de autotests, fila de `--career-test` (linea 337)
antes: `CAREERTEST desafios activo=<id>,<id>,<id>,<id> sembrado=<n> nombra=<bool>` y `CAREERTEST desafios camino=<bool> linea="Desafio <nombre>: <paso o estado>"`, `CAREERTEST desafios rotacion=<bool> siguiente=<id> aviso="Desafio <nombre>: completado Desafio <nombre>: <paso o estado>"` y `CAREERTEST hud liberado=<bool>`
despues: `CAREERTEST desafios activo=<id>,<id>,<id>,<id> sembrado=<n> nombra=<bool> idioma=<idioma>` y `CAREERTEST desafios camino=<bool> linea="Desafio <nombre>: <paso o estado>"`, `CAREERTEST desafios rotacion=<bool> siguiente=<id> aviso="<Desafio|Challenge> <nombre>: <completado|complete> <Desafio|Challenge> <nombre>: <paso o estado>" idioma=<idioma>` y `CAREERTEST hud liberado=<bool> idioma=<idioma>`, y `CAREERTEST desafios idioma es=<bool> linea_es="Desafio <nombre>: <paso o estado>" en=<bool> linea_en="Challenge <nombre>: <paso o estado>" foto=<bool> restaurado=<bool> idioma=<idioma>` (el camino se recorre primero en castellano y después en inglés sobre el mismo dato; `foto` es la línea castellana comparada contra el literal que mostró la ventana real y `restaurado` que el idioma de entrada quedó restituido para las banderas siguientes)
comando: Godot... --headless --path game -- --career-test
estado: consumido (ítem 571, 1/12/2026); aplicado en `PRUEBAS.md:339`; los tres `GD.Print` de `SelfTest.World.cs:1358,1464-1468` ya llevan `idioma=` y la línea `desafios idioma` existe
`

## Lo que no se cubre aca

- **`Hub.cs` `Desafio activo: <nombre>`** sigue siendo un literal castellano
  escrito en la escena, y `SelfTest.Hub.cs` lo fija igual en castellano: la
  prueba y la pantalla coinciden, pero la línea no pasa por la tabla. Es del
  frente de la pantalla del hub, no de la línea de vuelo, y no se toca aca.
- **El nombre y el paso del desafío siguen en castellano**: son datos del
  núcleo y viajan igual en los dos idiomas (lo declara el 543). La prueba los
  escribe sin acentos porque así los deja el HUD.
