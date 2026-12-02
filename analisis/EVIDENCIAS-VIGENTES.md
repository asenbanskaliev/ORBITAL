# Vigencia de las evidencias (item 519)

Medicion contra el arbol de hoy. El verificador no escribio archivos: entrego la tabla y las
correcciones exactas; el padre las transcribe y las aplica en la unidad 521.

## Recuento

**Vigentes 19 · Vencidas 35 · No medibles 6.**

| comando | salida literal | exit |
|---|---|---|
| `dotnet test... --list-tests` | `CASOS=1032` / `SUITES=125` | 0 |
| `dotnet test... --no-build` | `Correctas! - Con error: 0, Superado: 1032, Omitido: 0, Total: 1032` | 0 |
| `pwsh tools/verify.ps1 -ListarEscenas` | 26 banderas (`--autotest`... `--world-test`) | 0 |
| `pwsh tools/cobertura-mutacion.ps1` | `suites con auditoria: 125 / 125` / `suites sin auditoria: 0` / `pruebas auditadas: 363 de 1032 (35,2 %)` | 0 |
| `Select-String game/Scripts/*.cs '--[a-z0-9-]+'` | `COINCIDENCIAS=28` `UNICAS=27` | — |
| `Select-String PartCatalog.cs 'Id = "'` | `PIEZAS=30` | — |

## Vencidas: correcciones exactas

### ESTADO.md (6 mas una cita)

- `:40` `21 unicas (22 coincidencias)` -> `27 unicas (28 coincidencias)`
- `:42` `21 (20 + --editor-test)` -> `26 (24 en SelfTest.cs + --menu-test + --editor-test)`
- `:43` `124 de 125` -> `125 de 125` y la cita `AUDITORIAS-POR-MUTACION.md:137` es muerta: el recuento esta en `:117-119`
- `:80-82` `124 de 125 suites` / `359 de 1032 (34,8 %)` / `1 suite sin auditar: FixedKeysTests` -> `125 de 125` / `363 de 1032 (35,2 %)` / `0 suites sin auditar`
- `:83` `359 + 669 + 4 = 1032` -> `363 + 669 + 0 = 1032`

### PRUEBAS.md (10)

- `:30` y `:76` `860` -> `1032`
- **Tabla de suites (`:82-182`)**: 98 filas, suma **756**; el runner da **125 / 1032**. Faltan **27 suites** y **11 conteos** no coinciden (`ThermalTests 28->29`, `TransferTests 17->22`, `WorldTests 20->19`, `TelemetryTests 7->11`, `FleetSaveTests 9->15`, `ManoeuvreTests 14->15`, `GameSettingsTests 13->14`, `BandaParabolicaTests 4->5`, `ArtificialGravityTests 4->5`, `FleetCompatibilityTests 1->2`, `SystemDataTests 3->4`). **Regenerar desde el runner, no editar a mano.**
- `:196` `fisica por paso < 200 us` -> `< 12 us` (`physicsBudget = 12.0`, `SelfTest.World.cs:562`)
- `:321` `veintiseis coincidencias / veinticinco banderas` -> `veintiocho` / `veintisiete`
- `:323` y `:306` `veintidos` -> `veinticuatro`
- `:479` `37 lineas / veinte familias` -> `44 lineas / veinticuatro familias`
- `:484` `veintiuna familias` -> `veinticuatro`; faltan `dificultad_paracaidas=1`, `ingles_avisos=2`, `ingles_marcas=2`, `ingles_nucleo=2` y **`renglones` ya no existe**
- `:489-507` tabla de familias (17 filas) -> faltan 4 y sobra `renglones`
- `:545` `Rendimiento | --fleet-test` -> `--perf-test`

### ARQUITECTURA.md (3)

- `:292` `(793 lineas de caso; 106 clases)` -> `(1032 lineas de caso; 125 clases)`
- `:294` `21` / `24 coincidencias` / `23 banderas unicas` -> `26` / `28` / `27`
- `:269-271` `diecinueve de los veintiuno` -> `veinticuatro de los veintiseis`

###

- `:213` `TractionTests (18)` -> `(20)`; `:419` `18 casos` -> `20`
- `:220` `DragModelTests (3)` -> `(4)`
- `:218` `TerrainChunkTests (6)` -> `(7)`
- `:224` `RcsTranslationTests, 4 casos` -> `8 casos`

### Citas desplazadas

- `PRUEBAS-DIENTES-ESCALA-PERSISTIDA.md` (el informe afirma «citas vivas» en `:166`): `:30`/`:68` `SaveGame.cs:642` -> **650**; `:32`/`:69-70` `650-651` -> **658-659**; `:71-72` `979`/`982` -> **987/990**; `:31,34,35,37,73-75` `985` -> **993**; `:96` `Main.cs:2014` -> **2090**.
- `PRUEBAS-DIENTES-VERSION-PIEZA.md`: `:58` `SaveGame.cs:616` -> **227**; `:59` `:456` -> **464**; `:60` `:462` -> **937**; `:61` `:929` -> **937**; `:57,62` `:642,:985` -> **650, 993**.
- `PRUEBAS-DIENTES-VIDEO-MUNDO.md`: `:58` `:211`; `:53-57` `431,432,527,528`; `:60-64` `519,521,522,496,499` -> apuntan a comentarios o a otro bloque.

**Barrido global**: 2267 citas en 60 informes, **0 fuera de rango**, **0 archivos inexistentes**. El dano es **desplazamiento**, no rango.

## No medibles (con motivo)

`ARQUITECTURA.md:9` «160 ms», `README.md:140` «diez escalones», `README.md:144` «29 nombres / 9 etiquetas»,md:106` «no hay corrida de `--career-test` anotada»: no verificado.

## Foto de su fecha (no se toca)

Los 60 `PRUEBAS-DIENTES-*.md` conservan sus cifras como registro de su auditoria. Solo se
corrigen las **citas** que se usan para decidir.

## Fuera de la superficie del 519

`analisis/AUDITORIAS-POR-MUTACION.md:117-119,135,139` (124->125, 359->363, 578->593 filas,
muerde 537->552) y `tools/verify.ps1:111` («23 escenas»), `:130` («22 escenas»).

## Key Learnings

- La cifra que envejece no es el total: es el **recuento de banderas y escenas**. Tres documentos quedaron en 21/22/23 cuando hay 26.
- Una tabla de suites «generada desde el runner» puede quedar a medias (98 de 125) sin que nadie lo note: la afirmacion de que se regenera es la que hay que ejecutar.
- El riesgo real de las citas no es el rango (0 de 2267 se paso del final) sino el **desplazamiento**.
