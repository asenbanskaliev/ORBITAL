# 622 — `verify.ps1` persiste la evidencia de cada corrida

Ítem 622, paquete V3.2, `control/EVIDENCIA_REAL.md` («Recuentos y fallos
intermitentes») y `analisis/pre19/PRE19-E.md` §5.

## Qué se arregló

La puerta imprimía la salida de `dotnet test` y de cada escena y no la guardaba.
El fallo intermitente que reportó la unidad 599 no se pudo diagnosticar porque no
existía la línea de salida: sin log, un rojo aislado no se distingue de una
regresión perdida. Ahora cada corrida deja un registro en disco.

Superficie tocada: `tools/verify.ps1` y `.gitignore`. Nada de `src/`, `tests/`,
`game/` ni de los documentos del proyecto. Ningún veredicto cambia: el registro
se escribe siempre y nunca decide el código de salida.

## Formato del registro

Carpeta: `analisis/ejecuciones/<AAAAMMDDTHHMMSSZ>-<sha8>/`, una por corrida.
Repetir una corrida no pisa la anterior (si el id coincide se agrega `-2`, `-3`),
así que un rojo repetido conserva su copia.

Archivos:

| Archivo | Contenido |
| --- | --- |
| `ejecucion.txt` | manifiesto de la corrida: cabecera, un bloque por paso y el cierre |
| `NN-<paso>.stdout.txt` | stdout de **ese** proceso, solo |
| `NN-<paso>.stderr.txt` | stderr de **ese** proceso, solo |

Un par de archivos por proceso, nunca todo mezclado: `01-build`, `02-suite` y
`03..30` una por escena. El nombre del paso sale de la bandera que se lanzó
(`--hud-test` → `hud-test`) y, cuando hay escena explícita, de la escena
(`Main.tscn --click-test` → `click-test-Main`), así que el archivo de cada escena
se encuentra por su bandera sin leer el manifiesto.

Cabecera del manifiesto, con un campo por línea:

`text
id: 20261201T203907Z-c40ca7f3
sha: c40ca7f3c824682ce5e6f60d119cfd992b51efa5
sha_origen: git -C <directorio> rev-parse HEAD
inicio_utc: 2026-12-01T20:39:07Z
comando: pwsh -File <ruta>\tools\verify.ps1 -Perfil
linea_invocada: <la línea tal cual, o NO_MEDIDO si la lanzó otro script>
directorio: <raíz del worktree>
semilla: NO_MEDIDO (verify.ps1 no recibe semilla; cada prueba de fuzz genera la suya)
maquina: 8 hilos logicos; Microsoft Windows NT 10.0.26200.0; PowerShell 7.6.3
godot: <ruta del binario o NO_MEDIDO>
godot_origen: parametro -RutaGodot | variable de entorno GODOT | busqueda automatica
`

Bloque de paso:

`text
--
paso: 16-hud-test
comando: <ruta>\Godot_v4.7.2-stable_mono_win64_console.exe --headless --path game -- --hud-test
codigo: 0
termino: si
duracion_s: 0.9
stdout: 16-hud-test.stdout.txt (61 lineas)
stderr: 16-hud-test.stderr.txt (0 lineas)
`

Cierre:

`text
--
# cierre de la corrida
fin_utc: 2026-12-01T20:39:38Z
duracion_total_s: 30.8
codigo_puerta: 0
pasos: 30
--
# veredicto por escena, segun la puerta
veredicto: --hud-test = OK (codigo 0) HUDTEST OK...
cuenta_escenas: OK: 28
`

Decisiones de forma, con su motivo:

- **`codigo_puerta`** es el número de `Get-CodigoDeSalida`, el único lugar que lo
  decide. Esa función lo deja anotado porque el cierre corre en el `finally` y no
  ve el `exit`.
- **`sha` y `semilla` dicen `NO_MEDIDO`** cuando no se pueden medir. El paquete
  prohíbe rellenar el manifiesto con valores inventados; un hash fabricado es peor
  que un hueco declarado.
- **El veredicto por escena se copia de `$resultados`**, no se recalcula: la
  puerta es la única que decide. Por eso `OK`, `FALLIDO`, `ARNES`, `PERFIL`,
  `SALTEADO` y **`NO_MEDIDO`** aparecen con el nombre que muestra la tabla,
  incluido su detalle. `NO_MEDIDO` es justo el estado que hay que poder auditar
  después: sin el registro, «no midió» y «no se corrió» se leen igual.
- **Tope de 40000 líneas por archivo**, con marca `... [recortado: N de M lineas
  omitidas]` y el total real anotado en el manifiesto. No se trunca nada en la
  práctica (la suite deja 8 líneas, la escena más hablada 61); el tope existe
  para que un bucle de errores del motor no llene el disco.
- **Solo texto.** No se guardan `bin/`, `*.dll`, capturas ni binarios: cada
  archivo es la salida de texto del proceso.

## Escribir siempre, incluso en rojo, incluso a mitad

- El paso se escribe **apenas termina el proceso**, antes de que nadie decida su
  estado, con el código crudo y las dos salidas.
- El cierre corre en el `finally`, que PowerShell **sí** ejecuta en un `exit`
  dentro de `try` (comprobado aparte: `exit 7` dentro de `try`/`finally` deja el
  archivo escrito y el proceso sale 7). Un corte en el build deja cabecera y
  cierre con `pasos: 2` y sin escenas.
- `Close-Evidencia` es idempotente: un cierre explícito (build fallido, dotnet
  ausente, autoprueba) gana y el `finally` no vuelve a escribir.
- Un fallo de escritura del registro se avisa y no voltea la puerta: el registro
  no decide el veredicto. Si ni la carpeta se puede crear, se avisa y se sigue.

## La autoprueba comprueba el registro

`-AutopruebaCodigos` escribe su propio paso y después **mira el disco**: con la
carpeta creada, tiene que haber un `*.stdout.txt`, un `*.stderr.txt`, un `paso: ` y
un `sha: ` en el manifiesto. La comprobación mira archivos y no el valor que
devolvió la función: la primera versión dependía de ese valor y se saltaba sola
cuando la escritura se rompía. Se detectó con la mutación, que quedó en verde; la
versión corregida se pone roja. Si la carpeta no se pudo crear, avisa y no falla.

## Versionar: no

`analisis/ejecuciones/` va al `.gitignore`. Es un artefacto por corrida y por
máquina —decenas de archivos, decenas de KB por corrida, y decenas de corridas por
sesión—, y versionarlo hace que cada corrida ensucie el árbol. El paquete pide
conservar el registro para auditar, no commitearlo. La corrida que un informe cite
se adjunta o se cita por `id`; para versionar una excepción alcanza `git add -f`.

## Compatibilidad con la unidad 615

**La copia de este worktree no contiene el 615** (no hay `NO_MEDIDO` en
`Get-EstadoCorrida`, `Add-Fallo` no tiene la excepción y `-AutopruebaCodigos` tiene
cuatro casos de decisión). El registro **no asume dos estados en ningún lado**:

- `Get-EstadoCorrida` y `Add-Fallo` **no se tocaron**: el estado de tres valores
  pasa entero y el manifiesto copia lo que la puerta decidió.
- `cuenta_escenas` agrupa por el nombre del resultado, así que `NO_MEDIDO` aparece
  como una categoría más sin cambiar una línea.
- Ningún texto del registro dice «COMPLETA en verde»; el resumen de la consola no
  se tocó.

Al integrar el 615, las hunks de esta unidad son aditivas salvo tres zonas
compartidas: el bloque del build, el bloque de la suite y el interior de
`Invoke-ProcesoConLimite`. Si se integra tomando el archivo del 615 y
reaplicando estas hunks, no se pierde nada del 615.

## Fragmento de documento

`text
archivo: analisis/pre19/PRE19-E.md
donde: §5 «Qué haría falta para capturarlo», punto 1
antes: 1. **Persistir la salida de la suite** en un archivo por corrida (o al menos cuando el código
       de salida no sea 0), con fecha, total y nombre de la prueba que falló.
despues: 1. ~~Persistir la salida de la suite~~ **hecho en el ítem 622**: `tools/verify.ps1` deja
       `analisis/ejecuciones/<id>/` con SHA, hora UTC, comando, código, duración y
       `NN-<paso>.stdout.txt` / `.stderr.txt` por proceso (build, suite y cada escena), siempre,
       también en rojo y también en `NO_MEDIDO`.
comando: pwsh -File tools/verify.ps1
`

El punto 2 (carga de la máquina y duración) queda cubierto por `maquina:` y
`duracion_s:` por paso. El punto 3 (repetir la corrida) y el 4 (declararlo en
`TODO.md`) siguen abiertos: no son de esta unidad.

## Corridas citadas

| id | qué prueba | código |
| --- | --- | --- |
| `20261201T203907Z-c40ca7f3` | verde completa, 28 escenas, 1174 casos | 0 |
| `20261201T204013Z-c40ca7f3` | rojo: 28 escenas con `ERROR:` y código 0 | 1 |
| `20261201T204054Z-c40ca7f3` | rojo del arnés: Godot inexistente, corte tras la suite | 2 |
| `20261201T204307Z-c40ca7f3` | `-SoloNucleo`: verde del núcleo, escenas salteadas | 0 |
| `20261201T204219Z-c40ca7f3` | mutación: escritura rota, autoprueba en rojo | 1 |
