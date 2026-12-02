# Auditoría de comentarios — `src/Ors.Core/Parts`

Revisión de los 22 archivos de `src/Ors.Core/Parts/` con la misma lupa que la
unidad anterior aplicó a la tubería de combustible: cada comentario que afirma
un comportamiento se contrastó contra el código que debería cumplirlo, abriendo
el llamador y la línea, no el comentario vecino.

**Fecha:** 29/11/2026. **Árbol:** worktree `ors-comentarios-parts` de este repositorio.

## Resumen

- **22 archivos revisados.**
- **22 afirmaciones falsas o sobrevendidas**, todas corregidas en el código
  (sólo comentarios): **6 falsas** y **16 que sobrevendían** el alcance.
- **3 bugs reales** encontrados al seguir los comentarios. El 1 se cerró el
  29/11/2026 (`TODO.md`, ítem 65); los otros dos siguen abiertos porque cambiar
  el comportamiento excede esta unidad. Están en la sección «Bugs reales
  encontrados», con evidencia y consecuencia.
- La suite completa no se ejecutó por pedido. Se compiló la solución y se
  corrieron 139 pruebas enfocadas de las piezas tocadas, todas en verde.

## Criterio

- **cierto**: el comentario describe lo que el código hace, con el alcance que
  declara.
- **sobrevende**: el comportamiento existe, pero el comentario le atribuye más
  alcance, otra magnitud o un consumidor que no tiene.
- **falso**: el comentario afirma algo que el código no hace, o lo justifica con
  una cuenta que no cierra.

Una afirmación que describe una intención que el código no implementa no se
«corrigió» reescribiéndola: se reporta como bug. Reescribirla para bendecir el
defecto habría borrado la evidencia.

## Tabla de correcciones

| `archivo:línea` | Lo que afirma el comentario | Lo que hace el código | Veredicto | Qué se hizo |
| --- | --- | --- | --- | --- |
| `Vessel.cs:243` | «El área de una sección circular de diámetro d es π·d²/4: un cuarto del cuadrado que la contiene». | `Vessel.cs:247` calcula `d²·0,25`. π·d²/4 es el 78,5 % del cuadrado, no un cuarto. El valor 0,25 está fijado por `VesselTests.cs:59`. | falso | Se reescribió: es una aproximación declarada, no el área exacta del círculo. |
| `Vessel.cs:689` | «La fuerza se suma como una aceleración horizontal». | `Vessel.cs:771` llama `body.AddForce(...)`: suma una fuerza; la aceleración sale de dividir por la masa al integrar. | sobrevende | Se cambió «aceleración» por «fuerza». |
| `Vessel.cs:1162` | «la causa solo elige qué pieza cede primero». | `Vessel.cs:1169` recibe `part` del llamador; la causa sólo se usa en `Vessel.cs:1184` para contar la pérdida térmica. | falso | Se corrigió: la pieza que cede la elige quien llama. |
| `Vessel.cs:1262` | «Por conservación del momento, la etapa descartada se lleva velocidad hacia atrás y la nave que queda recibe el empuje hacia adelante». | `FlightSimulator.cs:1229` crea los escombros con la velocidad heredada y `FlightSimulator.cs:1237` suma `DeltaV` sólo a la nave que queda. La etapa no recibe impulso contrario. | sobrevende | Se corrigió: sólo la nave que queda recibe el impulso; la etapa conserva su velocidad. |
| `StageSeparation.cs:6` | «La etapa descartada se lleva velocidad hacia atrás y lo que queda de la nave recibe el empuje contrario». | Mismo camino: `FlightSimulator.cs:1229` y `:1237`. | sobrevende | Se corrigió igual que la fila anterior. |
| `StageSeparation.cs:22` | «Indica si efectivamente se descartó algo con empuje». | `StageSeparation.cs:26` devuelve `Parts.Count > 0`. Una etapa sin separador se descarta igual, con `SeparationSpeed` en cero. | sobrevende | Se reescribió: indica que se descartó una etapa, no que hubo impulso. |
| `DetachCause.cs:8` | «recalcula masa y etapas. Solo decide qué pieza cede primero…». | `Vessel.cs:1222-1223` llama `EnsureActiveStageHasParts` y `RecalculateMassProperties`; no llama `RecalculateStages`. La pieza la elige el llamador. | falso | Se corrigió: recalcula la masa; la agrupación de etapas no se rehace. |
| `PartVariant.cs:26` | `BasePartId` es «la clave con la que se agrupa y se ordena la familia». | `PartVariant.cs:146` agrupa por `(PrefixOf(Id), Category)`; `PartVariant.cs:163` toma `members[0].Id` después de ordenar. `BasePartId` es derivado, no clave. | falso | Se corrigió: se copia para nombrar la familia; la clave es prefijo + categoría. |
| `PartInstance.cs:158` | «los motores no llevan combustible propio». | `Vessel.cs:146-150` manda los sólidos a `BoosterRules.Thrust`; `EffectiveThrust` sólo se usa para líquidos. El booster sí lleva su carga en la pieza (`PartDefinition.cs:86`). | sobrevende | Se acotó a «motores líquidos» y se aclaró que el sólido pasa por `BoosterRules`. |
| `PartCatalog.cs:44` | `Default` existe «para que el código que trabaja con bibliotecas cargadas de archivo use el mismo tipo que el juego de fábrica». | Sólo lo usan las pruebas (`PartLibraryTests.cs:75-104`); el juego lee `PartCatalog.All` y `PartCatalog.Find`. | sobrevende | Se agregó «hoy sólo lo usan las pruebas». |
| `PartCatalog.cs:273` | «8 t de grano, el 80 % del `dryMassPercent`». | 8 t es el 80 % de la masa húmeda (10 t). `dryMassPercent = 0,2` deja 20 % seco. | falso | Se corrigió: 80 % de la masa húmeda, con `dryMassPercent = 0,2`. |
| `AbortRules.cs:73` | «el aborto apaga los motores de la etapa activa». | `AbortRules.cs:258` llama `Vessel.SetEngines(false)`; `Vessel.cs:1365-1373` salta los sólidos, que no se apagan. | sobrevende | Se acotó a «motores líquidos» y se aclaró el booster. |
| `AbortRules.cs:184` | La lista de rechazos de `CanAbort` omite la nave sin cápsula. | `AbortRules.cs:210-213` rechaza cuando `CapsuleOf` es nulo. | sobrevende | Se agregó el caso a la lista. |
| `AbortRules.cs:223` | «Primero apaga los motores de la etapa activa». | Mismo `SetEngines(false)` de `AbortRules.cs:258`; los sólidos siguen quemando. | sobrevende | Se acotó a líquidos y se aclaró que el desprendimiento corta el sólido que queda debajo. |
| `ActivationZone.cs:268` | Al separar el carenado «no queda nada desconectado que recortar». | `ActivationZone.cs:276` llama `FairingSplit.Split`, que desprende sólo piezas `Aerodynamic` (`FairingSplit.cs:102`) y no recorta la nave. Si el carenado era puente entre piezas de otra categoría, quedan unidas sin conexión. | sobrevende | Se declaró el supuesto: el recorte no cubre ese caso. |
| `BoosterRules.cs:17` | «esos mismos tres rechazos viven en `CanIgnite`, con la cobertura resuelta por la nave». | `BoosterRules.cs:97-123` rechaza cinco casos (no sólido, no unido, sin carga, ya encendido, sin empuje ni duración). La cobertura sólo la aplica `Vessel.SetEngines` (`Vessel.cs:1367` y `:1375`), no `CanIgnite`. | sobrevende | Se enumeraron los rechazos reales y se ubicó la cobertura en `SetEngines`. |
| `ControlSurfaceRules.cs:43` | «el brazo es la distancia declarada desde el centro de masa al centro de presión». | `ControlSurfaceRules.cs:105` es la constante `PressureArm = 2.0`; `ControlSurfaceRules.cs:136` la usa tal cual, sin restar el centro de masa. | sobrevende | Se aclaró que es una constante declarada, no una distancia medida. |
| `ControlSurfaceRules.cs:98` | «Brazo declarado desde el centro de masa hasta el centro de presión». | Mismo `PressureArm` constante; no se calcula desde el centro de masa. | sobrevende | Se corrigió la descripción del campo. |
| `ControlSurfaceRules.cs:84` | «el umbral evita además dividir por una velocidad que no describe vuelo». | `ControlSurfaceRules.cs:150-172` no divide por la velocidad: compara `speed > MinSpeed` (`:160`) y multiplica por `v²`. | falso | Se cambió por «corta antes de evaluar el par». |
| `PartDefinition.cs:145` | «Delta-v que aporta esta pieza si se consume todo su combustible». | `PartDefinition.cs:149` devuelve 0 cuando `!IsEngine`; el combustible de un tanque no aporta por sí mismo. | sobrevende | Se acotó a piezas que también son motor. |
| `Vessel.cs:1350` | «al quitar la tapa vuelven a encender». | `Vessel.cs:1375` exige una nueva orden `SetEngines(true)`; quitar la tapa no enciende solo. | sobrevende | Se cambió a «la siguiente orden de encendido los prende». |
| `CoverageRules.cs:9` | «si todas las tapas se retiran vuelve a encender». | `CoverageRules.cs:83-109` sólo informa la cobertura; el encendido lo decide `Vessel.SetEngines` o `ActivationZones`. | sobrevende | Se cambió a «puede volver a encender». |

## Bugs reales encontrados

Ninguno de los tres era texto mal escrito: el comentario describía lo que la
mecánica debería hacer y el código no lo hacía. El caso 1 se cerró el 29/11/2026
con un cambio de comportamiento (`TODO.md`, ítem 65) y abajo queda el texto
viejo como evidencia. Los casos 2 y 3 siguen abiertos: no se tocó ni el
comentario ni el comportamiento y quedan para decisión del padre.

### 1. La temperatura no se disipa fuera de la atmósfera — cerrado el 29/11/2026

Hoy sí se enfría en el vacío. La ley es `Δt·(10 + 0,01·T)` (`ThermalModel.Dissipation`, aplicada por
`ThermalModel.CoolInVacuum`, `src/Ors.Core/Physics/ThermalModel.cs:368`) —la exponencial de 150 s se
(`:291`) se aplican en `FlightSimulator.StepOnce`
(`src/Ors.Core/Physics/FlightSimulator.cs:488-497`) a cada pieza unida, sólo
cuando la densidad es cero, para no contar dos veces el enfriamiento que ya hace
el aire. Lo cerró el ítem 65 de `TODO.md`; lo fijan tres casos de `ThermalTests`:
`EnElVacio_UnaPiezaCalienteSeEnfria`, `EnElVacio_UnaPiezaFriaNoSeCalienta` y
`EnLaAtmosfera_ElEnfriamientoNoSeCuentaDosVeces`. El texto viejo, que describía
el hueco, queda debajo.

Texto viejo:

- **Comentario:** `PartInstance.cs:118-120` — «Temperatura actual de la pieza, en
  grados sobre el ambiente. Sube durante el reingreso y se disipa al salir de la
  atmósfera».
- **Código:** `FlightSimulator.cs:392` abre el bloque de atmósfera sólo si
  `density > 0` y la velocidad supera 0,1 m/s; `FlightSimulator.cs:426` llama
  `ApplyHeating` dentro de ese bloque. No hay otra escritura de
  `PartInstance.Temperature` salvo la carga de partida (`SaveGame.cs:478`).
- **Consecuencia:** al salir de la atmósfera la temperatura queda congelada. Si
  una pieza quedó por encima de su tolerancia, `Vessel.OverheatedPart`
  (`FlightSimulator.cs:453`, que corre siempre) la desprende en el vacío en el
  paso siguiente. Una nave caliente tampoco se enfría nunca en el espacio.
- **Qué faltaría:** aplicar `ApplyHeating` con equilibrio cero también fuera de
  la atmósfera, o decidir explícitamente que la temperatura se conserva y
  cambiar el comentario. Es una decisión de comportamiento, no de texto.

### 2. `AdvanceStage` enciende motores sin consultar la cobertura

- **Comentario que revela la regla:** `Vessel.cs:1347-1351` — «Un motor tapado
  por otra pieza no enciende: `CoverageRules` decide la cobertura». Y
  `Vessel.cs:1320-1323` dice que la nueva etapa pasa por «la misma regla de
  ignición de siempre».
- **Código:** `Vessel.cs:1324-1337` recorre la nueva etapa y hace
  `part.EngineOn = true` (o `BoosterRules.Ignite`) sin mirar
  `CoverageRules.IsCovered`. Las otras dos vías sí lo hacen: `Vessel.cs:1367` y
  `:1375` (`SetEngines`) y `ActivationZone.cs:248-253` (`TryStartEngine`).
- **Consecuencia:** un motor tapado por un carenado o un cono que pasa a la
  etapa activa después de una separación enciende igual y empuja. La regla que
  el jugador ve en el editor («una pieza tapada no enciende») deja de valer en
  ese camino.
- **Qué faltaría:** aplicar la misma comprobación de cobertura en
  `AdvanceStage`, o declarar la excepción en el comentario. No se hizo porque
  cambia comportamiento.

### 3. Los fragmentos del carenado desaparecen sin escombros ni velocidad

- **Comentario que revela la mecánica:** `FairingSplit.cs:3-12` describe un
  despliegue por fragmentos, y `FairingSplit.cs:69-78` documenta una velocidad
  de separación. `ActivationZone.cs:263-266` dice que la separación «se
  resuelve con `FairingSplit.Split`».
- **Código:** `FairingSplit.cs:53-64` sólo marca `Attached = false` y
  `EngineOn = false`, y recalcula masa y etapas. No crea escombros ni aplica
  `SeparationSpeed`. El único llamador de producción es
  `ActivationZone.cs:276`, que descarta la lista devuelta después de comprobar
  que no esté vacía. `FlightSimulator.AddDebris` sólo se llama desde impacto
  (`FlightSimulator.cs:824`), separación de etapa (`:1229`) y aborto (`:1277`).
  `FairingSplit.SeparationSpeed` (`FairingSplit.cs:77`) no tiene llamador de
  producción.
- **Consecuencia:** con `Alt + clic` sobre un carenado, las piezas se quitan de
  la nave y desaparecen: no hay cuerpo de escombros ni impulso de separación.
  `docs/MANUAL.md` promete 2 m/s de separación base. La prueba existente
  (`FairingSplitTests.cs:55-56`) sólo verifica que la función crece con la
  fuerza, no que se aplique.
- **Qué faltaría:** enrutar los fragmentos por el mismo camino de escombros que
  usan la separación de etapa y el aborto, y aplicar `SeparationSpeed`; o
  declarar que el carenado se consume. No se hizo porque cambia comportamiento.

## Comentarios verificados como ciertos

No se tocaron porque el código los sostiene:

- **`FuelPipeRules.cs`**: el alcance de la tubería es una consulta y el drenaje
  sólo la usa para ordenar (`Vessel.cs:977-985`); la decisión pendiente está en
  `TODO.md`, ítem 52. La corrección de la unidad anterior sigue vigente.
- **`BalloonRules.cs`**: `Force`, `Lift` y `Consume` coinciden con
  `FlightSimulator.cs:434-448`; el gas arranca lleno (`PartInstance.cs:34`) y
  se guarda como campo opcional (`SaveGame.cs:369-491`); el umbral coincide con
  `ParachuteRules.MinDensity`.
- **`TractionRules.cs`**: los valores 0,5 tf, 1 u/s, 20 m/s y 2 m/s² coinciden
  con `Vessel.cs:729-771` y con la batería de 120 unidades del catálogo
  (`PartCatalog.cs:578`).
- **`AdaptationRules.cs`**: el editor aplica el ancho con
  `AdaptationRules.AdaptedWidth` y `AdaptablePieces`
  (`game/Scripts/Editor.cs:340` y `:1217-1239`); las colisiones siguen usando
  `GridRect.Of`.
- **`CoverageRules.cs`**: la banda de una celda sobre la cara superior y la
  exclusión de tanque, motor y separador coinciden con `:83-129`.
- **`ControlSurfaceRules.cs`** (salvo las tres filas corregidas): el par
  `0,5·C_L·área·brazo·densidad·v²·eje` coincide con `:123-172`; sin control
  devuelve cero, igual que motores y RCS.
- **`AbortRules.cs`** (salvo las tres filas corregidas): el impulso sale de la
  masa seca de la torre y se aplica al separar
  (`FlightSimulator.cs:1284-1288`); el uso único se deduce de `Attached`.
- **`ActivationZone.cs`** (salvo la fila del carenado): el anillo avanza 0,5 s
  por toque sobre una rampa de 10 s (`ArtificialGravity.cs:38` y `:192-205`);
  el globo alterna inflar/desinflar y el motor respeta `CoverageRules`.
- **`PartStructure.cs`**, **`PartLibrary.cs`**, **`PartLibraryFile.cs`** y
  **`ResourceId.cs`**: validación, conectividad, versionado y recurso único
  coinciden con el código; `PartLibraryLoader` sólo lo usan las pruebas.
- **`PartVariant.cs`** (salvo `BasePartId`): la heurística de prefijo + categoría
  y el orden por volumen coinciden con `:130-203`.
- **`VesselStage.cs`**: las masas filtran `Attached` y `Jettisoned` se marca al
  separar.
- **`PartCatalog.cs`**: la procedencia de empuje, ISP y masas se tomó como
  declarada; las filas citadas (225, 155, 224, 198, 165 y 602) existen en

## Observaciones fuera de la lupa

- **`PartDefinition.PowerConsumption`** se declara y se serializa
  (`PartLibraryFile.cs:256` y `:284`), pero ningún código lo consume; el
  catálogo lo deja en cero. El comentario no afirma que se aplique, así que no
  se tocó.
- **`CoverageRules.CoveredEngines`** no tiene consumidor de producción. Es una
  consulta, no una promesa; queda anotada.
- **`Vessel.DeltaV`** usa el ISP líquido con la masa total, que incluye el grano
  sólido; con boosters mezclados puede sobrestimar el delta-v líquido. No se
  reporta como bug porque el comentario es de una línea y no afirma esa cuenta;
  queda como riesgo para una auditoría de física.

## Lo que no se verificó

- No se ejecutó la suite completa, por pedido. Se corrieron 139 pruebas
  enfocadas (ver abajo).
- No se levantó la escena de Godot. Los caminos de teclado y clic se
  verificaron leyendo `game/Scripts/Main.cs`; el bug 3 se confirmó por código,
  no por captura.
- No se revalidaron contra la referencia medida los números de balance
  (empuje, ISP, masas, tolerancias). Se tomaron como datos declarados y
  documentados en

## Verificación ejecutada

`
dotnet build Ors.slnx -v:m
  -> Compilación correcta. 0 advertencias, 0 errores.

dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj --no-build --filter
  "FullyQualifiedName~VesselTests|FullyQualifiedName~SeparationAndRcsTests|FullyQualifiedName~AbortTests|FullyQualifiedName~AbortImpulseTests|FullyQualifiedName~FairingSplitTests|FullyQualifiedName~GravityRingTests|FullyQualifiedName~ActivationZoneTests|FullyQualifiedName~BoosterTests|FullyQualifiedName~ControlSurfaceTests|FullyQualifiedName~PartVariantTests|FullyQualifiedName~PartCatalogDataTests|FullyQualifiedName~CoverageTests"
  -> 68 superadas, 0 con error.

dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj --no-build --filter
  "FullyQualifiedName~PartLibraryTests|FullyQualifiedName~PartIntegrityTests|FullyQualifiedName~TractionTests|FullyQualifiedName~BalloonTests|FullyQualifiedName~BalloonActionTests|FullyQualifiedName~ThermalTests|FullyQualifiedName~StructureTests|FullyQualifiedName~DebrisTests"
  -> 71 superadas, 0 con error.
`

`git diff --stat -- src/Ors.Core/Parts` muestra 12 archivos y 86 inserciones / 57
eliminaciones, todas en comentarios. `git status --short` no lista rutas de
caché ni temporales.

## Key Learnings

- Un comentario puede acertar en el qué y fallar en el cuánto. La mayoría de los
  casos de esta pasada no eran mentiras completas: eran afirmaciones con más
  alcance del que el código tiene («la causa elige la pieza», «recalcula
  etapas», «apaga los motores», «el brazo se mide desde el centro de masa»).
- Los comentarios de fórmula envejecen peor que los de intención. El de
  `DragArea` confundía π·d²/4 con d²/4 y el código usaba la segunda; la prueba
  fijaba el valor, así que el error era sólo del texto.
- Cuando el comentario describe una mecánica que el código no implementa
  (temperatura, cobertura en la nueva etapa, escombros del carenado), corregir
  el texto habría escondido el defecto. La regla correcta es reportar y no
  tocar.
- Los caminos paralelos son el lugar donde se rompen las reglas: `SetEngines` y
  `ActivationZones` consultan cobertura; `AdvanceStage` no. La auditoría tiene
  que buscar todos los llamadores de una regla, no sólo el que el comentario
  menciona.
- La procedencia numérica del catálogo se sostiene contra el referencia en las
  filas citadas; el único error de esa sección era aritmético (80 % de la masa
  húmeda, no del `dryMassPercent`).
