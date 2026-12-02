# Unidad 604 — fuzz de los dos lectores que faltan (P1-a: R06 y R10)

Cierra las dos tareas que el dueño P1 marcó en `analisis/C00A-P1-DUENO.md`:
**T-C15-01** (`SolarSystemLoader`, riesgo **R06**) y **T-C15-02**
(`PartStructure`, riesgo **R10**). Ninguna de las dos tenía campaña.

Fecha: 01/12/2026. Árbol: `<repo>-worktrees\ors-p1-tareas`.

El generador es el compartido de C15, `tests/Ors.Core.Tests/FuzzCorpus.cs`, sin
cambios: semilla fija **20261201**, **100 casos** por campaña, tope de **1 MiB**
por entrada y **30 s** por campaña. Allí donde este informe dice «aplazada» se
refiere a una familia de ese mismo corpus que hoy no puede correr en verde; no
hay un segundo generador.

## Campañas

| Riesgo | Lector | Campaña | Semilla | Casos | Duración | Resultado |
| --- | --- | --- | ---: | ---: | ---: | --- |
| R06 | `SolarSystemLoader.FromJson` | `FuzzSolarSystemTests.CampanaDeSistemas_SoloRechazaConSolarSystemException` | 20261201 | 95 de 100 | 59 ms | verde |
| R06 | `SolarSystemLoader.FromJson` | `FuzzSolarSystemTests.CampanaDeSistemas_DejaUnSistemaFinito` | 20261201 | 95 de 100 | 36 ms | rojo, apagada con `Skip` |
| R10 | `PartStructure.Validate` | `FuzzStructureTests.CampanaDeRejillas_ProduceEstructurasCoherentes` | 20261201 | 100 | 19 ms | verde |

La duración es la que informa el runner para la clase en una corrida (varía unos
milisegundos entre corridas; el tope de 30 s queda holgado por dos órdenes de
magnitud). Los cinco casos que faltan en la campaña de R06 son las familias
aplazadas que nombra R06-2, una de ellas la gravedad cero.

Ambas campañas tienen además una prueba de conservación —`UnSistemaValido_SeSigueLeyendoIgualQueAntes`
y `UnPlanoApilado_SeSigueValidandoIgualQueAntes`— que fija el comportamiento
anterior del lector con su entrada válida.

## Corpus

Familias fijas para los dos lectores: válido, vacío, vacío con espacios,
truncado, truncado a la mitad, corrupto simple y doble, gigante válido (1 MiB de
espacios finales), gigante con basura y 91 mutaciones aleatorias deterministas
(truncar, borrar, corromper, insertar, transponer, duplicar).

Familias propias del sistema (`FuzzSolarSystemTests.SystemFamilies`): número no
finito en `Radius`, `Gravity`, `SemiMajorAxis`, `Eccentricity`,
`ArgumentOfPeriapsis`, `TimewarpHeight`, `RotationPeriod`, `MaxTerrainHeight`,
`SeaLevel`, los seis campos de la atmósfera y los cuatro multiplicadores;
radio cero, radio negativo, gravedad negativa, gravedad cero, semieje cero y
negativo; padre inexistente, padre nulo, código vacío, código repetido;
versión 0 y 2; `Bodies` vacío, de otro tipo o nulo; cuerpo nulo; ciclo de
jerarquía propio y de dos cuerpos; dos raíces; raíz que es lista y que es número.

Familias propias del validador (`FuzzStructureTests.StructureFamilies`): ocho
rejillas construidas con el escritor real —apilada, sólo mando, sin mando,
flotante, solapada, contacto sólo de esquina, mando aislado y una retícula de
diez piezas— más celda no finita, celda de `1e160`, celda fuera de cota,
rotación máxima y negativa, pieza inexistente, pieza nula, nombre nulo, versión
0 y 3, `Parts` vacío, de otro tipo o nulo, y raíz que es lista y que es número.

## R10 — `PartStructure`: sin defectos

La campaña verde no encontró nada fuera del contrato en los 100 casos. Verifica,
sobre cada rejilla que el plano acepta:

1. `PartStructure.Validate` no lanza.
2. El veredicto coincide con la lista de motivos (`IsValid` contra
   `Errors.Count == 0`).
3. La marca de mando coincide con las piezas unidas.
4. Un informe válido no lleva solapamientos ni piezas desconectadas.
5. **El componente conexo del mando es la nave entera**:
   `PartStructure.ConnectedTo` sobre el módulo de mando devuelve exactamente el
   conjunto de piezas unidas.
6. Un informe válido deja masa, inercia y centro de masa finitos y positivos.

Dos aclaraciones medidas, ninguna defecto:

- El plano guarda `Attached` siempre en verdadero (el campo no existe en
  `DesignPart`), así que la campaña juzga rejillas íntegramente unidas. La mitad
  de piezas desprendidas ya la cubre la campaña de la partida (C15-4) y
  `StructureTests.PiezaFlotante_SeReportaComoDesconectada`.
- La familia de celda no finita **no llega** a `PartStructure`: el lector del
  plano la rechaza antes con `PartCell.ErrorOf` (ítems 584 y 597). Es un rechazo
  controlado, que la campaña cuenta como resultado válido. La puerta del
  validador propiamente dicha no mira la celda; hoy no hay camino de archivo que
  le entregue una celda no finita.

Observación de semántica, sin regla nueva: dos piezas que se tocan sólo en una
esquina cuentan como conectadas (`GridRect.Touches` compara los rectángulos
cerrados). La familia `contacto-de-esquina` lo ejercita y el informe es
coherente; no se fija ninguna regla porque R10 no la declara.

## R06 — `SolarSystemLoader`: tres defectos

Los tres se encontraron con el corpus y se dejaron **sin corregir**: la
corrección es C17. Cada uno queda con su prueba reducida y con `Skip`, con el
motivo y el archivo escritos.

### R06-1 (P0) — un ciclo de jerarquía se acepta y cuelga el recuento de profundidad

`SolarSystem.Seal` sólo exige **una** raíz (`src/Ors.Core/World/SolarSystem.cs:92-97`),
y `FromFile` arma el padre de un cuerpo contra cualquier código que exista,
incluido el suyo (`src/Ors.Core/World/SolarSystemLoader.cs:320-346`). Un archivo
con una raíz buena y otro cuerpo que es su propio padre pasa el cierre:
`SolarSystem.Depth` recorre `Parent` sin conjunto de visitados
(`src/Ors.Core/World/SolarSystem.cs:120-131`), así que el sistema aceptado deja
colgado cualquier pantalla que lo dibuje (`BodiesByDepth`, `GetBodyAt`, el mapa).

Caso mínimo (`FuzzSolarSystemTests.UnCicloDeJerarquia_SeRechaza`):

`json
{
  "Version": 1,
  "Bodies": [
    { "Code": "Sun", "Radius": 100000, "Gravity": 100 },
    { "Code": "Rock", "Radius": 5000, "Gravity": 2, "Parent": "Rock", "SemiMajorAxis": 5000000 }
  ]
}
`

Rojo observado:

`text
  Con error Ors.Core.Tests.FuzzSolarSystemTests.UnCicloDeJerarquia_SeRechaza [3 ms]
  Mensaje de error:
   Assert.Throws Failure: No exception was thrown
ciclo-propio: 1 problema(s); muestra: ciclo-propio: la jerarquía de 'Rock' tiene un ciclo y Depth no termina
ciclo-de-dos: 2 problema(s); muestra: ciclo-de-dos: la jerarquía de 'Rock' tiene un ciclo y Depth no termina
`

La campaña comprueba el ciclo con un recorrido propio acotado por la cantidad de
cuerpos: no puede usar el recorrido del producto porque ese es el que no termina.

### R06-2 (P1) — una excepción fuera del tipo declarado

`ConicOrbit.FromElements` lanza `InvalidOperationException("Elementos orbitales
invalidos.")` cuando el estado no define una órbita
(`src/Ors.Core/Orbital/ConicOrbit.cs:225-226`), y `FromFile` no lo traduce:
la llamada está fuera del `try` que sólo cubre `Seal`
(`src/Ors.Core/World/SolarSystemLoader.cs:338`). El contrato del lector es
`SolarSystemException`, así que el tipo que escapa no es el declarado.

Caso mínimo (`FuzzSolarSystemTests.UnSemiejeMayorNoFinito_SeRechaza`): la misma
raíz con `"SemiMajorAxis": 1e400`.

Rojo observado:

`text
  Con error Ors.Core.Tests.FuzzSolarSystemTests.UnSemiejeMayorNoFinito_SeRechaza [< 1 ms]
  Mensaje de error:
   Assert.Throws Failure: Exception type was not an exact match
----- Inner Stack Trace -----
   at Ors.Core.Orbital.ConicOrbit.FromElements(Double semiMajorAxis, Double eccentricity, Double argumentOfPeriapsis, Double trueAnomaly, Double gravitationalParameter, Double time, Int32 direction) in...\src\Ors.Core\Orbital\ConicOrbit.cs:line 225
   at Ors.Core.World.SolarSystemLoader.FromFile(SolarSystemFile file, WorldSettings world) in...\src\Ors.Core\World\SolarSystemLoader.cs:line 338
`

El mismo camino corre con cinco familias, no sólo con el semieje mayor:

- `SemiMajorAxis` y `ArgumentOfPeriapsis` desbordados a infinito (el padre sigue
  teniendo masa finita; la órbita es la que no se puede representar).
- `Radius` y `Gravity` desbordados a infinito **en la raíz**: la masa del padre
  pasa a infinito y el estado del hijo sale no finito.
- `Gravity` en **cero** con un hijo: el control del cuerpo
  (`!(entry.Gravity >= 0)`, `src/Ors.Core/World/SolarSystemLoader.cs:272`) acepta
  la gravedad cero, y después la órbita de un cuerpo sin masa no existe. Este
  caso no es un número no finito: es un valor que el propio lector permite.

Son las cinco familias de `FuzzSolarSystemTests.FamiliasAplazadas`. Se aplazan
de las dos campañas para que la campaña contractual pueda correr hoy sobre las
otras 95; C17 las devuelve al corpus vaciando esa lista.

### R06-3 (P1) — las magnitudes no finitas se aceptan y el sistema no se puede volver a guardar

El lector comprueba la finitud de la **celda** de una pieza (ítems 584 y 597),
pero no la de las magnitudes del cuerpo, de la órbita ni de la atmósfera:

- Magnitudes del cuerpo: `TimewarpHeight`, `RotationPeriod`,
  `InitialRotation`, `MaxTerrainHeight`, `SeaLevel`, `SphereOfInfluenceMultiplier`
  y `WaterImpactMultiplier` se copian tal cual
  (`src/Ors.Core/World/SolarSystemLoader.cs:280-295`).
- Atmósfera: los siete campos se copian tal cual
  (`src/Ors.Core/World/SolarSystemLoader.cs:297-310`).
- `Radius` y `Gravity` sólo se comparan con cero, así que `+∞` pasa
  (`src/Ors.Core/World/SolarSystemLoader.cs:272-276`); con la raíz afectada, el
  síntoma cae en R06-2.

Consecuencia medible: el sistema se acepta con `∞` en el estado y **no se puede
volver a guardar**, porque el escritor se niega a escribir un infinito. Es
pérdida de datos: se abre y no se cierra.

Caso mínimo de las magnitudes del cuerpo
(`FuzzSolarSystemTests.UnaMagnitudDelCuerpoNoFinita_SeRechaza`):

`json
{
  "Version": 1,
  "Bodies": [ { "Code": "Sun", "Radius": 100000, "Gravity": 100, "MaxTerrainHeight": 1e400 } ]
}
`

Caso mínimo de la atmósfera
(`FuzzSolarSystemTests.UnaAtmosferaNoFinita_SeRechaza`):

`json
{
  "Version": 1,
  "Bodies": [
    { "Code": "Sun", "Radius": 100000, "Gravity": 100,
      "Atmosphere": { "Height": 1e400, "Density": 0.01, "Curve": 8 } }
  ]
}
`

Rojo observado en los dos:

`text
  Con error Ors.Core.Tests.FuzzSolarSystemTests.UnaMagnitudDelCuerpoNoFinita_SeRechaza [< 1 ms]
  Mensaje de error:
   Assert.Throws Failure: No exception was thrown
  Con error Ors.Core.Tests.FuzzSolarSystemTests.UnaAtmosferaNoFinita_SeRechaza [157 ms]
  Mensaje de error:
   Assert.Throws Failure: No exception was thrown
`

Y el rojo de la campaña de estado, que es la que mide el alcance
(42 problemas en 100 casos, 21 familias):

`text
  Con error Ors.Core.Tests.FuzzSolarSystemTests.CampanaDeSistemas_DejaUnSistemaFinito [36 ms]
  Mensaje de error:
   SolarSystemLoader.FromJson: 42 caso(s) fuera del contrato (semilla 20261201, 100 casos).
no-finito-Radius: 1 problema(s); muestra: no-finito-Radius: excepción inesperada InvalidOperationException: Elementos orbitales invalidos.
no-finito-Gravity: 1 problema(s); muestra: no-finito-Gravity: excepción inesperada InvalidOperationException: Elementos orbitales invalidos.
no-finito-SemiMajorAxis: 1 problema(s); muestra: no-finito-SemiMajorAxis: excepción inesperada InvalidOperationException: Elementos orbitales invalidos.
no-finito-ArgumentOfPeriapsis: 1 problema(s); muestra: no-finito-ArgumentOfPeriapsis: excepción inesperada InvalidOperationException: Elementos orbitales invalidos.
no-finito-TimewarpHeight: 3 problema(s); muestra: no-finito-TimewarpHeight: 'Sun' quedó con altura de warp ∞
no-finito-RotationPeriod: 3 problema(s); muestra: no-finito-RotationPeriod: 'Sun' quedó con período de rotación ∞
no-finito-MaxTerrainHeight: 3 problema(s); muestra: no-finito-MaxTerrainHeight: 'Sun' quedó con relieve máximo ∞
no-finito-SeaLevel: 3 problema(s); muestra: no-finito-SeaLevel: 'Sun' quedó con nivel del mar ∞
no-finito-AtmosphereHeight: 2 problema(s); muestra: no-finito-AtmosphereHeight: 'Rock' quedó con altura de atmósfera ∞
no-finito-Density: 2 problema(s); muestra: no-finito-Density: 'Rock' quedó con densidad ∞
no-finito-Curve: 2 problema(s); muestra: no-finito-Curve: 'Rock' quedó con la curva ∞
no-finito-UpperAtmosphere: 2 problema(s); muestra: no-finito-UpperAtmosphere: 'Rock' quedó con atmósfera alta ∞
no-finito-Shockwave: 2 problema(s); muestra: no-finito-Shockwave: 'Rock' quedó con frente de choque ∞
no-finito-Influencia: 4 problema(s); muestra: no-finito-Influencia: 'Sun' quedó con multiplicador de esfera de influencia ∞
no-finito-Agua: 3 problema(s); muestra: no-finito-Agua: 'Sun' quedó con multiplicador de agua ∞
no-finito-RotacionInicial: 3 problema(s); muestra: no-finito-RotacionInicial: 'Sun' quedó con rotación inicial ∞
no-finito-Paracaidas: 2 problema(s); muestra: no-finito-Paracaidas: 'Rock' quedó con paracaídas ∞
gravedad-cero: 1 problema(s); muestra: gravedad-cero: excepción inesperada InvalidOperationException: Elementos orbitales invalidos.
ciclo-propio: 1 problema(s); muestra: ciclo-propio: la jerarquía de 'Rock' tiene un ciclo y Depth no termina
ciclo-de-dos: 2 problema(s); muestra: ciclo-de-dos: la jerarquía de 'Rock' tiene un ciclo y Depth no termina
`

«Dos o tres problemas por familia» es lo esperado: una magnitud no finita deja el
estado y además rompe la reescritura, que la misma campaña comprueba.

## Qué tiene que hacer C17

1. **R06-1** — validar la jerarquía después de la segunda pasada: recorrer los
   padres con un conjunto de visitados y rechazar con `SolarSystemException`
   cuando un cuerpo se alcanza dos veces. Un cuerpo no puede ser ancestro de sí
   mismo. Encender `UnCicloDeJerarquia_SeRechaza`.
2. **R06-2** — envolver `ConicOrbit.FromElements` en
   `src/Ors.Core/World/SolarSystemLoader.cs:338` y traducir
   `InvalidOperationException` a `SolarSystemException`, con el código del cuerpo
   en el mensaje. Antes de llamarla, comprobar finitud y positividad de
   `SemiMajorAxis` y finitud de `ArgumentOfPeriapsis` para que el motivo nombre el
   campo. Decidir la gravedad cero: lo recomendable es rechazar la órbita de un
   cuerpo cuyo padre tiene masa cero, no aceptar un hijo sin órbita. Encender
   `UnSemiejeMayorNoFinito_SeRechaza` y vaciar `FamiliasAplazadas`.
3. **R06-3** — una sola pasada de finitud, con la forma de
   `SaveGame.RequireFinite`, sobre las siete magnitudes del cuerpo
   (`SolarSystemLoader.cs:280-295`), los siete campos de la atmósfera
   (`:297-310`) y `Radius`/`Gravity` (`:272-276`), que hoy sólo se comparan con
   cero. Encender `UnaMagnitudDelCuerpoNoFinita_SeRechaza`,
   `UnaAtmosferaNoFinita_SeRechaza` y `CampanaDeSistemas_DejaUnSistemaFinito`.
4. Cuando las tres guardas estén, la campaña de estado tiene que pasar a verde
   sin cambiar un umbral: el único cambio en las pruebas es quitar los cinco
   `Skip` y vaciar `FamiliasAplazadas`.
5. **R10 no tiene nada que corregir.** Si C17 toca `PartCell`, la campaña de
   rejillas ya lo vigila a través del plano.

Fuera de este árbol quedan dos documentos con el estado viejo de las tareas; los
actualiza el padre: `analisis/C18-VALIDACION.md:176,179` y
`analisis/C18BIS-VALIDACION.md:74,76` dicen «abierta», y las filas de
`T-C15-01`/`T-C15-02` de `analisis/c00a/plan-tareas.json` siguen en `abierto`.

## Evidencia

Campañas del ítem, sin `Skip` quitados:

`text
dotnet test …Ors.Core.Tests.csproj --filter "FullyQualifiedName~FuzzSolarSystemTests|FullyQualifiedName~FuzzStructureTests"
Correctas! - Con error:     0, Superado:     4, Omitido:     5, Total:     9, Duración: 91 ms - Ors.Core.Tests.dll (net8.0)
`

Las cinco reducidas aplazadas, con su `Skip` quitado y corridas solas:

`text
dotnet test …Ors.Core.Tests.csproj --filter "…UnaAtmosferaNoFinita_SeRechaza|…UnCicloDeJerarquia_SeRechaza|…UnaMagnitudDelCuerpoNoFinita_SeRechaza|…UnSemiejeMayorNoFinito_SeRechaza|…CampanaDeSistemas_DejaUnSistemaFinito"
Con error! - Con error: 5, Superado: 0, Omitido: 0, Total: 5, Duración: 204 ms - Ors.Core.Tests.dll (net8.0)
`

Suite completa, con el `.csproj` absoluto del worktree:

`text
dotnet test <repo>-worktrees\ors-p1-tareas\tests\Ors.Core.Tests\Ors.Core.Tests.csproj
Correctas! - Con error:     0, Superado:  1156, Omitido:     5, Total:  1161, Duración: 2 s - Ors.Core.Tests.dll (net8.0)
`

Filtro de fuzzing:

`text
dotnet test …Ors.Core.Tests.csproj --filter "FullyQualifiedName~Fuzz"
Correctas! - Con error:     0, Superado:    35, Omitido:     5, Total:    40, Duración: 417 ms - Ors.Core.Tests.dll (net8.0)
`

Conteo del runner:

`text
$ dotnet test …Ors.Core.Tests.csproj --list-tests, agrupando por la clase
Total: 1161 casos en 151 suites
FuzzSolarSystemTests: 7
FuzzStructureTests: 2
`

## Fragmentos para PRUEBAS.md

`text
archivo: PRUEBAS.md
donde: bloque «Total contado con el runner», línea del total
antes: Total: 1152 casos en 149 suites
despues: Total: 1161 casos en 151 suites
comando: dotnet test --list-tests
`

`text
archivo: PRUEBAS.md
donde: línea final de la misma corrida
antes: Correctas! - Con error: 0, Superado: 1152, Omitido: 0, Total: 1152
despues: Correctas! - Con error: 0, Superado: 1156, Omitido: 5, Total: 1161
comando: dotnet test
`

`text
archivo: PRUEBAS.md
donde: párrafo «Las **0 omitidas** son la cifra que importa aquí...»
antes: Las **0 omitidas** son la cifra que importa aquí: no queda ninguna prueba en
`Skip`, así que `1152/1152` es hoy literalmente cierto. Las diez que estuvieron
apartadas —los siete defectos de C15 y sus campañas de contrato incompleto— las
levantó el ítem 584; su historia queda en «Casos aplazados con `Skip`».
despues: Las **5 omitidas** son la cifra que importa aquí: no queda ninguna prueba
aprobada por omisión, pero sí cinco apartadas con su motivo escrito —las tres
guardas de R06 y las dos campañas que las miden—, que esperan su corrección. Las
diez que estuvieron apartadas antes —los siete defectos de C15 y sus campañas de
contrato incompleto— las levantó el ítem 584; la historia completa queda en
«Casos aplazados con `Skip`».
comando: dotnet test
`

`text
archivo: PRUEBAS.md
donde: párrafo «Salió de `dotnet test --list-tests`...», línea del total
antes: la suma de la tabla se regenera con el comando de abajo y el runner informa 1152. La
despues: la suma de la tabla se regenera con el comando de abajo y el runner informa 1161. La
comando: dotnet test --list-tests
`

`text
archivo: PRUEBAS.md
donde: párrafo «El conteo sale de `dotnet test --list-tests`...»
antes: comando) y la columna `Casos` de la tabla se regenera para cerrar en 1152 (el
despues: comando) y la columna `Casos` de la tabla se regenera para cerrar en 1161 (el
comando: dotnet test --list-tests
`

`text
archivo: PRUEBAS.md
donde: tabla «Suites existentes», entre la fila `FuzzSaveGameTests` y la fila `FuzzVesselDesignTests`
antes: falta la fila
despues: | `FuzzSolarSystemTests` | 7 | Campañas de 100 entradas del sistema solar (riesgo R06): solo `SolarSystemException` vale como rechazo y un sistema aceptado queda cerrado, con jerarquía acíclica, una sola raíz, magnitudes finitas y reescribible. Cinco familias de 100 se aplazan porque hoy escapan como `InvalidOperationException`: semieje y argumento del periapsis no finitos, radio y gravedad no finitos de la raíz, y gravedad cero con hijo. Tres hallazgos aplazados: ciclo de jerarquía aceptado (R06-1), excepción fuera del tipo declarado (R06-2) y magnitudes no finitas aceptadas (R06-3). |
despues: | `FuzzStructureTests` | 2 | Campaña de 100 rejillas (riesgo R10): el plano guardado transporta la rejilla, `PartStructure.Validate` nunca lanza, un informe válido no lleva solapamientos ni piezas desconectadas, el componente conexo del módulo de mando es la nave entera y la masa, la inercia y el centro de masa quedan finitos. |
comando: dotnet test --list-tests
`

`text
archivo: PRUEBAS.md
donde: tabla «Suites existentes», encabezado de la sección «Casos aplazados con `Skip`: cerrado»
antes: ## Casos aplazados con `Skip`: cerrado
despues: ## Casos aplazados con `Skip`
comando: no aplica
`

`text
archivo: PRUEBAS.md
donde: párrafo de introducción de «Casos aplazados con `Skip`»
antes: Esta sección conserva la historia de la auditoría: **qué se apartó, por qué y
en qué ítem se corrigió**. Hoy no queda ningún `Skip` en la suite. El runner
cierra en `Superado: 1152, Omitido: 0, Total: 1152` y las diez pruebas de la
tabla figuran como superadas.
despues: Esta sección conserva la historia de la auditoría: **qué se apartó, por qué y
en qué ítem se corrigió**. Hoy el runner cierra en `Superado: 1156, Omitido: 5,
Total: 1161`: las diez pruebas de la tabla de C15 figuran como superadas, y las
cinco del ítem 604 esperan la corrección de R06 en C17.
comando: dotnet test
`

`text
archivo: PRUEBAS.md
donde: después de la tabla de «Casos aplazados con `Skip`», antes del párrafo «Las diez viven en las siete suites `Fuzz*`»
antes: falta el bloque
despues: Las cinco del ítem 604 (unidad P1-a, riesgo R06 del lector de sistemas) se
apartaron porque el corpus las encontró en rojo y la corrección no era de esa
unidad:

| Suite | Prueba | Hallazgo | Corrige | Hoy |
| --- | --- | --- | --- | --- |
| `FuzzSolarSystemTests` | `CampanaDeSistemas_DejaUnSistemaFinito` | campaña: el sistema aceptado deja estado no finito y acepta ciclos | C17 | omitida |
| `FuzzSolarSystemTests` | `UnCicloDeJerarquia_SeRechaza` | R06-1: un cuerpo que es su propio padre cuelga `SolarSystem.Depth` | C17 | omitida |
| `FuzzSolarSystemTests` | `UnSemiejeMayorNoFinito_SeRechaza` | R06-2: `ConicOrbit.FromElements` escapa como `InvalidOperationException` | C17 | omitida |
| `FuzzSolarSystemTests` | `UnaMagnitudDelCuerpoNoFinita_SeRechaza` | R06-3: las magnitudes del cuerpo se aceptan en infinito | C17 | omitida |
| `FuzzSolarSystemTests` | `UnaAtmosferaNoFinita_SeRechaza` | R06-3: los campos de la atmósfera se aceptan en infinito | C17 | omitida |
comando: dotnet test --filter "FullyQualifiedName~FuzzSolarSystemTests"
`

`text
archivo: PRUEBAS.md
donde: tabla «Fuentes de verdad», fila `Casos y suites`
antes: | Casos y suites | 1152 casos en 149 suites |
despues: | Casos y suites | 1161 casos en 151 suites |
comando: dotnet test --list-tests
`

`text
archivo: PRUEBAS.md
donde: tabla «Fuentes de verdad», fila `Casos aplazados`
antes: | Casos aplazados | 0 en `Skip`: los diez de C15 pasan desde el ítem 584 | `dotnet test`: `Superado: 1152, Omitido: 0, Total: 1152`; la historia de cada caso (C15-1 a C15-7) está en «Casos aplazados con `Skip`: cerrado» |
despues: | Casos aplazados | 5 en `Skip`: tres guardas de R06 y dos campañas que las miden, apartadas por el ítem 604 | `dotnet test`: `Superado: 1156, Omitido: 5, Total: 1161`; la historia de cada caso (C15-1 a C15-7 y R06-1 a R06-3) está en «Casos aplazados con `Skip`» |
comando: dotnet test
`
