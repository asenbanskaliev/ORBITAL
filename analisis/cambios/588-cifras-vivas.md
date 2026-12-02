# 588 — las cifras vivas después de C14 y C15

Unidad: `ors-cifras-c14c15`. Fecha: 1 de diciembre de 2026. Medido en este
worktree. Este archivo es el registro de la unidad; los seis documentos vivos ya
quedaron corregidos, no hay fragmentos pendientes de aplicar.

## Lo medido

`text
Correctas! - Con error:     0, Superado:  1122, Omitido:    10, Total:  1132
`

`text
Total: 1132 casos en 146 suites        (dotnet test --list-tests)
`

`text
== Inventario del runner
   suites:  146
   pruebas (filas de --list-tests): 1132
== Auditoria
   suites con auditoria: 129 / 146
   suites sin auditoria: 17
   pruebas auditadas: 397 de 1132 (35,1 %)
== Cierre del recuento
   397 auditadas + 683 en suites auditadas sin auditar + 52 en suites sin
   auditar = 1132   [OK]
`

`text
--hud-test: 55 lineas de familia con prefijo HUDTEST, en 33 familias
(Select-String -Path game/Scripts/SelfTest.Hud.cs -Pattern 'GD.Print\(\$"HUDTEST')
`

`pwsh tools/cobertura-mutacion.ps1 -Actualizar`, dos veces: la segunda cierra en
`Sin cambios: los bloques 'recuento', 'huecos-abiertos' y 'huecos-cerrados' de
AUDITORIAS-POR-MUTACION.md ya estaban al dia.`

## El ítem 588 venía corto

El ítem decía «1132 casos, 139 suites y 7 suites sin auditar». Las tres cifras
están viejas por motivos distintos:

- **139 suites** era el conteo de C14 (129 + 10 propiedades). C15 sumó siete
  suites más: hoy son **146**.
- **7 suites sin auditar** contaba sólo las `Fuzz*`. Las diez `Property*` de C14
  tampoco tienen fila de auditoría, así que son **17** y 52 pruebas, no 7 y 27.
- **1132 casos** sí era correcto, pero de esos casos **10 están en `Skip`**: 1122
  superadas, no 1132.

## Tabla antes/después

| cifra | antes | después | comando |
| --- | ---: | ---: | --- |
| Casos del runner | 1080 | **1132** | `dotnet test --list-tests` |
| Suites del runner | 129 | **146** | ídem, agrupando por el cuarto segmento |
| Superadas / omitidas | 1080 / 0 | **1122 / 10** | `dotnet test` |
| Suites con auditoría | 129 de 129 | **129 de 146** | `pwsh tools/cobertura-mutacion.ps1` |
| Suites sin auditoría | 0 | **17** | ídem |
| Pruebas auditadas | 397 de 1080 (36,8 %) | **397 de 1132 (35,1 %)** | ídem |
| Identidad del reparto | 397 + 683 + 0 = 1080 | **397 + 683 + 52 = 1132** | ídem |
| Filas de la tabla de `PRUEBAS.md` | 129 | **146** | la suma se calcula sobre la tabla |
| Familias de `--hud-test` | 55 líneas en 33 familias | sin cambio (se verificó) | el `Select-String` de arriba |

## Sumas de control

- La tabla de suites de `PRUEBAS.md` cierra en **146 filas y 1132 casos**, que es
  el número del runner:

`powershell
$filas = Get-Content PRUEBAS.md | Select-String '^\| `\w+Tests` \| (\d+) \|'
"Filas: $($filas.Count)  Suma: $(($filas | ForEach-Object { [int]$_.Matches[0].Groups[1].Value } | Measure-Object -Sum).Sum)"
# Filas: 146  Suma: 1132
`

- La tabla de familias de `--hud-test` tiene **32 filas** porque
  `ancho/alto/lineas` cubre tres familias, y suma **55 líneas** para las **33
  familias** que imprime el archivo. Se dejó dicho en el documento para que la
  cuenta se pueda repetir: 46 de las otras filas + 9 de `telemetria` + 0 = 55, o
  sea 32 filas = 33 familias - 3 fusionadas + 1.

## Cómo quedó declarada la cifra de omitidas

- **`ESTADO.md`**, tabla de cifras: la fila «Suite en verde» se partió en dos. Una
  dice `1122 superadas, 10 aplazadas con Skip, 0 errores, 1132 en total` con la
  línea literal del runner; la otra nombra los 10 casos como «siete pruebas
  reducidas de los defectos de C15 más tres campañas de contrato incompleto» y
  remite al ítem 584.
- **`PRUEBAS.md`**, encabezado del total: el bloque literal muestra las dos líneas
  del runner (casos/suites y superadas/omitidas) y dice, con esas palabras, que
  «las 10 omitidas no son verdes» y que «`1132/1132` sería falso mientras
  existan». Hay una sección propia, «Casos aplazados con `Skip`», con la tabla de
  los diez casos: suite, prueba, hallazgo C15-1 a C15-7 y el ítem que los corrige.
- **`PLAN.md`** (dos lugares) y **`README.md`**: la cifra va con el reparto
  completo (`1122` + `10`) y el ítem 584.
- En ningún documento vivo queda `1080`, `129 de 129` ni `397 de 1080`.

## Lo que no se tocó

- `analisis/c00a/*` y `analisis/linea-base.md` conservan `1080` a propósito: son
  la foto fechada del 1/12/2026.
- Los 60 informes `PRUEBAS-DIENTES-*.md` conservan sus cifras como registro de su
  auditoría.
- `todo.md` (ítem 588) sigue abierto: lo cierra el padre al revisar esta unidad.
