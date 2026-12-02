# Huérfanos de la API pública de `src/Ors.Core`

Ítem 254. Mapa de símbolos públicos sin llamador fuera de `tests/`.
La tabla de «falta cableado» sigue siendo trabajo pendiente: cada fila con ese
veredicto es un ítem por cablear. La tabla de «reliquia» quedó resuelta en el
ítem 260 (borrada, documentada o sin cambio por archivo reservado); lo que sigue
abierto se lee en su columna «destino». El ítem 268 agregó el conteo **por
tipo**, que destapó cuatro símbolos que el conteo por nombre no podía ver; el
detalle está en «Tapados por nombre». El ítem 330 repitió el barrido por tipo
con los autotests en un cajón aparte: midió **37** huérfanos abiertos y **8**
filas que el documento no tenía; el detalle está en «Segunda pasada por tipo».
El ítem 354 lo repitió tras el refactor de mando: **0** huérfanos nuevos y **0**
copias muertas de los cinco métodos reemplazados; el detalle está en «Tercera
pasada por tipo».

## Método

1. Se listaron las **1264 declaraciones `public`** de `src/Ors.Core`
   (153 tipos + 1111 miembros: 488 métodos, 615 propiedades/campos, 8 operadores).
2. Para cada miembro se contaron las apariciones de su identificador en
   `src/`, `game/Scripts/`, `game/*.tscn` y `tools/*.ps1`, **descartando la
   línea de la definición**. Se descartaron comentarios (`//`, `///`) y el texto
   de las cadenas, conservando los huecos `{…}` de las cadenas interpoladas
   (sin eso, `MathUtil.Rad2Deg` aparecía como huérfano por un `$"…{Rad2Deg}…"`).
3. Comprobación por símbolo (la que se usó para cada fila):

`powershell
$n = 'Decrease'
Get-ChildItem -Recurse src,game\Scripts -Filter *.cs |
  Select-String "\b$n\b" |
  ForEach-Object { "$($_.Filename):$($_.LineNumber): $($_.Line.Trim)" }
`

4. Solo se revisaron miembros: los **tipos** no entran en la tabla, porque un
   tipo público sin uso en `game/` es normal en una biblioteca de reglas.

5. La columna de llamadas cuenta **solo código de producción** (`src/`, `game/`).
   Una utilidad que hoy únicamente usan las pruebas se anota `1 (sólo pruebas)`
   y **no se borra** mientras sea una primitiva pequeña y probada (`LerpAngle`,
   `SmoothStep`, `RoundToMultiple`): borrarla y volver a escribirla cuando la
   cámara o el HUD la necesiten no gana nada. Si el método **duplica** un camino
   que ya existe y funciona distinto, se borra (así se hizo con
   `ResolveSphereOfInfluence`, ítem 367).

## Falta cableado (11)

La pieza existe y el jugador no la recibe.

| símbolo | archivo:línea | llamadores fuera de pruebas | veredicto | motivo |
|---|---|---|---|---|
| `CanBuild` | `src/Ors.Core/Career/CareerRules.cs:252` | 1 (ítem 330) | cableado | Ya no es huérfano: `Editor.CareerLaunchRejection` (`Editor.cs:1700-1706`) lo llama y el botón de lanzar, la compra y el despegue lo consultan (`Editor.cs:820`, `:922`, `:1679`), así que un diseño cargado con piezas bloqueadas ya no despega. |
| `DeployedParachuteArea` | `src/Ors.Core/Parts/Vessel.cs:268` | 1 (ítem 261) | cableado | Ya no es huérfano: `ParachuteRules.EffectiveDeployedArea` lo llama y le aplica la fracción de fase. La duplicación se retiró en el 261. |
| `SetLanguage` | `src/Ors.Core/Text/Localization.cs:77` | 0 | falta cableado | La tabla inglesa existe (`Localization.cs:45`, 22 entradas) y ningún menú llama a `SetLanguage`: el juego no puede pasar a inglés. |
| `RevertTo` | `src/Ors.Core/Persistence/RevertStack.cs:133` | 1 (solo el autotest) | limite declarado | La pila guarda **una** foto y la reemplaza en cada lanzamiento: los cortes de 30 s y 180 s devuelven esa misma foto (`RevertStack.cs:142`), asi que una tecla atada al corte corto solo agrega una negativa. F4 revierte al lanzamiento y se despacha por tabla (`Main.ApplyRevertKey`); el limite esta en el manual (1.3). |
| `Decrease` | `src/Ors.Core/Physics/TimeWarpController.cs:69` | 1 (ítem 262) | cableado | `Main.ApplyTimeWarpKey` lo llama con la coma; el mixed test 10 lo ejerce (sube dos, baja uno). |
| `IsFlyable` | `src/Ors.Core/Parts/Vessel.cs:1576` | 1 (item 259) | cableado | El aviso del editor lo consulta: sin motor o sin combustible dice que no vuela (`Editor.cs:1163`, autotest `ReportFlyableNotice`). |
| `TransferBetweenTanks` | `src/Ors.Core/Parts/Vessel.cs:1186` | 1 (├¡tem 285) | cableado | La tecla `O` lo pide por `Main.PumpActiveStageUp` (`Main.cs`), que elige el tanque de la etapa activa con m├ís combustible y el de arriba con m├ís hueco: es la ├║nica forma de conservar el combustible de una etapa antes de separarla, porque el drenaje del motor ya toma de todos los tanques unidos y el trasvase acoplado (`U`) exige otra nave. El caso de escena `MIXEDTEST 5b` fija el movimiento, la masa y el centro de masa. |
| `TryTeleportToSurface` | `src/Ors.Core/World/Teleport.cs:33` | 1 | cableado | `F7` en vuelo (`Main.cs:650`, `TeleportToSurface` en `Main.cs:1899`) salta a la superficie del cuerpo actual en la longitud de la nave; sobre el mar ameriza. `--teleport-test` fija las tres ramas. |
| `DeltaVCapacity` | `src/Ors.Core/Parts/PartDefinition.cs:149` | 1 (ítem 277) | cableado | La ficha de pieza del editor lo muestra: `Editor.cs:1310` llama a `PartDeltaVText` (`Editor.cs:1341`), que pone `delta-v propio <n> m/s sin carga` o el motivo por el que no hay cifra. El autotest `--editor-test` lo fija con `ficha_deltav`. |
| `BodiesByDepth` | `src/Ors.Core/World/SolarSystem.cs:172` | 1 (ítem 330) | cableado | Ya no es huérfano: el mapa del sistema dibuja las órbitas y los cuerpos en ese orden (`WorldRenderer.cs:515`, `:539`), así que un hijo nunca se dibuja antes que su padre y los hermanos conservan el orden de declaración. |
| `RotationAt` | `src/Ors.Core/World/CelestialBody.cs:248` | 0 | falta cableado | El arrastre usa `RotationPeriod` a mano (`FlightSimulator.cs:1066`) y el renderer nunca aplica el ángulo de superficie: la superficie no gira aunque la atmósfera sí arrastre. |
| `FindContainingAncestor` | `src/Ors.Core/World/SolarSystem.cs:304` | 1 (ítem 278) | cableado | `SaveGameService.Load` lo llama después de restaurar el estado: si la esfera de influencia del sistema actual ya no contiene la nave que el archivo declara, sube al ancestro que sí la contiene y reexpresa posición y velocidad con `EnterSphereOfInfluence`. |

Los conteos de esta tabla y del `Recuento` son la foto del barrido de los ítems
254 y 268, así que no se tocan cuando una fila cambia de veredicto; el ítem 285
lo hizo con `TransferBetweenTanks` y deja dos cifras recalculadas sobre las 12
filas de la tabla: **6** con veredicto «cableado» (antes 5) y **5** con «falta
cableado» (antes 6). El ítem 330 cierra dos filas más (`CanBuild` y
`BodiesByDepth`) y deja la tabla en **9 cableado**, **2 falta cableado**
(`SetLanguage`, `RotationAt`) y **1 límite declarado** (`RevertTo`), siempre
sobre las mismas 12 filas.

## Reliquia (34)

Ítem 260. Las 34 filas quedaron resueltas por lote: **8 borradas**, **25
documentadas en el código** y **1 sin cambio** porque vive en un archivo que
otra unidad tiene tomado. Ningún borrado se deshizo: ninguno rompió `game/` ni
una prueba.

Grupos usados, y el destino que les corresponde:

- **(a) duplicado de otra API viva**: la API viva ya hace exactamente lo mismo.
  Se borra. Se comprobó antes que no tuviera ningún llamador, ni en pruebas.
- **(b) helper de un solo uso histórico**: quedó de una versión anterior y no
  hay llamador. Se borra.
- **(c) dato de catálogo sin lector todavía**: el valor es correcto y hace falta
  cuando se cablee la pantalla que lo muestra. Se queda, y el código declara en
  un `<remarks>` por qué y quién debe llamarlo.
- **(d) conveniencia usada sólo por las pruebas**: su llamador previsto son las
  pruebas. Se queda, y el código lo declara.

Evidencia de cierre: `dotnet build Ors.slnx` con 0 errores y
`Superado: 678, Con error: 0` en `Ors.Core.Tests`.

| símbolo | archivo:línea | llamadores fuera de pruebas | grupo | destino | motivo |
|---|---|---|---|---|---|
| `AccumulatedForce` | `src/Ors.Core/Physics/RigidBody2D.cs:109` | 0 | (d) | documentado | Sonda de diagnóstico con 15 usos en pruebas de fuerzas; un panel de depuración la mostraría. |
| `AccumulatedTorque` | `src/Ors.Core/Physics/RigidBody2D.cs:113` | 0 | (d) | documentado | Ídem, con 2 usos en pruebas de giro. |
| `ActiveBurn` | `src/Ors.Core/Physics/TransferAutopilot.cs` (eliminado) | 0 | (b) | borrado | Accesor de `_burn`; el HUD recibe el piloto por `WantsRealtime` y `WarpTargetTime`, que ya existen. |
| `CanWarpAtAltitude` | `src/Ors.Core/Physics/TimeWarpController.cs:154` | 0 | (d) | documentado | Regla de altura del timewarp; la fijan 3 usos en `PhysicsTests` y `FlightSimulator` debe llamarla al subir escalones, porque hoy sólo corta por atmósfera (`FlightSimulator.cs:321`). |
| `CircularizationDeltaV` | `src/Ors.Core/Orbital/ConicOrbit.cs` (eliminado) | 0 | (b) | borrado | Helper de planificación sin llamador; `ManoeuvreNode` ya cubre la cuenta de Δv. |
| `CircularVelocityAt` | `src/Ors.Core/World/CelestialBody.cs:212` | 0 | (c) | documentado | Consulta de catálogo que hoy sólo usan 5 lugares de prueba; el HUD orbital debe preferirla antes que `KeplerSolver.CircularVelocity`. |
| `CoveredEngines` | `src/Ors.Core/Parts/CoverageRules.cs:67` | 0 | (d) | documentado | El rechazo al encender ya lo cubre `WhyCovered` (`ActivationZone.cs:475`); la lista queda para el panel de la nave que muestre motores tapados. |
| `DropToPhysics` | `src/Ors.Core/Physics/FlightSimulator.cs` (eliminado) | 0 | (a) | borrado | Duplicaba la transición rieles→física que ya hacen `FlightSimulator.cs:329-336` y `:1199-1201`. |
| `EscapeVelocity` | `src/Ors.Core/Orbital/KeplerSolver.cs:47` | 0 | (c) | documentado | Magnitud de catálogo que hoy sólo usan 5 lugares de prueba; la pantalla de datos orbitales debe mostrarla. |
| `FuelRequired` | `src/Ors.Core/Orbital/ManoeuvreNode.cs:127` | 0 | (c) | documentado | El HUD de nodos muestra Δv y tiempo de quema, no combustible; la regla se queda para cuando lo muestre. |
| `GravityAtRadius` | `src/Ors.Core/World/CelestialBody.cs:193` | 0 | (c) | documentado | Dato de catálogo sin lector en juego; el HUD de vuelo debe mostrar la gravedad local con esta consulta. |
| `Has` | `src/Ors.Core/Text/Localization.cs:96` | 0 | (d) | documentado | Diagnóstico de tablas; hoy sólo lo llama `LocalizationTests`. |
| `HasOwnPosition` | `src/Ors.Core/Crew/CrewMember.cs:147` | 0 | (c) | documentado | El HUD resuelve el EVA con `CrewRoster.Outside` (`Hud.cs:231`); la consulta se queda para ese HUD. |
| `HasReactionControl` | `src/Ors.Core/Parts/Vessel.cs:920` | 0 | (d) | sin cambio | El rechazo de RCS ya informa su motivo (`Vessel.cs:899-900`); 4 usos en pruebas. No se tocó el archivo: otra unidad lo tiene tomado. |
| `HasWater` | `src/Ors.Core/World/CelestialBody.cs:144` | 0 | (c) | documentado | Derivado del catálogo; el renderer consulta `SeaLevel` directo (`WorldRenderer.cs:273`) y debe pasar a esta propiedad. |
| `IsApproximately` | `src/Ors.Core/Numerics/Vec2d.cs:77` | 0 | (d) | documentado | Helper de pruebas dentro del núcleo, con 9 usos; su doc ya lo declaraba. |
| `IsEscaping` | `src/Ors.Core/Orbital/ConicOrbit.cs:87` | 0 | (c) | documentado | Simétrica de `IsClosed`, que sí tiene consumidor; la pantalla de trayectoria debe marcarlo. |
| `IsFailed` | `src/Ors.Core/Challenges/ChallengeProgress.cs:144` | 0 | (c) | documentado | El juego lee `Challenge.Failed` (`Main.cs:1160`); la consulta al progreso guardado se queda para la pantalla de desafíos. |
| `IsFull` | `src/Ors.Core/Telemetry/TelemetryRecorder.cs:58` | 0 | (d) | documentado | El descarte de muestras es interno; el panel de telemetría debe avisar que se descarta lo viejo. |
| `IsRealtime` | `src/Ors.Core/Physics/TimeWarpController.cs` (eliminado) | 0 | (a) | borrado | Duplicaba `Index == 0`; el HUD ya muestra `Warp.Speed` (`Hud.Telemetry.cs:151`). |
| `IsSynchronized` | `src/Ors.Core/Physics/VesselFleet.cs:158` | 0 | (d) | documentado | La flota se sincroniza sola; la bandera la comprueba `DockingTests` y el HUD de flota debería avisar si se desincronizan. |
| `Latest` | `src/Ors.Core/Telemetry/TelemetryRecorder.cs:54` | 0 | (d) | documentado | El HUD usa las series `Peak*`/`Final*`; la muestra la consultan 4 lugares de prueba y el panel de telemetría la mostraría. |
| `LerpAngle` | `src/Ors.Core/Numerics/MathUtil.cs:62` | 0 | (d) | documentado | Utilidad fijada por `MathTests`; la cámara y el HUD la usarán cuando suavicen giros. |
| `MissingKeys` | `src/Ors.Core/Text/Localization.cs:100` | 0 | (d) | documentado | Diagnóstico de tablas; hoy sólo lo llama `LocalizationTests`. |
| `NormalAtAngle` | `src/Ors.Core/World/TerrainGenerator.cs:72` | 0 | (c) | documentado | Nadie pide la normal; el renderer dibuja sin normales y debe usarla al iluminar la superficie. |
| `One` | `src/Ors.Core/Numerics/Vec2d.cs` (eliminado) | 0 | (a) | borrado | Constante que duplicaba `new Vec2d(1, 1)`; `Zero`, `Up` y `Right` sí tienen uso. |
| `PathToRoot` | `src/Ors.Core/World/SolarSystem.cs:273` | 0 | (c) | documentado | Ruta a la raíz sin lector; el mapa del sistema debe usarla para dibujar la jerarquía. |
| `ResolveSphereOfInfluence` | `src/Ors.Core/World/SolarSystem.cs:150` | 1 (sólo `WorldTests.cs:75`) | (c) | **borrado** (ítem 367) | Sin llamador de producción: `FlightSimulator.cs:1251` resuelve la SOI con su propio camino y margen 0,999. Se borró el método y su prueba; la suite pasó de 752 a 751. |
| `RoundToMultiple` | `src/Ors.Core/Numerics/MathUtil.cs:67` | 1 (sólo pruebas) | (d) | se queda (utilidad) | Primitiva pequeña y probada; ver la regla 5 del método. |
| `SmoothStep` | `src/Ors.Core/Numerics/MathUtil.cs:75` | 0 | (d) | documentado | Utilidad fijada por `MathTests`; la cámara y el desvanecido de atmósfera la usarán. |
| `TargetAngle` | `src/Ors.Core/Physics/BurnAutopilot.cs` (eliminado) | 0 | (b) | borrado | Accesor de `_targetAngle`; el piloto aplica el ángulo adentro y nadie lo pide. |
| `WithPosition` | `src/Ors.Core/Orbital/ConicOrbit.cs` (eliminado) | 0 | (a) | borrado | Duplicaba el constructor `new OrbitalState(Time, position, Velocity)`. |
| `WithTime` | `src/Ors.Core/Orbital/ConicOrbit.cs` (eliminado) | 0 | (a) | borrado | Ídem con el tiempo; `WithVelocity` (`:26`) se queda porque `CapturePlanner` y `ManoeuvreNode` lo usan. |
| `IsCompleted` | `src/Ors.Core/Challenges/ChallengeProgress.cs:140` | 1 (ítem 330) | (c) | cableado | El barrido por nombre lo tapaba: `TutorialProgress.cs:132` llama a **su** `IsCompleted`. Desde el ítem 330 lo llama `ChallengeCatalog.Active` (`ChallengeCatalog.cs:68`) para no volver al primer desafío cuando el progreso guardado ya los tiene cumplidos. |

## Tapados por nombre (4)

Ítem 268. El barrido del 254 contaba apariciones del **identificador**, así que
un miembro nuestro figuraba como usado cuando otra clase declaraba el mismo
nombre. El conteo de este ítem es **por tipo**: se cuentan los accesos
`Tipo.Miembro` y los `.Miembro` con receptor atribuible, se descartan las
declaraciones homónimas de otras clases y sólo después se decide si queda algún
llamador.

Comando por símbolo, sensible a mayúsculas (sin `-CaseSensitive`,
`Select-String` cuenta también `down` en minúscula, que es la trampa):

`powershell
Get-ChildItem -Recurse src,game\Scripts,tests -Filter *.cs |
  Select-String -CaseSensitive "(?<![\w])Down(?![\w])" |
  ForEach-Object { "$($_.Filename):$($_.LineNumber): $($_.Line.Trim)" }
`

El cruce por tipo enfrentó los 1111 miembros con los 325 pares
`TipoAjeno.MiembroNuestro` observados en el corpus (207 archivos: `src/`,
`game/Scripts/`, `game/*.tscn`, `tests/`, `tools/*.ps1`). Ningún `TipoAjeno` es
un tipo de `Ors.Core` y el corpus no usa `using static`. Se aislaron ocho
miembros sin acceso propio ni uso interno, todos con receptor en mayúscula;
siete son uso real, porque el receptor es una propiedad
(`part.Definition.HasParachute`) o un tipo nuestro (`Default.BodiesByDepth`), y
el octavo es `PartLibrary.ByCategory`, con llamador sólo en pruebas.
`Vec2d.Down` y `Vec2d.Left` quedaron fuera de ese filtro porque su único sostén
es un enum ajeno y no tienen ningún acceso propio: son los dos borrados.

| símbolo | archivo:línea | colisión | apariciones del nombre | veredicto | motivo |
|---|---|---|---|---|---|
| `Vec2d.Down` | `src/Ors.Core/Numerics/Vec2d.cs:23` | `Key.Down` (`Main.cs:360`) | 2: `Vec2d.cs:23` (definición) y `Main.cs:360` (`Key.Down`) | borrado | Ningún llamador en `src/`, `game/` ni `tests/`: `Vec2d.Down` = 0 apariciones. `Vec2d.Up`, `Right`, `Zero` sí se usan, así que el enum `Key` era el único sostén del conteo. |
| `Vec2d.Left` | `src/Ors.Core/Numerics/Vec2d.cs:24` | `Key.Left` (`Main.cs:361`, `Main.cs:370`), `MouseButton.Left` (`Editor.cs:1332`, `Main.cs:470`), `HorizontalAlignment.Left` (`UpgradeShop.cs:232`) | 6: `Vec2d.cs:24` (definición) y cinco accesos ajenos | borrado | `Vec2d.Left` = 0 apariciones. Los cinco accesos son a tres tipos de Godot; ninguno es de `Ors.Core`. |
| `PartLibrary.ByCategory` | `src/Ors.Core/Parts/PartLibrary.cs:73` | `PartCatalog.ByCategory` (`Editor.cs:363`, `Editor.cs:793`, `GravityRingTests.cs:73`, `PartLibraryTests.cs:101`, `VesselTests.cs:293`) | el estático homónimo se lleva los cinco accesos; el de instancia sólo aparece en `PartLibraryTests.cs:102` (`PartCatalog.Default.ByCategory(...)`) | documentado | Llamador sólo en pruebas: la instancia se ejerce desde `PartLibraryTests`, no desde `game/`. Queda con `<remarks>` en el código. |
| `MathUtil.Tau` | `src/Ors.Core/Numerics/MathUtil.cs:8` | `System.Math.Tau` (25), `Mathf.Tau` (7) | 5 propias (`MathUtil.cs:31,34,38,47,48`), 0 externas | sin cambio | Tiene llamador real dentro de `src/`: `NormalizeAngle` y `PositiveAngle` lo usan. El barrido por nombre lo daba por usado por `System.Math.Tau`, que es otro símbolo; se queda porque su consumidor existe, no porque lo tape nadie. |

Contraste que el conteo por tipo deja ver: `Vec2d.Up` (21 accesos
calificados), `Vec2d.Right` (22) y `Vec2d.Zero` (275) no son huérfanos, y
`MathUtil.Clamp` tampoco pese a los 31 `Math.Clamp` del corpus.

Cierre del ítem: `dotnet build Ors.slnx` con **0 errores** y
`Superado: 678, Con error: 0` en `Ors.Core.Tests` después de los dos borrados y
del `<remarks>`.

## Segunda pasada por tipo (ítem 330)

Ítem 330. El barrido se repitió después de las unidades que cablearon
`FindContainingAncestor` (`SaveGame.cs:558`), `HasDryLiquidEngine`
(`Editor.cs:1408`), `ChallengeCatalog.Active` (`Main.cs:1258`) y
`ParachuteRules.EffectiveDeployedArea` (`FlightSimulator.cs:497`,
`Hud.Marks.cs:245`, `Hud.Telemetry.cs:423`): hacía falta que las filas viejas
dejaran de contar como abiertas cuando ya tienen llamador y que un miembro
nuevo sin llamador no quedara invisible.

### Corrección de método: los autotests no son juego

`game/Scripts/SelfTest*.cs` son los 10 archivos de autotest: viven en `game/`
pero los ejecuta `--*-test`, no el jugador. El 254 los contó como llamadores del
juego, y por eso `RevertTo` figuraba con «1 (solo el autotest)». El 330 los pone
en un cajón propio: un miembro cuyo único llamador está ahí queda huérfano,
igual que si estuviera en `tests/`.

### Cómo se contó

1. Se extrajeron las **1131 declaraciones `public`** de `src/Ors.Core`
   (1068 miembros después de descontar 63 constructores) con el tipo contenedor
   de cada una. Control de completitud: las líneas `public` que no declaran un
   tipo y que no entraron en la lista son **0**.
2. El corpus son **227 archivos** (`src/`, `game/Scripts/`, `game/*.tscn`,
   `tests/`, `tools/*.ps1`), 59.940 líneas: se descartan los comentarios y el
   texto de las cadenas, y se cuentan tokens con **comparador ordinal**. Sin
   eso, `Capacity` y `capacity` se suman en la misma clave y el huérfano
   desaparece; el barrido anterior a esta corrección perdía así tres filas.
3. Cada aparición se atribuye por receptor: `Tipo.Miembro` se descarta si `Tipo`
   no es de `Ors.Core`; `.Miembro` con receptor en mayúscula se revisó a mano.
4. Un miembro es huérfano si no tiene **ninguna** aparición fuera de su
   declaración en `src/` + `game/` (sin `SelfTest*.cs`).

Comando, por símbolo (sin `-CaseSensitive` el recuento no vale):

`powershell
$n = 'InRange'
Get-ChildItem -Recurse src,game\Scripts,tests -Filter *.cs |
  Select-String -CaseSensitive "(?<![\w])$n(?![\w])" |
  Where-Object { $_.Line.Trim -notmatch '^(//|\*)' } |
  ForEach-Object { "$($_.Filename):$($_.LineNumber): $($_.Line.Trim)" }
`

Cruce por receptor sobre los 1068 miembros: **12** miembros quedaron con todas
sus apariciones detrás de un receptor en mayúscula que no es nombre de tipo, y
los 12 son propiedades o tipos del proyecto (`.Warp.Reset`,
`.Telemetry.PeakSpeed`, `.Features.HasRing`, `.CurrentBody.IsInsideAtmosphere`,
`.Scaling.ApplyRadius`, `.SystemScaling.Unscaled`, `.Transfer.WaitTime`): ningún
homónimo ajeno sostiene un miembro nuestro. `PartLibrary.ByCategory` sigue
tapado por `PartCatalog.ByCategory` y su único llamador es
`PartCatalog.Default.ByCategory(...)` en `PartLibraryTests.cs:102`, donde el
receptor `Default` es del tipo `PartLibrary` (`PartCatalog.cs:47`): la fila del
268 queda confirmada.

### Huérfanos nuevos (8)

| símbolo | archivo:línea | llamadores fuera de pruebas | veredicto | motivo |
|---|---|---|---|---|
| `DockingCheck.InRange` | `src/Ors.Core/Physics/DockingRules.cs:23` | 0 (1 autotest) | borrar | Agrega las tres condiciones que `DockingRules.CanDock` (`DockingRules.cs:90`) ya resuelve con motivo, y el HUD ya informa cuál falla (`Hud.Marks.cs:134,139,144`). Su único llamador es `SelfTest.Hud.cs:1050`: se borra junto con esa consulta. |
| `FlightSimulator.SetOrbit` | `src/Ors.Core/Physics/FlightSimulator.cs:1307` | 0 (11 autotests) | documentar (d) | El camino del jugador entra por `Teleport.TryTeleportToOrbit` (`Teleport.cs:82`), que repite la cuenta sobre la longitud actual. `SetOrbit` es la herramienta con la que los autotests arman el escenario (`SelfTest.Flight.cs:78`, `SelfTest.World.cs:192`). |
| `SolarSystem.TerrainChunkCount` | `src/Ors.Core/World/SolarSystem.cs:214` | 0 (1 autotest) | documentar (d) | Diagnóstico de la caché de terreno: lo consulta `SelfTest.World.cs:362`. Ninguna vista cuenta tramos. |
| `TractionRules.WheelMass` | `src/Ors.Core/Parts/TractionRules.cs:83` | 0 (1 autotest) | sin cambio (d) | Ya está declarado en el código (`TractionRules.cs:79-81`): es el caso de referencia de la rueda sola y su llamador previsto son las pruebas, que lo consultan en `SelfTest.Hud.cs:502`. |
| `SampleVessel.TwoStage` | `src/Ors.Core/Parts/SampleVessel.cs:35` | 0 (32 en pruebas) | sin cambio (d) | El `<summary>` de la declaración ya dice que es el vehículo de referencia del banco de balance y de las pruebas del núcleo (`SampleVessel.cs:26-30`). |
| `TerrainChunk.Heights` | `src/Ors.Core/World/TerrainChunks.cs:54` | 0 (3 en pruebas) | documentar (c) | Lo usan la comparación de regeneración y la prueba de muestras (`TerrainCacheTests.cs:103,118`, `TerrainChunkTests.cs:50`); el renderer pide una altura suelta por `TerrainChunk.HeightAt`, que sí tiene llamador en `game/`. |
| `TerrainChunkCache.Capacity` | `src/Ors.Core/World/TerrainChunks.cs:267` | 0 (3 en pruebas) | documentar (d) | Sólo `TerrainCacheTests.cs:29,38,39` comparan contra la capacidad; un panel de depuración la mostraría. |
| `OrbitalState.SpecificEnergy` | `src/Ors.Core/Orbital/ConicOrbit.cs:32` | 0 (5 en pruebas) | documentar (c) | Energía específica de la órbita: la fijan `OrbitalTests.cs:124,131`, `OrbitalPropertyTests.cs:157-158` y `FlightPropertyTests.cs:196`; la pantalla de datos orbitales debe mostrarla en vez de recalcularla. |

El recuento agregado da **38** miembros con cero apariciones fuera de la
declaración; esta tabla trae los 8 que el documento no tenía, y los otros 30 son
las filas de «Reliquia» y de «Falta cableado» que siguen abiertas más los dos
falsos positivos ya conocidos (`Vec2d.GetHashCode`, `PartSave.LegacyFuel`).

Ninguno de los 8 tiene un camino del jugador que lo pida, así que ninguno se
cablea: el único borrado propuesto es `DockingCheck.InRange` y queda como ítem
para el padre, con su coste (mover `SelfTest.Hud.cs:1050` a las tres banderas).

`HudChallengeLine` no entra en la tabla: es `private static` de
`SelfTest.World.cs:1114`, no API de `Ors.Core`. Los cuatro miembros que la
tanda anterior agregó a `src/Ors.Core` sí tienen llamador y por eso no figuran:
`FindContainingAncestor` (`SaveGame.cs:558`), `HasDryLiquidEngine`
(`Editor.cs:1408`), `ChallengeCatalog.Active` (`Main.cs:1258`) y
`EffectiveDeployedArea` (`Hud.Marks.cs:245`).

### Filas viejas que ya tienen consumidor

| símbolo | llamador medido | veredicto anterior | veredicto en el 330 |
|---|---|---|---|
| `CareerRules.CanBuild` | `Editor.cs:1700-1706`, consumido en `Editor.cs:820`, `:922`, `:1679` | falta cableado | cableado |
| `SolarSystem.BodiesByDepth` | `WorldRenderer.cs:515`, `:539` | falta cableado | cableado |
| `ChallengeProgress.IsCompleted` | `ChallengeCatalog.cs:68` | reliquia (c) documentado | cableado |

Siguen abiertas, con el mismo veredicto, medidas en el 354:
`Localization.SetLanguage` (`Localization.cs:93`, 10 usos en pruebas y 2 en
`SelfTest.Pause.cs`, ninguno en el juego) y `CelestialBody.RotationAt`
(`CelestialBody.cs:261`, 11 usos en pruebas, ninguno en `game/`).

## Tercera pasada por tipo (ítem 354)

Ítem 354. El refactor de mando pasó cinco métodos privados de `Main.cs` a tablas
`Apply*Key` con su `Handle*Outcome`. Esta pasada comprueba dos cosas: que no
quedaran copias muertas de los métodos reemplazados y que el barrido por tipo no
tenga huérfanos nuevos.

### Métodos reemplazados: cero copias muertas

Comando (no devuelve ninguna línea de `.cs`; las once apariciones que quedan de
los nombres viejos están en seis documentos —`TODO.md:481,487`,
`AUDITORIA-CABLEADO-JUEGO-2.md:31,242,243,271`, `AUDITORIA-CABLEADO.md:32`,
`JUGABILIDAD.md:94,203`, `PLAN.md:352` y `PROGRESO.md:166`—, todas como
historia, ninguna como código):

`powershell
Get-ChildItem -Recurse -File -Include *.cs |
  Select-String 'SpawnModule|PumpToNextStage|AbortLaunch|TransferFromDocked|\bCycleFleet\b' -CaseSensitive
`

| método reemplazado | apariciones en `.cs` | dónde vive ahora | llamador medido |
|---|---|---|---|
| `SpawnModule` | 0 | `ApplyProbeKey` (`Main.cs:2106`); arma el módulo en `:2130-2143` | despacho en `Main.cs:633`; autotest `SelfTest.Flight.cs:1643,1648` |
| `CycleFleet` | 0 | `CycleFleetToNext` (`Main.cs:2266`) | `ApplyFleetKey` (`Main.cs:2051`) y `SelfTest.Fleet.cs:65,113-115` |
| `PumpToNextStage` | 0 | `PumpActiveStageUp` (`Main.cs:2312`) | `ApplyPumpKey` (`Main.cs:2084`) y `SelfTest.Flight.cs:794-888` |
| `AbortLaunch` | 0 | `ApplyAbortKey` (`Main.cs:1994`); llama `sim.Abort` en `:2010` | despacho en `Main.cs:605`; autotest `SelfTest.Flight.cs:1495,1506,1508` |
| `TransferFromDocked` | 0 | `ApplyDockedTransferKey` (`Main.cs:2157`); llama `DockedTransfer.TryTransfer` en `:2187` | despacho en `Main.cs:639`; autotest `SelfTest.Flight.cs:1672,1676,1688,1742` |

Ninguno quedó huérfano y ninguno dejó cuerpo duplicado: cada camino del núcleo
(`sim.Abort`, `DockedTransfer.TryTransfer`, `Vessel.TransferBetweenTanks`,
`fleet.Add`) aparece una sola vez en `Main.cs` (`:2010`, `:2187`, `:2344`,
`:2138`).

### Las tablas y sus auxiliares

Las quince tablas `Apply*Key` se despachan una vez cada una desde
`_UnhandledInput` (`Main.cs:490-646`) y tienen entre 2 y 6 usos de autotest; las
diez `Handle*Outcome` también se despachan una vez cada una y no tienen llamador
en autotests porque son `private`: la prueba ejerce la tabla, no el aplicador.
`HandleSaveOutcome` se reusa además desde `RunSaveKey` (`Main.cs:2886`). Pares
medidos (declaración → despacho):

`text
ApplyTimeWarpKey 1482->513   ApplyRevertKey 1526->522     ApplySaveKey 1578->532
ApplyPauseKey    1668->490   ApplyTargetKey 1699->551     ApplyManoeuvreKey 1751->557
ApplyTransferKey 1801->569   ApplyEvaKey 1852->582        ApplySeparateKey 1938->596
ApplyLaunchKey   1963->611   ApplyAbortKey 1994->605      ApplyFleetKey 2028->616
ApplyPumpKey     2068->622   ApplyProbeKey 2106->633      ApplyDockedTransferKey 2157->639
HandleAbortOutcome 742->607  HandleManoeuvreOutcome 938->565   HandleTransferOutcome 982->578
HandleEvaOutcome 1011->584   HandleFleetOutcome 2356->618     HandleProbeOutcome 2375->635
HandleDockedTransferOutcome 2391->646   HandlePumpOutcome 2410->624
HandleTargetOutcome 2515->553   HandleSaveOutcome 2899->542,2886
`

`SelfTest.Flight.cs` ejerce trece de las quince tablas (incluida `ApplyPauseKey`
en `:1174-1176`); las dos restantes las ejercen `SelfTest.Save.cs`
(`ApplySaveKey`, `:221-321`) y `SelfTest.Revert.cs` (`ApplyRevertKey`,
`:142-150`). Ninguna tabla quedó sin prueba.

### Recuento del barrido por tipo

Método: índice de tokens con comparador ordinal, comentarios y literales de
cadena descartados (huecos de interpolación conservados), sin `SelfTest*.cs` en
el cajón de juego. Corpus: **226 archivos** (220 `.cs` + 6 `.ps1`), **62.641
líneas**, **8.236 identificadores distintos** y **126.187 apariciones**. Las 3
escenas `game/Scenes/*.tscn` (21 líneas) se revisaron aparte con el mismo criterio
y no contienen ningún candidato ni ninguna tabla. De `src/Ors.Core` se revisaron
**1.116** declaraciones `public`/`internal`, que dejan **1.051 miembros** con
nombre en la misma línea (se descartaron tipos, constructores y los `override` de
`ToString`/`Equals`/`GetHashCode`).

Comando por símbolo:

`powershell
$n = 'Capacity'
Get-ChildItem -Recurse src,game\Scripts,tests -Filter *.cs |
  Select-String -CaseSensitive "(?<![\w])$n(?![\w])" |
  Where-Object { $_.Line.Trim -notmatch '^(//|\*)' } |
  ForEach-Object { "$($_.Filename):$($_.LineNumber): $($_.Line.Trim)" }
`

Resultado: **36** candidatos con cero apariciones fuera de su declaración en
`src/` + `game/`, y son exactamente las filas que el documento ya tenía abiertas:
**25** documentadas del 260, **7** nuevas del 330 (`SpecificEnergy`, `TwoStage`,
`WheelMass`, `SetOrbit`, `TerrainChunkCount`, `Heights`,
`TerrainChunkCache.Capacity`), las **3** de «Falta cableado»/«límite declarado»
(`SetLanguage`, `RotationAt`, `RevertTo`) y el falso positivo `LegacyFuel`.
**Ninguna fila nueva.**

| concepto | cantidad |
|---|---|
| candidatos con 0 apariciones fuera de la declaración en el 354 | 36 |
| falsos positivos dentro de esos 36 | 1 (`PartSave.LegacyFuel`) |
| huérfanos por tipo en el 354 | 35 |
| tapados por nombre que siguen | 1 (`PartLibrary.ByCategory`) |
| **huérfanos abiertos en el 354** | **36** |
| huérfanos nuevos del 354 | 0 |
| copias muertas del refactor | 0 |

La diferencia con los 37 del 330 es un solo borrado: `DockingCheck.InRange` ya no
existe (`DockingRules.cs:91` declara `CanDock` y ninguna línea de `game/Scripts`
nombra `InRange`).

No hay código muerto nuevo que proponer: los 35 huérfanos por tipo tienen al menos
un llamador en `tests/` o en `SelfTest*.cs`, y el único con cero apariciones en
todas partes es `PartSave.LegacyFuel` (`SaveGame.cs:47`), que el deserializador de
JSON llena por `[JsonPropertyName("Fuel")]` y sigue siendo falso positivo. Por eso
esta pasada no deja ítem de borrado.

### Colisiones comprobadas a mano

- `Vec2d.Down` y `Vec2d.Left` siguen borrados: `Vec2d.cs` no contiene `Down` ni
  `Left`. El único `Down` del corpus es `Key.Down` en `Main.cs:365`.
- `capacity` en minúscula no declara ningún miembro nuestro: son locales de
  `ActivationZone.cs:643`, `BoosterRules.cs:53,168`, `Vessel.cs:1227` y el
  parámetro de `SaveGame.cs:322`. El miembro es `TerrainChunkCache.Capacity`
  (`TerrainChunks.cs:267`), con 3 usos en `TerrainCacheTests.cs:29,38,39`.
- `PartCatalog.ByCategory` (`PartCatalog.cs:54`) sigue tapando
  `PartLibrary.ByCategory` (`PartLibrary.cs:73`, con `<remarks>` en `:72`): el
  único acceso de instancia es `PartCatalog.Default.ByCategory(...)` en
  `PartLibraryTests.cs:102`; los otros cinco son al estático.

### Miembros de `game/Scripts` que devolvieron las tablas

- `NodePlan`: **0 apariciones** en todo el corpus (`*.cs` y `*.md`): el símbolo no
  existe. Lo que las tablas devuelven es `BurnAutopilot?`
  (`ApplyManoeuvreKey`, `Main.cs:1751`) y `TransferPlan?`
  (`TransferPlanner.cs:12`), no un `NodePlan`.
- `SpinSwitch`: es un enum (`ArtificialGravity.cs:380`), no un miembro; lo
  devuelve `ArtificialGravity.Toggle` (`:268`) y lo consume
  `ActivationZone.cs:537,542`. Tiene 0 apariciones en `game/` porque la escena
  llama `ActivationZones.TryActivate`; no es huérfano.
- `PlanetFeatures.Create`: la sobrecarga con sistema (`PlanetFeatures.cs:185`)
  tiene llamador de juego (`WorldRenderer.cs:66`); la sobrecarga sin argumentos
  (`:157`) sólo la llaman 5 lugares de prueba
  (`PlanetFeaturesTests.cs:22,37,58,78,127`). Es grupo (d), y el conteo por
  nombre no puede separar sobrecargas.

## Falsos positivos descartados (11)

| símbolo | archivo:línea | llamadores fuera de pruebas | veredicto | motivo |
|---|---|---|---|---|
| `operator + - * / == !=` (8 sobrecargas) | `src/Ors.Core/Numerics/Vec2d.cs:24-32` | — | no es huérfano | Se invocan como sintaxis, no como nombre (`bodyFirst.Velocity - bodySecond.Velocity`, `DockingRules.cs:74`). `Select-String` no ve el token del operador. |
| `GetHashCode` | `src/Ors.Core/Numerics/Vec2d.cs:82` | 0 | no es huérfano | `override` que llama el runtime al usar el tipo en diccionarios y conjuntos. |
| `LegacyFuel` | `src/Ors.Core/Persistence/SaveGame.cs:47` | 0 | no es huérfano | Propiedad de sólo escritura con `[JsonPropertyName("Fuel")]` (`:46`): la llena el deserializador de JSON, no el código. |
| `ChallengeProgress.IsCompleted` | `src/Ors.Core/Challenges/ChallengeProgress.cs:140` | 0 | veredicto: reliquia, cableado en el 330 | Ya contado arriba; se repite acá porque el conteo automático lo dio por usado. Desde el 330 lo llama `ChallengeCatalog.Active` (`ChallengeCatalog.cs:68`). |

No se encontró ningún otro nombre construido por cadena ni consumido por
reflexión: los únicos enlaces por nombre del proyecto son `JsonPropertyName`
(arriba) y las escenas de Godot, y ningún huérfano aparece en `game/*.tscn`.

## Cadenas muertas observadas

- `CanWarpAtAltitude` → `TimewarpRadiusAscend` / `TimewarpRadiusDescend`
  (`CelestialBody.cs:180,186`): la regla de altura de timewarp está completa y
  aislada; la guarda real es la atmósfera. Queda documentada en el grupo (d) y la
  cadena sigue muerta hasta que `FlightSimulator` la llame al subir escalones.
- `BodiesByDepth` y `PathToRoot` comparten la jerarquía de `SolarSystem`.
  `PathToRoot` quedó documentado en el grupo (c); `BodiesByDepth` dejó de ser
  eslabón muerto en el ítem 330, porque `WorldRenderer.cs:515,539` lo llama.
- `CircularVelocityAt` → `KeplerSolver.CircularVelocity`: envoltorio de una capa,
  documentado en el grupo (c) porque sólo lo usan las pruebas.

## Recuento

| concepto | cantidad |
|---|---|
| declaraciones `public` en `src/Ors.Core` | 1264 |
| tipos públicos (fuera del alcance de la tabla) | 153 |
| miembros públicos revisados | 1111 |
| candidatos con 0 apariciones fuera de la definición | 55 |
| falsos positivos dentro de esos 55 | 10 |
| huérfanos del barrido | 45 |
| huérfanos que el barrido por nombre no ve (colisión) | 4 |
| **huérfanos totales** | **49** |
| **falta cableado** | **11** |
| **reliquia** | **34** |
| **tapados por nombre (ítem 268)** | **3** |
| borrados en el 260 (grupos a y b) | 8 |
| documentados en el 260 (grupos c y d) | 25 |
| sin cambio en el 260 por archivo reservado | 1 |
| borrados en el 268 (tapados) | 2 |
| documentados en el 268 (tapado con llamador sólo en pruebas) | 1 |
| pares de colisión de nombre revisados en el 268 | 325 |
| símbolos tapados con consumidor real (sin cambio) | 1 |
| huérfanos que siguen abiertos (medido en el 330) | 37 |
| declaraciones `public` recontadas en el 330 | 1131 (1068 miembros + 63 constructores) |
| archivos del corpus del 330 | 227 |
| identificadores distintos en el corpus del 330 (ordinal) | 8413 |
| miembros con 0 apariciones fuera de la declaración en el 330 | 38 |
| falsos positivos dentro de esos 38 | 2 (`GetHashCode`, `LegacyFuel`) |
| huérfanos por tipo en el 330 (38 − 2 + 1 tapado) | 37 |
| falta cableado abierto en el 330 | 2 |
| huérfanos nuevos del 330 | 8 |
| filas viejas que ganaron consumidor en el 330 | 3 |
| archivos del corpus del 354 | 226 (220 `.cs` + 6 `.ps1`) |
| escenas verificadas aparte en el 354 | 3 (`game/Scenes/*.tscn`, 21 líneas, 0 apariciones) |
| líneas del corpus del 354 | 62.641 |
| identificadores distintos en el corpus del 354 (ordinal) | 8.236 |
| apariciones de identificador en el corpus del 354 | 126.187 |
| declaraciones `public`/`internal` revisadas en el 354 | 1.116 |
| miembros revisados en el 354 | 1.051 |
| candidatos con 0 apariciones fuera de la declaración en el 354 | 36 |
| falsos positivos dentro de esos 36 | 1 (`LegacyFuel`) |
| huérfanos por tipo en el 354 (36 − 1) | 35 |
| huérfanos abiertos en el 354 (35 + 1 tapado) | 36 |
| huérfanos nuevos del 354 | 0 |
| copias muertas detectadas en el 354 | 0 |

## Límites del método

- El conteo es **por nombre, no por tipo**: un miembro puede parecer usado
  porque otra clase declara un miembro homónimo. El 260 detectó un caso
  (`ChallengeProgress.IsCompleted`) y revisó a mano los nombres cortos
  (≤6 caracteres) con pocas apariciones. El ítem 268 cerró el límite con un
  cruce por tipo sobre los 1111 miembros y los 325 pares de colisión: aparecieron
  **tres** huérfanos más (`Vec2d.Down`, `Vec2d.Left`, `PartLibrary.ByCategory`) y
  un caso sin cambio (`MathUtil.Tau`). El detalle está en «Tapados por nombre»;
  el conteo por tipo es el que se corre ahora cuando un nombre corto muestra
  pocas apariciones.
- Una cadena muerta donde A llama a B y nadie llama a A deja a B fuera de la
  tabla: sólo se listan los eslabones sin ningún llamador.
- Los operadores y los `override` no son medibles con `Select-String`; se
  verificaron por lectura.
- Los **autotests cuentan como pruebas, no como juego** desde el 330:
  `game/Scripts/SelfTest*.cs` (10 archivos) ejecuta `--*-test`, así que un
  miembro cuyo único llamador vive ahí queda huérfano. El 254 los contó como
  `game/`, y por eso cinco filas (`RevertTo` y cuatro más) figuraban con
  llamador.
- La cuenta de nombres tiene que ser **ordinal**: un `Hashtable` de PowerShell
  compara sin distinguir mayúsculas y suma `capacity` con `Capacity`. El barrido
  sin ese cuidado había perdido `TerrainChunk.Heights`,
  `TerrainChunkCache.Capacity` y `OrbitalState.SpecificEnergy`. El mismo
  `Hashtable` esconde sus propias propiedades: si el corpus tiene el token
  `Count`, `$indice.Count` devuelve la lista de apariciones de ese token y no la
  cantidad de claves; hay que contar con `GetEnumerator`.
- El conteo no separa **sobrecargas**: `PlanetFeatures.Create` sin argumentos
  queda fuera de la tabla porque la sobrecarga con `SolarSystem` sí tiene
  llamador de juego (`WorldRenderer.cs:66`). Se midió a mano.
- El 354 contó `public` **e** `internal`, así que su cifra de declaraciones
  (1.116) no es comparable fila a fila con las 1.131 públicas del 330: aquel
  incluyó constructores y declaraciones repartidas en varias líneas; este sólo
  cuenta las que tienen el nombre en la misma línea.
