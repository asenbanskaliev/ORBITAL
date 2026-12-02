# Auditoría del manual: los cuatro bloques restantes (TODO 92)

Verificación de las afirmaciones de `docs/MANUAL.md` que el ítem 92 dejó sin
contrastar: precios del árbol de mejoras (bloque 1), formatos de guardado y audio
(bloque 2), el tope de relieve de 4° (§4.2) y la procedencia de §6. Se leyó el
código de `src/Ors.Core` y de `game/Scripts`; no se editó código ni pruebas, no
se ejecutó Godot y no se usó `git`. Este informe se apoya en
`analisis/PROCEDENCIA.md` como documento de procedencia del proyecto.

---

## Bloque 1 — Precios del árbol de mejoras

**La premisa no existe en el manual.** `docs/MANUAL.md` no publica precios de
mejoras, y tampoco hay mejoras llamadas «velocidad», «tanque» o «control». Las
tres únicas menciones a la tienda son la tecla `F7` (líneas 33 y 327) y la frase
de §6 que clasifica el árbol como contenido propio (línea 589). Por eso **no hay
ninguna cifra de mejora que comparar: 0 afirmaciones de precio, 0 falsas.**

El árbol real del código tiene seis mejoras, y la tienda muestra su costo en el
botón (`game/Scripts/UpgradeShop.cs:229`):

| Mejora | Costo | Fuente |
| --- | ---: | --- |
| Control de actitud RCS | 250 | `src/Ors.Core/Career/UpgradeTree.cs:70` |
| Protección térmica | 320 | `UpgradeTree.cs:79` |
| Etapas desacoplables | 380 | `UpgradeTree.cs:87` |
| Atraque orbital | 700 | `UpgradeTree.cs:100` |
| Aterrizaje de precisión | 600 | `UpgradeTree.cs:110` |
| Energía solar | 650 | `UpgradeTree.cs:120` |

Esos seis precios no figuran en el manual, así que no se corrigen. Se registran
para que el padre sepa que la tabla que pedía no tiene contraparte editorial.

Lo que el manual sí afirma de la carrera se verificó y es correcto:

| Afirmación del manual | Valor en código | Veredicto |
| --- | --- | --- |
| «La partida arranca con 1200 créditos» (línea 46) | `CareerRules.StartingFunds = 1200.0` (`src/Ors.Core/Career/CareerRules.cs:51`) | Verdadera |
| «base por categoría más 10 créditos por tonelada de masa seca» (líneas 46-48) | `MassPriceFactor = 10.0` (`CareerRules.cs:57`); `BasePrice + 10 · DryMass` (`:117`), redondeo (`:118`), bases por categoría (`:220-233`) | Verdadera |
| «Las piezas bloqueadas se compran desde la paleta» (línea 48) | `Editor.Place` rechaza lo no desbloqueado y remite a la paleta (`game/Scripts/Editor.cs:1049-1052`) | Verdadera |
| `F7` abre la tienda de mejoras (líneas 33 y 327) | `Editor.cs:951-953`; `UpgradeShop.Toggle` en `game/Scripts/UpgradeShop.cs:134-144` | Verdadera |
| Precios, fondos, árbol y desafíos son propios (línea 589) | `analisis/PROCEDENCIA.md:63-65`, `:162-164` y `:316` | Verdadera |

**Resultado del bloque 1: 5 afirmaciones verificadas, 0 falsas.** La comparación
uno por uno que pedía el ítem no se puede hacer porque el manual no da esos
precios; queda dicho, sin inventar una tabla editorial que no existe.

---

## Bloque 2 — Formatos de guardado y audio

El manual no nombra ningún formato de archivo (no aparecen `.json`,
`partida.json` ni `diseno.json` en todo el texto) y tampoco enumera sonidos: las
afirmaciones de audio se reducen a la tecla `F2` (línea 89 y tabla de la línea
289). Se verificaron las siete afirmaciones de guardado y audio que sí existen:

| Afirmación | Código | Veredicto |
| --- | --- | --- |
| `F5` guarda el diseño en el editor (líneas 31 y 326) | `Editor.cs:997-998` → `SaveDesign` (`:1110-1123`) → `VesselDesignStore.Save` (JSON v1, `src/Ors.Core/Persistence/VesselDesignStore.cs:16` y `:48-52`) | Verdadera |
| `F9` carga un diseño (líneas 32 y 326) | `Editor.cs:1001-1002` → `TryLoadDesign` (`:1125-1155`) | Verdadera |
| «Al lanzar se guarda el diseño» (línea 42) | `Editor.Launch` llama `SaveDesign` antes de cambiar de escena (`Editor.cs:1102-1107`) | Verdadera |
| En vuelo `F5` guarda y `F9` carga la partida (línea 88) | `game/Scripts/Main.cs:549-550` y `:561-562` → `SaveGame` (`:1563`) y `LoadGame` (`:1592`) | Verdadera |
| La condición de LES usado sobrevive a guardar y cargar (líneas 458-459) | `SaveGame` guarda todas las piezas con su bandera `Attached` (`src/Ors.Core/Persistence/SaveGame.cs:371-382`, restauración en `:493`); `AbortRules.CanAbort` deduce el uso de que la torre ya no está unida (`src/Ors.Core/Parts/AbortRules.cs:185-199`) | Verdadera |
| `F2` silencia o reactiva el audio (línea 89) | `Main.cs:437-438` → `AudioSystem.ToggleMute` (`game/Scripts/AudioSystem.cs:97-102`) | Verdadera |
| La tabla de controles rotula `F2` como «Audio» (línea 289) | `game/Scripts/Hud.cs:210` incluye `F2 audio` | Verdadera |

Formatos que el código usa y el manual no contradice: `partida.json`,
`diseno.json`, `carrera.json`, `mejoras.json`, `desafios.json`, `ajustes.json` y
`sistema.json` (`game/Scripts/GameFlow.cs:22-48`); partida en JSON versión 2
(`SaveGame.cs:216`, lee desde la 1 en `:222`), flota en versión 2
(`src/Ors.Core/Persistence/FleetSave.cs:47`) y diseño en versión 1
(`VesselDesignStore.cs:16`).

Sonidos que el código sintetiza y reproduce: bucle de motor, golpe, explosión,
pitido y golpe metálico (`src/Ors.Core/Audio/SoundBank.cs:25`, `:62`, `:82`,
`:108` y `:132`), todos cableados en `AudioSystem.cs:34-41` y disparados en
`:88` (etapa), `:91` (aterrizaje) y `:94` (destrucción); el pitido es la alarma
térmica (`AudioSystem.cs:67-84`). El manual no promete un inventario de sonidos,
así que no hay nada falso que corregir.

**Resultado del bloque 2: 7 afirmaciones verificadas, 0 falsas.**

---

## Bloque 3 — El tope de relieve de 4°

### Qué dice el manual

§4.2 afirmaba, en la versión original: «el freno de rodadura de 2 m/s² […]
sostiene cualquier cuesta cuya componente de gravedad no le gane, y eso pide unos
11,8° en un cuerpo de 1 g. El relieve del sistema por defecto se queda muy por
debajo de ese umbral, así que una nave aparcada no se va sola»
(`docs/MANUAL.md:418-426`, texto ya reescrito).

### Cómo se midió

El relieve no es una tabla: lo genera `TerrainGenerator` con tres octavas y un
hash estable por nombre de cuerpo (`src/Ors.Core/World/TerrainGenerator.cs:20-29`
y `:82-105`). La altura por ángulo está en `TerrainGenerator.cs:38-52` y la
pendiente es una derivada central (`:58-65`). La amplitud máxima por cuerpo sale
de `Math.Max(20.0, body.Radius * 0.006)` (`src/Ors.Core/World/SolarSystem.cs:186`,
y `MaxTerrainHeight` se toma de ese mismo generador
(`src/Ors.Core/World/DefaultSolarSystem.cs:392`).

Se transcribió el generador a un script de 1.000.000 de muestras por cuerpo con
refinamiento local (script en `%TEMP%\opencode\ors-relief\relief2.js`, fuera del
worktree) y se contrastó con una segunda implementación independiente
(`relief.py`) en cuatro cuerpos, con resultados idénticos. Como control analítico:
con `|d(noise)/dx| ≤ 3`, la derivada de la altura queda acotada por
`MaxHeight · 0,5 · 3 · (3 + 0,28·11 + 0,09·47) / 1,37 = 11,288 · MaxHeight`; la
pendiente es esa cota dividida por el radio y el ángulo es su arcotangente.

### Resultado medido

| Cuerpo | Radio (m) | MaxHeight (m) | Pendiente máx. | Ángulo máx. |
| --- | ---: | ---: | ---: | ---: |
| Asteroide cercano | 100 | 20,0 | 1,185761 | 49,858° |
| Deimos | 600 | 20,0 | 0,228488 | 12,870° |
| Pan | 705 | 20,0 | 0,182471 | 10,341° |
| Fobos | 1.000 | 20,0 | 0,155971 | 8,865° |
| Náyade | 1.650 | 20,0 | 0,090705 | 5,183° |
| Hidra | 1.900 | 20,0 | 0,075189 | 4,300° |
| Ganimedes (máximo con radio ≥ 3.333 m) | 132.000 | 792,0 | 0,049189 | 2,817° |
| Sol (referencia) | 34.817.000 | 208.902,0 | 0,043352 | 2,482° |

Los datos del sistema por defecto están en `DefaultSolarSystem.cs` (asteroide:
`:200`; Deimos: `:209`; Sol: `:108`). Todos los cuerpos con radio de 3.333 m o más
quedan por debajo de 2,82°: el máximo es Ganimedes con 2,817°, y la cota analítica
para ese grupo es 3,875° (`11,288 · 0,006` en radianes).

### Veredicto

1. **«El relieve del sistema por defecto se queda muy por debajo de ese umbral»:
   FALSA.** Seis cuerpos superan los 4° y dos superan los 11,8°: el asteroide
   cercano llega a 49,858° y Deimos a 12,870°. El comentario del código que dice
   «las lomas del sistema por defecto no pasan de 4°»
   (`src/Ors.Core/Parts/TractionRules.cs:120`; repetido en
   `src/Ors.Core/Physics/FlightSimulator.cs:779`) también es falso, pero queda
   fuera de la superficie editable y se informa como riesgo.
2. **«Eso pide unos 11,8° en un cuerpo de 1 g»: cifra imprecisa.** El umbral es
   `atan(2 / 9,8) = 11,535°` (comando: `[math]::Atan(2/9.8)*180/[math]::PI`).
   Se corrigió a 11,5°.
3. **«Una nave aparcada no se va sola»: VERDADERA en la práctica.** El paso de
   rodadura resta `RollingBrake = 2,0 m/s²` y se detiene si la componente
   tangencial no le gana (`FlightSimulator.cs:829-845`; regla en
   `TractionRules.cs:123` y `:146-151`). La tangencial máxima es
   `g · sen(atan(pendiente))`: 0,0260 m/s² en el asteroide, 0,0120 en Deimos y
   1,0711 en Júpiter, el mayor del sistema fuera del Sol. Solo el Sol la supera
   (10,698 m/s² con g = 247, `DefaultSolarSystem.cs:108`); la velocidad orbital en
   su superficie es 92,7 km/s (`sqrt(247 · 34.817.000)`), así que no es un destino
   de aterrizaje practicable y el caso queda fuera de la frase.
4. **«Una ladera de verdad sí la baja»: VERDADERA.** Con pendiente por encima de
   `atan(2/g)`, la gravedad tangencial supera el freno y la nave se desliza
   (`FlightSimulator.cs:833-845`).

**Resultado del bloque 3: 4 afirmaciones verificadas, 1 falsa y 1 cifra
imprecisa; las otras 2 son verdaderas.** Se reescribió el párrafo de §4.2 con los
valores medidos (`docs/MANUAL.md:418-430`).

---

## Bloque 4 — Procedencia de la sección 6

Se contrastaron las 17 afirmaciones de §6 (`docs/MANUAL.md:544-595`): 8 de
«Transcrito dla referencia medida» y 9 de «Decisión propia». El criterio es el
que pidió el ítem: si `analisis/PROCEDENCIA.md` respalda la atribución.

| # | Afirmación de §6 | Respaldo en PROCEDENCIA | Veredicto |
| ---: | --- | --- | --- |
| 1 | Empuje, ISP y masa seca de los cinco motores y masa del RCS | `:83-84` (motores) y `:201` (RCS 0,05 t) | Respaldada |
| 2 | Masas húmedas de los tanques con fracción seca del 10 % | `:192-195`; el 2×8 es calibración (`:194`, `:235-240`) | **Falsa como está**: el 2×8 usa 40 t y el referencia da 50 t |
| 3 | Tolerancias térmicas y de impacto por pieza (400/1000/6000 y 2,5/5,5/12,5) | `:111` y `:118`; las piezas sin colisión usan 9/12/8/6 (`:118`) | **Falsa como está**: hay piezas fuera de esos niveles |
| 4 | Sistema de 40 cuerpos, atmósferas, agua en Tierra y Titán, mar anclado al radio | `:157`; aclaración en `:261-265` | Respaldada |
| 5 | Paracaídas: 2500 m, 250 m/s, 3 m/s y apertura total al 20 % | `:109` | Respaldada |
| 6 | `el factor de area a volumen` y `el multiplicador de sustentacion` del globo; rueda solo con contacto | `:121-122` | Respaldada |
| 7 | Masas del LES y los tres presets con sus factores | `:128` (LES) y `:156` (presets) | Respaldada |
| 8 | Comportamiento del booster sólido, no sus números | `:87` | Respaldada |
| 9 | Empuje e ISP del booster (60/225) y 30 s derivados de la fórmula | `:87-88` y `:393` | Respaldada |
| 10 | Impulso del LES: grano de la masa seca y 40 m/s | `:128` y `:287` | Respaldada |
| 11 | Modelo de rueda: 1,0, 0,5 tf, 1 u/s, 20 m/s, 2 m/s² y pendiente | `:122` y `:293-294` | Respaldada |
| 12 | Masa, tamaño, inflado ×4 y 90 s del globo | `:121` y `:304` | Respaldada |
| 13 | Aleta: 0,5, 2 m, 900 °C y 8 m/s | `:129` y `:300-301` | Respaldada |
| 14 | Todo el modelo eléctrico | `:150` y `:302` | Respaldada |
| 15 | Anillo, tubería, aleta y globo como piezas del catálogo | `:205`, `:212`, `:214`; la tubería es de la referencia (`:98` y `:206`) | **Falsa en la tubería**: sí está en el catálogo original (filas 846/847) |
| 16 | Precios, fondos, árbol de mejoras y desafíos | `:162-164` y `:316` | Respaldada |
| 17 | Preset Fácil, multiplicadores, perfil del océano y tope de warp | `:156` y `:317` | Respaldada |

**Resultado del bloque 4: 17 afirmaciones verificadas, 14 respaldadas y 3 falsas
(2, 3 y 15).** Se corrigieron las tres en `docs/MANUAL.md` sin borrar ninguna
atribución: la del 2×8 conserva la masa de la referencia y explica la desviación; la
de tolerancias distingue los niveles transcriptos de los asignados; la de la
tubería la saca de «piezas propias» y declara propia solo la categoría.

Ninguna atribución quedó «sin respaldo» en `PROCEDENCIA.md`. Lo que no se puede
verificar desde este repositorio es la fuente última: el material de referencia del juego de
referencia vive fuera del worktree y `PROCEDENCIA.md:31-37` y `:448-450` declaran
que sus citas a `.cs` son transcripciones de segunda mano. Por eso las 14
respaldadas son **declaraciones del proyecto**, no una verificación independiente
del binario.

---

## Resumen

| Bloque | Afirmaciones | Falsas | Correcciones en el manual |
| --- | ---: | ---: | --- |
| 1. Precios de mejoras | 0 de precios; 5 de carrera | 0 | Ninguna |
| 2. Guardado y audio | 7 | 0 | Ninguna |
| 3. Relieve de 4° | 4 | 1 (+1 cifra imprecisa) | Párrafo de §4.2 reescrito |
| 4. Procedencia de §6 | 17 | 3 | Tres viñetas de §6 |

Total: 33 afirmaciones verificadas, 4 falsas y 1 cifra imprecisa. Quedó sin
verificar el contenido del material de referencia original (fuera del repositorio) y no se
pudo comparar una tabla de precios de mejoras porque el manual no la publica.
Riesgo abierto para el padre: los comentarios de `TractionRules.cs:120` y
`FlightSimulator.cs:779` repiten el tope de 4°, que la medición desmiente; están
fuera de la superficie editable de este ítem.

## Key Learnings

- El manual no lista precios de mejoras ni sonidos: el ítem 92 describía bloques
  que el texto no contiene. Verificar la premisa antes de buscar la tabla evita
  inventar correcciones.
- El relieve no es uniforme: `max(20, 0,006·radio)` hace que los cuerpos de menos
  de 3,3 km tengan laderas de hasta 49,9°, aunque su gravedad ínfima impide que
  una nave aparcada se deslice.
- Decir «el relieve queda por debajo del umbral» confunde dos cosas: la pendiente
  geométrica y la componente tangencial de la gravedad. El umbral no es 11,5° para
  todos los cuerpos, es `2/g`.
- `PROCEDENCIA.md` respalda 14 de las 17 atribuciones, pero es una declaración:
  sus citas al material de referencia son de segunda mano y no se pueden revalidar aquí.
