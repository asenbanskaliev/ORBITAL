# PRUEBAS.md — Estrategia de pruebas

## Principio

Se prueba la **regla física o de dominio**, no el código. Una prueba debe fallar
si alguien cambia el comportamiento observable, y debe seguir pasando si alguien
refactoriza sin cambiar el comportamiento.

Por eso el núcleo no depende de Godot: la física se verifica con `dotnet test`
en milisegundos, sin abrir una ventana.

## Cómo ejecutar

`powershell
dotnet test                                              # toda la suite
dotnet test --filter "FullyQualifiedName~FlightTests"    # una suite
dotnet test --filter "FullyQualifiedName~Ascenso"        # los casos cuyo nombre contiene el texto
`

Total contado con el runner el 2/12/2026:

`
Total: 1213 casos en 172 suites
`

y la línea final de esa misma corrida, que es la que dice cuántos quedan sin
ejecutar:

`
Correctas! - Con error:     0, Superado:  1213, Omitido:     0, Total:  1213
`

Las **0 omitidas** son la cifra que importa aquí: no queda ninguna prueba en
`Skip`, así que `1213/1213` es hoy literalmente cierto. Las diez que estuvieron
apartadas —los siete defectos de C15 y sus campañas de contrato incompleto— las
levantó el ítem 584; su historia queda en «Casos aplazados con `Skip`».

Salió de `dotnet test --list-tests`, filtrando las líneas de caso y agrupando
por la clase del nombre completo, con el comando de «Suites existentes». La
tabla de esa sección suma lo mismo, y eso también se comprueba con un comando:
la suma de la tabla se regenera con el comando de abajo y el runner informa 1213. La
línea final de una ejecución completa de `dotnet test` (`Superado`/`Total`) es
la que hay que volver a mirar antes de creerle al número; la duración cambia en
cada ejecución, el total no. El filtro por texto es una coincidencia de nombre,
no un caso único: `~Ascenso` hoy trae cuatro pruebas
(`dotnet test --list-tests --filter "FullyQualifiedName~Ascenso"` da 4).

## Criterios de escritura

1. Nombre en español y descriptivo de la regla: `Arrastre_CreceConElCuadradoDeLaVelocidad`.
2. Siempre una tolerancia explícita en comparaciones de punto flotante.
3. Valores esperados calculados a mano o con la fórmula analítica, nunca copiados
   de la salida del propio código.
4. Los casos límite se prueban: velocidad nula, densidad nula, excentricidad 0,
   excentricidad casi 1, combustible agotado, raíz del sistema.
5. Las naves de prueba se construyen con `TestVessels`, para que un cambio de
   balance del catálogo se ajuste en un solo lugar.

## Suites existentes

Esta tabla se genera desde el runner, no se escribe a mano. Para regenerarla,
desde la raíz del repositorio:

`powershell
$t = dotnet test --list-tests | Select-String '^\s{4}Ors\.Core\.Tests\.'
$t | ForEach-Object { ($_.Line.Trim -split '\.')[3] } | Group-Object | Sort-Object Name |
  ForEach-Object { '{0}: {1}' -f $_.Name, $_.Count }
"Total: $($t.Count) casos en $((($t | ForEach-Object { ($_.Line.Trim -split '\.')[3] }) | Sort-Object -Unique).Count) suites"
`

La agrupación es por la parte del nombre completo anterior al método, así que da
una fila por clase de prueba. Un `[Theory]` cuenta un caso por fila de datos, que
es lo mismo que cuenta `dotnet test` al final.

La suma no se afirma de palabra: se calcula sobre la propia tabla. Desde la raíz
del repositorio:

`powershell
$filas = Get-Content PRUEBAS.md | Select-String '^\| `\w+Tests` \| (\d+) \|'
"Filas: $($filas.Count)  Suma: $(($filas | ForEach-Object { [int]$_.Matches[0].Groups[1].Value } | Measure-Object -Sum).Sum)"
`, que es el mismo total que
informa el runner. Si la suma no da eso, la tabla quedó a medias.

 El conteo sale de
`dotnet test --list-tests` agrupando por la clase del nombre completo (el primer
comando) y la columna `Casos` de la tabla se regenera para cerrar en 1213 (el
segundo comando), sin suites repetidas ni ausentes. Si la tabla y `--list-tests`
discrepan, se regenera la tabla, no se corrige el número a mano.

| Suite | Casos | Qué verifica |
| --- | ---: | --- |
| `AbortImpulseTests` | 4 | Impulso de escape del LES: el aborto entrega a la cápsula un Δv hacia afuera del eje de la nave y la etapa abandonada conserva su velocidad; el impulso escala con la masa (mismo momento, menos velocidad si pesa más), sin torre no hay impulso ni escombros y el escape no enciende ni suma empuje de motor. |
| `AbortTests` | 6 | Aborto de lanzamiento: sin torre de escape o sin control se rechaza con motivo y sin tocar la nave, con la torre desprende la cápsula y apaga los motores de la etapa, el segundo intento no separa nada y desde el simulador lo desprendido pasa a escombros con la cápsula como nave. |
| `ActivationZoneTests` | 3 | Zonas activables por pieza: qué piezas ofrecen una y que activarla dispara su acción, mientras una pieza sin acción no tiene zona ni cambia de estado. |
| `AdaptationTests` | 4 | Ancho adaptado de las piezas estructurales y aerodinámicas al vecino de arriba, recortado al rango de 0,5 a 2 veces el ancho propio; motores, tanques y mando no adaptan y conservan su ancho. |
| `ArtificialGravityTests` | 5 | Gravedad artificial por rotación: la velocidad angular da la gravedad pedida en el borde del anillo, fuera del radio no hay aceleración, sin energía no se gira, la rampa llega al objetivo y sin pedido de freno la rampa directa conserva el giro. |
| `BalanceMarginTests` | 2 | Margen del balance de masas: la pila mínima de la carrera, volada con el piloto de ascenso del núcleo, cruza el desafío de los 10 km con el margen vigilado de 11 174 m ± 150 m (el despegue devuelve a la nave la velocidad de la superficie del cuerpo, así que el apogeo sobre el terreno sube de 19 449 a 21 174 m y la pérdida del costeo baja de 5 551 a 3 826 m, medidos 3 825,7), derivado de las constantes del balance; el delta-v por etapa del bietapa de referencia supera con la holgura exigida lo que cuesta la órbita en la Tierra, la pila mínima no alcanza para órbita y con una sola etapa la suma por etapa coincide con `Vessel.DeltaV`. |
| `BalloonActionTests` | 4 | Acción del globo desde su zona: en el vacío el inflado se rechaza con su motivo y no toca la reserva, en el aire la zona infla y desinfla con el nombre de cada acción sin gastar gas, y un globo agotado no se vuelve a inflar. |
| `BalloonSaveTests` | 3 | Gas del globo en el guardado: la reserva a medio gastar vuelve con lo que le quedaba, un globo agotado no revive al cargar y una partida escrita sin el campo `GasRemaining` abre con el globo lleno. |
| `BalloonTests` | 4 | Sustentación del globo: sin atmósfera no empuja ni gasta gas, con densidad el empuje supera el peso y hace ascender la nave gastando la reserva, agotado el gas deja de sustentar y la nave cae, y el globo no altera la flotabilidad ni el empuje de Arquímedes en el agua. |
| `BandaParabolicaTests` | 5 | Banda parabolica: una excentricidad a cuatro ulps de 1 no propaga NaN (se rechaza en `TryCreate`), la parabola exacta tambien se rechaza, el escape justo afuera de la banda sigue siendo valido, una orbita cerrada de referencia (e = 0,2) se sigue creando con apoapsis y periapsis finitos y el piso de la banda rechaza justo por debajo y acepta justo por encima. |
| `BaseActionTests` | 4 | Acción de vuelo de la base: la zona del módulo de base ofrece «Anclar base» y desaparece si la pieza está dañada o desprendida, activarla ancla la nave y la zona pasa a «Soltar base», sin módulo de mando se rechaza con el motivo exacto y soltar deja la nave libre y la zona vuelve a ofrecer anclar. |
| `BaseAnchorTests` | 4 | Anclaje de una base: una nave en vuelo, una en el agua y una sin módulo de base unido e intacto se rechazan con su motivo exacto, una nave apoyada sin módulo de mando se rechaza igual, y una nave apoyada en suelo seco con módulo de base y mando se ancla, conserva la bandera en su copia y se puede soltar. |
| `BasePartTests` | 2 | Pieza de base en el catálogo y en la carrera: `base_core_2x2` es una Utility de 2×2 con 1,8 t y 118 créditos que se compra con los fondos iniciales, y la pieza colocada encima de un motor lo deja tapado y sin empuje (comportamiento fijado a propósito). |
| `BaseRepairTests` | 6 | Reparación por servicio de una base: con la base anclada y energía, 10 s de servicio suben 0,2 la integridad de la pieza dañada (0,4 → 0,6) y cuestan 2 unidades de batería; sin energía no repara, una nave intacta no consume batería y una pieza desprendida no se repara; `DosPiezasDanadas_SeReparaPrimeroLaMasDanada` gasta el presupuesto en la más dañada (el tanque pasa de 0,8 a 1,0 mientras `probe_core` se queda en 0,95) y `DosPiezasConLaMismaIntegridad_SeReparaLaDelIdMenor` desempata por `Id` cuando las dos tienen 0,7 (sube a 1,0 la del `Id` menor y la otra no se toca). |
| `BaseRepairZoneTests` | 3 | Zona de reparación de base: con una visitante a 3 m que tiene una pieza unida dañada, la zona del módulo ofrece «Reparar desde base» y con la misma visitante sana vuelve a ofrecer el reabastecimiento; activarla sube la integridad (0,4 → 0,6) y gasta 2 unidades de batería (120 → 118) sin desanclar la base ni mover a la visitante, y sin energía se rechaza con «la base no tiene energía» sin tocar nada; con la visitante sana y el tanque vacío la zona ofrece «Reabastecer desde base» y activarla la llena hasta su capacidad. |
| `BaseSaveTests` | 4 | Anclaje en el guardado: una nave anclada escribe `IsAnchored` como campo aditivo de la versión 2 y vuelve anclada y en modo apoyo, una nave suelta no escribe el campo, una partida escrita sin él abre sin anclar y una flota conserva el anclaje de cada nave por separado; `UnaNaveAnclada_ConservaElAnguloAlGuardarYCargar` exige además que la actitud de la base se conserve al guardar y cargar: la nave se ancla con 0,375 rad, un ángulo distinto de cero para que perder la actitud se note, y el ángulo cargado coincide con tolerancia 1e-6. |
| `BaseServeTests` | 12 | Servicio por cercanía de una base: sin anclar la base no da servicio, anclada y a 3 m reabastece al cliente conservando la masa total, fuera de alcance (6 m contra 5 m) no mueve combustible, `ConElTanqueCasiLleno_ElReabastecimientoSeRecortaAlHueco` mueve sólo el hueco que queda en el destino (se piden 1,0 t y entran 0,1 t, el tanque queda lleno y la base conserva lo no transferido), la zona del módulo ofrece «Reabastecer desde base» con una visitante atendible por `CanServe` y vuelve a ofrecer «Soltar base» cuando la visitante está fuera de alcance o en otro cuerpo, el visitante en otro cuerpo o en vuelo se rechaza y sin combustible en la base no se mueve nada. |
| `BoosterTests` | 6 | Booster sólido: apagado no empuja ni consume carga, encendido da su empuje completo sin importar el acelerador, no hay forma de apagarlo, al agotarse corta para siempre y no vuelve a encender; la pieza sobrevive la ida y vuelta del archivo y una sin duración se rechaza. |
| `BuoyancyTests` | 4 | Flotabilidad por volumen sumergido: una nave menos densa que el mar flota, una más densa se hunde, sin agua no hay empuje y amerizar ya no congela la nave en el contacto. |
| `BurnAutopilotTests` | 9 | Ejecución de maniobras: llega al Δv pedido, la órbita resultante coincide con la planificada, no quema antes del nodo ni desalineada, aborta sin combustible y el consumo sigue a Tsiolkovsky sin depender de la aceleración temporal. |
| `CampaignC02Tests` | 2 | Campaña C-02 (riesgo R13): el período medido sobre el integrador coincide con la tercera ley `T = 2π·√(a³/μ)` en dos mitades, con el paso que elige la regla `k` y con el tope `FlightSimulator.MaxPhysicsStep`; la muestra son tres cuerpos (Luna, Marte y Tierra) por tres excentricidades con el periapsis mínimo, y la mitad del tope pide tramos de veinte pasos para que el error de período crezca diez veces si el tope sube a 0,5 s. |
| `CampaignC03Tests` | 1 | Campaña C-03 (riesgo R04): vis-viva, periapsis y período de las 39 órbitas del catálogo en `t = 0` y `t = k·T/5`, con las 27 de excentricidad nula contrastadas además contra la invariante circular (`r = a` y `|v| = √(μ/a)`); el oráculo sale de la tabla congelada y lo medido es `ConicOrbit.StateAt`, así que no compara el catálogo consigo mismo. |
| `CampaignC04Tests` | 1 | Campaña C-04 (riesgo R03): el momento angular específico de las 39 órbitas vale `h = √(μ·a·(1−e²))` en ocho instantes por vuelta y con el signo del sentido de giro, con `r × v` del estado propagado contra la ley y sin leer `SemiLatusRectum` ni la masa del cuerpo. |
| `CampaignC05Tests` | 1 | Campaña C-05 (riesgo R02): en las 12 órbitas excéntricas del catálogo la anomalía media deducida del estado avanza a `n = √(μ/a³)` y la ecuación de Kepler se cumple por residuo, con `cos E` y `sin E` tomados de `r` y de `r·v` y no del solver; las 27 circulares quedan fuera porque la deducción divide por la excentricidad. |
| `CampaignC06Tests` | 1 | Campaña C-06: 400 pasos de 0,05 s de caída libre con `a = 1,42 m/s²` coinciden con la forma cerrada del Euler semiimplícito y se desvían de la solución continua exactamente `(a/2)·T·dt = 0,71 m`, el signo que separa el esquema implícito del explícito por 1,42 m. |
| `CampaignC07Tests` | 1 | Campaña C-07: el delta-v medido de `TestVessels.SingleStage` coincide con Tsiolkovsky dentro del error propio del rectángulo izquierdo (2,5e-3) y la escala del empuje, el gasto másico y el tiempo de agotamiento son los de la ley escritos con los literales del catálogo, no leídos del código. |
| `CampaignC09Tests` | 1 | Campaña C-09 (riesgo R05): en el borde exacto de la atmósfera no hay densidad ni arrastre (cero bit a bit), un paso desde el borde deja la velocidad en `v + g·dt` sin componente de arrastre y un metro por debajo la pérdida es la de la ley de densidad, 3000 veces menor que si el borde dejara pasar la densidad de la superficie. |
| `CampaignC10Tests` | 1 | Campaña C-10: el anillo de gravedad sigue el perfil lineal `a(d) = g·d/r` —la gravedad pedida en el borde, la mitad a medio radio, cero en el eje y fuera del anillo— medido desde un centro que no es el origen, y la rampa de 2 s llega al objetivo pasando por la mitad a 1 s; el giro se mide con el `AngularVelocity` que muestra el HUD. |
| `CampaignC11Tests` | 1 | Campaña C-11: el trasvase entre naves acopladas mueve el mínimo de pedido, disponible y hueco, conserva la masa total de las dos, rechaza sin mutar ningún observable y elige el tanque de menor `GridY` con hueco, que es la regla de selección que la conservación sola no distingue. |
| `CampaignC12Tests` | 1 | Campaña C-12 (riesgos R07 y R41): el momento de inercia de cada placa del fixture coincide con `m·(w² + h²)/12` por la ruta de la nave (`Vessel.Inertia`) y por la del escombro que deja `SeparateStage` (`Debris.Body.Inertia`), así que las dos copias dan el mismo número y la tabla del catálogo se evalúa con sus literales. |
| `CampaignC15Tests` | 1 | Campaña C-15 (riesgo R01): la normalización angular conserva el ángulo hasta 1e9 rad —seno y coseno del reducido contra los de la referencia a 1e-7, circunferencia unitaria a 4e-15— y declara el rango real `[0, τ)`, con `AngleDifference` antisimétrica bit a bit salvo en el corte `±π`; el oráculo es `System.Math` sobre el ángulo original. |
| `CampaignC16Tests` | 1 | Campaña C-16 (riesgo R16): el cruce de una esfera de influencia no se saltea con warp máximo en ninguna de las dos direcciones, sobre un fixture de tres cuerpos sin atmósferas cuyas esferas salen de la fórmula de la tarjeta, con el cuerpo central cambiado y el estado absoluto continuo. |
| `CampaignC17Tests` | 1 | Campaña C-17 (riesgo R22): la foto de reversión vuelve idéntica byte a byte tras revertir al lanzamiento —con ángulo, índice de warp, temperatura e integridad distintos de fábrica— y sobrevive a una segunda reversión; la tolerancia es cero porque la igualdad es de cadenas y el rojo nombra la primera línea que difiere. |
| `CampaignC18Tests` | 1 | Campaña C-18 (riesgo R42): los veinte valores por defecto que `PartLibraryLoader` replica con `??` coinciden campo por campo con los de `PartDefinition` por la igualdad de `record`, y un archivo al que le falta un solo campo recibe el de fábrica del tipo; la pieza mínima omite los veinte a la vez. |
| `CapturePlannerTests` | 9 | Captura alrededor de un cuerpo: la aproximación directa impacta, el apuntado sube el periapsis al radio pedido con no más de 1000 m/s y la circularización cierra la órbita en el periapsis. |
| `CareerEconomyGuardTests` | 5 | Guardas de la economía de la carrera: un premio que no es positivo y finito se rechaza sin tocar el estado, una pieza sin identificador se rechaza con su propio motivo, un desbloqueo repetido en el archivo se lee una sola vez, la pieza de una mejora se reconoce sin distinguir mayúsculas y una mejora con los fondos justos se ofrece y se compra. |
| `CareerTests` | 11 | Carrera y economía: comprar sin fondos, dos veces o una pieza bloqueada se rechaza sin cambiar nada, y con fondos descuenta, desbloquea y sobrevive al guardado. |
| `CatalogoAlVueloTests` | 4 | El campo del catalogo llega al vuelo, no solo al literal: empuje (hawk y titan), ISP (hawk y kolibri), masa seca (cohete y sonda) y capacidad de tanque (1x2 y 2x4). Cada caso usa **dos piezas de valor distinto**, que es lo que delata una constante en la fisica |
| `ChallengeTests` | 10 | Desafíos por pasos: un paso no se cumple sin los anteriores, la destrucción lo cierra como fallido, el catálogo tiene tres desafíos con pasos evaluables, el progreso se guarda y se carga, y el desafío que toca jugar es el primero del catálogo que no está cumplido (con los tres cumplidos queda el último, y uno fallido se vuelve a proponer). |
| `ClavesUsadasEnElJuegoTests` | 2 | Claves que usa la capa de juego, cruzadas contra la tabla sin abrir Godot: toda clave con forma de clave que aparece en `game/Scripts/*.cs` existe en las dos tablas y se traduce, con un piso de doscientas para que el extractor no pase en verde sin haber leído nada; y la derivación del motivo del aborto tiene un solo dueño. |
| `ControlSurfaceTests` | 9 | Superficie de control: con densidad y eje de giro la aleta genera par en el sentido pedido y sin densidad, en reposo o con el eje en cero no gira; el eje negativo invierte el giro y la aleta no altera el empuje de los motores. |
| `ControlTorqueTests` | 10 | Par de las piezas de control: sin RCS, cardán ni aletas el pedido de giro igual cambia la velocidad angular, el par de la pieza no depende del motor ni del combustible, sin pieza de mando o sin control el eje no gira la nave, con el eje en cero el par es cero, sólo las piezas equivalentes del catálogo declaran par, la autoridad se suma por pieza unida, el par del paso es la autoridad por el tiempo y el de la pieza se suma al del RCS y al de la aleta. |
| `CoRotationTests` | 5 | Co-rotación con una sola cuenta: la velocidad del suelo en el ecuador de la Tierra vale 45,8105295417 m/s (el literal de siempre), un cuerpo sin rotación da cero exacto, la velocidad relativa al aire es la del cuerpo rígido menos la co-rotación, una nave que acompaña el suelo no siente aire lateral, y el paracaídas mide el borde de 250 m/s contra ese mismo aire. |
| `CoverageTests` | 6 | Cobertura de piezas: una pieza encima tapa al motor y le impide encender, quitar la tapa lo vuelve a habilitar y al cambiar de etapa el motor tapado de la etapa nueva no enciende mientras el descubierto sí. |
| `CrewControlTests` | 4 | Control tripulado: una sonda vuela sola, una cápsula vacía no tiene control, con un tripulante lo recupera y sin control el motor no empuja. |
| `CrewEvaTests` | 10 | Tripulación y EVA: se sale sólo con la nave apoyada, el tripulante no atraviesa el suelo, vuelve sólo cerca de la escotilla y sin oxígeno se pierde; la tripulación viaja con el guardado: el tripulante que estaba en EVA vuelve afuera, en su punto, con el oxígeno y la mochila que le quedaban, y una partida escrita sin el bloque carga con el roster vacío. |
| `DebrisTests` | 7 | Escombros con cuerpo propio: separar una etapa los crea, se alejan, caen bajo la gravedad, arrancan con la velocidad del punto y en rieles quedan congelados, con tope para los más viejos. |
| `DifficultyHeatTests` | 4 | Dificultad del calor: dos dificultades calientan en la proporción del preset, el ajuste del jugador se multiplica con el preset, en Normal el ajuste del jugador llega solo y una dificultad fuera del enum cae en Normal sin romper el vuelo. |
| `DifficultyParachuteTests` | 7 | Dificultad del paracaídas: dos dificultades cambian el descenso terminal en la proporción del preset, el ajuste del jugador se multiplica con el preset y en Normal llega solo, un ajuste fuera de rango se recorta, una dificultad fuera del enum cae en Normal sin romper el vuelo, el archivo guarda el ajuste crudo y la composición se hace al leer, y el factor de la atmósfera se multiplica sin reemplazarse. |
| `DifficultyTests` | 4 | Presets de dificultad: Normal es neutro, Realista aplica los multiplicadores de ISP y masa de la referencia, aplicar un preset no altera el catálogo y todo multiplicador es positivo y finito. |
| `DockedTransferTests` | 7 | Transferencia entre naves acopladas: mueve combustible conservando la masa de las dos juntas y se rechaza sin atraque, sin espacio o contra sí misma; la forma directa mueve lo pedido sin superar la capacidad del destino y recalcula la masa de las dos naves. |
| `DockingTests` | 16 | Flota, atraque y fusión: la flota mantiene las naves sincronizadas y propaga la aceleración temporal, el atraque exige puertos, poca velocidad relativa y ejes alineados, y fusionar suma masa con estructura válida. |
| `DragModelTests` | 4 | Velocidad terminal del arrastre: con el paracaídas abierto la terminal que informa `DragModel` aplica el multiplicador de la atmósfera y coincide con la que da integrar el descenso; el descenso con 4 t y una campana de 6 m² es 5,6 m/s, la cifra de la referencia (la curva 250 en apertura total), y la media apertura queda en sqrt(10) veces ese valor; sin paracaídas o con el paracaídas cerrado la terminal es la de la nave sola. |
| `EscalaPersistidaTests` | 19 | Escala persistida por pieza: un diseño y una partida escalados guardan y releen las mismas cifras y las declaran en el archivo, un diseño del catálogo no escribe cifras propias, las piezas escaladas y las del catálogo conviven en el mismo archivo, una nave del catálogo en un mundo realista no cambia al recargar, un diseño o una partida viejos sin cifras propias se abren con las del catálogo, un ISP o una masa propios inválidos, un literal no finito o un número desbordado dan error claro, y un diseño con una sola cifra propia completa la otra del catálogo. |
| `EvaAttitudeTests` | 4 | Actitud del EVA: el eje pedido gira al tripulante y el eje opuesto al revés, el giro sale de la misma mochila que el empuje con tope de velocidad angular, sin propulsión no gira y el giro no altera la traslación. |
| `EvaBackpackTests` | 4 | Mochila propulsora del EVA: sin propulsión no hay empuje, con propulsión acelera en la dirección pedida gastando la tasa declarada, la carga se agota y deja de empujar, y al volver a la nave se rellena. |
| `FairingIdentityTests` | 3 | Identidad del carenado: el del catálogo se reconoce y ofrece separarlo, uno fuera de la categoría aerodinámica no se reconoce ni lo ofrece, y en el catálogo el prefijo y la categoría dan el mismo veredicto. |
| `FairingSplitTests` | 5 | Carenado por fragmentos: desplegarlo desprende todas sus piezas, una pieza que no es carenado no se parte y un carenado desplegado no se vuelve a desplegar; los fragmentos quedan como escombros y salen con la velocidad de separación que el vuelo publica, también con la perilla en 2,0 (4 m/s), donde el valor publicado y el aplicado tienen que coincidir. |
| `FixedKeysTests` | 4 | Teclas fijas del juego: no se repiten, una repetida nombra el rol que la pierde, una lista vacía es un problema y las teclas fijas quedan reservadas. |
| `FleetCollisionTests` | 3 | Choque dentro de la flota: dos naves que se cruzan intercambian momento, dos sin puertos chocan igual y dos que están atracando no se empujan. |
| `FleetCompatibilityTests` | 2 | Compatibilidad del formato: un archivo suelto de la versión 1 se abre por la ruta de flota como flota de una nave, y una partida v1 con el escalar `fuel` se abre por la puerta de flota sin perder combustible. |
| `FleetGuardTests` | 11 | Guardas de la flota: un texto vacío se rechaza como flota vacía, un documento sin forma de flota, una lista nula o una nave nula se rechazan, el error de una nave se envuelve, un sobre con cualquier número en la raíz se lee por su forma, un archivo suelto con versión fuera de rango se rechaza, una flota sin campo de versión se lee igual, una versión ilegible en la raíz no decide nada y la restauración rechaza argumentos nulos. |
| `FleetSaveTests` | 15 | Guardado de la flota: ida y vuelta de una y de dos naves con tiempo, posición, masa, cuerpo central y combustible, el mundo viaja en el sobre y se relee (una flota vieja con el mundo por nave lo recupera y una sin mundo en ninguna parte abre con el de fábrica), el mundo de la raíz manda sobre el de las naves, un sobre con la versión del contenido en la raíz se abre, una nave con versión imposible se rechaza con el mensaje de la flota, el archivo viejo se lee con su literal intacto y los errores dan mensaje claro. |
| `FlightPropertyTests` | 2 | Propiedades del vuelo: doscientos pasos de caída libre sin atmósfera conservan la energía específica y doscientos pasos de vuelo no producen posición ni velocidad no finitas. |
| `FlightTests` | 7 | Simulador de vuelo completo: caída libre, impacto destructivo, descenso suave, órbita estable en física, rieles que vuelven al punto de partida, separación en vuelo y ascenso a órbita de dos etapas con circularización. |
| `FrontalAreaTests` | 8 | Área frontal por silueta: dos piezas en fila no duplican el área y lado a lado la suman, el área crece linealmente con el ancho, el eje del flujo y la rotación de la pieza eligen la silueta, dos piezas desplazadas suman sólo lo que no se solapa, la pila mínima expone la unión de sus siluetas y la silueta no depende de la posición en la rejilla. |
| `FuelFeedTests` | 4 | Alimentación por conectividad: un motor toma combustible de un tanque de otra etapa, la etapa activa se consume primero, un tanque desprendido no alimenta y sin combustible alcanzable el motor se apaga. |
| `FuelPipeTests` | 4 | Tubería de combustible: la pieza se reconoce y no se confunde con una estructura ni con un tanque, sin tubería la consulta no aporta ningún camino nuevo, con tubería el recorrido que la cruza sí alcanza el tanque separado por el hueco y el drenaje lo consume, y la etapa activa conserva la prioridad de orden. Nota: no mide alcance nuevo; el drenaje ya incluye todo tanque unido y la pieza hoy solo desempata el orden (ver `TODO.md`, ítem 52). |
| `FuzzCareerTests` | 3 | Campaña de 100 entradas por lector de carrera (`CareerState.FromJson` y `CareerUpgrades.FromJson`) con semilla 20261201: válidas, truncadas, corruptas, vacías, gigantes y con números no finitos; solo `CareerException` vale como rechazo y un estado aceptado no deja fondos no finitos ni desbloqueos que no existan. |
| `FuzzChallengeProgressTests` | 2 | Campaña de 100 entradas de progreso de desafíos: el orden de los pasos es un prefijo exacto, la marca de completo coincide con los pasos y ninguna entrada se repite. |
| `FuzzGameSettingsTests` | 2 | Campaña de 100 entradas de ajustes: la lectura tolerante nunca lanza y todo valor vuelve dentro de rango, con enums definidos y una resolución soportada; el infinito del desbordamiento `1e400` se recorta. |
| `FuzzKeyBindingsTests` | 2 | Campaña de 100 entradas de teclas: solo `KeyBindingsException` vale como rechazo, y un mapa aceptado tiene todas las acciones, sin teclas repetidas, reservadas ni en blanco; la lectura tolerante nunca lanza. |
| `FuzzPartLibraryTests` | 4 | Campaña de 100 catálogos de piezas: solo `PartLibraryException` vale como rechazo y un catálogo aceptado no conserva ningún número no finito; la prueba reducida de la tripulación negativa rechaza las magnitudes negativas fuera de masa y combustible. Las dos estuvieron en `Skip` por C15-7 y las levantó el ítem 584. |
| `FuzzSaveGameTests` | 15 | Campañas de fuzzing de la partida guardada (riesgo R19): 100 entradas para `Load`, 100 para `ReadWorld` y 100 para `ReadTutorials`, con semilla 20261201 y topes de 1 MiB y 30 s; solo `SaveGameException` vale como rechazo. Las seis pruebas que estuvieron en `Skip` —la campaña que exige estado finito y las cinco reducidas de C15-1 (estado del vuelo no finito), C15-2 (celda no finita), C15-3 (temperatura e integridad sin validar), C15-4 (nave sin piezas unidas, de masa cero) y C15-5 (índice de etapa desmedido)— las levantó el ítem 584 y hoy pasan. El ítem 597 sumó la cota de la celda: una celda finita enorme (`1e160`) cuyo cuadrado desborda se rechaza, y una nave de un kilómetro con las piezas a mil celdas se sigue leyendo con la inercia finita. El ítem 603 sumó la cota de la inercia, que es la suma de los productos de cada pieza: dos celdas de `±1e150` con masa seca `1e8` se aceptaban por separado y desbordaban juntas (`UnaInerciaSumadaQueDesborda_SeRechaza`, con el motivo de la suma y no el de una pieza), una suma finita pero sobre el tope de la representación también se rechaza (`UnaInerciaFinitaSobreElTope_SeRechaza`) y una celda justo en el tope de la regla del 597 se sigue leyendo (`UnaCeldaEnElTopeDeLaReglaDel597_SeSigueLeyendo`), para que la cota nueva no se trague el borde de la anterior. |
| `FuzzSolarSystemTests` | 7 | Campaña de 100 sistemas solares con semilla 20261201: solo `SolarSystemException` vale como rechazo y un sistema aceptado queda cerrado, con una sola raíz, jerarquía acíclica y magnitudes finitas; un sistema válido se sigue leyendo igual que antes y las reducidas rechazan un ciclo de jerarquía, un semieje mayor no finito, una magnitud del cuerpo no finita y una atmósfera no finita. |
| `FuzzStructureTests` | 2 | Campaña de 100 rejillas con semilla 20261201: `PartStructure.Validate` no lanza y toda rejilla termina en un informe válido o en un rechazo con motivo, y con el informe válido el componente conexo del módulo de mando es la nave completa; un plano apilado se sigue validando igual que antes. |
| `FuzzVesselDesignTests` | 7 | Campaña de 100 planos: solo `DesignException` vale como rechazo y un plano aceptado deja masa, inercia y celdas finitas; la prueba reducida rechaza la celda en `1e400`. Las dos estuvieron en `Skip` por C15-6 y las levantó el ítem 584. El ítem 597 sumó la misma cota de la celda que la partida: un `GridX` de `1e160` que desborda al cuadrado se rechaza, y un plano con las piezas separadas por cien celdas se sigue leyendo con la inercia finita. El ítem 603 sumó la cota de la inercia sumada, que en el plano es la misma regla que en la partida: dos celdas opuestas pasan la puerta por separado y desbordan juntas (`UnaInerciaSumadaQueDesborda_SeRechaza`). |
| `GameDifficultyTests` | 1 | El perfil de vuelo se compone con la dificultad de la partida. |
| `GameSettingsTests` | 14 | Preferencias del jugador: los valores de fábrica son los literales escritos (cada campo con default propio tiene su valor exacto, no un rango), guardar y cargar conserva y recorta, los valores fuera de rango se recortan, una dificultad inválida cae en Normal y un archivo roto, vacío o inexistente devuelve fábrica; el idioma elegido se guarda y se relee del archivo, un idioma desconocido (número fuera del enum o texto que no es un idioma) cae en español y el de fábrica es español. |
| `GimbalRulesSurfaceTests` | 1 | La superficie pública de `GimbalRules` no expone `Motors`. |
| `GimbalToggleTests` | 9 | Cardán por pieza: sin motor con cardán no cambia nada ni cuenta ninguno, el primer toque apaga todos los motores con cardán y el segundo los enciende, un motor desprendido no cuenta ni cambia, un estado mezclado converge al encendido en un solo toque, con el eje de giro positivo el cardán suma par en el sentido del mando y apagado el motor no vectoriza ni inclina el empuje, con el motor sobre el centro de masa suma par, a su altura no aporta par ni rompe la cuenta y dos motores de brazos distintos suman cada uno. |
| `GravedadDeContactoTests` | 3 | Gravedad de contacto de la capa de juego: la capa no lee la gravedad del cuerpo por su cuenta —sólo consulta la puerta del simulador—, el HUD lee la misma puerta que el paso de rodadura en sus dos lecturas (la carga por rueda de la telemetría y la velocidad límite del paracaídas) y la carga por rueda sale de la gravedad de contacto: con un cuerpo de prueba de 1,62 m/s² distinto de `g0`, la aceleración medida coincide con `TractionRules.WheelLoad` calculada con `ContactGravityMagnitudeAt`. |
| `GravityRingTests` | 9 | Pieza de anillo de gravedad: existe en el catálogo junto a las estructurales, una pieza unida ofrece su zona en vuelo y activarla la pone a girar, la rampa avanza con el tiempo de vuelo, el interruptor la detiene o la rechaza sin batería; el giro viaja con la partida: el anillo guardado en régimen vuelve girando y con su pedido, y una partida escrita sin el bloque carga con el anillo quieto. |
| `ImpactStepTests` | 6 | Paso de impacto del desafío: un contacto por debajo de la tolerancia cumple y por encima no, justo en la tolerancia cumple, sin impacto registrado no cumple, amerizar no cumple y una tolerancia no positiva se rechaza. |
| `IntegritySaveTests` | 3 | Integridad en el guardado: cada pieza conserva la suya, una partida vieja sin el campo se lee intacta y una pieza desprendida vuelve desprendida con su daño. |
| `KeyBindingsTests` | 57 | Teclas reasignables: las de fábrica son las escritas y forman una partición, remapear una acción no toca las demás y rechaza la tecla que ya usa otra acción, una reservada o una vacía con el motivo salido de la tabla, las reservadas son las fijas más las del movimiento continuo, reset vuelve a la de fábrica; guardar y cargar conserva el remapeo con la versión del formato, un archivo roto, de otra versión, con una tecla reservada, con dos acciones en la misma tecla o con una acción desconocida vuelve a la fábrica o conserva las filas válidas, informa las que cambiaron, un archivo parcial completa lo que falta y el aviso no se escribe en el archivo. |
| `LineasDelHudEnNavesDeFabricaTests` | 6 | Líneas del HUD en las naves de fábrica: la nave de la partida rápida lleva las aletas que disparan la línea, la de servicio no lleva paracaídas ni torre ni aletas, la carga pesada lleva el paracaídas y la torre, la de referencia no lleva ninguna de las tres y quitar las aletas deja la nave sin la pieza que dispara la línea. |
| `LocalizationTests` | 17 | Textos en dos idiomas: ambos tienen exactamente las mismas claves, ninguna traducción está vacía, el eslogan cambia con el idioma y el nombre del juego no, una clave inexistente o vacía devuelve la clave o la cadena vacía y el menú de pausa y la pantalla de trucos toman sus etiquetas de la tabla; además, las 56 claves de los nombres de acción, etiquetas de tecla, naves de ejemplo y selector de dificultad existen en las dos tablas y cambian de idioma, salvo las que se justifican iguales (una sigla y seis nombres de tecla o símbolos), y el texto español de esos cuatro bloques es letra por letra el que ya mostraba la pantalla. |
| `ManoeuvreTests` | 15 | Nodos de maniobra: la quema prograde sube el apoapsis, la retrógrada baja el periapsis, el Δv total es la hipotenusa de sus componentes, la órbita pasa por el punto de encendido, la duración sigue la ecuación del cohete y el tiempo hasta el nodo es la diferencia con el ahora; un Δv negativo que anula la velocidad deja la órbita resultante en nula, un radial extremo no produce números no finitos y una maniobra nula no consume tiempo ni combustible aunque no haya motor. |
| `MathTests` | 15 | Utilidades numéricas y angulares: vectores, rotación y signo del producto cruz, normalización de ángulos en ambos rangos, diferencia por el camino corto, interpolación angular, redondeo a múltiplo, `Clamp` y `SmoothStep`. |
| `NewPartsCareerTests` | 4 | Piezas nuevas en la carrera: las seis piezas del cambio (las cinco nuevas y la cápsula de 4 t) tienen precio positivo y se compran con los fondos iniciales, ninguna está detrás de una mejora ni viene desbloqueada, la tienda descuenta el precio exacto y rechaza sin fondos sin tocar nada, y el desafío de los 10 km se alcanza volando la pila inicial con la cápsula de 4 t. |
| `OrbitalPropertyTests` | 2 | Propiedades de la órbita: estados aleatorios no producen una órbita con NaN en `TryCreate` y una órbita cerrada conserva la energía específica entre el origen y otro instante. |
| `OrbitalTests` | 14 | Mecánica orbital contra soluciones analíticas: período circular, elementos de la elipse, hipérbola abierta, conservación de energía y momento angular, reversibilidad, solver de Kepler, escape y esfera de influencia de Laplace. |
| `ParachuteCurveTests` | 3 | Curva de arrastre anclada en literales: cerrado no aporta area, media apertura aporta 25 sobre 250 y apertura total 250 sobre 250, con la fila de la referencia citada. La prueba vieja compara contra la constante y por eso no detectaba un cambio de dato. |
| `ParachuteTests` | 14 | Reglas de paracaídas: no despliega sin atmósfera, fuera de ella, a velocidad excesiva, ya desplegado, con la nave destruida o apoyada, y sí despliega descendiendo, con las fases parcial y total y el límite estricto del 20 %. |
| `PartCatalogDataTests` | 20 | Valores del catálogo fijados contra el referencia: RCS de 1,5 tf y 120 s (fila 783), cápsula de 4 t sin combustible (fila 712), las cinco masas secas de motor (0,5 / 3,5 / 2 / 6 / 12 t), despliegue del paracaídas a 250 m/s (filas 487 y 488), las once masas secas corregidas del ítem 398 (sonda 3 t, tanque 2×8 5 t, estructura 1×4 1,6 t, batería 0,5 t, pata 0,5 t, paracaídas 0,4 t, escudo 0,5 t, separador 0,4 t, atraque 0,2 t, carenado 0,1057 t, estructura 1×1 0,05 t) y la capacidad de 36 t del tanque 2×8. |
| `PartColorPaletteTests` | 4 | Paleta de colores: sin color propio el primer toque pinta el primero, el ciclo recorre la paleta entera y vuelve al catálogo, un color que no está en la paleta vuelve al primero y la paleta tiene colores distintos y no vacíos. |
| `PartColorTests` | 8 | Color por pieza: un color propio sobrevive el guardado de la partida y el plano, dos piezas del mismo tipo conservan colores distintos, una pieza sin color propio no escribe el campo y vuelve sin color, un color que no es #RRGGBB se rechaza al cargar, el texto guardado es #RRGGBB en mayúsculas y vuelve a entrar, se lee recortando los extremos pero exigiendo el numeral y seis dígitos hexadecimales, y la copia de una pieza conserva su color. |
| `PartIntegrityTests` | 7 | Integridad por pieza: un golpe fuerte rompe la aleta y no la nave, dos golpes suaves rompen lo que uno fuerte, el sobrecalentamiento suelta la cola y sin módulo de mando la nave se destruye. |
| `PartLibraryTests` | 15 | Piezas desde datos: ida y vuelta del catálogo de fábrica, ids repetidos o vacíos, dimensiones, masa o capacidad inválidas, motor sin ISP, JSON roto y versión no soportada dan errores tipados. |
| `PartStateSaveTests` | 6 | Estado por pieza en el guardado: una batería drenada, la vectorización de un motor con cardán y un globo plegado vuelven como estaban, una partida escrita sin esos campos abre con la batería llena y el cardán encendido en cero, y una carga fuera de rango se recorta a la capacidad o a cero. |
| `PartVariantTests` | 4 | Variantes derivadas del catálogo: la familia agrupa por prefijo y categoría, cada variante conserva dimensiones, masa y capacidad de su pieza y el precio sale de las reglas de carrera, sin tabla paralela. |
| `PersistenceGuardTests` | 7 | Guardas de la partida: una partida o una pieza nulas se rechazan como vacías, una versión por debajo de la primera se rechaza, una clave de recurso numérica y una reserva de gas negativa se rechazan, un ángulo de vectorización fuera de rango se recorta y un modo de vuelo desconocido se lee como física. |
| `PersistenceTests` | 14 | Guardado y carga de la partida: posición, velocidad, tiempo, cuerpo, combustible, masa, etapa activa, modo y aceleración temporal, con archivo real, JSON legible y errores con mensaje útil. |
| `PhysicsTests` | 19 | Integrador, arrastre y tiempo: Euler semi-implícito, torque por fuerza descentrada, arrastre que se opone a la velocidad y crece con su cuadrado, velocidad terminal, escaleras de física y rieles, recorte de límite y calor, y el warp de física que sigue multiplicando el tiempo bajo el radio de timewarp. |
| `PlanetFeaturesTests` | 8 | Anillos planetarios y nubes: Saturno tiene anillos fuera de su radio, la Tierra tiene capa de nubes y un planeta sin datos no tiene ninguna de las dos, con construcción inválida rechazada; la altura de la capa y los radios del anillo salen del sistema recibido, así que la atmósfera escalada por el preset los mueve (Normal deja la Tierra en 3000 m, Realista en 10 000 m). |
| `PlayerFileBackupTests` | 8 | Respaldo como plan B de la puerta de escritura: una partida y una flota con el archivo vivo corrupto se cargan desde el `.bak`, un archivo vivo sano tiene prioridad y no se lee el respaldo, el aviso nombra el archivo y el respaldo cargado, la versión no soportada del archivo vivo manda sobre un respaldo corrupto (y al revés), un archivo vivo corrupto sin respaldo da el error de hoy y conserva el archivo, y un archivo vivo ausente no se recupera desde el respaldo. |
| `PlayerFileQuarantineTests` | 6 | Cuarentena del archivo roto que el respaldo rescató: tras recuperar y guardar, la copia sana sigue en el respaldo y el roto queda apartado; un guardado normal deja un solo respaldo y ningún apartado, tras la cuarentena el siguiente guardado vuelve a rotar el respaldo, recuperar un archivo no aparta el guardado de otro, otra lectura que acepta el mismo texto no desarma la cuarentena y si el temporal no llega a la ruta viva el apartado vuelve a su lugar. |
| `PlayerFileTests` | 10 | Puerta única de escritura de los archivos del jugador: cada escritura pasa por un temporal del mismo directorio, deja la versión anterior en el respaldo `.bak` y no toca el archivo vivo cuando falla el temporal o el reemplazo; sin archivo previo no hay respaldo ni temporales sueltos, los bytes son los mismos que dejaba `File.WriteAllText` (acentos y sin marca de orden), los siete escritores del núcleo comparten la puerta, un `carrera.json` que esta compilación no entiende se reescribe dejando recuperable el anterior, y una escritura fallida en plena carrera conserva el archivo anterior. |
| `PositiveAngleBordeTests` | 9 | El contrato `[0, 2π)` de `MathUtil.PositiveAngle` en los bordes: un negativo que redondea a τ queda en cero y nunca devuelve τ, las vueltas completas dan cero exacto, más de una vuelta se reduce al resto (2,5 y 7,75 vueltas, con signo) y tres vueltas negativas menos 1e-9 quedan justo por debajo de τ, que es lo que separa `% Tau` de restar τ una sola vez. |
| `PowerTests` | 6 | Electricidad: la batería arranca cargada, la generación la carga hasta el tope, el RCS consume energía y sin energía no gira aunque haya combustible. |
| `PrecisionLandingTests` | 7 | La mejora de aterrizaje de precision sube la tolerancia de choque de las patas (`landing_`) un 50 %: la pata sufre menos dano en el mismo impacto, el mando queda intacto y sin la mejora el multiplicador es neutro |
| `PropertyActivationZoneTests` | 3 | Propiedad de la matriz estado × acción de las zonas de activación (C14, R11): cada estado ofrece sólo la acción de su fila, con su nombre visible y su motivo exacto, ejecutarla devuelve el resultado declarado y el rechazo no muta ningún observable (integridad, motor, paracaídas, globo, gas, batería, anclaje, masa, combustible ni cantidad de zonas); después de cada acción, la zona que queda es la de la tabla. El oráculo no consulta `ActivationZones` para decidir qué esperar. |
| `PropertyAeroTests` | 3 | Propiedades del aire (C14): el arrastre cuadruplica la fuerza al duplicar la rapidez (cociente 4, con la escala absoluta `1,5 A v² rho` fijada como literal), duplica la fuerza al duplicar el área, es opuesto a la velocidad y nulo sin velocidad o sin aire; la velocidad terminal anunciada equilibra el peso medido sobre la fuerza del modelo, con el área del paracaídas derivada de la curva de la referencia; y el arrastre se mide en el marco del aire: una nave que acompaña el suelo no siente fuerza y una misma diferencia sobre un cuerpo quieto da la misma fuerza. |
| `PropertyAtmosphereTests` | 2 | Propiedad de la atmósfera (C14) en todos los cuerpos que declaran aire: densidad cero exacta en el borde y fuera del intervalo, valor de superficie igual a `rho0 (1 - e^-c)` con los datos del catálogo, y densidad estrictamente positiva y decreciente en 400 puntos interiores; junto al borde la densidad converge a cero sin salto. |
| `PropertyCareerFundsTests` | 2 | Propiedad de los fondos de la carrera (C14, R23): 100 operaciones con semilla 20261209 conservan `saldo_final = saldo_inicial + premios − gastos` y el saldo nunca queda negativo, con el precio y el gasto recalculados por la fórmula y el árbol declarados en la prueba, no leídos del escritor; y una compra por el precio exacto alcanza mientras un crédito menos se rechaza sin tocar nada. |
| `PropertyCollisionTests` | 2 | Propiedad del choque (C14, R17): 100 muestras con semilla 20261207 conservan el momento lineal total y la restitución medida vale cero exacto, con el estado posterior reconstruido por la ley del choque inelástico escrita en la prueba y la normal tomada de la geometría, no del solucionador; y un contacto que se separa no aplica impulso ni toca las velocidades. |
| `PropertyCoRotationTests` | 2 | Propiedad de la co-rotación (C14): la velocidad del suelo lleva un punto de la superficie una vuelta por período en el sentido del período (radio constante y avance angular `2π dt / T`), y en el ecuador la rapidez vale `2πR/T`. |
| `PropertyGravityTests` | 2 | Propiedad de la gravedad (C14) en todos los cuerpos del sistema por defecto: al triplicar la distancia la gravedad cae a la novena parte, el vector apunta al centro, `|g(R)| = g0` y `|g(r)| = mu/r²` con `mu = g0 R²`; en el centro vale cero y la ley vuelve a regir pasado el borde. |
| `PropertyInertiaTests` | 3 | Propiedad del momento de inercia (C14): coincide con la integral numérica de `r² dm` sobre una malla por placa y con la fórmula `m (w² + h²) / 12`, y ata la copia de `Vessel.cs` con la de `FlightSimulator.cs` —la pieza suelta y su escombro valen lo mismo—; es positiva y aumenta al alejar una pieza del centro de masa. |
| `PropertyIntegratorTests` | 3 | Propiedad del integrador (C14): un paso actualiza la velocidad y después la posición con la velocidad nueva, así que la diferencia con el Euler explícito es `a dt²`; una órbita circular conserva la energía acotada con el semi-implícito y la gana con el explícito; y el Δv del cohete coincide con la integral de la aceleración. |
| `PropertyLimitsTests` | 3 | Propiedad de los umbrales (C14), con los dos lados ejercitados en la misma muestra y los valores tomados de la especificación y no de la constante del código: la banda parabólica rechaza dentro y acepta fuera de `1e-9`, calor y arrastre se anulan por debajo de 250 m/s y 0,01 m/s, y el paracaídas cambia de fase justo en el 20 % de la altura de despliegue. |
| `PropertyOrbitTests` | 2 | Propiedad de la órbita propagada (C14): la anomalía media avanza a `n = sqrt(mu/a³)` y la ecuación de Kepler se cumple por residuo, con la anomalía y los elementos deducidos del estado y no del solucionador; y el momento angular específico se conserva en todo instante, calculado con el producto vectorial del estado. |
| `PropertyThermalTests` | 3 | Propiedad del calor de equilibrio (C14): regresión log-log que mide la pendiente 1,85 en la velocidad y 1/2,2 en la densidad, con los exponentes fijados como literales de la referencia, y el arranque del modelo en los 250 m/s, medidos sobre la malla donde el modelo está en su región pura. |
| `PropertyTransferTests` | 2 | Propiedad del trasvase (C14): cualquier pedido entre dos tanques conserva la masa total, no supera la capacidad del destino y no mueve una cantidad negativa ni mayor que la pedida; un trasvase rechazado no muta cantidad, masa, centro de masa ni inercia y devuelve el motivo. |
| `RailDriftTests` | 1 | Rieles largos: 10^6 s a 2500x y 24000 fotogramas no acumulan deriva de tiempo (1e-5 s) ni de posicion (1e-2 m) contra la conica evaluada una sola vez. |
| `RailsSafetyTests` | 6 | Tiempo acelerado que no atraviesa cuerpos: un salto que cruza la atmósfera se corta al entrar, uno que cruza el terreno no entierra la nave, uno que baja sobre un cuerpo sin atmósfera se corta a la altura de descenso declarada, uno que se pide bajo esa altura no arranca, uno en ascenso no se corta al radio de descenso y uno que no cruza nada se propaga entero. |
| `RailsWaterTests` | 2 | Bloqueo en rieles contra la superficie con agua: un salto sobre el mar no deja la nave por debajo de la superficie y la superficie del agua queda sobre el terreno. |
| `RcsTranslationTests` | 8 | RCS traslacional: los propulsores desplazan la nave sin girarla, la autoridad escala el empuje, sin propulsores o sin combustible no hay empuje y el consumo es el mismo que el del giro. |
| `RelativeImpactTests` | 5 | Impacto relativo a la superficie: un descenso de 3 m/s sobre la Tierra aterriza entero y el daño por pieza se mide en el mismo marco, un descenso de 40 m/s sigue destruyendo, el amerizaje suave conserva la masa, un cuerpo sin rotación mide la velocidad del cuerpo rígido y la Luna conserva su número (su suelo se mueve centímetros por segundo). |
| `ResourceModelTests` | 3 | Recurso tipado: combustible y recurso comparten la misma cantidad, un tanque arranca lleno y clonar conserva la cantidad por recurso. |
| `ResourceSaveTests` | 4 | Recursos en el guardado: el mapa viaja con tanques vacíos y a medias, una partida de versión 1 se lee por el alias de combustible y un recurso desconocido o una cantidad negativa se rechazan con su nombre. |
| `ResourceTransferTests` | 6 | Transferencia entre tanques: lo que no cabe llena el destino y sobra en el origen, se conserva la masa total y se rechaza sin tocar nada contra sí misma o cuando el destino no puede almacenar el recurso; pedir más de lo que hay mueve solo lo disponible, sin rechazo. |
| `RevertGuardTests` | 4 | Guardas de la reversión: con la tolerancia, un paso antes del corte habilita el punto, sin lanzamiento volver al lanzamiento se rechaza, volver reinicia el tiempo transcurrido y registrar un vuelo nulo se rechaza. |
| `RevertTests` | 5 | Reversión de vuelo: sin lanzamiento no se puede revertir, los cortes de 30 s y 3 min habilitan puntos y volver al lanzamiento restaura tiempo, posición y combustible. |
| `SandboxTests` | 13 | Casillas del sandbox de vuelo: el combustible infinito no baja el tanque y el motor empuja con el tanque vacío, sin gravedad la nave no cae en el aire pero en órbita la gravedad sigue actuando, sin arrastre conserva la velocidad y el calentamiento sigue, con piezas irrompibles el impacto no rompe ni desprende y sin daño por calor la pieza sobrecalentada sigue unida; el relleno deja los tanques en la capacidad de la definición, las casillas viajan con la partida y vuelven al cargar (una partida de la versión anterior al bloque abre con todas apagadas), la flota las escribe en todas las naves y las nuevas las heredan, sin casillas el vuelo es el de siempre y el indicador del HUD lee las casillas del vuelo. |
| `SaveAllPartsTests` | 5 | Guardado de todas las piezas: una nave con las 30 del catálogo vuelve pieza por pieza con posición, rotación, unión y combustible, el gas del globo y el booster encendido sobreviven, una partida sin esos campos abre con el globo lleno y el booster apagado, y guardar, cargar y guardar otra vez produce la misma partida. |
| `SaveSlotTests` | 4 | Formato de `partida.json` en la puerta `SaveSlotService`: con más de una nave se escribe el sobre de flota y se relee con los tiempos de cada nave, con una nave o sin flota se escribe una partida individual que también abre la carga de flota, y la decisión de formato vive una sola vez (`WritesFleetEnvelope`), no copiada en la prueba. |
| `SaveSphereOfInfluenceTests` | 2 | Carga de partida con la esfera de influencia desactualizada: la nave sube al ancestro que hoy la contiene sin moverse, y con la esfera vigente conserva cuerpo y estado. |
| `SaveVersionTests` | 4 | Versión de la partida: una v2 sin los bloques nuevos abre con valores de fábrica y con ellos los conserva, una partida de la versión nueva se abre y la que escribe esta compilación declara la versión nueva y se relee. |
| `SeparationAndRcsTests` | 7 | Separación con impulso y control de actitud: separar empuja en el eje local con Δv repartido por masas, sin separador no hay impulso y el RCS gira y consume sólo su propio combustible. |
| `SolarSystemLoaderTests` | 27 | Sistemas solares desde archivo: jerarquía, atmósfera y esfera de influencia, ida y vuelta del sistema de 40 cuerpos y errores claros para dos raíces, padre inexistente, código repetido, radio inválido, JSON roto y versión no soportada. |
| `SoundBankTests` | 10 | Señales de audio sintetizadas: todas finitas y dentro de [-1, 1], el motor audible y determinista por semilla, el bucle sin salto al empalmar, el golpe y la explosión que decaen, el pitido con la frecuencia pedida y sin chasquido. |
| `SphereOfInfluenceTests` | 5 | Cambio de cuerpo central: entrar en la esfera lunar lo cambia sin saltar la posición, salir vuelve a la Tierra, en el borde no oscila entre cuerpos y una nave apoyada permanece en la Tierra. |
| `StructureTests` | 8 | Validación estructural y simetría: cohete apilado válido, pieza flotante, solapamiento, nave vacía, falta de módulo de mando, arista compartida y reflejo simétrico sin duplicar la pieza centrada. |
| `SystemDataTests` | 4 | Datos del sistema tomados dla referencia medida: radio, gravedad, atmósfera y relieve de la Tierra, el piso de 20 m como límite declarado con su costo medido, los 40 cuerpos con radio y gravedad positivos y la Tierra con mar y costa. |
| `SystemMapFrameTests` | 14 | Encuadre del mapa del sistema: todos los cuerpos entran con el margen previsto, el centro es la raíz o el foco, la escala es positiva y finita también con viewport vacío y el mapa cambia con el tiempo. |
| `SystemOverrideTests` | 4 | Overrides por cuerpo del preset de dificultad: Normal es idéntico al sistema sin escalar (huella SHA-256), en Realista la Luna escala su gravedad por su factor propio y los cuerpos chicos su radio, mu se recalcula con los valores efectivos y el sistema escalado conserva órbitas y esferas de influencia válidas. |
| `SystemScaleTests` | 4 | Escala del sistema por dificultad: Normal no cambia ningún cuerpo, Realista escala el radio, la masa y la velocidad orbital con la raíz del radio, atmósfera y esfera de influencia con el mismo factor sin que ninguna luna quede enterrada, y dos presets no comparten instancias de cuerpo. |
| `TelemetryEventTests` | 17 | Eventos del vuelo como línea de bitácora: el aterrizaje deja una línea que no se repite mientras el estado sigue, el amerizaje también la deja, el choque una sola vez, la destrucción por calor no se registra como choque, la órbita alcanzada deja una línea y una órbita que toca la atmósfera no cuenta, el reingreso deja la línea al cruzar el borde de la atmósfera y el acople la deja con el nombre de la nave invitada; la bitácora publica los eventos del más viejo al más nuevo, limpiar borra los eventos y vuelve a sembrar el estado, cada tipo de evento tiene su texto en los dos idiomas sin acentos, la línea y el encabezado salen de la tabla en los dos idiomas y el panel de bitácora toma la redacción de los eventos de la tabla. |
| `TelemetryTests` | 11 | Historial de vuelo: muestrea por intervalo y no por fotograma, los parámetros inválidos se rechazan, el buffer circular descarta lo viejo y conserva lo último, las muestras guardan altitud, velocidad y combustible y las estadísticas salen de ellas, limpiar reinicia, y la bitácora devuelve las últimas muestras de vieja a nueva con sus cifras formateadas, vacía sin muestras y recortada a su tope con un tope inválido rechazado. |
| `TeleportTests` | 5 | Teletransporte: a superficie deja la nave apoyada en el relieve de su longitud, sobre el mar la deja en el agua en modo amerizaje, a órbita deja una órbita circular en sentido prograde o retrógrado y una altura imposible se rechaza con motivo sin tocar el vuelo. |
| `TerrainCacheTests` | 4 | Cache de tramos: no supera su capacidad al pedir cientos de claves, al desbordar descarta el menos usado y conserva el tocado, pedir dos veces no duplica y el tramo descartado se regenera identico. |
| `TerrainChunkTests` | 7 | Terreno por tramos: el tramo cubre su arco con muestras de una grilla de paso fijo, las alturas coinciden con el generador, sólo se generan tramos cercanos, el borde compartido es continuo desde los dos lados, el paso fino no muestrea más grueso que la polilínea directa, el mismo ángulo con pasos distintos no se mezcla y el error entre muestras queda bajo la cota `132,3 · MaxHeight · paso²` de la clase (0,0066 m medidos contra 0,0662 m de cota con paso 0,0005, y también con paso 0,002). |
| `TerrainSeedTests` | 28 | Semilla del terreno escrita por el jugador: se lee como el número que escribió (con espacios alrededor y ceros a la izquierda), una inválida se rechaza sin inventar un valor, sin texto no hay semilla, el largo sale del tope declarado y se rechaza un dígito de más, otro tope lee el largo que le corresponde, la semilla de fábrica y el formato de pantalla no cambian, el largo del texto tiene un solo dueño, el rango se recorta y se escribe en el formato de la pantalla, y la semilla elegida cambia el relieve mientras la de fábrica deja el terreno de siempre. |
| `TextosConUnSoloDuenoTests` | 6 | Textos con un solo dueño: el aviso de aborto sale de la tabla en los dos idiomas, la fila del paracaídas tiene su propia clave de ajuste, la franja de controles usa una sola familia de claves, los datos del desafío y del tutorial se derivan de sus claves en vez de copiarse, el botón de carrera, la bitácora entera y el motivo de la nave vacía salen de la tabla con el español que mostró la ventana (ítem 572), y los cuatro motivos de la validación estructural nacen en `PartStructure` siguiendo el idioma activo, sin copia de la frase en el núcleo. |
| `ThermalTests` | 29 | Reingreso térmico con las constantes de la referencia: equilibrio nulo sin atmósfera y creciente con la velocidad, con ascender calentando menos que descender y el descenso lento sin calentar, la fórmula `v^1,85·ρ^(1/2,2)/1,47 − 500·0,2` anclada y el punto de 500 m/s a 10 km con la relación 2,7 del informe, la absorción acumulada con constante de tiempo de 34–38 s y el cruce de 400 a 700 °C en 3,4–3,7 s, superficie expuesta que calienta más rápido y tapada que no, reingreso sin escudo que se quema y con escudo que sobrevive, calor sólo en la cara frontal con la franja expuesta salida de la silueta tapada y una pieza fuera de tolerancia que invalida la nave; además una pieza caliente se enfría en el vacío, una fría no se calienta y en la atmósfera el enfriamiento no se cuenta dos veces; el desprendimiento tolera un 3 % sobre la tolerancia (a 400 °C son 12 grados) y en el vacío la pérdida es la de la referencia, 18 °C/s a 800 °C; la Tierra con el radio y la gravedad publicados, una masa que devuelve esa gravedad a la distancia del radio y los tres niveles térmicos de la referencia anclados en 400, 1000 y 6000 °C. |
| `TractionTests` | 20 | Rodadura en el suelo: sin contacto o sin energía la rueda no tracciona, no gasta y publica su motivo; con contacto acelera sobre la tangente sin girar la nave y con la batería como fuente; no altera el empuje ni el consumo de los motores, en el simulador la nave con rueda rueda mientras la misma nave sin ruedas queda quieta, y en el aire sólo la que lleva rueda avisa que hay que estar apoyada; además la tracción es fricción y crece con la carga, en una pendiente la gravedad tira hacia abajo y subir exige más tracción, en llano la rodadura no cambia, un vehículo cuyo peso lo lleva la rueda rinde igual que antes y sin ruedas unidas no hay tracción. |
| `TrajectoryPredictorTests` | 7 | Predicción por tramos: una órbita circular es un solo tramo, un escape encadena con el cuerpo padre, los tramos son continuos, la esfera lunar se anticipa, se respeta el máximo y un estado degenerado no produce tramos. |
| `TransferAutopilotTests` | 17 | Piloto de transferencia: sin combustible aborta antes de salir, esperando la ventana publica el instante de la quema, la quema de salida termina costeando y costeando elige la aceleración que no salta la llegada; la llegada con órbita cerrada la declara, con periapsis alto frena en el periapsis, con periapsis bajo sube el periapsis antes de frenar conservando la fase de apuntado, y aborta sin órbita válida, sin combustible o con el periapsis ya pasado; sin llegar, el vencimiento del plazo aborta, y en costeo no se declara terminada. |
| `TransferTests` | 22 | Transferencias de Hohmann: Tierra–Luna con 595 m/s de salida, 12,4 h y 113° de fase, la ventana existe en el futuro, es la primera y la fase coincide en ella (también la geométrica), la elipse toca los dos radios, el Δv total suma salida y circularización y Tierra–Marte da 625 m/s y 61 días con su ventana dentro del horizonte; un destino más cercano pide frenar, dos órbitas coincidentes o casi iguales, un μ inválido y una órbita de destino abierta no producen plan —o sí, si la ventana solo tarda— con el motivo publicado sin plan y ninguno cuando hay plan. |
| `TutorialTests` | 9 | Tutoriales: el de construcción no avanza sin piezas y completa en orden, un paso fuera de orden no se cumple, el de vuelo no da por aterrizado sin haber subido —y, con un tutorial que no trae el paso de altura, tampoco lo da por aterrizado sin ese paso completado—, completa con ascenso y regreso, el progreso se guarda y se carga por sí solo, viaja dentro de la partida y se relee como cumplido, y una partida vieja sin el bloque abre en fábrica sin romper la carga. |
| `UpgradeTests` | 5 | Árbol de mejoras: sin fondos no se compra, con fondos descuenta y desbloquea, una comprada no se compra dos veces, una bloqueada por otra no aparece entre las siguientes y el progreso se guarda y se carga. |
| `VersionDatosPorPiezaTests` | 8 | Versión por pieza: un archivo v3 con cifras por pieza las pierde al pasar por el lector de la v3 y la partida de esta compilación la rechaza; una v3 sin cifras propias sigue abriendo con las del catálogo; un plano v1 con cifras propias las pierde y el de esta compilación lo rechaza el lector de la v1, mientras el color propio sobrevive; un plano v1 se sigue abriendo y uno posterior a la v2 se rechaza; y esta compilación declara la versión nueva en la partida y en el plano. |
| `VesselCollisionTests` | 6 | Choque entre naves: las separadas no colisionan, las que se cruzan conservan el momento total, las superpuestas se separan y una nave en rieles no se resuelve. |
| `VesselDesignTests` | 13 | Persistencia del diseño del cohete: conserva piezas, posiciones, rotaciones, masa, masa seca y etapas, el diseño es un plano que se materializa con tanques llenos y sin piezas separadas, un diseño válido sigue válido y los errores y el archivo legible están cubiertos. |
| `VesselTests` | 20 | Nave ensamblada: masas, centro de masa ponderado, inercia, área frontal de la sección más ancha, etapas, delta-v, relación empuje-peso, flujo y consumo, empuje en el eje local, separación de etapa y catálogo sin ids duplicados. |
| `VideoSettingsTests` | 10 | Video: de fábrica la ventana usa la resolución del proyecto y la lista soportada es la escrita, la resolución base es la del viewport, una soportada se conserva y una fuera de la lista se recorta a la base, guardar y cargar conserva pantalla completa y resolución, un archivo sin campos de video conserva lo demás, guardar una resolución inválida escribe la base, el texto de los ajustes lleva la pantalla y la resolución, y un archivo con resolución inválida vuelve a la base. |
| `WaterTests` | 9 | Agua y amerizaje: sin agua el contacto sigue siendo aterrizaje, un impacto que en tierra destruiría ameriza, uno muy violento destruye igual, amerizada no despega y el mar tapa el terreno y la Tierra por defecto tiene mar, relieve y costa. |
| `WindowJumpTests` | 6 | Salto a la ventana de transferencia: sin plan no hay instante al que saltar, con plan devuelve el de la ventana, una ventana pasada o fuera del tope se rechaza, sin ventana se rechaza y el tope de warp es un paso en el escalón más alto. |
| `WorldSettingsTests` | 15 | Ajustes del mundo: sin semilla el terreno es el de siempre, dos semillas distintas generan relieves distintos y la misma los reproduce, la dificultad elige el preset del sistema, el mundo viaja con la partida y se relee, una partida sin mundo lee el de fábrica, un mundo ilegible, un bloque que no es objeto, una dificultad numérica desconocida y una partida nula se rechazan, un sistema propio conserva la geometría del archivo y la dificultad de la partida, y el mundo declara si su dificultad escala los cuerpos. |
| `WorldTests` | 19 | Sistema solar: 40 cuerpos con raíz única, velocidad orbital terrestre coherente con `√(μ/a)`, esferas de influencia, `GetBodyAt`, atmósfera que corta en el borde, ley del cuadrado inverso, terreno determinista y distinto por cuerpo, rotación en un período (también retrógrada y con período cero), orden por profundidad y ruta hacia la raíz. |

### Perfil de rendimiento

`--perf-test` mide en vez de suponer y separa dos veredictos. El `digest`
  del resumen estable no depende de la maquina y decide siempre: si un valor
  deriva, la escena sale con codigo 1 y `tools/verify.ps1` se pone roja sin
  banderas. El presupuesto de tiempos si depende: sus ventanas son de 4 a 8 ms y
  una pausa del planificador las infla, asi que solo decide con
  `pwsh -File tools/verify.ps1 -Perfil`, que pasa `--perfil` a la escena; sin esa
  bandera la escena se corre en cada verificacion con sus numeros enteros a la
  vista y un presupuesto fuera de rango se informa como `[perfil]` sin cambiar el
  codigo de salida. Un `ERROR:` o una fuga de esta escena deciden siempre. El presupuesto
está en el código (`game/Scripts/SelfTest.World.cs`): física por paso < 12 µs, salto
en rieles < 250 us, prediccion < 12 ms, catalogo < 630 us, mecanicas < 320 us, rodadura < 75 us, tramo < 330 us y consulta < 0,36 us.

Muestra de una ejecución local:

`
PERFTEST fisica=1,7 µs/paso rieles=33,5 µs/salto prediccion=1,49 ms  cuerpos=40
PERFTEST fisica29=63,9 µs/paso simple_descenso=13,4 µs/paso piezas=30/30 valida=True pasos=1049/1049
PERFTEST mecanicas=24,3 µs/paso rodadura=6,5 µs/paso booster=True globo=True rueda=True pasos=1200/1200 rodadura_pasos=2000/2000
PERFTEST terreno=100 tramos (59,2 µs/tramo) consulta=0,05 µs/altura altura_media=1049,9 m cache=64/64 acierto=True
PERFTEST veredicto digest=ok presupuesto=ok perfil=no
PERFTEST resumen cuerpos=40 piezas=30/30 pasos=5200/5200 altura_media=1049.864 cache=64/64 acierto=True ok=True digest=1713c240
PERFTEST OK
`

Las cinco primeras líneas llevan tiempos y son de una máquina concreta: no se
verifican desde el repositorio. La última, `PERFTEST resumen`, no lleva ninguno, así
que dos corridas de la misma versión dan esa línea idéntica byte a byte, y dos
versiones se comparan con un diff sin enmascarar nada a mano.

El `digest` no es decorativo: es un FNV-1a de 32 bits sobre esos campos y el perfil lo
compara con `ExpectedSummaryDigest`. Entra en el `ok`, asi que un valor que derive
-una pieza menos, un paso que no corrió, otro terreno, el caché que deja de acertar-
deja la corrida en `PERFTEST FALLIDO` en vez de imprimir la cifra nueva y seguir.
Cambiar el catalogo o la ventana medida obliga a actualizar la constante: es la senal
de que el perfil cambio. `cuerpos=40` ademas lo afirma `WorldTests`.

## Verificación sin ventana (capa Godot)

Las pruebas de `dotnet test` no tocan Godot. Para no dar por buena una capa que
nadie ejecutó, cada escena tiene un autotest que devuelve código de salida; 27 de
las 28 corren en modo headless y `--hud-test` corre con ventana, porque su familia
de píxeles necesita framebuffer para medir (ítem 649). La puerta la lanza sola,
serializada y con un `APPDATA` propio redirigido a un scratch: la escena escribe
`ajustes.json` del jugador y los archivos reales se hashean antes y después de esa
corrida, y una diferencia es rojo.

`powershell
# Vuelo completo: arranca el juego, lanza la nave y comprueba la inserción
Godot... --headless --path game -- --autotest

# Editor: coloca una nave por el mismo camino que los clics y la valida
Godot... --headless --path game res://Scenes/Editor.tscn -- --editor-test

# Clic con Alt: mueve el puntero, aprieta Alt y toca el paracaidas
Godot... --headless --path game res://Scenes/Main.tscn -- --click-test

# Menú: comprueba que la escena principal construye su interfaz
Godot... --headless --path game -- --menu-test

# Nodo de maniobra: planifica sobre una orbita circular
Godot... --headless --path game -- --node-test

# Banda casi parabolica: el estado limite del 307 en vuelo, sin NaN ni cuelgue
Godot... --headless --path game -- --band-test

# Transferencia: planeta a una de sus lunas
Godot... --headless --path game -- --transfer-test

# Maniobra: planificar, ejecutar y verificar la orbita final
Godot... --headless --path game -- --burn-test

# Viaje a la Luna: ventana, quema, costeo y captura
Godot... --headless --path game -- --moon-test

# Vista del sistema: encuadre de Tierra-Luna y del sistema solar
Godot... --headless --path game -- --system-test

# Diseno: guardar y releer el cohete y las dos naves de ejemplo
Godot... --headless --path game -- --design-test

# Aborto: desprender la capsula, apagar los motores y rechazar el segundo intento
Godot... --headless --path game -- --abort-test

# EVA: salir de la nave apoyada en la Luna, empujar, girar y agotar la mochila
Godot... --headless --path game -- --eva-test

# Piezas nuevas: booster, rueda, globo, aleta, tuberia, aborto y vuelo final
Godot... --headless --path game -- --mixed-test

# HUD: franja de controles y telemetria entran en el viewport, y redaccion
Godot... --path game --quit-after 200000 -- --hud-test     # sin --headless: mide píxeles

# Carrera: un aterrizaje real paga, la cifra se guarda y comprar una pieza la baja
Godot... --headless --path game -- --career-test

# Hub de carrera: saldo, desafios y mejoras leidos de los archivos, sin escribirlos
Godot... --headless --path game res://Scenes/Hub.tscn -- --hub-test

# Rendimiento: fisica por paso, salto en rieles y prediccion contra presupuesto
Godot... --headless --path game -- --perf-test
`

`--autotest` funciona desde la escena principal, porque es el menú el que
delega en `SelfTest` antes de dibujar nada; `--abort-test` corre por el mismo
camino, y `--career-test` también, porque `SelfTest.TryRun` lo despacha junto a
los demás.

Cada autotest imprime una o más líneas con su prefijo y termina en `<NOMBRE> OK`
o `<NOMBRE> FALLIDO`, y devuelve código de salida 0 o 1. Los campos que imprime
cada uno salen de `game/Scripts/SelfTest*.cs`, `Menu.cs`, `Editor.cs` y `Hub.cs`:

| Autotest | Líneas |
| --- | --- |
| `--menu-test` | `MENUTEST botones=<n> titulo="<título>" naves=<n>`, `MENUTEST naves_ejemplo=<id>=<piezas>/<valida> esperadas=<n> piezas_ok=<bool>,..., `MENUTEST ajustes volumen=<n>/<texto> calor=<n>/<texto> warp=<n>/<texto> silencio=<bool> bus=<bool> pantalla_completa=<bool> resolucion=<ancho>x<alto> aplicado="<modo real> <ancho>x<alto>" ancho=<ancho>/<viewport> alto=<alto>/<viewport> margen=<px> guardado=<bool> volumen_ok/calor_ok/warp_ok/silencio_ok/video_ok/alto_ok`, `MENUTEST ajustes_video rotulo="<Aplicado: modo ancho>x<alto>" real="<modo real> <ancho>x<alto>" coincide=<bool> refresco=<bool> ok=<bool>`, `MENUTEST dificultad primero=<nivel> despues=<nivel> guardado=<nivel> preset=<nivel> isp=<n> sistema=<n> marcada=<texto> ok`, `MENUTEST silencio tecla=<bool>/<bool> tras_tecla=<bool> restaurado=<bool> silenciado_otra_vez=<bool> tras_volumen=<bool> guardado=<bool> ajuste=<bool> bus=<bool>`, `MENUTEST geometria ancho=<n>/<viewport> alto=<n>/<viewport> margen=<px> entra=<bool>`, `MENUTEST dificultad medida ancho=<n>/<viewport> alto=<n>/<viewport> margen=<px> entra=<bool>`, `MENUTEST pantallas OK` |
| `--pause-test` | `PAUSATEST inicio_cerrado/etiquetas/tabla_es/claves_filtradas/esc_abre/esc_cierra/esc_reabre/esc_cierra_dos/panel_unico/otra_tecla/abrir_dos/cerrar_dos/tabla_en/remapeo/tecla_mapa`, `PAUSATEST medida ancho=<n>/<viewport> alto=<n>/<viewport> margen=<px> entra=<bool> ok=<bool>`, `PAUSATEST forzado ancho=<n>/<viewport> alto=<n>/<viewport> margen=<px> entra=<bool> ok=<bool>`, `PAUSATEST es=`, `PAUSATEST esperado_es=`, `PAUSATEST en=`, `PAUSATEST tecla_mapa_es=`, `PAUSATEST filtradas=`, `PAUSATEST 8 sandbox boton=<bool> casillas=<n> estado=<bool> tabla_es=<bool> aviso=<bool> indicador="<texto>" indicador_ok=<bool> apagar=<bool> otra_tecla=<bool> esc_cierra=<bool> tabla_en=<bool> alto=<n>/<viewport> margen=<px> entra=<bool> ok=<bool>`, `PAUSATEST 8 es=`, `PAUSATEST 8 esperado=`, `PAUSATEST 8 en=`, `PAUSATEST 9 sandbox_vuelo abre=<bool> partida=<bool> sim=<bool> caida=<n>/<n>/<n> m/s entera=<bool> tanques=<n> lleno=<bool> aviso=<bool> ok=<bool>`, `PAUSATEST 9 aviso="<texto>" esperado="<texto>"`, y el cierre `PAUSATEST OK`/`PAUSATEST FALLIDO` |
| `--autotest` | `AUTOTEST nave/piezas/masa/deltaV`, `AUTOTEST fase/etapa/altura/velocidad`, `AUTOTEST apoapsis/periapsis/periodo` |
| `--editor-test` | `EDITORTEST tienda estados con_saldo/compra/saldo_inicial/bajo/costo/pago/sin_saldo/costo_sin_saldo/rechazada/saldo/intacta/motivo`, `EDITORTEST catalogo_saldo antes/suma/despues/descontado`, `EDITORTEST piezas/etapas/masa/valida/tutorial/tutorial_guardado`, `EDITORTEST familias=..., `EDITORTEST adaptado <id>=<ancho>-><ancho>`, `EDITORTEST catalogo/paleta/seleccionadas/faltan/repetidas/texto`, `EDITORTEST nave_catalogo piezas/valida/faltan`, `EDITORTEST diseno piezas/archivo/igual/valida/aviso`, `EDITORTEST tienda abierta/cerrada/compradas/archivo/releidas/saldo_inicial/gastado/saldo/descontado/registradas/piezas/estado/fondos`, `EDITORTEST tienda rechazo: <motivo>`, `EDITORTEST tienda fallo descuento=[...] sin_registrar=[...] bloqueadas=[...]`, `EDITORTEST desafios archivo/pasos/desafio/aviso`, `EDITORTEST carrera estructura/bloqueado/comprada/permitido/aviso`, `EDITORTEST vuelo estructura/sin_motor/sin_combustible/ambas/volable/lanzable/aviso_sin_motor`, `EDITORTEST ingles_editor medidas/restan_espanol/faltan_ingles/restaurado_espanol/motivo_vacio/ok`, `EDITORTEST ingles_editor barra="<linea de estado en ingles>"`, `EDITORTEST ingles_editor motivo_es="<motivo de la nave vacia en espanol>" motivo_en="<motivo en ingles>"`, `EDITORTEST medidas_pantalla paleta_ancho=<n>/<viewport> paleta_alto=<n>/<viewport> paleta_margen=<px> status_ancho=<n>/<viewport> status_alto=<n>/<viewport> status_margen=<px> separacion=<px> primera="<pieza>" pieza_ancho=<n> pieza_alto=<n> barra_alto=<n> barra_visible=<bool> tapadas=<n> pieza_dentro=<bool> entra=<bool>`, `EDITORTEST aviso_texto aviso="<texto>" mostrado=<bool> salto=<bool> no_barra=<bool> ok=<bool>` |
| `--node-test` | `NODETEST dv/apoapsis_antes/apoapsis_despues/quema` |
| `--band-test` | `BANDTEST estado_limite rechazada/orbita/prediccion/rieles_a_fisica/modo/posicion_finita/velocidad_finita/apoapsis/periapsis` |
| `--transfer-test` | `TRANSFERTEST destinos/dv/salida/viaje_h/espera_h` |
| `--burn-test` | `BURNTEST fase/aplicado/apoapsis_plan/apoapsis_real/error` |
| `--moon-test` | `MOONTEST fase/cuerpo/altura/excentricidad/viaje_h` |
| `--system-test` | `SYSTEMTEST foco_tierra_hijos/luna_px/foco_sol_hijos/pluton_px` |
| `--design-test` | `DESIGNTEST nave="<nombre>" piezas=<n>/<n> masa=<m>/<m> etapas=<n>/<n> valida=<bool>`, `DESIGNTEST ejemplo_piezas=12/12 faltan=ninguna` |
| `--abort-test` | `ABORTTEST torre=<bool> piezas_unidas=<n>-><n> sueltas=<n> escombros=<n> masa=<m>/<m> empuje=<f>-><f>`, `ABORTTEST segundo_aborto=<bool> sueltas=<n> motivo="<texto>"` |
| `--eva-test` | `EVATEST cuerpo/salida/propelente=<>-><>/giro/desplazamiento/consumo=<>/<>`, `EVATEST cuerda cerca=<> m lejos=<> m vuelve_cerca=<bool> vuelve_lejos=<bool> motivo="<texto>"`, `EVATEST agotado=<bool> motivo="<texto>"` |
| `--mixed-test` | `MIXEDTEST nave/piezas/unidas/masa/valida/apoyada`, `MIXEDTEST 1 booster encendido/empuje/etapa/sigue_quemando/liquido_obedecio/ok`, `MIXEDTEST 1b booster subida/velocidad/carga/empuje_tras_apagar/empuja`, `MIXEDTEST 2 rueda rodado/traccion_contacto/sin_contacto/motivo/ok`, `MIXEDTEST 3 globo densidad/sustentacion/gas/vacio/ok`, `MIXEDTEST 4 aleta par/giro/esperado/vacio/ok`, `MIXEDTEST 5 tuberia montada/tanques_extra/tanque/ok`, `MIXEDTEST 5b trasvase etapa/movido/abajo/arriba/masa/centro/segunda/ok`, `MIXEDTEST 5c trasvase_demo arriba/nace_lleno/activa/lanzamiento/quemada/activa/separada/hace_algo/con_hueco/ok`, `MIXEDTEST 6 aborto intacta/unidas/sueltas/escombros/impulso/ok`, `MIXEDTEST 8 rcs empuje=<f>/<f> m/s desplazamiento=<n>/<n> m combustible=<n> t bateria=<n> giro=<n> suelta=<bool> ok=<bool>, `MIXEDTEST 7 vuelo modo/altura/velocidad/escombros/ok`, `MIXEDTEST 9 rcs lateral eje/mapa/teclas/rueda/empuje/desplazamiento/combustible/bateria/giro/sin_propulsores/ok`, `MIXEDTEST 10 tiempo sube/baja/real/piso/otra_tecla/ok`, `MIXEDTEST 11 teclas pausa/destino/ejecutar/transferir/eva/ok`, `MIXEDTEST 11a destino=<nombre>-><nombre>-><nombre|ninguno> aviso/sin_hijos`, `MIXEDTEST 11b ejecutar aviso/motor/sin_nodo/sin_motor`, `MIXEDTEST 11c transferir aviso/sin_destino/en_suelo`, `MIXEDTEST 11d eva sale/vuelve/sin_tripulacion`, `MIXEDTEST 12 teclas_vuelo separar/lanzar/abortar/trasvasar/flota/ok`, `MIXEDTEST 12a separar etapa/sueltas/escombros/sin_etapa/otra_tecla/ok`, `MIXEDTEST 12b lanzar apoyada/modo/motor/foto/vuelve_apoyada/altura/ok`, `MIXEDTEST 12c abortar aviso/sueltas/impulso/escombros/rechazo/ok`, `MIXEDTEST 12d trasvasar aviso/abajo/arriba/rechazo/ok`, `MIXEDTEST 12e flota aviso/activa/sin_flota/sin_naves/ok`, `MIXEDTEST 13 nodo crea/ejes/sin_pulsar_n/borrar/suelo/otra_tecla/ok`, `MIXEDTEST 13a nodo prograde/radial/deriva_orbita/avi_crear/aviso/suelo`, `MIXEDTEST 13b paracaidas despliega/aviso/area/otra_tecla/rechazo/ok`, `MIXEDTEST 14 vista zoom/editor/ok`, `MIXEDTEST 14a zoom dos_mas/dos_menos/tope/piso/otra_tecla/ok`, `MIXEDTEST 14b editor escena/otra_tecla/ok`, `MIXEDTEST 15 sonda suelta/flota/distancia/aviso/otra_tecla/ok`, `MIXEDTEST 15a trasvase sola/sin_atraque/acoplada/razon/par/movido/ok`, `MIXEDTEST 16 ventana salto/plan/espera/saltado/llego/warp/aviso/ok`, `MIXEDTEST 16a ventana sin_plan aviso/saltado/reloj/G_sin_shift/otra_tecla/ok`, `MIXEDTEST 17 remapeo fabrica/ata/fabrica_muda/nueva_hace/escala/conflicto/conflicto_intacto/reservada/reservada_intacto/guardado/restaurado/ok` |
| `--revert-test` | `REVERTTEST 1 corto transcurrido/habilitado/largo_cerrado/restaurado_t/modo/posicion_error/combustible_gastado/combustible_error/abandonado/profundidad/instancia_nueva/ok`, `REVERTTEST 2 largo.../igual_al_corto`, `REVERTTEST 3 corte.../rechazo`, `REVERTTEST 3 motivo="..."`, `REVERTTEST 4 tecla f4/antes_de_30s/restaurado_t/otra_tecla/pila_vacia/ok`, `REVERTTEST 5 limite cortes/profundidad/foto/ok`, y el cierre `REVERTTEST OK`/`REVERTTEST FALLIDO` |
| `--hud-test` | Una familia por primer token después de `HUDTEST`: `ancho/alto/lineas`, `faltan`, `ingles`, `ingles_telemetria`, `ingles_nucleo`, `ingles_avisos`, `ingles_marcas`, `ingles_vuelo`, `piloto`, `telemetria`, `ruedas`, `energia`, `piezas`, `booster`, `paracaidas`, `dificultad_paracaidas`, `torre`, `carenado`, `acople`, `anclaje`, `dano`, `texto`, `renglones`, `bitacora`, `bitacora_ancho`, `bitacora_podado`, `redaccion`, `mapa`, `mapa_ancla`, `mapa_solape`, `mapa_banda`, `franja_centro`, `franja_pixeles`, `aviso`, `nombres`, y el cierre `HUDTEST OK`/`HUDTEST NO_MEDIDO`/`HUDTEST FALLIDO`. La cuenta de familias, las líneas de cada una y el comando que las mide, ver «Qué emite `--hud-test`» |
| `--career-test` | `CAREERTEST inicio/plataforma/premio/esperado/ancla/impacto/aterrizo/suave/saldo/misiones/apoyo_sin_premio/cambio_sin_premio/salto/salto_pico/salto_sin_premio/pago/guardado/visible/linea="Fondos: <n> creditos"`, `CAREERTEST compra=<id> precio=<n> saldo=<n> descontado=<bool>`, `CAREERTEST desafios activo=<id>,<id>,<id>,<id> sembrado=<n> nombra=<bool> idioma=<idioma>` y `CAREERTEST desafios camino=<bool> linea="Desafio <nombre>: <paso o estado>"`, `CAREERTEST desafios rotacion=<bool> siguiente=<id> aviso="<Desafio|Challenge> <nombre>: <completado|complete> <Desafio|Challenge> <nombre>: <paso o estado>" idioma=<idioma>` y `CAREERTEST hud liberado=<bool> idioma=<idioma>`, y `CAREERTEST desafios idioma es=<bool> linea_es="Desafio <nombre>: <paso o estado>" en=<bool> linea_en="Challenge <nombre>: <paso o estado>" foto=<bool> restaurado=<bool> idioma=<idioma>` (el camino se recorre primero en castellano y después en inglés sobre el mismo dato; `foto` es la línea castellana comparada contra el literal que mostró la ventana real y `restaurado`, que el idioma de entrada quedó restituido para las banderas siguientes), `CAREERTEST llegada suave desde=<n> tope=<v> impacto=<v> aterrizo=<bool> paso=<bool> cierra=<bool>` y `CAREERTEST llegada dura desde=<n> tope=<v> impacto=<v> aterrizo=<bool> paso=<bool> cierra=<bool>` (las dos `llegada` son el paso de impacto del regreso medido en la escena: la suave toca por debajo de la tolerancia, cumple el paso y cierra el desafío; la dura toca por encima, no lo cumple y el desafío no avanza) (`liberado` es la liberación de los tres HUD que leen el texto de los desafíos; si falta, la corrida imprime `liberado=False`, sale con código 1 y Godot avisa de 3 RIDs «Canvas» y 3 instancias de ObjectDB filtradas) |
| `--hub-test` | `HUBTEST saldo archivo=<n> en_archivo=<bool> pantalla=<bool> misiones=<bool> ok=<bool>`, `HUBTEST desafios catalogo=<n> nombres=<bool> cumplido=<bool> pendientes=<bool> activo=<bool> ok=<bool>`, `HUBTEST mejoras total=<n> ramas=<n> nombres=<bool> comprada=<bool> sin_comprar=<bool> ramas_ok=<bool> global=<bool> ok=<bool>`, `HUBTEST escritura intacta=<bool> sin_carrera=<bool> no_rompe=<bool> aviso=<bool> listas=<bool> archivos_ausentes=<bool>`, `HUBTEST acciones botones=<n> ok=<bool>`, `HUBTEST medida ancho=<n>/<viewport> alto=<n>/<viewport> margen=<px> entra=<bool>`, y el cierre `HUBTEST OK`/`HUBTEST FALLIDO` |
| `--base-test` | `BASETEST escena nave/piezas/cuerpo/seca/apoyada/valida/anclada/zona/ok`, `BASETEST anclar accion/anclada/zona/motivo/ok`, `BASETEST guardado archivo/anclada/modo/cuerpo/posicion_error/zona/ok`, `BASETEST servicio distancia/apoyada/zona_inicial/reparaciones/integridad/zona/accion/motivo/combustible/base/masa/anclada/ok` (la visitante entra dañada: la zona ofrece `Reparar desde base`, repara hasta dejarla sana y sólo entonces ofrece `Reabastecer desde base`), `BASETEST rechazo distancia/zona/servicio/ok`, `BASETEST rechazo motivo/ok` (la visitante a 6 m contra un máximo de 5 m: `servicio=False` y `zona="Soltar base"`, el motivo de la regla `está a 6.0 m y el máximo es 5 m` en la línea `motivo`, y ningún tanque movido), `BASETEST soltar accion/anclada/zona/motivo/ok` |
| `--save-test` | `SAVETEST 1 vigente cuerpo/posicion_error/dentro/ok`, `SAVETEST 2 roto archivo_fuera/cargado_de/cargado_a/dentro/posicion_error/velocidad_error/ok`, `SAVETEST 3 vuelo guardado/archivo/fuera/combustible_gastado/alejado/etapa/cargado/combustible_error/posicion_error/tiempo_error/etapa_cargada/piezas_pegadas/borrado/aviso_carga/ok`, `SAVETEST 4 tabla otra_tecla/sin_partida/aviso/ok`, `SAVETEST 5 danado/naves/aviso/sin_naves/aviso/escena_intacta/ok`, `SAVETEST 6 tutorial nuevo/guardado/releido/sin_bloque/ok`, `SAVETEST 7 arranque nueva/continuar/tutorial_nueva/tutorial_continuar/ok`, `SAVETEST 8 f9 mundo_sesion/archivo/cargado/sistema/tierra_cargada/tierra_archivo/tierra_sesion/perfil/reescrito/borrado/aviso/ok`, `SAVETEST 9 sandbox guardado/cargado/otras_apagadas/v4/piezas/borrado/ok`, y el cierre `SAVETEST OK`/`SAVETEST FALLIDO` |
| `--mar-test` | `MARTEST orden=<mar,terreno>/esperado/ok`, `MARTEST mar_radio/radio/nivel`, `MARTEST muestras/tapadas/destapadas/cierre` |
| `--teleport-test` | `TELEPORTTEST 1 tierra cuerpo/modo/radio/esperado/altura/velocidad/longitud/motivo/ok`, `TELEPORTTEST 2 mar muestras/mojadas/porcentaje/nivel/radio/esperado/modo_apoyo/modo_paso/ok`, `TELEPORTTEST 3 rechazo motivo/modo/quieta`, y el cierre `TELEPORTTEST OK`/`TELEPORTTEST FALLIDO` |
| `--fleet-test` | `FLEETTEST 1 abandono empuje/giro/traccion/traslado/activa/lateral/giro_medido/combustible/caida/ok`, `FLEETTEST 2 relevo segunda/tercera/vuelta/orden/limpieza_sigue/valida/motivo/ok`, `FLEETTEST 3 a pie salida/fuera/empuje/giro/traccion/traslado/campos_limpios/combustible/giro_medido/deriva/apoyada/ok`, `FLEETTEST 4 carga empuje/giro/traccion/traslado/campos_limpios/anterior_limpia/lateral/giro_medido/combustible/caida/ok`, `FLEETTEST 5 mando empuje/giro/traccion/traslado/copia_sin_cambios/ok`, `FLEETTEST 5b continuar naves=<n> piezas=<n> individual=<n>/<n> archivo_borrado=<bool> ok=<bool>`, `FLEETTEST 5c arranque archivo/flota/sobre/version_futura/rechazo/individual/nueva/archivo_borrado/ok`, `FLEETTEST 5d ajuste/partida/calor/esperado/paracaidas/relevo/tras_relevo/ok`, `FLEETTEST 5e piloto ascenso=<bool>/<bool> quema=<bool>/<bool> transferencia=<bool>/<bool> anterior_quieta=<bool> relevo=<bool> ok=<bool>`, `FLEETTEST 5f sandbox dos_naves/tras_relevo/nave_nueva/ok`, `FLEETTEST 5g plan nodo=<bool>/<bool> transferencia=<bool>/<bool> prediccion=<bool>/<bool> vuelta_limpia=<bool> relevo=<bool> ok=<bool>`, `FLEETTEST 5h bitacora tras_salida=<texto> tras_carga=<texto> activa_conserva=<bool> muestras=<n> ok=<bool>`, `FLEETTEST 6 mapa naves=<n>/<n> activa=<n> tenues=<n> separadas=<bool> ok=<bool>`, `FLEETTEST 7 sistema naves=<n>/<n> activa=<n> tenues=<n> separadas=<bool> vista=<bool> ok=<bool>`, y el cierre `FLEETTEST OK`/`FLEETTEST FALLIDO` |
| `--color-test` | `COLORTEST piezas=<n>/<n> primera=#RRGGBB segunda=#RRGGBB tercera=#RRGGBB catalogo=#RRGGBB distintos=<bool> colores_propios=<bool> usa_catalogo=<bool> ok=<bool>`, y el cierre `COLORTEST OK`/`COLORTEST FALLIDO` |
| `--perf-test` | `PERFTEST fisica=<n> us/paso rieles=<n> us/salto prediccion=<n> ms cuerpos=<n>` |
| `--click-test` | `CLICTEST marco centro=<x>,<y> nave=<x>/<y> m error=<n> m`, `CLICTEST 1 sin_alt desplegado=<bool> aviso="<texto>" ok=<bool>`, `CLICTEST 2 desvio_200 desplegado=<bool> aviso="<texto>" ok=<bool>`, `CLICTEST 3 alt_clic desplegado=<bool> aviso="<texto>" ok=<bool>`, y el cierre `CLICTEST OK`/`CLICTEST FALLIDO` |

El reparto de las banderas no se escribe a mano: `pwsh tools/verify.ps1
-ListarEscenas` imprime la lista que corre la verificación, una bandera por línea
y en el orden de las escenas. La cuenta de usos se comprueba con
`Select-String -Path game/Scripts/*.cs -Pattern '"--[a-z0-9-]+"' -AllMatches`,
que hoy devuelve treinta coincidencias para veintinueve banderas únicas
(`--editor-test` aparece dos veces, una por cada `Array.IndexOf` de `Editor.cs`);
`SelfTest.TryRun` despacha veinticinco de ellas, `Menu.cs`, `Editor.cs` y
`Hub.cs` agregan una cada uno y `--perfil` es la modificadora que lee la escena
de perfil. Las escenas que corre la verificación son veintiocho: las
veinticinco de `SelfTest.cs` más `--menu-test`, `--editor-test` y `--hub-test`.

Los valores numéricos no están verificados en este documento: dependen de la
máquina y del balance del catálogo, y nada en el repositorio los compara. Lo
verificable es la forma de la salida, el texto `OK`/`FALLIDO` y el código de
salida. Una muestra vieja decía `AUTOTEST fase=Done...` sin las líneas de
`nave`/`masa` ni el campo `tutorial` del editor: los campos cambiaron y la
muestra quedó atrás, por eso no se congela ninguna.

### Qué cuenta cada campo de `--editor-test`

La primera línea no habla del catálogo: `piezas` cuenta la nave que arma el
autotest. Son cinco colocaciones (`engine_hawk`, dos `tank_2x4`, `probe_core` y
`parachute_2x1`) y con la simetría activa cada colocación agrega su reflejo, así
que `piezas=10` son diez instancias y cinco piezas distintas. Cuántas piezas
ofrece el catálogo lo informa la línea `catalogo`.

Forma de la salida. Los conteos siguen el tamaño del catálogo,
`PartCatalog.All.Count`, que hoy da 30: `catalogo`, `paleta` y `seleccionadas`
valen 30 y las dos partes de `piezas=<colocadas>/<catálogo>` también.

`
EDITORTEST catalogo_saldo antes=<n> suma=<n> despues=<n> descontado=<bool>
EDITORTEST catalogo=<n> paleta=<n> seleccionadas=<n> faltan=ninguna repetidas=0 texto=ok
EDITORTEST nave_catalogo piezas=<n>/<n> valida=True faltan=ninguna
EDITORTEST diseno piezas=<n>/<n> archivo=True igual=True valida=True aviso="Diseno cargado (<n> piezas)."
`

Un registro anterior de esta sección mostraba los conteos del catálogo previo a
`base_core_2x2`. La cifra no se congela: se recalcula con el comando de
`catalogo`, y un número viejo en esta muestra no es evidencia de nada.

- `catalogo_saldo`: la compra suelta del catálogo, la que hace el autotest para
  desbloquear las piezas que no entrega una mejora. `antes` es el saldo antes de
  ese bucle, `suma` la suma de `CareerRules.PriceOf` de las compras aceptadas
  (las que ya entregó una mejora no se cobran y no entran en la cuenta),
  `despues` es el saldo al terminar y `descontado` exige `suma > 0` y que
  `antes - suma` coincida con `despues` dentro de `1e-6`. Se imprime antes del
  resto y entra en el veredicto: con un `Buy` que no descuenta, el autotest
  cierra con `EDITORTEST FALLIDO: saldo del catalogo: bajo <n> y debia bajar <n>`.
- `catalogo`: `PartCatalog.All.Count`. Da 30 también con
  `Select-String -Path src/Ors.Core/Parts/PartCatalog.cs -Pattern '^\s+Id = "'`,
  que devuelve 30 coincidencias.
- `paleta`: botones que construyó el editor. Tiene que igualar `catalogo`; si
  falta una pieza, el autotest falla.
- `seleccionadas`: piezas que quedaron elegidas al pulsar cada botón, uno por
  uno, por el mismo manejador que el clic del jugador.
- `faltan`: identificadores del catálogo que no tienen botón. `ninguna` es el
  valor esperado; si no, lista los ids.
- `repetidas`: botones que dejaron la selección anterior en vez de elegir la
  suya. `0` significa que cada botón selecciona una pieza distinta.
- `texto`: compara la etiqueta de cada botón con el `DisplayName` de la pieza
  elegida. `ok` cuando coinciden todas; si no, lista las etiquetas malas.
- `nave_catalogo piezas=<colocadas>/<catálogo>`: instancias colocadas al armar
  una nave con cada pieza una vez. `faltan=ninguna` cuando el catálogo entero
  quedó en la nave y `valida` es el veredicto de `PartStructure`.
- `diseno piezas=<releídas>/<guardadas>`: ida y vuelta por F5 y F9.
  `archivo=True` si el archivo se escribió, `igual=True` si id, posición y
  rotación coinciden en orden, `valida=True` si la nave releída valida y
  `aviso` es el texto que el editor muestra al cargar.
- `ficha_deltav`: el delta-v propio de la pieza elegida, en la ficha del editor.
  `booster` afirma la cifra del booster sólido —225 s × 9,8 m/s² × ln(10 t / 2 t)
  = 3548,8 m/s, que la ficha redondea a `delta-v propio 3549 m/s sin carga`— y que
  la línea sigue nombrando la pieza (`Pieza: Booster`) y su desbloqueo; `separador`
  afirma que una pieza sin empuje ni combustible propio no muestra una cifra sino
  el motivo (`delta-v propio: solo en un motor con tanque propio`) y que no queda
  el sufijo ` m/s sin carga`. `PartDefinition.DeltaVCapacity` es el delta-v ideal
  del propelente de la propia pieza con su propio motor y sin carga útil, así que
  sólo es distinto de cero cuando la pieza es motor y tanque a la vez: hoy, sólo
  `booster_solid_1x2`. Se imprime antes del veredicto y entra en él: sin la cola en
  la ficha, `--editor-test` cierra con
  `EDITORTEST FALLIDO: ficha de pieza: falta el delta-v propio o aparece una cifra donde no hay propelente`.

- `aviso_texto`: el aviso que dispara la tecla `C` sobre una pieza pintada, tal como queda publicado en la barra de estado. `aviso` es el texto del aviso, `mostrado` que la barra empiece por ese texto, `salto` que lo separe de la ficha con un salto de línea de verdad y `no_barra` que el texto publicado no traiga ni una barra invertida ni un acento grave. Entra en el veredicto del autotest: con el separador escrito en otro lenguaje, `--editor-test` cierra con `EDITORTEST FALLIDO: aviso: la barra no pone el aviso en su propia linea con un salto de verdad`.

### Qué vigilan `--menu-test` y `--design-test`

El menú arma dos columnas: la de las acciones del jugador y una segunda a su
derecha con un rótulo y un botón por nave de `game/Scripts/ExampleShips.cs`, que
se lanzan sin pasar por el editor. `--menu-test` lo comprueba sobre la escena
real, no sobre una copia: `botones` cuenta los botones de la columna principal
(siete, con el de `Carrera` que agregó el ítem 572) y `naves` cuenta los hijos de
la columna de ejemplos menos su rótulo, que
no es un botón; ese número tiene que igualar `ExampleShips.All.Count`.
`naves_ejemplo` arma cada nave con la misma API de piezas que el editor, la
valida y la informa separada por comas con el id de la nave y cuatro campos:
las piezas armadas, la validez estructural, la composición esperada y si coincide.
`esperadas` se escribe a mano en el autotest (`servicio` = 13 piezas, `carga` = 8;
el origen único de esos dos números es `expectedParts` en `game/Scripts/Menu.cs`)
y no se lee de `ExampleShips`, porque un conteo tomado de la misma lista que arma
la nave no compara nada; `piezas_ok` dice si el conteo real da ese número. El
autotest falla si una nave no valida, si falta un botón o si una nave pierde una
pieza: perder una punta no invalida la estructura, así que el número es lo único
que lo delata.

`
MENUTEST botones=6 titulo="<título>" naves=2 idioma_arranque=<idioma> lema="<lema>"
MENUTEST naves_ejemplo=<id>=<piezas>/True esperadas=<n> piezas_ok=<bool>,<id>=<piezas>/True esperadas=<n> piezas_ok=<bool>
MENUTEST OK
`

`--design-test` recorre tres naves por la ida y vuelta de archivo: el cohete de
demostración (`DemoRocket`) y las dos de ejemplo. La línea `nave="<nombre>"` dice
cuál se está midiendo, y `piezas`, `masa`, `etapas` y `valida` comparan la copia
releída contra la original; una nave de ejemplo que no sobreviva el guardado
rompe el autotest igual que el cohete de demostración.

`
DESIGNTEST nave="Demostracion" piezas=<n>/<n> masa=<m>/<m> etapas=<n>/<n> valida=True
DESIGNTEST nave="Nave de servicio" piezas=<n>/<n> masa=<m>/<m> etapas=<n>/<n> valida=True
DESIGNTEST nave="Carga pesada" piezas=<n>/<n> masa=<m>/<m> etapas=<n>/<n> valida=True
DESIGNTEST ejemplo_piezas=12/12 faltan=ninguna
DESIGNTEST OK
`

La última línea cierra la deuda de cobertura de piezas. La auditoría de
`analisis/COBERTURA-PIEZAS.md` dejó doce piezas que sólo aparecían en autotests,
sin ninguna nave de ejemplo que las mostrara al jugador: `tank_2x8`, `tank_4x8`,
`engine_titan`, `engine_valiant`, `engine_frontier`, `rcs_thruster`,
`strut_1x4`, `gravity_ring_4x2`, `fairing_2x2`, `nose_cone_2x2`,
`heat_shield_2x1` y `landing_leg`. `ejemplo_piezas` cuenta cuántas de esas doce
están montadas entre las dos naves de ejemplo y `faltan` nombra las que no, o
`ninguna`. El doce sale de la lista fija del autotest y no del catálogo: si
alguien quita una nave o una pieza de su composición, el renglón lo delata
aunque el catálogo no cambie.

Los conteos de `piezas` siguen la composición de cada nave (diez colocaciones
en el cohete de demostración —siete de la pila, dos aletas y el puerto—, trece
en la nave de servicio y ocho en la de carga, una por llamada a `AddPart`), y
`masa` y `etapas` cambian con el balance del catálogo. Por eso la muestra deja
los números como forma y no los congela.

### Qué vigila `--hud-test`

- Franja de controles: mide ancho y alto reales de la etiqueta con la fuente del tema contra el viewport en sus dos estados de alto (sin EVA y con la línea de EVA), y exige que ambos entren, que el bloque de EVA aparezca solo con el tripulante afuera y que no falte ninguna tecla. La vuelve a medir con el idioma en inglés: ninguna de las doce palabras que delatan castellano (`acelerador`, `giro`, `ruedas`, `etapa`, `lanzar`, `abortar`, `tiempo`, `destino`, `traslacion`, `paracaidas`, `trasvasar`, `editor`) puede quedar en la franja, cada frase `hud.controls.*` de la tabla tiene que estar con el texto que la tabla da en inglés, y la medición en inglés también tiene que entrar en el viewport. Al volver al español, el texto y el alto medidos tienen que ser iguales a los de la medición anterior: cablear la tabla no cambió lo que el jugador ya leía.
- Telemetría: mide ancho y alto de la etiqueta de telemetría contra el viewport en siete vuelos reales (paracaídas, sin paracaídas, Luna, aleta, piezas, sistemas y pilotos) y exige `entra=True` en cada uno.
- Aviso y telemetría: el aviso se apoya debajo del alto medido de la telemetría (`Hud.PlaceMessage`) y la escena mide los dos rectángulos con la fuente del tema en los dos extremos del alto medido —el vuelo de piezas (`alto=321/720`) y el de la Luna (`alto=159/720`)—, con un aviso real visible. Exige cero intersección entre los dos rectángulos, una separación mínima de 8 px (los dos contornos de 4 px de `Hud.CreateLabel`), que el aviso entre en el viewport y que no se cruce con la franja de controles. Antes el aviso estaba en un `y` fijo (168) y caía dentro de la columna de texto en los dos casos: `telemetria_fin=335` contra `aviso_y=168`, y `telemetria_fin=173` contra `aviso_y=168`.
- Fondos de la carrera: sobre el mismo descenso con paracaídas se pone `Hud.CareerText = Hud.FundsLine(CareerRules.StartingFunds)` y se vuelve a medir; exige que la medición entre en el viewport y que el texto contenga `Fondos: 1200 creditos`, el formato que produce `Hud.FundsLine` (`\nFondos: <n> creditos`, sin acentos), y después limpia el campo para no cambiar los anchos ya medidos. No es un vuelo nuevo: la cifra se suma a la telemetría del vuelo que ya estaba medido, y en la escena el campo lo llena `Main` con `Hud.FundsLine(_income?.Career.Funds)`.
- Línea de descenso: exige que aparezca en los dos descensos con aire y que falte en el vacío de la Luna, con los tres vuelos en modo `Physics` para que la ausencia no se deba a otro motivo.
- Línea de aletas: exige que aparezca solo en el vuelo con aleta montada, en su variante más ancha (`alabeando=True`) y con par positivo (`par` en kNm) publicado por el último paso.
- Tracción con carga real: sobre una cápsula apoyada en la Luna con una `wheel_1x1` y una `battery_1x1`, la línea de ruedas que ve el jugador se parte en sus dos celdas y la nave tiene que haber llegado a modo `Landed` (`apoyada=True`); la tracción esperada se calcula con el núcleo, contando las ruedas unidas con `TractionRules.IsWheel` y pasando masa total, gravedad local y ese número a `TractionRules.WheelLoad` y luego a `TractionRules.WheelThrust` con `onGround` verdadero, y la primera celda tiene que ser exactamente `Ruedas: traccion <n> tf` con dos decimales, una tracción positiva y distinta de `TractionRules.WheelMass`, la referencia de la rueda sola que se publicaba antes; la segunda celda es el estado y `entra` exige que el texto medido entre en el viewport. La carga ya no comparte esa línea: salió a la línea de energía.
- Energía sin ruedas: sobre una nave con cápsula y `battery_1x1`, sin ninguna rueda y con la carga de la batería fijada a mano, exige que la línea aparezca igual (`sin_ruedas=True`) y que sus dos celdas sean exactamente las del núcleo: `Energia: <carga>/<capacidad> unidades`, con los números tomados de `Vessel.PowerStored` y `Vessel.PowerCapacity`, no una copia, y `generacion <n> unidades/s` con dos decimales de `Vessel.PowerGeneration`; la medición tiene que entrar en el viewport. Antes la carga vivía dentro del bloque de ruedas, así que una nave con batería y sin ruedas no la publicaba.
- Una línea por pieza nueva: una nave con `probe_core`, `rcs_thruster`, `gravity_ring_4x2` y batería, sin ruedas, se mide con las tres piezas unidas y después desprendiendo cada una. La línea de sonda pide dos celdas, `Sonda: masa <n> t` y `genera <n> unidades/s`, con la masa seca y la generación de la definición; la de RCS pide cinco, `RCS: 1 propulsor`, `empuje <n> tf`, `autoridad <n>`, `combustible etapa <n> t` y el estado `sin combustible`, con el empuje declarado de la pieza, `Sim.ReactionAuthority` y el combustible de la etapa activa que el núcleo ya resuelve; la del anillo pide tres, `Anillo: giro <n> rad/s` con tres decimales, `gravedad <n> m/s2` y `girando`, con el giro logrado activando la zona real del anillo, no una bandera, y la gravedad evaluada en su borde por `ArtificialGravity`. Cada pieza desprendida tiene que hacer desaparecer su línea y las cuatro mediciones tienen que entrar en el viewport. La del paracaídas es la cuarta línea de pieza, pero no entra en ese vuelo: se mide aparte, en la viñeta siguiente.
- Línea del paracaídas: sobre una cápsula con `parachute_2x1` a 1.000 m sobre la Tierra se mide el mismo vuelo plegado y desplegado, y se exigen dos textos exactos y distintos: `Paracaidas: 1 plegado`, con el área nominal de la pieza y el rango de apertura de `ParachuteRules`, y `Paracaidas: 1 desplegado`, con el área efectiva de la fase en curso (a esa altura, la media apertura, que publica `apertura parcial`), contrastada contra `ParachuteRules.EffectiveDeployedArea` y no contra una copia del formateo. Sin la pieza unida la línea tiene que faltar; forzar el estado a plegado con la pieza desplegada tiene que cambiar la primera celda, y devolver el despliegue tiene que reproducir el texto medido. El ancho de las dos variantes se mide con la fuente del tema y las mediciones plegada, desplegada y sin pieza tienen que entrar en el viewport.
- Torre de escape y carenado: sobre una nave con `escape_tower_1x2` a 1.000 m sobre la Tierra se mide la torre armada, la misma nave con `HasControl` en falso y la torre desprendida; la primera celda es `Torre: 1 torre` y la segunda, `armada`, `armada, sin poder abortar` con el motivo que devuelve `AbortRules.CanAbort` en una tercera celda, o `usada o desprendida`, que es el único rastro que el núcleo deja del uso único. El carenado se mide puesto dos veces —con la velocidad base de `FairingSplit.SeparationSpeed(1.0)` y con la que publica el simulador después de subir `FairingForceMultiplier` a 2,0, que delata un HUD que copiara el default— y después separado por `SeparateFairing`, con `Carenado: 1 puesto` y `Carenado: separado`; `aplicada` exige que los escombros salgan exactamente a la velocidad publicada. Las dos líneas faltan en el vuelo de piezas, que no lleva ninguna de las dos piezas, y las cuatro mediciones de cada familia tienen que entrar en el viewport.
- Línea de acople: sobre dos vuelos reales a 200 km sobre la Tierra, uno con `docking_port_1x1` y otro sin él, se fijan a mano la distancia entre puertos, la velocidad relativa y el error de ejes, y cada caso tiene que fallar por una sola condición con el texto que ve el jugador: `Acople: en rango` con las tres cumplidas, `Acople: falta <n> m` sólo por distancia, `Acople: acerca <n> m/s` sólo por velocidad y `Acople: gira <n> grados` sólo por ángulo, cada cifra contrastada contra `DockingRules.Evaluate` para el mismo par de naves y no contra una copia del formateo. El umbral de presentación tiene su borde: a 60 m entre puertos la línea falta y a 49 m aparece con lo que falta para llegar a los 2 m de la regla, y `umbral=True` exige las dos mitades. La línea tampoco existe sin puerto propio ni sin otra nave en la flota, aunque la geometría esté en rango (`sin_puerto`, `sin_vecina`). La prueba muerde por el camino real: con el par en rango se acerca la otra nave demasiado rápido y `forzado` exige que la línea deje de decir `en rango` y pase a `acerca`, con ese texto en `linea_forzada`; al restaurar la geometría `restaurado` exige que vuelva el texto medido. Las seis mediciones (los cuatro casos, sin vecina y sin puerto) se miden con la fuente del tema y todas tienen que entrar en el viewport. No hay una segunda copia de los umbrales: `DockingRules.Evaluate` es la única medición de las tres condiciones y `CanDock` la consume, así que el HUD sólo formatea lo que la regla midió.
- Redacción: sobre el mismo texto medido, comprueba unidades en descenso, empuje, ruedas, globo y energía, que el modo no repita el paréntesis, fases en español sin nombres internos, todos los valores del enum cubiertos y ausencia de acentos. Sobre una nave con globo a 1.000 m sobre la Tierra se exigen los cuatro estados del globo como textos distintos: `sustentando` lleno, `sin sustentacion (bolsa purgada)` después de `BalloonRules.TryDeflate` con la reserva intacta (la línea sigue diciendo `sustentacion 90 s`), `sustentando` al volver a inflarlo con `TryInflate`, `desinflado` con la reserva en cero, y `sin sustentacion (hace falta atmosfera)` con el mismo globo inflado sobre la Luna; `motivos_distintos` exige que las tres causas sin sustentación no compartan frase.
- Piloto automático: comprueba que la marca aparezca en vuelo, desaparezca al llegar a la fase final y no exista sin piloto.
- Marca de anclaje y su convivencia con el piloto: sobre la misma cápsula apoyada en la Luna se mide primero con la nave anclada y el piloto de ascenso emitiendo su marca, y después suelta; exige que `anclada` sea verdadero en el momento de la medición, que la marca `[anclada]` salga en el caso anclado junto con la del piloto (`piloto=True`), que las dos mediciones entren en el viewport y que al soltar la nave la marca falte (`suelta_marca=False`). El caso `anclada` de telemetría informa ese mismo texto medido, no uno aparte.
- Daño visible: sobre esa misma cápsula apoyada en la Luna, con la integridad de la pieza en 0,4, la nave anclada y el piloto de ascenso emitiendo su marca, exige que la línea de modo traiga `[dano:`, el nombre de la pieza sin acentos (`Capsula pequena`) y su porcentaje (`40%`), que conviva en la misma línea con `[piloto automatico]` y `[anclada]`, que la medición entre en el viewport y que al devolver la integridad a 1 tanto la marca como el nombre de la pieza falten. Antes `PartInstance.Integrity` no se publicaba en ninguna línea y el renderer pinta por categoría, así que una pieza al 40 % volaba sin aviso.

- Bitácora de vuelo: el `TelemetryRecorder` guarda una muestra por segundo y hasta hoy la leían sólo las pruebas; el HUD publicaba cinco agregados y el historial no tenía lector. Sobre un vuelo real de tres muestras a 100 km sobre la Luna, el panel abierto con `F1` tiene que mostrar más de un renglón (`renglones` igual a los que devuelve `TelemetryRecorder.Log`), la última fila tiene que ser exactamente `Hud.LogLine` de la muestra más nueva y el encabezado `Bitacora: <n> de <n> muestras`. Nueve muestras más llevan el historial a doce y el panel tiene que recortarse a `Hud.LogRowLimit` renglones; sin historial dice `Bitacora: sin muestras`; la tecla se comprueba por su tabla (`Main.ApplyLogKey`), con `F1` abriendo y cerrando y otra tecla sin tocarla; y las dos mediciones entran en el viewport y van sin acentos.
- Bitácora podada: el panel recorta el historial con dos topes, `Hud.LogRowLimit` para las muestras y `Hud.LogEventLimit` para los eventos, y hasta el 566 ninguna prueba medía el recorte con el número escrito aparte —`logCapped` decide contra la misma constante que vigila, y los eventos no tenían sonda—. Sobre un vuelo de doce muestras y seis acoples, el texto del panel tiene que mostrar `quedan` igual a 8 y `quedan_eventos` igual a 4, los topes son literales de la escena (`LogRowsTope`/`LogEventsTope`) para que mover el tope del código sea rojo, y tiene que sobrevivir la muestra y el evento más nuevos y haberse descartado los más viejos (`vieja_fuera`, `nueva_dentro`, `evento_viejo_fuera`, `evento_nuevo_dentro`).
- Nombres largos: el renglón del destino, la línea de EVA y el aviso de acople insertan nombres que no escribe el juego —el `DisplayName` que trae el sistema solar del jugador (`SolarSystemLoader.cs:248`) y el nombre que el jugador le pone a la nave o al tripulante—, así que se mide un vuelo con el cuerpo, la nave y el tripulante nombrados con más de doscientos caracteres. El tope es el 78 % del ancho visible menos 8 px de contorno (`Hud.HudWidthShare` y `Hud.OutlineReserve`), aplicado en un solo lugar (`Hud.SetText`), que recorta cada renglón con puntos suspensivos; un renglón que ya entra se escribe igual. La prueba exige que el nombre siga a la vista (`conserva`), que el recorte esté marcado (`recorte`) y que las dos medidas —telemetría y aviso— entren bajo el tope global. Con nombres normales el ancho no cambia: el peor caso medido antes de este tope era 915 px y ninguna línea existente pasa de ahí.
- Etiquetas del mapa: sobre un renderizador real en modo mapa se piden las etiquetas con el viewport del jugador y se miden dos cosas además del recuento. El ancla: el rectángulo del nombre del cuerpo central tiene que quedar a `WorldRenderer.MapLabelBodyGap` del borde del disco que el propio renderizador cuenta (`MapDiscFor`), con un tope de 12 px que es literal de la escena para que subir ese margen no mueva la aserción; se mide en tres casos, órbita, destino fuera del encuadre y nave apoyada, para que el ancla siga al disco cuando cambia la escala. El solape: con la misma cuenta que el renderizador usa para desplazar (`MapLabelGap`), ninguna pareja de etiquetas puede quedar a menos de `MapLabelMargin`; el caso de la nave apoyada sobre el punto del disco donde el mapa escribe el nombre es el que separaba los dos textos por 2,5 px y dejaba uno encima del otro.
- Franja de la telemetría: el mapa se dibuja sobre todo el viewport y la telemetría escribe encima, así que con desafío y tutorial puestos el disco del cuerpo y la marca de la nave activa entraban en el rectángulo del texto y el blanco sólo se leía por el contorno (item 563). La escena arma un vuelo real apoyado en el borde oeste del disco, mide el cruce del disco y de la marca -proyectados con `WorldRenderer.MapDiscFor` y `WorldRenderer.MapPointFor`- contra el rectángulo medido de la telemetría, y lo repite a 1024x600 porque el cruce depende de la altura de la ventana. Después mide la banda que el HUD reserva (`Hud.MeasureTelemetryStrip`): tiene que cubrir el rectángulo del texto con un aire de 0 a 12 px por lado, entrar en el viewport y, sobre blanco puro -el color más claro que el mapa puede poner ahí-, quedar por debajo de 0,20 de luminancia. Los dos topes son literales de la escena para que las constantes del HUD no los muevan. Medición de hoy: `cruce=378x137`, `marca=0x0`, `chico=360x161`, `disco=425`, `texto=802`, `banda=800x283`, `tinta=0,00/0,20`, `aire=8/8`.
- Franja contra el centro de cámara: la nave se dibuja en el centro exacto del área de dibujo (`WorldRenderer.DrawFlight`: `center = size * 0.5`) y la banda de la telemetría es opaca, así que cuando la columna crece con las líneas del vuelo -descenso, órbita, destino, sistemas- baja hasta la fila del centro y, si su línea más larga pasa la columna del centro, la nave queda debajo (item 612). La escena mide la banda con la telemetría del vuelo rico -la nave de piezas, destino elegido, desafío, tutorial y fondos- en las dos ventanas que midió el informe del 610 (1582x853 y 1920x991), convertidas al lienzo en el que miden el HUD y el renderizador por el modo de estirado del proyecto (`canvas_items`: escala = el menor de los dos cocientes ventana/base). La regla es que el centro de cámara quede fuera de la banda, con un halo de 4 px, y que la banda siga cubriendo el rectángulo del texto. Medición de hoy: `banda=10,6 643x445 borde_x=653 centro=668,360 texto=627x429 fuera=True cubre=True` a 1582x853 y `banda=10,6 678x445 borde_x=688 centro=698,360 texto=662x429 fuera=True cubre=True` a 1920x991.
- Píxeles de nave en el centro: `--hud-test` es la única escena que corre después de `_Ready` para medir una captura del viewport (`StartHudSelfTest`), y solo con ventana. Dibuja un `WorldRenderer` propio con el vuelo de la banda dentro de un `SubViewport` propio —la captura del viewport raíz puede devolver un cuadro congelado— y cuenta los píxeles del blanco de la nave en una caja de 41x41 centrada: la corrida en ventana de hoy mide `nave_px=32 banda=10,6 622x445 centro=640,360 tapada=False` a 1280x720, y la misma corrida con el recorte de ancho revertido mide `nave_px=0 banda=10,6 800x445 centro=640,360 tapada=True`. En `--headless` la línea publica `imagen=sin_ventana caja=41 nave_px=no_medido banda=0,0 0x0 centro=640,360 tapada=no_medido ok=no_medido` y la escena cierra `HUDTEST NO_MEDIDO`: no hay framebuffer que leer, así que la regla no se ejerce y no se cuenta como verde (ítem 615).
- Familia que se salta a sí misma: la medición de píxeles vive dentro de `if (DisplayServer.GetName != "headless")` y el veredicto era `headless || shipPixels > 0`, así que en `--headless` publicaba `nave_px=0... tapada=False` sin contar un píxel y la puerta la sumaba como verde (ítem 615). Una regla que no se puede medir se registra como `NO_MEDIDO`: la familia publica `nave_px=no_medido tapada=no_medido ok=no_medido`, la escena cierra `HUDTEST NO_MEDIDO` y `verify.ps1` la informa `no_medido` en la tabla y en el cierre, sin contarla como verde. La geometría (`franja_centro`) sí mide sin ventana y sigue decidiendo; el criterio de píxeles, medido, sigue siendo obligatorio. Desde el ítem 649 la puerta le da ventana a `--hud-test`, así que el cierre `HUDTEST NO_MEDIDO` solo lo ve quien corre la escena a mano en `--headless`; sin ventana no se mide y no se cuenta como verde.
- Líneas de vuelo en inglés: la ventana real mostró cadenas de vuelo en castellano con la interfaz en inglés (items 543 y 555), así que se miden las quince líneas de vuelo que declara `FlightLineProbes` —tripulación, tripulación afuera, desafío, tutorial, paso listo, audio, vistas, telemetría y las cuatro de la bitácora: encabezado, renglón, vacía y descarte (item 572)—. En español cada línea tiene que ser exactamente la foto de la ventana (`espanol_igual=foto`) y llevar dentro sus propios datos; en inglés no puede quedar ninguna de las palabras castellanas que la escena extrae del catálogo con el idioma ya puesto, tiene que aparecer el dato en inglés y su versión castellana no puede quedar (`restan_espanol`, `faltan_ingles`), y el texto tiene que cambiar entre los dos idiomas (`datos_cambian`). Al volver al español la medición tiene que reproducir la foto.
- Bitácora recortada: el evento de acople inserta el nombre de la nave invitada y el panel se apoya contra el borde derecho, así que un nombre largo lo empujaba fuera de la pantalla y encima de la telemetría. El texto del panel entra por el mismo punto que recorta el resto del HUD (`Hud.SetText`), y su ancho es el menor entre el tope global del 78 % y el hueco que deja la telemetría medida (`Hud.LogMaxWidth`, `Hud.Log.cs`). Sobre el vuelo de nombres largos, con la telemetría en su peor ancho, el panel tiene que entrar en el viewport (`entra`) y no cruzarse con la telemetría (`cruce=False`); la línea publica el ancho, el borde izquierdo del panel y el borde derecho de la telemetría. Con un historial de nombres normales el ancho medido no cambia (305 px).

#### Qué emite `--hud-test`

Una fila por familia de línea, agrupadas por el primer token que sigue a `HUDTEST`.
Los campos están transcritos de los `GD.Print` de `game/Scripts/SelfTest.Hud.cs`, en
el orden en que salen; `<n>` es un número, `<bool>` es `True`/`False` y `<texto>` es
texto que produce el HUD, entre comillas en la salida. Las 58 líneas de familia
con prefijo `HUDTEST ` que declara el archivo se reparten en treinta y cinco familias,
más la línea final `HUDTEST OK`/`HUDTEST NO_MEDIDO`/`HUDTEST FALLIDO` y una línea de fallo global,
`HUDTEST FALLIDO: excepcion..., que sólo sale si el autotest lanza. Se comprueba con
`Select-String -Path game/Scripts/SelfTest.Hud.cs -Pattern 'GD.Print\(\$"HUDTEST'`,
que devuelve 59 líneas —las 58 de familia y la de fallo—; repetido con
`-Pattern 'GD.Print\(\$"HUDTEST (\w+)'` y agrupando la captura por primer token,
devuelve treinta y cinco familias más ese grupo `FALLIDO`:
`acople=6, ancho=3, anclaje=1, aviso=2, bitacora=1, bitacora_ancho=1, bitacora_podado=1, booster=1, carenado=1, dano=1, dificultad_paracaidas=1, energia=1, faltan=1, franja_centro=2, franja_pixeles=1, ingles=1, ingles_avisos=2, ingles_marcas=2, ingles_nucleo=2, ingles_telemetria=2, ingles_vuelo=2, mapa=1, mapa_ancla=1, mapa_banda=1, mapa_solape=1, nombres=1, paracaidas=1, piezas=1, piloto=1, redaccion=2, renglones=1, ruedas=1, telemetria=9, texto=1, torre=1`.
Las dos diferencias entre el archivo y la corrida son condicionales. La familia de
`acople` declara seis impresiones y no cinco porque una de ellas, `acople FALLA`,
sólo sale cuando la nave de la partida rápida no tiene puerto de atraque, y la
impresión de `franja_centro` que mide cada ventana vive dentro de un bucle de dos
vueltas, así que en la corrida sale dos veces. Por eso el archivo declara 58 líneas de
familia y la escena emite otras 58 —cinco de `acople` en vez de seis y tres de
`franja_centro` en vez de dos—, y con el cierre la corrida imprime 59
líneas con prefijo `HUDTEST `. El cierre es `HUDTEST OK` cuando todo lo que la
escena imprime se midió, `HUDTEST NO_MEDIDO` cuando la corrida no tuvo framebuffer
(`--headless`) o la captura del viewport no se pudo leer y `franja_pixeles` no
pudo contar píxeles (ítem 615), y `HUDTEST FALLIDO` cuando alguna regla falló. La
tabla de abajo suma las 58 del archivo.

| Familia | Líneas | Campos |
| --- | ---: | --- |
| `ancho/alto/lineas` | 3 | `ancho=<n>/<n> alto=<n>/<n> lineas=<n> con_eva=0 entra=<bool> sin_bloque_eva=<bool>`; con el bloque de EVA, `ancho=<n>/<n> alto=<n>/<n> lineas=<n> con_eva=1 entra=<bool> salida=<bool> bloque_eva=<bool> mas_alto=<bool>`; y el tope global, `ancho peor=<n>/<n> tope=<n> cuota=<n> margen=<n> libre=<n> ok=<bool>` |
| `faltan` | 1 | `faltan=<teclas>`, con `ninguna` cuando no falta ninguna tecla y si no las teclas ausentes separadas por barras verticales |
| `ingles` | 1 | `ancho=<n>/<n> alto=<n>/<n> lineas=<n> entra=<bool> restan_espanol=<literales> faltan_ingles=<claves> restaurado_espanol=<bool> ok=<bool>`, con `ninguna` en los dos primeros cuando no queda castellano y no falta ninguna frase, y si no las palabras o las claves ausentes separadas por barras verticales |
| `ingles_telemetria` | 2 | `plano_ancho=<n>/<n> apoyada_ancho=<n>/<n> mision_ancho=<n>/<n> entra=<bool> restan_espanol=<literales> faltan_ingles=<claves> cifras_iguales=<bool> restaurado_espanol=<bool> ok=<bool>`; y `lineas plano="<texto>" apoyada="<texto>" mision="<texto>"` |
| `ingles_nucleo` | 2 | `torre_ancho=<n>/<n> destino_ancho=<n>/<n> fases_ancho=<n>/<n> entra=<bool> restan_espanol=<literales> faltan_ingles=<claves> espanol_igual=<bool> ok=<bool>`; y `lineas torre="<texto>" destino="<texto>" piloto="<texto>" transferencia="<texto>"` |
| `ingles_avisos` | 2 | `aborto=<bool> cardan=<bool> sin_motor=<bool> espanol_igual=<bool> ok=<bool>`; y `lineas rechazo="<texto>" cardan="<texto>" sin_motor="<texto>" espanol_antes="<texto>" espanol_despues="<texto>"` |
| `ingles_marcas` | 2 | `ancho=<n>/<n> descenso_ancho=<n>/<n> acople_ancho=<n>/<n> entra=<bool> restan_espanol=<literales> faltan_ingles=<claves> estado_descenso=<bool> pieza_dato=<bool> fases_ingles=<bool> cifras_iguales=<bool> restaurado_espanol=<bool> ok=<bool>`; y `lineas modo="<texto>" descenso="<texto>" acople="<texto>" aviso="<texto>" fases="<texto>"` |
| `ingles_vuelo` | 2 | `lineas=<n> restan_espanol=<literales> faltan_ingles=<claves> datos_cambian=<bool> espanol_igual=<foto\|literales> ok=<bool>`, con `ninguna` en los dos primeros cuando no queda castellano y no falta ningún dato en inglés, y `foto` cuando el texto en español de cada línea es el que la ventana mostraba; y `texto="<texto>" texto_es="<texto>"`, con las quince líneas de vuelo que declara `FlightLineProbes` medidas en inglés y en español (las cuatro últimas son la bitácora del ítem 572) |
| `mapa` | 1 | `etiquetas=<n>/3 fuera=<n> cuerpo=<bool> destino=<bool> nave=<bool> nombres="<texto>" borde=<n> fuera_borde=<n> borde_nombrado=<bool> ok=<bool>` |
| `bitacora_ancho` | 1 | `ancho=<n>/<n> borde=<n> telemetria=<n> nombre=<bool> entra=<bool> cruce=<bool> ok=<bool>` |
| `nombres` | 1 | `largo_cuerpo=<n> largo_nave=<n> eva=<bool> ancho=<n>/<n> aviso_ancho=<n>/<n> conserva=<bool> recorte=<bool> ok=<bool>` |
| `mapa_ancla` | 1 | `orbita=<n> borde=<n> superficie=<n> tope=<n> declarada=<n> ok=<bool>`, con la distancia en px entre el borde del disco del cuerpo central y el rectángulo de su nombre en los tres casos, el tope de la escena, el margen que declara el renderizador y el veredicto |
| `mapa_solape` | 1 | `orbita=<n> borde=<n> superficie=<n> hueco=<n> margen=<n> ok=<bool>`, con las parejas de etiquetas que quedan a menos del margen en cada caso, el hueco mínimo observado en px y el margen declarado |
| `mapa_banda` | 1 | `cruce=<n>x<n> marca=<n>x<n> chico=<n>x<n> disco=<n> texto=<n> banda=<n>x<n> tinta=<n>/<n> aire=<n>/<n> tope=<n> ok=<bool>`, con el ancho y el alto del cruce del disco del cuerpo, el de la marca activa y el del caso de ventana chica contra el rectángulo de la telemetría, el borde izquierdo del disco, el borde derecho del texto, el tamaño de la banda reservada, la luminancia del tinte que queda sobre blanco contra su techo, el aire mínimo y máximo de la banda alrededor del texto y el tope declarado |
| `franja_centro` | 2 | `ventana=<n>x<n> lienzo=<n>x<n> banda=<n>,<n> <n>x<n> borde_x=<n> borde_y=<n> centro=<n>,<n> texto=<n>x<n> fuera=<bool> cubre=<bool>`; y `halo=<n> ok=<bool>` con el veredicto de las dos ventanas |
| `franja_pixeles` | 1 | `imagen=<n>x<n>\|sin_ventana\|sin_imagen caja=<n> nave_px=<n>\|no_medido banda=<n>,<n> <n>x<n> centro=<n>,<n> tapada=<bool>\|no_medido ok=<bool>\|no_medido`. Con ventana mide y publica `imagen=1280x720 caja=41 nave_px=32 banda=10,6 622x445 centro=640,360 tapada=False ok=True`, y el número depende del tamaño de la ventana: `97` con 1920x1080 y `94` con la de 1280x720 que abre `tools/verify.ps1` (ítem 649). Sin framebuffer la corrida publica `imagen=sin_ventana caja=41 nave_px=no_medido banda=0,0 0x0 centro=640,360 tapada=no_medido ok=no_medido` y la escena cierra `HUDTEST NO_MEDIDO`; si la captura existe pero no se puede leer, `imagen=sin_imagen` con los mismos `no_medido` (ítem 615) |
| `piloto` | 1 | `marca_en_vuelo=<bool> marca_al_terminar=<bool> sin_piloto=<bool> fase=<fase> ok=<bool>` |
| `telemetria` | 9 | base en `paracaidas`, `sin_paracaidas` y `luna`: `ancho=<n>/<n> alto=<n>/<n> entra=<bool> con_descenso=<bool> aletas=<bool> modo=<modo> caso=<caso>`; el caso `aleta` intercala `alabeando=<bool> par=<n> kNm` antes de `modo`; `piezas`, `sistemas` y `pilotos` traen sólo `ancho=<n>/<n> alto=<n>/<n> entra=<bool> caso=<caso>`; `carrera` trae `ancho=<n>/<n> alto=<n>/<n> entra=<bool> con_fondos=<bool> caso=carrera`; y `anclada` trae `ancho=<n>/<n> alto=<n>/<n> entra=<bool> caso=anclada piloto=<bool> suelta_marca=<bool> modo=<modo>` |
| `ruedas` | 1 | `apoyada=<bool> traccion="<texto>" esperada="<texto>" entra=<bool> ok=<bool>` |
| `energia` | 1 | `sin_ruedas=<bool> cifra="<texto>" esperada="<texto>" entra=<bool> ok=<bool>` |
| `piezas` | 1 | `sonda=<bool> rcs=<bool> anillo=<bool> sonda_oculta=<bool> rcs_oculto=<bool> anillo_oculto=<bool> entra=<bool> ok=<bool>` |
| `aviso` | 2 | `caso=piezas telemetria_fin=<n> aviso_y=<n> cruce=<bool> separacion=<n> entra=<bool> banda=<bool>`; y `caso=luna telemetria_fin=<n> aviso_y=<n> cruce=<bool> separacion=<n> entra=<bool> banda=<bool> margen_min=<n> texto="<texto>" ok=<bool>` |
| `booster` | 1 | `frio="<texto>" encendido="<texto>" agotado="<texto>" ancho=<n>/<n> entra=<bool> falta_sin_pieza=<bool> estados_distintos=<bool> ok=<bool>` |
| `paracaidas` | 1 | `estado=plegado/desplegado linea="<texto>" plegada="<texto>" ancho=<n>/<n> ancho_plegada=<n>/<n> entra=<bool> falta_sin_pieza=<bool> forzado=<bool> restaurada=<bool> ok=<bool>` |
| `dificultad_paracaidas` | 1 | `escena=x<n> factor=<n>/<n> hud=<n>/<n> vuelo=<n>/<n> linea="<texto>" ok=<bool>` |
| `torre` | 1 | `armada="<texto>" sin_mando="<texto>" desprendida="<texto>" motivo="<texto>" ancho=<n>/<n> entra=<bool> falta_sin_pieza=<bool> forzado=<bool> restaurada=<bool> ok=<bool>` |
| `carenado` | 1 | `puesto="<texto>" separado="<texto>" default="<texto>" ancho=<n>/<n> ancho_separado=<n>/<n> entra=<bool> falta_sin_pieza=<bool> aplicada=<bool> celda=<n> escombros=<n> forzado=<bool> restaurado=<bool> ok=<bool>` |
| `acople` | 6 | `en_rango="<texto>" distancia="<texto>" (puertos a <n> m) velocidad="<texto>" (relativa <n> m/s) angulo="<texto>" (error <n> grados) lineas=<bool> distancia_ok=<bool> velocidad_ok=<bool> angulo_ok=<bool>`; `umbral=<bool> a_fuera="<texto>" a_dentro="<texto>" sin_puerto=<bool> sin_vecina=<bool> forzado=<bool> linea_forzada="<texto>" restaurado=<bool> ok=<bool>`; `ancho=<n> distancia=<n> velocidad=<n> angulo=<n> alto=<n> limite=<n> entra=<bool>`; `nave="<texto>" puertos=<n> piezas=<n> masa=<n> ok=<bool>`; `aviso="<texto>" esperado="<texto>" consumado=<bool> masa_antes=<n> masa_despues=<n> motivo="<texto>" viejo="<texto>" forzado=<bool> ok=<bool>`; y `FALLA nave="<texto>" sin puerto de atraque: la linea Acople: no puede aparecer en la partida rapida`, que sólo sale cuando la nave de la partida rápida no tiene puerto |
| `anclaje` | 1 | `anclada=<bool> marca=<bool> entra=<bool>` |
| `dano` | 1 | `pieza=<id>/<pct>% entra=<bool> ancho=<n>/<n> marca=<bool> convive=<bool> sana_falta=<bool> linea="<texto>" ok=<bool>` |
| `texto` | 1 | `modo_apoyada="<texto>" modo_vuelo="<texto>" combustible="<texto>" velocidad="<texto>" termico="<texto>"\|"<texto>" dano="<texto>" modo_ok=<bool> combustible_ok=<bool> velocidad_ok=<bool> termico_ok=<bool> dano_exacto=<bool> entra=<bool> ok=<bool>` |
| `renglones` | 1 | `pieza=<n> orbita="<texto>" sin_orbita="<texto>" nodo="<texto>" destino="<texto>" sin_plan="<texto>" mision="<texto>" eva="<texto>" altura_ok=<bool> orbita_ok=<bool> sin_orbita_ok=<bool> nodo_ok=<bool> destino_ok=<bool> sin_plan_ok=<bool> mision_ok=<bool> eva_ok=<bool> ok=<bool>` |
| `bitacora` | 1 | `muestras=<n> renglones=<n> esperados=<n> tope=<n>/<n> lineas_tope=<n> ancho=<n>/<n> alto=<n>/<n> entra=<bool> ultima=<bool> vacia=<bool> tecla=<bool> cerrada=<bool> ok=<bool>` |
| `bitacora_podado` | 1 | `muestras=<n> quedan=<n> tope=<n> eventos=<n> quedan_eventos=<n> tope_eventos=<n> vieja_fuera=<bool> nueva_dentro=<bool> evento_viejo_fuera=<bool> evento_nuevo_dentro=<bool> ok=<bool>` |
| `redaccion` | 2 | `descenso=<bool> empuje=<bool> modo=<bool> ruedas=<bool> globo=<bool> energia=<bool> fase=<bool> fases=<bool> sin_acentos=<bool> piloto="<texto>" transferencia="<texto>" linea_descenso="<texto>"`; y `globo lleno="<texto>" purgado="<texto>" reinflado="<texto>" sin_gas="<texto>" sin_aire="<texto>" motivos_distintos=<bool> linea="<texto>" entra=<bool> ok=<bool>` |

Cada familia tiene su viñeta arriba: `ancho/alto/lineas` y `faltan` salen de la
franja de controles, y `piloto` de la marca del piloto automático. La fila
`ancho/alto/lineas` nombra en su rótulo las tres líneas de la familia `ancho`,
así que la tabla tiene 35 filas —una por familia— y suma las 58 líneas de las 35
familias. La tabla no congela valores numéricos: sólo la forma de cada línea.

## Casos aplazados con `Skip`: cerrado

Esta sección conserva la historia de la auditoría: **qué se apartó, por qué y
en qué ítem se corrigió**. Hoy no queda ningún `Skip` en la suite. El runner
cierra en `Superado: 1213, Omitido: 0, Total: 1213` y las diez pruebas de la
tabla figuran como superadas.

Diez pruebas estuvieron en `Skip` entre C15 (ítem 583) y C17-a (ítem 584). El
`Skip` era deliberado: el caso no se ejecutaba y dejaba escrito el defecto con
su texto mínimo, porque **una suite con omitidas no es una suite verde** —un
caso que no corre no verifica nada—. Siete eran pruebas reducidas —el caso
mínimo de cada defecto— y tres eran campañas cuyo contrato completo todavía no
se cumplía. El ítem 584 corrigió los siete defectos y quitó los diez `Skip`; las
diez pruebas pasan desde entonces. El detalle de cada hallazgo está en
`analisis/cambios/C15-fuzzing.md` y la corrección, en
`analisis/cambios/C17-fuzzing.md`.

| Suite | Prueba | Hallazgo | Corrige | Hoy |
| --- | --- | --- | --- | --- |
| `FuzzSaveGameTests` | `CampanaDePartidas_DejaEstadoFinito` | campaña: la partida aceptada no deja estado finito | ítem 584 | pasa |
| `FuzzSaveGameTests` | `UnTiempoNoFinito_SeRechaza` | C15-1: `Time = 1e400` se carga y después no se puede volver a guardar | ítem 584 | pasa |
| `FuzzSaveGameTests` | `UnaCeldaNoFinita_SeRechaza` | C15-2: una celda en `1e400` deja la inercia en NaN | ítem 584 | pasa |
| `FuzzSaveGameTests` | `UnaTemperaturaNoFinita_SeRechaza` | C15-3: `Temperature` e `Integrity` no se validan | ítem 584 | pasa |
| `FuzzSaveGameTests` | `UnaPartidaSinPiezasUnidas_SeRechaza` | C15-4: una nave sin piezas unidas se acepta con masa 0 | ítem 584 | pasa |
| `FuzzSaveGameTests` | `UnIndiceDeEtapaDesmedido_SeRechaza` | C15-5: `StageIndex` sin cota agota la memoria | ítem 584 | pasa |
| `FuzzVesselDesignTests` | `CampanaDeDisenos_DejaLaNaveFinita` | campaña: el plano aceptado no deja la nave finita | ítem 584 | pasa |
| `FuzzVesselDesignTests` | `UnaCeldaNoFinita_SeRechaza` | C15-6: el plano acepta una celda no finita | ítem 584 | pasa |
| `FuzzPartLibraryTests` | `CampanaDeCatalogos_DejaCifrasValidas` | campaña: el catálogo aceptado no deja sólo cifras válidas | ítem 584 | pasa |
| `FuzzPartLibraryTests` | `UnaTripulacionNegativa_SeRechaza` | C15-7: magnitudes negativas fuera de masa y combustible | ítem 584 | pasa |

Las diez viven en tres suites `Fuzz*` —`FuzzSaveGameTests` (6),
`FuzzVesselDesignTests` (2) y `FuzzPartLibraryTests` (2)—, que el índice ya cuenta
con auditoría: `pwsh tools/cobertura-mutacion.ps1` informa `suites con auditoria:
167 / 172` y `suites sin auditoria: 5`, así que las tres tienen al menos una fila
en `analisis/PRUEBAS-DIENTES*.md` (ítem 587, C16). Las seis suites que el ítem 608
sumó a la auditoría —`FuzzSolarSystemTests`, `FuzzStructureTests`,
`PropertyActivationZoneTests`, `PropertyCollisionTests`, `PropertyCareerFundsTests`
y `ClavesUsadasEnElJuegoTests`— tienen su fila en
`analisis/PRUEBAS-DIENTES-155.md`.

## Pruebas que faltan

No quedan filas. Las cinco deudas que tenía esta tabla están cubiertas:

- **Interfaz Godot** — clics reales en el editor: `EDITORTEST clics` (ítem 304).
- **Guardado de partida en vuelo** — `F5`/`F9`: `SAVETEST 3` y `4` (ítem 298).
- **Rieles largos** — deriva en 10⁶ s: `RailDriftTests` (ítem 300).
- **Terreno** — pendiente y normal: `TractionTests.NormalDelTerreno_EsUnitariaYPerpendicularAlPerfil` (ítem 301).
- **Nodos de maniobra** — Δv negativo y radial extremo: `ManoeuvreTests` (ítem 302).

Se agrega una fila cuando una deuda nueva no tenga prueba; hoy no hay ninguna.

## Lo que no se prueba con `dotnet test`

La capa Godot (render, input, audio) requiere pruebas de escena o verificación
manual guiada. El proyecto de presentación ya existe (`game/`) y sus autotests
cubren el flujo —la lista viva la imprime `pwsh tools/verify.ps1 -ListarEscenas`, una
por línea—; 27 escenas corren sin ventana y `--hud-test` con ventana, la única que
mira el render: cuenta los píxeles de la nave sobre una captura del viewport (ítem
649). El ratón lo cubre `--click-test`; `GdUnit4` sigue sin incorporarse.

## Fuentes de verdad

Cada cifra tiene un solo origen. Cuando dos documentos discrepan, manda este:

| Dato | Valor | De dónde sale |
| --- | ---: | --- |
| Casos y suites | 1213 casos en 172 suites | `dotnet test --list-tests`, agrupando por la clase del nombre completo (el comando de «Suites existentes»); la tabla se regenera, no se edita a mano |
| Casos aplazados | 0 en `Skip`: los diez de C15 pasan desde el ítem 584 | `dotnet test`: `Superado: 1213, Omitido: 0, Total: 1213`; la historia de cada caso (C15-1 a C15-7) está en «Casos aplazados con `Skip`: cerrado» |
| Banderas de autotest | 29 únicas (28 las corre la verificación) | `pwsh tools/verify.ps1 -ListarEscenas` imprime las escenas que corre la verificación, una por línea, y son 28; `Select-String -Path game/Scripts/*.cs -Pattern '"--[a-z0-9-]+"' -AllMatches` devuelve treinta coincidencias en el código y veintinueve banderas únicas (`--editor-test` dos veces y `--perfil`, que no es una escena) |
| Piezas del catálogo | 30 | `PartCatalog.All.Count` o `Select-String -Path src/Ors.Core/Parts/PartCatalog.cs -Pattern 'Id = "'`, que devuelve 30 coincidencias |
| Cuerpos del sistema | 40 | `DefaultSolarSystem` y `WorldTests` |
| Estado de una mecánica o de una deuda | `TODO.md` y el código | `PROGRESO.md` es bitácora: sus cifras son la foto de cada sesión, no el estado vivo |
| Líneas de un archivo | `(Get-Content archivo).Count` | Es una medida del momento; no se cita como verdad estable |
| Rendimiento | `--perf-test` | `PERFTEST fisica=<n> us/paso rieles=<n> us/salto prediccion=<n> ms cuerpos=<n>`, las líneas de mecánicas y de terreno, y la línea estable `PERFTEST resumen` con su `digest` (ver la fila de `--perf-test`) |
| `--perf-test` | Presupuesto: física < 12 µs/paso, rieles < 250 µs/salto, predicción < 12 ms; resumen estable `digest=1713c240` | Presupuesto y `ExpectedSummaryDigest` en `game/Scripts/SelfTest.World.cs` (`physicsBudget = 12.0`, `railsBudget = 250.0`, `predictionBudget = 12.0`, `ExpectedSummaryDigest = "1713c240"`); cada techo es el triple de lo medido el 29/11/2026 (física 1,5 / 1,4 / 2,3 µs/paso, rieles 26,8 / 30,3 / 35,6 µs/salto, predicción 1,11 / 1,19 / 1,41 ms); los tiempos cambian con la máquina, pero la línea `PERFTEST resumen` no: se compara byte a byte entre versiones y su `digest` entra en el `ok` |

`PLAN.md`, `TODO.md` y
ejecución las cambia, se actualizan todos a la vez desde el comando, nunca
«corrigiendo» un número contra otro documento.
