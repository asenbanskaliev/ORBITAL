# 596 — C18: fragmentos de cifras para la pasada única del padre

Unidad `ors-c18-validacion`, 01/12/2026, SHA `dffb563`. Esta unidad **no** edita los
documentos: deja los fragmentos y el detalle medido en `analisis/C18-VALIDACION.md`.
Las siete cifras de abajo salen de la corrida del 01/12/2026 sobre ese SHA y son las
mismas tres puertas que el 594 regeneró: `dotnet test --list-tests` (**1148 casos en
149 suites**), `dotnet test` (`1148 superadas, 0 omitidas`) y
`pwsh tools/cobertura-mutacion.ps1` (**148 de 149** suites, **449 de 1148** pruebas,
**1** sin auditar: `GravedadDeContactoTests`). La escena 28 se cuenta con
`pwsh -File tools/verify.ps1 -ListarEscenas`.

El motivo del vencimiento no es un error de cuenta del 594: el **593** agregó
`GravedadDeContactoTests` (3 casos, 1 suite) **después** de que el 594 regenerara el
bloque, y el **595** sumó `--f9-test` a las escenas sin tocar `ESTADO.md`.

## PRUEBAS.md

`text
archivo: PRUEBAS.md
donde: bloque «Total contado con el runner», línea del total (hoy:23)
antes: Total: 1145 casos en 148 suites
despues: Total: 1148 casos en 149 suites
comando: dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj --list-tests
`

`text
archivo: PRUEBAS.md
donde: línea literal del runner (hoy:30)
antes: Correctas! - Con error: 0, Superado: 1145, Omitido: 0, Total: 1145
despues: Correctas! - Con error:     0, Superado:  1148, Omitido:     0, Total:  1148
comando: dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj
`

`text
archivo: PRUEBAS.md
donde: párrafo «el runner informa 1145» (hoy:41) y la columna «Casos» (hoy:88)
antes: el runner informa 1145. La
despues: el runner informa 1148. La
comando: dotnet test --list-tests
`

`text
archivo: PRUEBAS.md
donde: sección «Casos aplazados con Skip», cierre (hoy:641)
antes: `148 / 148` y `suites sin auditoria: 0`, así que las siete tienen al menos una
despues: `148 / 149` y `suites sin auditoria: 1` (`GravedadDeContactoTests`, nacida en el 593), así que las siete tienen al menos una
comando: pwsh tools/cobertura-mutacion.ps1
`

`text
archivo: PRUEBAS.md
donde: tabla de cifras de control, fila «Casos y suites» (hoy:670)
antes: | Casos y suites | 1145 casos en 148 suites |
despues: | Casos y suites | 1148 casos en 149 suites |
comando: dotnet test --list-tests, agrupando por la clase del nombre completo
`

Al aplicar, la tabla de suites necesita además **una fila nueva** para
`GravedadDeContactoTests` (3 casos, creada en el 593) y la suma de la columna «Casos»
tiene que cerrar en 1148. No hay fila ni suma posible sin ella.

## ESTADO.md

`text
archivo: ESTADO.md
donde: tabla «Cifras al día», fila «Casos de prueba» (hoy:37)
antes: | Casos de prueba | 1145 | `dotnet test --list-tests` |
despues: | Casos de prueba | 1148 | `dotnet test --list-tests` |
comando: dotnet test --list-tests
`

`text
archivo: ESTADO.md
donde: fila «Suites» (hoy:38)
antes: | Suites | 148 | ídem, agrupando por el cuarto segmento del nombre completo |
despues: | Suites | 149 | ídem, agrupando por el cuarto segmento del nombre completo |
comando: dotnet test --list-tests
`

`text
archivo: ESTADO.md
donde: fila «Resultado de la suite» (hoy:39)
antes: | Resultado de la suite | 1145 superadas, **0 omitidas**, 0 errores, 1145 en total |
despues: | Resultado de la suite | 1148 superadas, **0 omitidas**, 0 errores, 1148 en total |
comando: dotnet test
`

`text
archivo: ESTADO.md
donde: fila «Autotests de escena» (hoy:42)
antes: | Autotests de escena | 27 (24 en `SelfTest.cs` + `--menu-test` + `--editor-test` + `--hub-test`) |
despues: | Autotests de escena | 28 (24 en `SelfTest.cs` + `--menu-test` + `--editor-test` + `--hub-test` + `--f9-test`) |
comando: pwsh -File tools/verify.ps1 -ListarEscenas
`

`text
archivo: ESTADO.md
donde: fila «Suites con auditoría por mutación» (hoy:44)
antes: **148 de 148** (amplitud: cada suite tiene al menos una fila); **449 de 1145** pruebas auditadas, 39,2 % (profundidad)
despues: **148 de 149** (amplitud: cada suite tiene al menos una fila salvo `GravedadDeContactoTests`); **449 de 1148** pruebas auditadas, 39,1 % (profundidad)
comando: pwsh -File tools/cobertura-mutacion.ps1
`

`text
archivo: ESTADO.md
donde: bloque entre los marcadores «cifras de auditoria» (hoy:83-98)
antes: **148 de 148 suites** tienen al menos una mutación observada. Esa cifra mide
despues: **148 de 149 suites** tienen al menos una mutación observada; la que no la tiene es `GravedadDeContactoTests` (3 casos, ítem 593). Esa cifra mide
comando: pwsh -File tools/cobertura-mutacion.ps1
`

Dentro del mismo bloque hay tres frases más que hay que regenerar juntas, no por
separado: `**449 de 1145 pruebas** (39,2 %)` → `**449 de 1148 pruebas** (39,1 %)`;
`«suites con auditoria: 148 / 148», «suites sin auditoria: 0»` → `«suites con
auditoria: 148 / 149», «suites sin auditoria: 1»`; y `«449 auditadas + 696 en suites
auditadas sin auditar + 0 en suites sin auditar = 1145 [OK]»` → `«449 auditadas + 696
en suites auditadas sin auditar + 3 en suites sin auditar = 1148 [OK]»`
(3 = los casos de `GravedadDeContactoTests`).

`text
archivo: ESTADO.md
donde: limitaciones, cierre de la corrida (hoy:122-126)
antes: «verificacion COMPLETA en verde: build, suite y 27 verificaciones de escena».
despues: «verificacion COMPLETA en verde: build, suite y 28 verificaciones de escena».
comando: pwsh -File tools/verify.ps1
`

La misma sección repite `27 de 27` dos líneas después; pasa a `28 de 28`.

## README.md, PLAN.md y ARQUITECTURA.md

`text
archivo: README.md
donde: párrafo «Con prueba ejecutable» (hoy:115-117)
antes: (`dotnet test`, 1145 casos
despues: (`dotnet test`, 1148 casos
comando: dotnet test --list-tests
`

`text
archivo: PLAN.md
donde: nota del número histórico (hoy:50) y cifras de control (hoy:447)
antes: hoy son 1145 casos en 148
despues: hoy son 1148 casos en 149
comando: dotnet test --list-tests
`

`text
archivo: ARQUITECTURA.md
donde: tabla de cifras, fila «Casos de prueba» (hoy:299)
antes: | Casos de prueba | 1145 casos en 148 suites |
despues: | Casos de prueba | 1148 casos en 149 suites |
comando: dotnet test --list-tests
`

## Lo que no se toca

- `analisis/c00a/*`, `analisis/linea-base.md` y
  `1080` a propósito: son la foto fechada del inventario.
- `analisis/AUDITORIAS-POR-MUTACION.md` está vencido también (`:114` dice `148` suites y
  `1145` pruebas, `:118` dice `0` sin auditar). Se regenera con
  `pwsh tools/cobertura-mutacion.ps1 -Actualizar`; no se transcribe a mano.
- Los 64 informes `PRUEBAS-DIENTES-*.md` conservan sus cifras como registro de su
  auditoría.

## Hallazgos del 596 que piden fila propia

`text
archivo: PRUEBAS.md
donde: tabla de suites, fila nueva `GravedadDeContactoTests`
antes: falta la fila
despues: | `GravedadDeContactoTests` | 3 | Guarda de fuente y de número del hallazgo A2 de C13 (ítem 593): la capa de juego no lee `.GravityAt(` por su cuenta, el HUD consulta `ContactGravityMagnitudeAt` y la carga por rueda sale de esa misma gravedad. Sin fila de mutación todavía: es la única suite sin auditar (`148 / 149`). |
comando: dotnet test --list-tests
`

Los otros tres hallazgos (la triangulación del renderizador, la celda finita que
desborda la inercia y el aviso de guardado fuera de la tabla) están en
`analisis/C18-VALIDACION.md` §5 con su archivo:línea: no se aplican como fragmento
porque piden código o prueba, no documento.
