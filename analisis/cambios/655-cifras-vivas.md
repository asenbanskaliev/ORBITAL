# Ítem 655 — cifras vivas y fragmentos del 615 que quedaron sin aplicar

> **Cifra corregida por el ítem 650 (02/12/2026).** La cifra `nave_px` de este fragmento salió de la captura del viewport raíz, que devuelve un cuadro congelado con el menú de arranque: no era la nave. La familia captura ahora en un `SubViewport` propio y publica `nave_px=32` a 1280x720 (y a 1920x1080). Lo medido hoy está en `analisis/650-NAVE-PX.md`.

Dos defectos de la fase anterior, con la misma causa: un documento que describe un
estado que ya cambió. `ESTADO.md` declaraba la suite de antes (`1174` sobre
`1174`) y `PRUEBAS.md` seguía con los fragmentos del ítem 615 pendientes, algunos
de ellos obsoletos después del ítem 649. Este informe es la reconciliación: lo que
se aplicó, lo que se descartó y con qué comando se midió cada cifra.

## 1. Medición

Todas las cifras de abajo salieron de la corrida del 1/12/2026 en este worktree.

| cifra | valor | comando |
| --- | ---: | --- |
| Casos de la suite | 1189 | `dotnet test...\Ors.Core.Tests.csproj` → `Correctas! - Con error: 0, Superado: 1189, Omitido: 0, Total: 1189` |
| Suites | 157 | `dotnet test...\Ors.Core.Tests.csproj --list-tests`, agrupando por el cuarto segmento del nombre completo |
| Escenas de la puerta | 28 | `pwsh -NoProfile -File tools/verify.ps1 -ListarEscenas` |
| Cierre de la puerta | `OK: 28` | `analisis/ejecuciones/20261201T220903Z-0742b25f/ejecucion.txt` (corrida de cierre), línea `cuenta_escenas: OK: 28`; la primera corrida de verificación del ítem, `20261201T220301Z-0742b25f`, informó lo mismo |
| Suites con auditoría | 157 / 157, 0 sin auditoría | `pwsh -NoProfile -File tools/cobertura-mutacion.ps1` |
| Pruebas auditadas | 485 de 1189 (40,8 %) | ídem |
| Filas de auditoría | 810 (muerde 769, diente corto 8, no muerde 23, sin clasificar 10) | ídem |
| Filas de veredicto flojo | 41, 0 huecos abiertos | ídem |
| Banderas de autotest | 29 únicas en 30 coincidencias | `Select-String -Path game/Scripts/*.cs -Pattern '"--[a-z0-9-]+"' -AllMatches` |
| Piezas del catálogo | 30 | `Select-String -Path src/Ors.Core/Parts/PartCatalog.cs -Pattern '^\s+Id = "'` |
| Líneas de `PROGRESO.md` / `TODO.md` | 1512 / 780 | `(Get-Content archivo).Count` |

La tabla de suites de `PRUEBAS.md` se mide con su propio comando, que suma las
filas: antes de esta pasada daba `Filas: 155  Suma: 1174`, y el runner informaba
1189 en 157. Las tres diferencias eran `PlayerFileBackupTests` (8 casos, sin
fila), `PlayerFileQuarantineTests` (6 casos, sin fila) y `PlayerFileTests`, que
declaraba 9 y tiene 10. Se agregaron las dos filas y se corrigió la tercera; ahora
el comando da `Filas: 157  Suma: 1189`.

Las 59 impresiones `HUDTEST ` y las 35 familias tampoco cambiaron:
`Select-String -Path game/Scripts/SelfTest.Hud.cs -Pattern 'GD.Print\(\$"HUDTEST'`
sigue devolviendo 59 y agrupando por primer token da 36 grupos, que son las 35
familias más el grupo `FALLIDO`.

## 2. Lo que hace la escena hoy, medido

Las dos corridas se hicieron a mano con `APPDATA` redirigido a un scratch para no
tocar los archivos del jugador.

Sin framebuffer (`--headless`, código de salida 0):

`text
HUDTEST franja_pixeles imagen=sin_ventana caja=41 nave_px=no_medido banda=0,0 0x0 centro=640,360 tapada=no_medido ok=no_medido
HUDTEST NO_MEDIDO
`

Con ventana de 1280x720 (código de salida 0):

`text
HUDTEST franja_pixeles imagen=1280x720 caja=41 nave_px=94 banda=10,6 622x445 centro=640,360 tapada=False ok=True
HUDTEST OK
`

Es decir: el ítem 615 **sigue vivo en la escena** y el ítem 649 cambió **quién
corre la escena y con qué**. Por eso los fragmentos del 615 no son todos
obsoletos: los que describen la salida de la escena se aplican; el que describía
el cierre de la puerta no.

## 3. Fragmentos del 615: aplicados y descartados

### Aplicados

1. **Los tres cierres en la fila de `--hud-test` de la tabla de banderas**
   (`PRUEBAS.md`, antes línea 380): `HUDTEST OK`/`HUDTEST NO_MEDIDO`/`HUDTEST
   FALLIDO`. Es literal en `game/Scripts/SelfTest.Hud.cs:3682-3684`, donde el
   cierre tiene tres ramas sobre una sola línea.
2. **Los tres cierres en «Qué emite `--hud-test`»** (antes línea 569) y el
   párrafo de las 58 líneas (antes líneas 581-583). El recuento no se movió: la
   rama nueva no agregó una impresión, así que la corrida sigue imprimiendo 59
   líneas. El texto se ajustó a lo que hace el código: `HUDTEST NO_MEDIDO` sale
   cuando la corrida no tuvo framebuffer **o** la captura no se pudo leer
   (`sin_imagen`), no sólo por el framebuffer.
3. **La viñeta «Píxeles de nave en el centro»** (antes línea 558): el literal de
   `--headless` se reemplazó por el medido arriba. Además, el literal de la
   corrida con ventana que traía (`nave_px=97`) no es el de la ventana de la
   puerta; quedó `nave_px=94` con `1280x720`, que es el que se observó.
4. **La viñeta nueva «Familia que se salta a sí misma»**, con una corrección: el
   fragmento decía «la forma en que `verify.ps1` corre las 28 escenas», y eso
   dejó de ser cierto en el ítem 649 (27 sin ventana y `--hud-test` con ventana).
   La viñeta cierra diciendo que desde el 649 el cierre `HUDTEST NO_MEDIDO` sólo
   lo ve quien corre la escena a mano en `--headless`.

### Descartado

5. **`ESTADO.md`, viñeta de la línea 126: «27 en verde y una NO MEDIDA».** No se
   aplicó. El ítem 649 le da ventana a `--hud-test` en la puerta, la familia de
   píxeles mide y la escena cierra `HUDTEST OK`; la corrida de cierre de este
   ítem informa `cuenta_escenas: OK: 28` y `[verde] verificacion COMPLETA en
   verde`. Aplicarlo habría vuelto a declarar como no medida una escena que la
   puerta mide. El 649 ya lo había marcado como descartado en
   `analisis/cambios/649-hud-ventana.md`, sección 5.

## 4. La fila `franja_pixeles` de la tabla de familias

Quedó **una sola** descripción para los dos modos, en lugar de la del 615 y la
del 649 superpuestas:

- la forma declara los dos estados de cada campo medido (`<n>`/`no_medido`) y los
  tres valores de `imagen` (`<n>x<n>`, `sin_ventana`, `sin_imagen`);
- con ventana mide y publica `nave_px=94` en la ventana de 1280x720 que abre la
  puerta, y el número depende del tamaño: `97` con 1920x1080;
- sin framebuffer publica `nave_px=no_medido... ok=no_medido` y la escena cierra
  `HUDTEST NO_MEDIDO`;
- si la captura existe pero no se puede leer, `imagen=sin_imagen` con los mismos
  `no_medido`.

El literal de `--headless` lo confirmó la corrida de la sección 2: `banda=0,0 0x0`
y `centro=640,360`, porque sin ventana la banda medida es el `Rect2` por defecto.

## 5. Qué se corrigió en `ESTADO.md`

Doce números en diez filas, todos con el comando de la tabla de la sección 1:

| dónde | antes | después |
| --- | --- | --- |
| tabla de cifras, casos | 1174 | 1189 |
| tabla de cifras, suites | 155 | 157 |
| tabla de cifras, resultado | 1174 superadas sobre 1174 | 1189 superadas sobre 1189 |
| tabla de cifras, auditoría | 155 de 155; 470 de 1174; 40,0 % | 157 de 157; 485 de 1189; 40,8 % |
| sección 6, amplitud | 155 de 155 | 157 de 157 |
| sección 6, profundidad | 470 de 1174 (40,0 %) | 485 de 1189 (40,8 %) |
| sección 6, filas del índice | 797 sobre 470 | 810 sobre 485 |
| sección 6, cierre del script | 470 + 704 = 1174 | 485 + 704 = 1189 |
| documentos internos | `TODO.md` (676) | `TODO.md` (780) |
| sección 8, corrida | 1174 superadas sobre 1174 | 1189 superadas sobre 1189 |

Y cuatro citas que ya no caían en su línea, medidas contra el archivo citado:
`PRUEBAS.md:192` → `PRUEBAS.md:278` (los tiempos de `--perf-test`),
`analisis/PROCEDENCIA.md:368` → `:31-32` (el material de referencia fuera del worktree),
`Vessel.cs:719` y `FlightSimulator.cs:621` → `src/Ors.Core/Parts/Vessel.cs:806` y
`src/Ors.Core/Physics/FlightSimulator.cs:640`.

### Qué se corrigió en `PRUEBAS.md`, además de los fragmentos

El mismo `1174` viejo estaba repetido en la cabecera, en la tabla de suites
generada y en las cifras de control: diez números en nueve filas.

| dónde | antes | después |
| --- | --- | --- |
| cabecera «Cómo ejecutar» | 1174 casos en 155 suites | 1189 casos en 157 suites |
| cabecera, línea final del runner | `Superado: 1174, Omitido: 0, Total: 1174` | `Superado: 1189, Omitido: 0, Total: 1189` |
| cabecera, frase de los omitidos | `1174/1174` | `1189/1189` |
| cabecera, dos veces más | el runner informa 1174 / cerrar en 1174 | 1189 |
| cabecera, ejemplo del filtro | `~Ascenso` trae tres pruebas (da 3) | cuatro pruebas (da 4) |
| tabla de «Suites existentes» | 155 filas, suma 1174 | 157 filas, suma 1189 |
| «Casos aplazados con `Skip`: cerrado» | `Superado: 1174, Omitido: 0, Total: 1174` | 1189 |
| «Casos aplazados», cierre del script | `suites con auditoria: 155 / 155` | `157 / 157` |
| «Fuentes de verdad», casos y suites | 1174 casos en 155 suites | 1189 casos en 157 suites |

El filtro `~Ascenso` se midió aparte:
`dotnet test... --list-tests --filter "FullyQualifiedName~Ascenso"` devuelve 4.


### Cifras que ya estaban bien

- Banderas de autotest: 29 únicas en 30 coincidencias.
- Piezas del catálogo: 30.
- Autotests de escena: 28, con 25 en `SelfTest.cs` y uno en `Menu.cs`,
  `Editor.cs` y `Hub.cs`.
- Sandbox: `SandboxTests` tiene 13 casos.
- HUD: 35 familias.
- Casos aplazados: 0, `Omitido: 0`.
- Las seis suites del ítem 608: 18 pruebas.
- Filas de veredicto flojo: 41, con 0 huecos abiertos.
- `PROGRESO.md`: 1512 líneas.
- La viñeta de la línea 126 (28 escenas, `--hud-test` con ventana): el 649 ya la
  había corregido y es lo que la puerta hizo de nuevo en el cierre.

## 6. Fuera de la superficie de este ítem

Las cifras `1174` y `155 suites` están repetidas en documentos que este ítem no
podía tocar, y siguen viejas:

- `README.md:115-117` (1174 casos, 1174 superadas).
- `ARQUITECTURA.md:299` (1174 casos en 155 suites).
- `PLAN.md:50-56` y `PLAN.md:447` (1174 casos en 155 suites, 1174 superadas).
- `TODO.md:736-739` son la historia de los ítems 608 a 611 y son correctas como
  historia; el ítem 655 es la fila 780.

`PLAN.md` es el que más pesa: `PRUEBAS.md:706` dice que esas cifras se actualizan
todas a la vez, y hoy `ESTADO.md` y `PRUEBAS.md` dicen 1189/157 mientras el plan
y la arquitectura siguen con 1174/155.

## 7. Lo que no se pudo medir

- Las fechas del documento («Verificada el 1/12/2026» arriba y «completa el
  2/12/2026» en la sección 8) no son cifras que un comando produzca y no se
  tocaron. La corrida de cierre de este ítem quedó registrada con
  `fin_utc: 2026-12-01T22:09:36Z` (corrida de cierre).
- El literal de `nave_px=0... tapada=True` con el recorte de ancho revertido que
  cita la viñeta de píxeles viene del informe del ítem 612: reproducirlo exige
  revertir código de `game/`, fuera de la superficie de este ítem, así que se dejó
  como estaba.
