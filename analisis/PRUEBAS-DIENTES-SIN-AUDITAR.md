# Pruebas dientes de las suites que el cruce no veía

Ítem 379. `tools/cobertura-mutacion.ps1` informaba **6 suites sin auditoría**. El
inventario por nombre de clase sólo encontraba tres de ellas, porque buscaba los
archivos y las clases que ya llevaba otra unidad. Este informe fija el criterio
real del script, nombra las seis, descarta las tres del ítem 377 y audita las
otras tres —`CareerTests`, `CareerEconomyGuardTests` y `PersistenceGuardTests`—
con una tabla que el script sí sabe leer.

## Criterio del script: qué cuenta como suite y qué como fila

Las dos decisiones están en el código, no en la salida:

1. **Suite = el primer segmento después de `Ors.Core.Tests.`** en cada línea de
   `dotnet test --list-tests` (`tools/cobertura-mutacion.ps1:382-392`). No es el
   nombre de la clase ni el del archivo: es el segmento del nombre completo.
   `$partes = $resto.Split('.')`, `$suite = $partes[0]`, `$prueba = $partes[1]`.
   Las pruebas se cuentan por fila de `--list-tests` (751 hoy), así que una suite
   sin ninguna fila no existiría para el script.
2. **Una tabla cuenta como auditoría sólo si su cabecera tiene una columna
   `suite` o una columna `prueba`/`test`** (`:482-499`). Si no las tiene, la
   tabla entera se descarta como «tabla ignorada» (`:516-519`), por más que sus
   filas nombren pruebas en otra columna.
3. **Una fila cuenta sólo si su celda de prueba resuelve** a un
   `Suite.Prueba` que exista en `--list-tests` (`:556-604`): patrón
   `XTests.Y`, `idem`, par `suite`+`prueba`, herencia por número, o nombre suelto
   que aparezca en una sola suite (`Resolve-BareTest`, `:441-458`).
4. Fuera de las tablas, una mención en prosa con backticks
   ( `Suite.Prueba` ) también cuenta (`:642-662`).

Consecuencia: un informe puede auditar una suite de punta a punta y el script no
verla, si su tabla usa la cabecera `# | rama (archivo:línea) | mutación | corrida
| rojo observado | veredicto`. Eso es exactamente lo que pasaba.

## Las seis suites, y por qué el script las cuenta

Salida del script antes de este informe: `suites sin auditoria: 6`.

- **`CareerEconomyGuardTests` (5 filas).** Su auditoría vive en
  `PRUEBAS-DIENTES-CARRERA.md:76-82` (tabla de `UpgradeRules.cs`) y en las
  aserciones H1-H5 de `:101-107`. Ninguna tabla de ese informe declara columna
  `suite` ni `prueba`: las cuatro cabeceras son
  `# | rama (archivo:línea) | mutación | corrida | rojo observado | veredicto`
  (`:26`, `:49`, `:58`, `:76`). Cero filas atribuidas.
- **`CareerTests` (11 filas).** Igual: aparece en `PRUEBAS-DIENTES-CARRERA.md:29-44`
  y `:64-65` como texto dentro de la celda «rojo observado», y en prosa sin
  backticks (`:6`, `:9`). El script no lee celdas de rojo ni prosa sin backticks.
- **`FleetGuardTests` (11 filas).** No aparece en ningún informe:
  `Select-String -Path analisis/PRUEBAS-DIENTES*.md` no la encuentra. Su auditoría
  es la del ítem 377.
- **`PersistenceGuardTests` (7 filas).** Su auditoría vive en
  `PRUEBAS-DIENTES-PERSISTENCIA.md:127-160` (S01-S31 sobre `SaveGame.cs`),
  cabecera `# | guarda (archivo:línea) | qué valida... | mutación | corrida |
  veredicto`, y en `:163`, `:188`, `:201`. Ninguna declara `suite` ni `prueba`.
  Las únicas filas que el script lee de ese informe son las de la primera tabla
  (`:12`), que son de otras suites de persistencia.
- **`PrecisionLandingTests` (7 filas).** No aparece en ningún informe. Su
  auditoría es la del ítem 377.
- **`RevertGuardTests` (4 filas).** No aparece en ningún informe. Su auditoría es
  la del ítem 377.

Verificación del motivo, línea por línea, con la salida del propio script:

`text
   tablas ignoradas (no son de auditoria): 13
     PRUEBAS-DIENTES-CARRERA.md:26  columnas: # | rama (archivo:linea) | mutacion | corrida | rojo observado | veredicto
     PRUEBAS-DIENTES-CARRERA.md:49  columnas: # | rama (archivo:linea) | mutacion | corrida | rojo observado | veredicto
     PRUEBAS-DIENTES-CARRERA.md:58  columnas: # | rama (archivo:linea) | mutacion | corrida | rojo observado | veredicto
     PRUEBAS-DIENTES-CARRERA.md:76  columnas: # | rama (archivo:linea) | mutacion | corrida | rojo observado | veredicto
     PRUEBAS-DIENTES-CARRERA.md:89  columnas: # | rama | por que no hay estado que observar
     PRUEBAS-DIENTES-CARRERA.md:120  columnas: rama (archivo:linea) | que decide | donde se ejerce hoy
     PRUEBAS-DIENTES-PERSISTENCIA.md:127  columnas: # | guarda (archivo:linea) | que valida y que devuelve al fallar | mutacion | corrida | veredicto
     PRUEBAS-DIENTES-PERSISTENCIA.md:163  columnas: # | guarda (archivo:linea) | que valida y que devuelve al fallar | mutacion | corrida | veredicto
     PRUEBAS-DIENTES-PERSISTENCIA.md:188  columnas: # | guarda (archivo:linea) | que valida y que devuelve al fallar | mutacion | corrida | veredicto
     PRUEBAS-DIENTES-PERSISTENCIA.md:201  columnas: # | guarda | por que no hay estado que observar
`

Y la prueba de que las tres suites existen en el runner, con su nombre de clase
y su archivo:

`text
CareerEconomyGuardTests.cs:18   public class CareerEconomyGuardTests
CareerTests.cs:13               public class CareerTests
PersistenceGuardTests.cs:18     public class PersistenceGuardTests
PersistenceGuardTests.cs:163    public class FleetGuardTests
PersistenceGuardTests.cs:298    public class RevertGuardTests
PrecisionLandingTests.cs:22     public class PrecisionLandingTests
`

`FleetGuardTests` y `RevertGuardTests` no tienen archivo propio: viven dentro de
`PersistenceGuardTests.cs`. Ese detalle es una trampa para cualquier inventario
por nombre de archivo, y explica por qué un recuento por archivo encuentra tres
donde el runner encuentra seis.

## Las tres que esta unidad no toca

`FleetGuardTests`, `RevertGuardTests` y `PrecisionLandingTests` quedan para el
ítem 377. Este informe no las mide ni las cita en sus tablas: no hay ninguna fila
de auditoría de esta unidad que las nombre.

## Tabla: rama del núcleo que vigila cada prueba

Método por fila: (1) una edición de una línea en `src/Ors.Core`, (2) `dotnet test`
sobre la solución completa, (3) restauración byte a byte del archivo desde una
copia externa al árbol de trabajo y `SHA-256` del archivo igual al de antes de
mutar. Sin pruebas nuevas: las 23 caen con la suite que ya existía, así que el
recuento del runner no cambia.

La columna `rama` cita primero la prueba (`archivo:línea` del método) y después la
rama del núcleo que la mutación mueve. Las celdas con `\|\|` son pipes escapados:
el operador lógico de C#.

### `CareerTests` (11 pruebas)

| # | suite | prueba | rama (archivo:línea) | mutación | corrida | rojo observado | veredicto |
|---|---|---|---|---|---|---|---|
| CT01 | CareerTests | `UnaPiezaBloqueada_NoDejaConstruir` | prueba `CareerTests.cs:22`; núcleo `CareerRules.cs:266`: la nave se arma sólo con piezas desbloqueadas | `if (!career.IsUnlocked(part.Id))` → `if (career.IsUnlocked(part.Id))` | `Con error: 3` de 751 | `CareerTests.cs:32`: `Assert.Contains Failure: Sub-string not found` | muerde |
| CT02 | CareerTests | `UnaPiezaComprada_DejaConstruir` | prueba `CareerTests.cs:43`; núcleo `CareerRules.cs:273`: la consulta no deja motivo cuando deja construir | `rejection = string.Empty;` → `rejection = "la pieza no esta desbloqueada";` | `Con error: 1` de 751 | `CareerTests.cs:53`: `Assert.Equal Failure: Strings differ` | muerde |
| CT03 | CareerTests | `ComprarSinFondos_SeRechazaSinCambiarNada` | prueba `CareerTests.cs:58`; núcleo `CareerState.cs:172`: con los fondos insuficientes no se gasta | `if (amount < 0 \|\| Funds < amount)` → `if (amount < 0 \|\| Funds > amount)` | `Con error: 17` de 751 | `CareerTests.cs:64`: `Assert.False Failure` | muerde |
| CT04 | CareerTests | `ComprarConFondos_DescuentaYDesbloquea` | prueba `CareerTests.cs:73`; núcleo `CareerRules.cs:166`: la compra sólo sigue si el gasto entró | `if (!career.TrySpend(price))` → `if (career.TrySpend(price))` | `Con error: 9` de 751 | `CareerTests.cs:84`: `Assert.True Failure` | muerde |
| CT05 | CareerTests | `UnaPiezaQueDependeDeUnaMejora_NoSeCompraSuelta` | prueba `CareerTests.cs:100`; núcleo `CareerRules.cs:158`: la pieza de una mejora no se compra suelta | `if (upgrade is not null)` → `if (upgrade is not null && career.Funds < 0.0)` | `Con error: 1` de 751 | `CareerTests.cs:108`: `Assert.False Failure` | muerde |
| CT06 | CareerTests | `UnaPiezaSuelta_SigueComprandose` | prueba `CareerTests.cs:133`; núcleo `UpgradeTree.cs:43`: la mejora se busca por la pieza que declara, no por la primera | `upgrade.UnlockedParts.Any(id => string.Equals(id, partId, StringComparison.OrdinalIgnoreCase))` → `upgrade.UnlockedParts.Any(id => true)` | `Con error: 10` de 751 | `CareerTests.cs:137`: `Assert.Null Failure: Value is not null` | muerde |
| CT07 | CareerTests | `ComprarDosVeces_LaSegundaSeRechaza` | prueba `CareerTests.cs:152`; núcleo `CareerRules.cs:150`: una pieza ya desbloqueada no se recompra | `if (career.IsUnlocked(part.Id))` → `if (false)` | `Con error: 2` de 751 | `CareerTests.cs:161`: `Assert.False Failure` | muerde |
| CT08 | CareerTests | `UnaPiezaQueNoExiste_SeRechazaConMensaje` | prueba `CareerTests.cs:167`; núcleo `CareerRules.cs:314`: el motivo de catálogo nombra la pieza | `$"la pieza '{partId}' no existe en el catálogo"` → `"la pieza no existe en el catálogo"` | `Con error: 1` de 751 | `CareerTests.cs:176`: `Assert.Contains Failure: Sub-string not found` | muerde |
| CT09 | CareerTests | `PremioDeMision_EsElPromedioDeLasPiezasQueLaCarreraNoTrae` | prueba `CareerTests.cs:192`; núcleo `CareerRules.cs:206`: el premio promedia las piezas que la carrera no trae | `.Where(part => !starter.IsUnlocked(part.Id))` → `.Where(part => starter.IsUnlocked(part.Id))` | `Con error: 2` de 751 | `CareerTests.cs:202`: `Assert.Equal Failure: Values are not within 6 decimal places` | muerde |
| CT10 | CareerTests | `PremioDeMision_CubreElCatalogoRestanteEnVuelosFinitos` | prueba `CareerTests.cs:218`; núcleo `CareerRules.cs:54`: fondos iniciales 1200 | `public const double StartingFunds = 1200.0;` → `1201.0` | `Con error: 1` de 751 | `CareerTests.cs:236`: `Assert.Equal Failure: Values are not within 6 decimal places` | muerde |
| CT11 | CareerTests | `GuardarYCargar_ConservaFondosYDesbloqueos` | prueba `CareerTests.cs:241`; núcleo `CareerState.cs:40`: el estado se escribe indentado, legible a mano | `WriteIndented = true,` → `WriteIndented = false,` | `Con error: 1` de 751 | `CareerTests.cs:256`: `Assert.Contains Failure: Sub-string not found` | muerde |

### `CareerEconomyGuardTests` (5 pruebas, 6 mutaciones)

| # | suite | prueba | rama (archivo:línea) | mutación | corrida | rojo observado | veredicto |
|---|---|---|---|---|---|---|---|
| CE01 | CareerEconomyGuardTests | `UnPremioQueNoEsPositivoYFinito_SeRechazaSinTocarElEstado` | prueba `CareerEconomyGuardTests.cs:32`; núcleo `CareerRules.cs:229`: el premio tiene que ser positivo | `amount <= 0)` → `amount < 0)` | `Con error: 1` de 751 | `CareerEconomyGuardTests.cs:39`: `Assert.Throws Failure: No exception was thrown` | muerde |
| CE02 | CareerEconomyGuardTests | `UnaPiezaSinIdentificador_SeRechazaConSuPropioMotivo` | prueba `CareerEconomyGuardTests.cs:53`; núcleo `CareerRules.cs:305`: una pieza en blanco tiene motivo propio | `if (string.IsNullOrWhiteSpace(partId))` → `if (partId is null)` | `Con error: 1` de 751 | `CareerEconomyGuardTests.cs:62`: `Assert.Contains Failure: Sub-string not found` | muerde |
| CE03 | CareerEconomyGuardTests | `UnDesbloqueoRepetidoEnElArchivo_SeLeeUnaSolaVez` | prueba `CareerEconomyGuardTests.cs:76`; núcleo `CareerState.cs:160`: el desbloqueo no acumula duplicados | `if (!IsUnlocked(part.Id))` → `if (true)` | `Con error: 1` de 751 | `CareerEconomyGuardTests.cs:89`: `Assert.Single Failure: The collection contained 2 items` | muerde |
| CE04 | CareerEconomyGuardTests | `LaPiezaDeUnaMejora_SeReconoceSinDistinguirMayusculas` | prueba `CareerEconomyGuardTests.cs:101`; núcleo `UpgradeTree.cs:43`: la pieza de una mejora se busca sin distinguir mayúsculas | `string.Equals(id, partId, StringComparison.OrdinalIgnoreCase)` → `string.Equals(id, partId, StringComparison.Ordinal)` | `Con error: 1` de 751 | `CareerEconomyGuardTests.cs:108`: `Assert.NotNull Failure: Value is null` | muerde |
| CE05 | CareerEconomyGuardTests | `UnaMejoraConLosFondosJustos_SeOfreceYSeCompra` | prueba `CareerEconomyGuardTests.cs:119`; núcleo `UpgradeTree.cs:58`: los fondos alcanzables, el borde es «alcanza» | `.Where(upgrade => career.Funds >= upgrade.Cost)` → `.Where(upgrade => career.Funds > upgrade.Cost)` | `Con error: 1` de 751 | `CareerEconomyGuardTests.cs:128`: `Assert.Contains Failure: Item not found in collection` | muerde |
| CE06 | CareerEconomyGuardTests | `UnaMejoraConLosFondosJustos_SeOfreceYSeCompra` | prueba `CareerEconomyGuardTests.cs:119`; núcleo `UpgradeRules.cs:47`: el borde de `CanBuy` es «alcanza», no «sobra» | `if (career.Funds < canonical.Cost)` → `if (career.Funds <= canonical.Cost)` | `Con error: 1` de 751 | `CareerEconomyGuardTests.cs:129`: `Assert.True Failure` | muerde |

CE05 y CE06 son la misma regla vista por los dos lados: `Next` decide qué ofrecer
y `CanBuy` decide qué cobrar. Cada mutación deja en rojo una aserción distinta de
la misma prueba.

### `PersistenceGuardTests` (7 pruebas)

| # | suite | prueba | rama (archivo:línea) | mutación | corrida | rojo observado | veredicto |
|---|---|---|---|---|---|---|---|
| PG01 | PersistenceGuardTests | `UnaPartidaNula_SeRechazaComoVacia` | prueba `PersistenceGuardTests.cs:23`; núcleo `SaveGame.cs:419`: una partida nula se rechaza como vacía | `if (save is null)` → `if (save is null && false)` | `Con error: 1` de 751 | `PersistenceGuardTests.cs:27`: `Assert.Throws Failure: Exception type was not an exact match` | muerde |
| PG02 | PersistenceGuardTests | `UnaVersionPorDebajoDeLaPrimera_SeRechaza` | prueba `PersistenceGuardTests.cs:33`; núcleo `SaveGame.cs:424`: borde inferior del rango de versiones | `if (save.Version < FirstSupportedVersion \|\| save.Version > CurrentVersion)` → `if (save.Version > CurrentVersion)` | `Con error: 1` de 751 | `PersistenceGuardTests.cs:45`: `Assert.Throws Failure: No exception was thrown` | muerde |
| PG03 | PersistenceGuardTests | `UnaPiezaNula_SeRechazaComoVacia` | prueba `PersistenceGuardTests.cs:51`; núcleo `SaveGame.cs:447`: un hueco en la lista de piezas se rechaza | `if (saved is null)` → `if (saved is null && false)` | `Con error: 1` de 751 | `PersistenceGuardTests.cs:63`: `Assert.Throws Failure: Exception type was not an exact match` | muerde |
| PG04 | PersistenceGuardTests | `UnaClaveDeRecursoNumerica_SeRechaza` | prueba `PersistenceGuardTests.cs:69`; núcleo `SaveGame.cs:240`: la clave se compara por nombre ordinal, «0» no es un recurso | `if (string.Equals(ResourceKey(candidate), name, System.StringComparison.Ordinal))` → `if (candidate.ToString == name \|\| (int)candidate == 0 && name == "0")` | `Con error: 1` de 751 | `PersistenceGuardTests.cs:84`: `Assert.Throws Failure: No exception was thrown` | muerde |
| PG05 | PersistenceGuardTests | `UnaReservaDeGasNegativa_SeRechaza` | prueba `PersistenceGuardTests.cs:90`; núcleo `SaveGame.cs:306`: reserva de gas negativa, se rechaza | `if (gas < 0.0)` → `if (gas < 0.0 && false)` | `Con error: 1` de 751 | `PersistenceGuardTests.cs:103`: `Assert.Throws Failure: No exception was thrown` | muerde |
| PG06 | PersistenceGuardTests | `UnAnguloDeVectorizacionFueraDeRango_SeRecorta` | prueba `PersistenceGuardTests.cs:109`; núcleo `SaveGame.cs:346`: el ángulo se recorta al rango del motor | `return System.Math.Clamp(angle, -range, range);` → `return angle;` | `Con error: 1` de 751 | `PersistenceGuardTests.cs:130`: `Assert.Equal Failure: Values are not within 9 decimal places` | muerde |
| PG07 | PersistenceGuardTests | `UnModoDeVueloDesconocido_SeLeeComoFisica` | prueba `PersistenceGuardTests.cs:134`; núcleo `SaveGame.cs:541`: un modo que esta compilación no conoce cae en física | `: FlightMode.Physics;` → `: FlightMode.Landed;` | `Con error: 1` de 751 | `PersistenceGuardTests.cs:151`: `Assert.Equal Failure: Values differ` | muerde |

## Equivalentes por dominio: ninguna

Las 23 pruebas mordieron en el primer intento con la mutación de su rama. No hubo
rama sin estado observable que justificar ni hueco que cerrar con una aserción
nueva, así que el recuento del runner no se movió: 751 antes y 751 después.

## Corrección del 30/11/2026

El recuento de «suites sin auditoría = 6» era correcto como cifra del script y
falso como cifra del repositorio: tres de esas suites ya tenían auditoría por
mutación documentada (`CareerTests` y `CareerEconomyGuardTests` en
`PRUEBAS-DIENTES-CARRERA.md`, `PersistenceGuardTests` en
`PRUEBAS-DIENTES-PERSISTENCIA.md`), pero en tablas cuya cabecera no declara
columna `suite` ni columna `prueba`, que es lo único que el script sabe leer.

La tabla de este informe vuelve a medir esas tres suites —23 pruebas, 24
mutaciones, 23 rojos— con la cabecera `suite`, `prueba`, `rama`, `mutación`,
`corrida`, `rojo observado`, `veredicto`, de modo que el cruce las atribuya. No se
reescribieron los informes anteriores: la fila vieja es el registro de la
auditoría del día en que se hizo, y este es el registro de hoy.

Después de este informe el script cuenta `suites sin auditoria: 3` y
`suites con auditoria: 100 / 103`: las tres que quedan son `FleetGuardTests`,
`RevertGuardTests` y `PrecisionLandingTests`, que mide el ítem 377. Las 24 filas
nuevas entran como `muerde`, así que los huecos abiertos siguen en **0**.

## Estado del árbol y del núcleo

`src/` quedó idéntico: 94 archivos, hash agregado de `src/Ors.Core` (ruta relativa
+ `SHA-256` de cada archivo, ordenado, en un solo `SHA-256`):

`text
antes de mutar:  FB17B56BFF6F1AE006BEB90E2DC50ABF5F25F70650614F503307DD31BA1C6AD6
después:         FB17B56BFF6F1AE006BEB90E2DC50ABF5F25F70650614F503307DD31BA1C6AD6
`

Cada una de las 24 corridas restauró el archivo mutado y verificó su `SHA-256`
(`restaurado=True`). Después de la última restauración se recompiló de cero
(`dotnet build --no-incremental`) y el `hash` de la `DLL` quedó estable entre dos
reconstrucciones limpias consecutivas:

`text
dll mutada (PG07, antes de recompilar): 19514F52A76813754F6280FEB2B22239435DF9C8ECFF9C08BFDE8102D2FCAB12
rebuild-1:                             0308A1C68B91B3D31C7CFDDD65C1D740CBA9C527A5C37C6490505FADA23CEA9A
rebuild-2:                             0308A1C68B91B3D31C7CFDDD65C1D740CBA9C527A5C37C6490505FADA23CEA9A
dll tras la suite completa:            0308A1C68B91B3D31C7CFDDD65C1D740CBA9C527A5C37C6490505FADA23CEA9A
`

La suite completa, con el núcleo recompilado desde el fuente restaurado:

`text
Correctas! - Con error:     0, Superado:   751, Omitido:     0, Total:   751, Duración: 1 s - Ors.Core.Tests.dll (net8.0)
`
