# Dientes del idioma en el hub, la tienda y el aviso de aterrizaje (723)

Ítem 723, `C23-B` filas `X25`, `X26` y `X27` (`C23-B-EJECUCION.md:114-116`). El
`706` midió **0 coincidencias de `Localization.`** en `Hub.cs` y en
`UpgradeShop.cs`: la cadena no faltaba en la tabla, estaba escrita en el código.
En `Main.cs` el aviso del aterrizaje cobrado pasaba lo mismo, con el resto de los
avisos de vuelo ya en la tabla.

Esta unidad rutea **cinco** cadenas por la tabla y las mide desde la escena: los
tres títulos del hub (`Hub.cs:68`, `:74`, `:80`), el título de la tienda
(`UpgradeShop.cs:60`) y el aviso del aterrizaje cobrado. El `706` citó el aviso
en `Main.cs:2015`; en este árbol el literal estaba en `Main.cs:2027`
(`:2026-2028`), porque la línea se corrió.

Los dientes son de escena: las reglas viven en `game/Scripts/` y se miden con
`--hub-test`, `--editor-test`, `--c22-drop-test` y `--hud-test`, así que sus filas
van con `bandera` y el índice las lee como tablas de escena, igual que
`PRUEBAS-DIENTES-716.md`. No hay `[Fact]` nuevo en `tests/Ors.Core.Tests/`: la
paridad de claves ya la mide `LocalizationTests` y el hueco estaba en el
llamador.

## Qué cambió, con su línea

| archivo | antes | después |
|---|---|---|
| `game/Scripts/Hub.cs:68`, `:74`, `:80` | `Title("CARRERA", 30)`, `Title("DESAFIOS", 20)`, `Title("MEJORAS", 20)` | tres `Label` vacíos en `_Ready` y `WriteTitles` (`Hub.cs:163-168`) que los escribe desde `Reload` (`Hub.cs:111`) |
| `game/Scripts/UpgradeShop.cs:60` | `Text = "TIENDA DE MEJORAS"` | `Text = Localization.Get("shop.title")` (`:62`), reescrito al abrir (`:129`) |
| `game/Scripts/Main.cs:2027` | `_hud.ShowMessage($"Aterrizaje completo: +{reward:0} creditos. " + $"Fondos: {...:0}.")` | `_hud.ShowMessage(Hud.LandedPaidNotice(reward, _income.Career.Funds))` (`:2026`) |
| `game/Scripts/Hud.Format.cs` | — | `LandedPaidNotice` (`:245-246`), hermano de `StepDoneNotice` y `AudioMessage`: la frase sale de la tabla y las cifras entran por `TelemetryLine` |

`Hud.Format.cs` no estaba en la superficie del encargo: es el mismo frente (los
avisos de vuelo se arman todos ahí) y sin él el aviso habría quedado con una
traducción suelta al lado del llamador, que es lo que el ítem prohíbe.

Los títulos del hub se escriben en `Reload` y no solo en `_Ready` porque
`Reload` es la puerta que la prueba de escena ya usa para volver a pintar: sin
eso la cadena no se podía medir sin montar una escena nueva, y una pantalla
abierta con el idioma cambiado se quedaba en el idioma anterior.

## Entradas agregadas

| clave | castellano (`Localization.cs`) | inglés (`Localization.cs`) |
|---|---|---|
| `hub.title.career` | `CARRERA` (`:483`) | `CAREER` (`:899`) |
| `hub.title.challenges` | `DESAFIOS` (`:484`) | `CHALLENGES` (`:900`) |
| `hub.title.upgrades` | `MEJORAS` (`:485`) | `UPGRADES` (`:901`) |
| `shop.title` | `TIENDA DE MEJORAS` (`:486`) | `UPGRADE SHOP` (`:902`) |
| `hud.notice.landingPaid` | `Aterrizaje completo: +{0:0} creditos. Fondos: {1:0}.` (`:364`) | `Landing complete: +{0:0} credits. Funds: {1:0}.` (`:780`) |

No se reusó ninguna clave existente porque ninguna decía lo mismo: `menu.career`
es `Carrera` (minúscula, menú), `hud.telemetry.funds` es `Fondos: {0:0} creditos`
(sin premio) y `editor.notice.bought` es `Compraste {0} por {1}.` (otra frase). El
castellano de las cinco es copia literal del que estaba en el código; el inglés
es nuevo.

## Tabla de dientes

| bandera | caso | mutación | rojo observado | restitución | veredicto |
|---|---|---|---|---|---|
| `--hub-test` | `HUBTEST ingles` | `Hub.cs:165` vuelve a `_careerTitle.Text = "CARRERA";` | `HUBTEST ingles titulos=3 faltan_ingles=hub.title.career restan_espanol=CARRERA espanol_igual=foto ok=False` y `HUBTEST FALLIDO`, código 1 | SHA-256 de `Hub.cs` `E17D6FC3FC266DFCC81F01C9D73E91F00338E84360170579EDF1C19B585F51C3`, el mismo de la corrida verde | muerde |
| `--editor-test` | `EDITORTEST tienda ingles` | `UpgradeShop.cs:129` vuelve a `_title.Text = "TIENDA DE MEJORAS";` | `EDITORTEST tienda ingles titulo="UPGRADE SHOP" es_titulo=False castellano_fuera=False castellano_igual=True ok=False` y `EDITORTEST FALLIDO: tienda de mejoras: una compra no desconto, no quedo registrada o no dejo respaldo`, código 1 | SHA-256 de `UpgradeShop.cs` `5679F164B3E09AB3A6AED8C4AFF8EDB58C30F3D680DD10369073F38786F96108`, el mismo de la corrida verde | muerde |
| `--c22-drop-test` | `C22TEST n13 cerrar` | `Main.cs:2026` vuelve al aviso armado en el llamador | `aviso="Aterrizaje completo: +198 creditos. Fondos: 1398." aviso_ingles=False ok=False` y `C22TEST cierre FALLIDO`, código 1 | SHA-256 de `Main.cs` `E10D6B7AE7DE02DD0A6DD818D63E603D92FAA7EC334BF0E271939D18D8E12F09`, el mismo de la corrida verde | muerde |
| `--hud-test` | `HUDTEST ingles_vuelo` | `Hud.Format.cs:246` vuelve a armar la frase en castellano sin la tabla | `HUDTEST ingles_vuelo lineas=16 restan_espanol=aterrizaje_cobrado=Aterrizaje faltan_ingles=Landing complete datos_cambian=False espanol_igual=foto ok=False` y `HUDTEST FALLIDO`, código 1 | SHA-256 de `Hud.Format.cs` `4BAD3725B79862CF933D832CC614344A853D482CAE5E2948ED99984E77857CFE`, el mismo de la corrida verde | muerde |

Las cuatro muerden con la mutación de su propia línea. La tercera es la que
importa para `X27`: no muta el constructor del aviso, muta el **llamador**, que
es exactamente el defecto que el `706` midió (una cadena escrita al lado de la
llamada). La cuarta mide el otro extremo, que el constructor saque la frase de la
tabla.

## Lo que la prueba no cubre

- **El cuerpo del hub y de la tienda sigue en castellano.** `Hub.cs:176-177`
  (`Saldo: … creditos`, `Misiones completadas: …`), `:183-184` (`Sin carrera
  iniciada`), `:143` (`No se pudo leer el progreso de desafios`), `:209`
  (`Desafío activo:`), `:215-216` (`cumplido`/`fallido`/`pendiente`), `:219`
  (`… pasos`), `:233` (`Mejoras compradas:`), `:244` (`Rama:`), `:249-250`
  (`comprada`/`no comprada`), `:253` (`creditos`) y `:281-286` (las cuatro
  acciones); `UpgradeShop.cs:99`, `:130`, `:166`, `:175`, `:182`, `:199`, `:216`
  y `:237`. Por eso `X25` y `X26` quedan cubiertas **solo en la cadena que el 706
  citó**: con el juego en inglés el hub dice `CAREER` arriba de filas en
  castellano. El ítem nombra tres cadenas y esta unidad no amplió su alcance.
- **Los nombres y las descripciones de las mejoras** son datos del catálogo
  (`UpgradeTree.cs:86`), no texto de interfaz: la tabla no los cubre por su propia
  regla (`Localization.cs:67-70`) y se leen igual en los dos idiomas.
- **El motivo del rechazo** de una compra sale de `UpgradeRules.CanBuy`, texto del
  núcleo que no está en la tabla; la tienda lo imprime tal cual.
- **El aviso real del vuelo** se mide en `--hud-test` con la foto de cifras
  (450/1200) y en `--c22-drop-test` por el camino de la escena (198/1398); no hay
  instrumento que aterrice una nave con el teclado real.

## Evidencia literal

Antes del cambio, medido por el `706` (`C23-B-EJECUCION.md:114-116`): 0
coincidencias de `Localization.` en `Hub.cs` y `UpgradeShop.cs`; `Hub.cs:68`
`"CARRERA"`, `:74` `"DESAFIOS"`, `:80` `"MEJORAS"`; `UpgradeShop.cs:60`
`"TIENDA DE MEJORAS"`; `Main.cs:2015` el aviso cobrado en castellano.

Después, las cuatro escenas en verde:

`text
HUBTEST ingles titulos=3 faltan_ingles=ninguno restan_espanol=ninguno espanol_igual=foto ok=True
HUBTEST OK
HUB_EXIT=0
`

`text
EDITORTEST tienda ingles titulo="UPGRADE SHOP" es_titulo=True castellano_fuera=True castellano_igual=True ok=True
EDITORTEST OK
EDITOR_EXIT=0
`

`text
C22TEST n13 cerrar premio=198 saldo=1398 pasos_memoria=2 desafios=False partida=False carrera=True saldo_disco=1398
aviso="Landing complete: +198 credits. Funds: 1398." aviso_ingles=True ok=True
C22TEST cierre OK
C22_EXIT=0
`

`text
HUDTEST ingles_vuelo lineas=16 restan_espanol=ninguna faltan_ingles=ninguna datos_cambian=True espanol_igual=foto ok=True
HUD_EXIT=0
`

El castellano no se movió: la foto en español de la sonda del aviso es
`Aterrizaje completo: +450 creditos. Fondos: 1200.` (`espanol_igual=foto`) y el
hub devuelve `CARRERA`, `DESAFIOS` y `MEJORAS` con el idioma en castellano
(`HUBTEST ingles … espanol_igual=foto`).

Cómo se fuerza el inglés: la prueba llama `Localization.SetLanguage(Language.English)`
en memoria y lo devuelve en el `finally`; no escribe `ajustes.json`, así que los
ajustes del jugador no se tocan. En `--c22-drop-test` se pone el inglés alrededor
de la llamada a `AnnounceFlightEvents` y se lee `Hud.MessageText`.

Suite y puerta:

`text
dotnet test <repo>-worktrees\ors-idiomas-3\tests\Ors.Core.Tests\Ors.Core.Tests.csproj
Correctas! - Con error:     0, Superado:  1272, Omitido:     0, Total:  1272, Duración: 6 s - Ors.Core.Tests.dll (net8.0)
`

`text
pwsh -NoProfile -File <repo>-worktrees\ors-idiomas-3\tools\verify.ps1
[verde] verificacion COMPLETA en verde: build, suite y 28 verificaciones de escena.
`

El cierre de esa corrida, en el registro que escribe la propia puerta
(`analisis/ejecuciones/20261202T071752Z-7f78cf85/ejecucion.txt`):

`text
cuenta_escenas: OK: 28
codigo_puerta: 0
duracion_total_s: 41.1
ventana_archivos_jugador: intacto
archivo: 20261202T071752Z-7f78cf85
`

Restitución de las cuatro mutaciones:

`text
Hub.cs,          SHA-256 antes de la primera mutación: E17D6FC3FC266DFCC81F01C9D73E91F00338E84360170579EDF1C19B585F51C3
Hub.cs,          SHA-256 al cerrar el barrido:         E17D6FC3FC266DFCC81F01C9D73E91F00338E84360170579EDF1C19B585F51C3
UpgradeShop.cs,  SHA-256 antes de la primera mutación: 5679F164B3E09AB3A6AED8C4AFF8EDB58C30F3D680DD10369073F38786F96108
UpgradeShop.cs,  SHA-256 al cerrar el barrido:         5679F164B3E09AB3A6AED8C4AFF8EDB58C30F3D680DD10369073F38786F96108
Main.cs,         SHA-256 antes de la primera mutación: E10D6B7AE7DE02DD0A6DD818D63E603D92FAA7EC334BF0E271939D18D8E12F09
Main.cs,         SHA-256 al cerrar el barrido:         E10D6B7AE7DE02DD0A6DD818D63E603D92FAA7EC334BF0E271939D18D8E12F09
Hud.Format.cs,   SHA-256 antes de la primera mutación: 4BAD3725B79862CF933D832CC614344A853D482CAE5E2948ED99984E77857CFE
Hud.Format.cs,   SHA-256 al cerrar el barrido:         4BAD3725B79862CF933D832CC614344A853D482CAE5E2948ED99984E77857CFE
dotnet build Ors.slnx -t:Rebuild (cierre):            0 Errores
`

## Recuento

| veredicto | mutaciones | filas |
|---|---:|---:|
| detectadas (al menos un rojo observado) | 4 | 4 |
| supervivientes | 0 | 0 |
| inválidas (no compilan o rompen el arnés) | 0 | 0 |
| **total** | **4** | **4** |

## Key Learnings

- Una cadena escrita en la escena no se arregla agregando la entrada a la tabla:
  `Get("shop.title")` sin llamador sigue mostrando el literal. Los cuatro dientes
  que importan son los del llamador, y el `--c22-drop-test` es el único que
  distingue «la frase existe en la tabla» de «el vuelo la usa».
- Un título creado en `_Ready` y nunca refrescado no se puede medir cambiando el
  idioma: hubo que escribirlo en la puerta de pintado (`Reload`) y al abrir la
  tienda. Sin eso la prueba habría tenido que montar otra escena y el jugador que
  cambia el idioma en los ajustes seguiría viendo el bloque viejo.
- Traducir los títulos deja la pantalla a medio traducir: con el inglés puesto el
  hub dice `CAREER` sobre filas en castellano. Está escrito en `risks` con sus
  líneas; no se amplió porque el ítem nombra tres cadenas.
