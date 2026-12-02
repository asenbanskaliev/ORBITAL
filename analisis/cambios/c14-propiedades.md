# C14 · Fragmentos de cifras (item 582, pruebas basadas en propiedades)

Unidad: `ors-c14-propiedades`. Fecha: 1 de diciembre de 2026.
Medido en este worktree con `dotnet test` sobre
`<repo>-worktrees\ors-c14-propiedades\tests\Ors.Core.Tests\Ors.Core.Tests.csproj`.

Cifras de la unidad, literales del runner:

`text
Correctas! - Con error: 0, Superado: 1105, Omitido: 0, Total: 1105, Duración: 1 s
`

(la duración varia entre 1 y 3 s según la carga de la máquina; el recuento no).

Conteo por el criterio del script (`--list-tests`, agrupando por el cuarto segmento
del nombre completo): `casos: 1105`, `suites: 139`. Antes de esta unidad: `1080` y
`129`. La unidad agrega **25 casos en 10 suites nuevas** y no toca `src/`.

---

## Fragmentos

`text
archivo: PRUEBAS.md
donde: linea 23, el total del encabezado de la tabla
antes: Total: 1080 casos en 129 suites
despues: Total: 1105 casos en 139 suites
comando: dotnet test <repo>-worktrees\<unidad>\tests\Ors.Core.Tests\Ors.Core.Tests.csproj
`

`text
archivo: PRUEBAS.md
donde: linea 29
antes: la suma de la tabla se regenera con el comando de abajo y el runner informa 1080. La
despues: la suma de la tabla se regenera con el comando de abajo y el runner informa 1105. La
comando: dotnet test <Ors.Core.Tests.csproj>
`

`text
archivo: PRUEBAS.md
donde: linea 76
antes: comando) y la columna `Casos` de la tabla se regenera para cerrar en 1080 (el
despues: comando) y la columna `Casos` de la tabla se regenera para cerrar en 1105 (el
comando: dotnet test <Ors.Core.Tests.csproj>
`

`text
archivo: PRUEBAS.md
donde: linea 602, fila «Casos y suites» de la tabla de cifras de control
antes: | Casos y suites | 1080 casos en 129 suites |
despues: | Casos y suites | 1105 casos en 139 suites |
comando: dotnet test --list-tests, agrupando por la clase del nombre completo
`

`text
archivo: ARQUITECTURA.md
donde: linea 297, fila «Casos de prueba» de la tabla de cifras
antes: | Casos de prueba | 1080 casos en 129 suites | `dotnet test --list-tests` (1080 lineas de caso; 129 clases de prueba) |
despues: | Casos de prueba | 1105 casos en 139 suites | `dotnet test --list-tests` (1105 lineas de caso; 139 clases de prueba) |
comando: dotnet test --list-tests
`

`text
archivo: ESTADO.md
donde: linea 37, fila «Casos de prueba»
antes: | Casos de prueba | 1080 | `dotnet test --list-tests` |
despues: | Casos de prueba | 1105 | `dotnet test --list-tests` |
comando: dotnet test --list-tests
`

`text
archivo: ESTADO.md
donde: linea 39, fila «Suite en verde»
antes: | Suite en verde | 1080/1080, 0 omitidas | `dotnet test` |
despues: | Suite en verde | 1105/1105, 0 omitidas | `dotnet test` |
comando: dotnet test <Ors.Core.Tests.csproj>
`

`text
archivo: ESTADO.md
donde: linea 83, recuento de pruebas auditadas por mutacion
antes: **397 de 1080 pruebas** (35,8 %) tienen un mutante que las pone en rojo. Las dos
despues: **397 de 1105 pruebas** (35,9 %) tienen un mutante que las pone en rojo. Las dos
comando: pwsh tools/cobertura-mutacion.ps1
`

`text
archivo: ESTADO.md
donde: linea 89, la identidad de la brecha suites/pruebas
antes: «397 auditadas + 683 en suites auditadas sin auditar + 10 en suites sin auditar = 1080 [OK]».
despues: «397 auditadas + 683 en suites auditadas sin auditar + 25 en suites sin auditar = 1105 [OK]».
comando: pwsh tools/cobertura-mutacion.ps1
`

`text
archivo: README.md
donde: linea 115
antes: **Con prueba ejecutable** (`dotnet test`, 1080 casos -`dotnet test --list-tests`
despues: **Con prueba ejecutable** (`dotnet test`, 1105 casos -`dotnet test --list-tests`
comando: dotnet test <Ors.Core.Tests.csproj>
`

`text
archivo: PLAN.md
donde: linea 50
antes: El numero «134 pruebas» de la tabla original es historico: hoy son 1080 casos en 129
despues: El numero «134 pruebas» de la tabla original es historico: hoy son 1105 casos en 139
comando: dotnet test --list-tests
`

`text
archivo: PLAN.md
donde: linea 444
antes: - Cifras de control: 1080 casos en 129 suites (`dotnet test
despues: - Cifras de control: 1105 casos en 139 suites (`dotnet test
comando: dotnet test --list-tests
`

## Cifras derivadas que hay que regenerar, no transcribir

`pwsh tools/cobertura-mutacion.ps1` recalcula de su propia corrida:

- `suites: 129` pasa a **`suites: 139`** (medido con el criterio del script).
- `pruebas (filas de --list-tests): 1080` pasa a **`1105`** (medido).
- `suites con auditoria: 129 / 129` pasa a **`129 / 139`** (previsto: las diez suites
  nuevas no tienen filas de auditoría, y C16 es quien las audita).
- `pruebas auditadas: 397 de 1080 (36,8 %)` pasa a **`397 de 1105 (35,9 %)`** (previsto).
- La identidad `397 + 683 + 0 = 1080` pasa a **`397 + 683 + 25 = 1105`**: las 25
  pruebas nuevas viven en las diez suites nuevas, que no tienen filas de auditoría, y
  no en las 683 que ya están en suites auditadas.

Los tres importes marcados «previsto» no se midieron: se derivan del reparto
(10 suites nuevas, 25 pruebas nuevas) y hay que confirmarlos con el script antes de
publicarlos.

## Nota sobre el conteo de suites

El conteo propio de esta unidad con el criterio del script da `139` suites después de
la unidad y `129` antes, que coincide con lo publicado. Un conteo alternativo (cortar
el nombre por el último punto) da `140` y `130`: la diferencia no es de esta unidad,
pero conviene que la próxima que toque cifras use el criterio del script.

## Documentos que no se actualizan

`analisis/c00a/*` y
1/12/2026 y conservan `1080` a propósito: son el registro de lo medido ese día, no un
tablero. Igual criterio para `analisis/linea-base.md`.
