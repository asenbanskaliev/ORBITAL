# Jugabilidad de las mecánicas nuevas

Auditoría de lectura: qué puede hacer de verdad un jugador con las mecánicas que
se cablearon al núcleo. No se ejecutó `dotnet test` ni Godot; cada conclusión
sale de abrir el llamador y la línea, no del comentario que dice llamarlo.

El pedido original habla de nueve mecánicas y la lista enumeraba diez entradas; se
auditaron las diez y se mantiene ese conjunto para que la comparación con la
pasada anterior sea posible. A esas diez se les suma una entrada que no estaba en
el pedido y que es lo más reciente del proyecto: las bases planetarias. La tabla
y el conteo trabajan ahora sobre once mecánicas.

Actualización del 29/11/2026. Desde la última pasada cambiaron ocho frentes con
efecto directo sobre lo que el jugador ve, y se audita por primera vez una
mecánica nueva:

- **Aletas.** `PartSystemsText` ganó una línea para la superficie de control:
  `Aletas: {par} kNm {estado}` (`game/Scripts/Hud.Telemetry.cs:361`), con los estados «sin
  aire», «neutras», «alabeando izq» y «alabeando der» (`Hud.Telemetry.cs:353-359`). El par
  sale del paso ya ejecutado (`FlightSimulator.ControlTorque`,
  `src/Ors.Core/Physics/FlightSimulator.cs:426`), no de un recálculo del HUD.
  `--hud-test` mide esa línea con una nave que lleva la pieza y el eje pedido
  (`game/Scripts/SelfTest.Hud.cs:316-377`).
- **Velocidad terminal.** La telemetría muestra una línea de descenso con la
  velocidad actual, la terminal y su estado («frenando», «casi terminal»,
  «superando la terminal»), y solo con aire suficiente
  (`game/Scripts/Hud.Marks.cs:210-254`, línea en `:253`). No cambia ningún veredicto de
  la tabla porque la velocidad terminal no es una de las once mecánicas
  auditadas: se registra acá para que la próxima pasada no la busque.
- **Globo.** La zona de vuelo alterna entre inflar y desinflar según el estado de
  la bolsa (`src/Ors.Core/Parts/ActivationZone.cs:160-168`), y desinflar no gasta
  reserva: solo marca la bolsa como purgada (`BalloonRules.TryDeflate`,
  `src/Ors.Core/Parts/BalloonRules.cs:252-268`; la reserva queda intacta según
  `:200-205`).
- **Tubería.** Los textos de la pieza ya no prometen alimentar tanques fuera del
  alcance: dicen que solo reordena el drenaje
  (`src/Ors.Core/Parts/FuelPipeRules.cs:17-24`,
  `src/Ors.Core/Parts/Vessel.cs:932-939`,
  `src/Ors.Core/Parts/PartCatalog.cs:353-355`), coherente con la decisión
  registrada en `TODO.md:181`.
- **Ruedas.** El rechazo ya no es mudo: el núcleo publica el motivo cuando se
  pide tracción en el aire (`FlightSimulator.cs:738-748`), la escena lo anuncia
  una vez por transición (`game/Scripts/Main.cs:358`) y la línea del HUD nombra
  el estado y publica la tracción disponible en tf (`Hud.Telemetry.cs:281-329`).
- **Fusión de naves.** `VesselMerge.CombineState`
  (`src/Ors.Core/Physics/VesselMerge.cs:91-123`) conserva batería, integridad,
  temperatura y gas del globo; el acople se anuncia desde `Main.cs:1228-1238`.
  No es una de las once mecánicas y no tiene señal propia, pero deja de perder
  estado al acoplar.
- **Marcador de autopiloto.** Se deriva de la fase real del piloto
  (`Hud.Marks.cs:22-23`) y la escena suelta la referencia al llegar a órbita
  (`Main.cs:305-313`, `:710-719`), así que el marcador se apaga y el mando vuelve
  al jugador. `--hud-test` comprueba los tres estados (`SelfTest.Hud.cs:274-300`).
- **Marca de anclaje.** `Hud.AnchorMark` devuelve `   [anclada]` sólo si
  `Vessel.IsAnchored` (`game/Scripts/Hud.Marks.cs:33-34`), y la línea de modo lo
  anexa junto al marcador del piloto (`Hud.Telemetry.cs:41-42`, `:151`), así que las dos
  marcas condicionales conviven. `--hud-test` mide el caso anclado, la
  convivencia y el ancho (`game/Scripts/SelfTest.Hud.cs:984-1012`; 476/1280 en el
  peor caso).
- **Bases planetarias.** Entrada nueva, y la primera que se audita después de
  estar cerrada. Una base no es un objeto nuevo del mundo: es la misma nave
  apoyada, con un módulo de base unido e intacto y la bandera
  `Vessel.IsAnchored` encendida (`src/Ors.Core/Physics/BaseRules.cs:33-51`,
  condiciones en `:113-150`). El jugador la activa con Alt+clic sobre el módulo,
  que ofrece anclar, soltar, reparar o reabastecer a la visitante que la regla
  acepte (`ActivationZone.cs:317-340`), y `--base-test` recorre anclaje,
  guardado, servicio y suelte (`SelfTest.Base.cs:49-325`). La señal de estado ya
  existe: la marca permanente de anclaje de la línea de modo
  (`Hud.Marks.cs:33-34`, `Hud.Telemetry.cs:151`).

La franja de controles (`Hud.cs:200-219`) ya está cerrada: nombra las flechas de
las ruedas (`:187`), Retroceso para abortar (`:188`), `Alt + clic pieza` (`:193`)
y la línea del EVA (`:199`), y `--hud-test` comprueba por nombre las teclas que
vigila (`SelfTest.Hud.cs:248-272`) y que la franja entre en pantalla
(`SelfTest.Hud.cs:262-272`). Por eso este documento la usa como señal, a diferencia
de la pasada anterior.

## Criterio de veredicto

- **Jugable**: hay una acción del jugador y el resultado se ve, con el estado en
  pantalla cuando la pieza lo necesita.
- **Invisible**: funciona, pero el jugador no recibe señal de su estado.
- **Sin control**: existe en el núcleo y no hay forma de usarla desde el juego.
- **Automática**: el sistema la aplica solo; no requiere acción.

## Tabla

| Mecánica | Cómo la activa el jugador | Señal en pantalla | Autotest | Veredicto |
| --- | --- | --- | --- | --- |
| Booster sólido | Automático al lanzar (Enter, `Main.cs:445-457`) y al separar etapa (Espacio, `Main.cs:425-428`); también Alt+clic sobre la pieza (`Main.cs:389-397`) | `Booster solido X/Y s (P%) estado` (`Hud.Telemetry.cs:232`): carga restante y si está sin encender, encendido sin apagarse o agotado (`Hud.Telemetry.cs:225-229`) | Sí: `--mixed-test` (`SelfTest.Flight.cs:508-525`, `:554-588`) | Jugable |
| Tubería de combustible | Solo se coloca en el editor (`Editor.cs:512-546`, `:1056-1063`); en vuelo no hay acción | Ninguna: `PartSystemsText` (`Hud.Telemetry.cs:193-612`) no tiene rama para la tubería | Sí: `--mixed-test` (`SelfTest.Flight.cs:660-683`), que comprueba que no agrega tanques | Invisible |
| Ruedas | Flechas ←/→ (`Main.cs:292-303`), aplicadas como `Drive` (`Main.cs:349`), solo con la nave apoyada | `Ruedas: bateria X/Y unidades   traccion N tf   estado` (`Hud.Telemetry.cs:328`): batería, tracción disponible como fricción por la carga de cada rueda y estado «sin contacto», «sin mando», «sin energia», «traccionando» o «detenidas» (`Hud.Telemetry.cs:313-329`), más el aviso de rechazo (`Main.cs:358`) y las flechas en la franja (`Hud.cs:203`) | Sí: `--mixed-test` (`SelfTest.Flight.cs:527-551`) y `--hud-test` compara la celda de tracción con la carga repartida (`SelfTest.Hud.cs:440-488`) | Jugable |
| Globos | Sustentación automática; Alt+clic sobre el globo para inflar o desinflar (`ActivationZone.cs:160-168`, traducido en `Main.cs:608-667`) | `Globo: gas N s estado` (`Hud.Telemetry.cs:264`) con «sustentando», «sin sustentacion (hace falta atmosfera)» o «desinflado» (`Hud.Telemetry.cs:255-259`) | Sí: `--mixed-test` (`SelfTest.Flight.cs:590-611`); el Alt+clic no tiene prueba de escena | Jugable |
| LES / aborto | Retroceso (`Main.cs:433-435` → `AbortLaunch`, `:584-598`), con la torre de escape montada | Aviso «Aborto: …» (`Main.cs:596-597`), escombros dibujados (`WorldRenderer.cs:343-381`) y `Retroceso abortar` en la franja (`Hud.cs:204`) | Sí: `--abort-test` (`SelfTest.Flight.cs:200-289`) y `--mixed-test` (`:1182-1225`) | Jugable |
| Superficies de control | A/D, el mismo eje de giro (`Main.cs:280-289`), mientras hay aire | `Aletas: {par} kNm {estado}` (`Hud.Telemetry.cs:361`), con el par del paso (`FlightSimulator.cs:426`) y el estado de alabeo (`Hud.Telemetry.cs:353-359`); `--hud-test` la mide con la pieza (`SelfTest.Hud.cs:316-377`) | Sí: `--mixed-test` (`SelfTest.Flight.cs:614-657`) | Jugable |
| Actitud del EVA | H para salir y volver (`Main.cs:441-443`); W/S empujan y A/D giran (`DriveEva`, `Main.cs:926-977`) | `EVA Nombre: propelente X/Y rumbo Z°` (`Hud.Telemetry.cs:607-608`), marca de rumbo (`WorldRenderer.cs:329-330`), oxígeno (`Main.cs:1041-1044`) y la línea de la franja (`Hud.cs:215`) | Sí: `--eva-test` (`SelfTest.Flight.cs:290-427`), pero llama a `EvaRules` y no a `DriveEva` | Jugable |
| Terreno por tramos | Nada: se genera al dibujar (`WorldRenderer.cs:171-235`, `SolarSystem.cs:216-226`) | El relieve se dibuja y la nave se apoya en él; la física usa la altura analítica (`SolarSystem.cs:189-192`, `FlightSimulator.cs:527-533`) | No de escena; figura entre las pruebas que faltan (`PRUEBAS.md:303`) | Automática |
| Dificultad que escala el sistema | Menú → «Dificultad», cuatro botones (`Menu.cs:79`, `:141-145`), aplicados al construir el sistema (`Main.cs:198-216`) y a cada pieza del editor (`Editor.cs:1040-1041`) | El panel describe piezas y sistema (`DifficultySelector.cs:64`, `:203-206`); en vuelo no hay línea (`Hud.Telemetry.cs:21-164`) ni en el editor (`Editor.cs:902-913`) | No de escena | Invisible |
| Overrides por cuerpo | Nada: se derivan de Difícil y Realista (`DifficultyPreset.cs:219-229`, `:361`, `:383`) | Ninguna; el panel de dificultad no los menciona (`DifficultySelector.cs:173-211`) | No de escena | Automática |
| Bases planetarias | Alt+clic sobre el módulo de base (`Main.cs:389-394` → `ActivatePartAtClick`, `:608-667`): anclar, soltar, reparar o reabastecer a la visitante que `CanServe` acepte, y el módulo elige una sola acción por toque según su estado (`ActivationZone.cs:317-340`) | `Modo... [anclada]` en la línea de modo mientras `Vessel.IsAnchored` (`Hud.Marks.cs:33-34`, agregado en `Hud.Telemetry.cs:151`), además del aviso de cinco segundos con el nombre de la acción (`Main.cs:666`, `Hud.cs:230-238`) | Sí: `--hud-test` mide la marca, su convivencia con el piloto y el ancho (`SelfTest.Hud.cs:984-1012`); `--base-test` recorre apoyo, anclaje, guardado, servicio y suelte (`SelfTest.Base.cs:49-325`); la zona de servicio y el retorno a soltar están en `BaseServeTests.cs:317-432` | Jugable |

## Detalle por mecánica

### 1. Booster sólido

- **Activación.** Se enciende al lanzar (`Main.cs:445-457`: `Launch` y después
  `SetEngines(true)` en `:455-456`), al separar etapa (`Main.cs:425-428`) y con
  Alt+clic sobre la pieza (`Main.cs:389-397` → `ActivationZones`,
  `src/Ors.Core/Parts/ActivationZone.cs:147`).
- **Señal.** `Booster solido X/Y s (P%) {estado}` (`Hud.Telemetry.cs:232`), armada con la
  carga que queda y el estado de ignición (`Hud.Telemetry.cs:215-232`). El Alt+clic
  responde con el nombre de la acción (`Main.cs:666`). El contador genérico de
  combustible también baja (`Hud.Telemetry.cs:136`).
- **Autotest.** `--mixed-test` monta una nave con booster y comprueba que enciende
  una sola vez, que el pedido de apagado no lo apaga y que sigue empujando en el
  aire (`SelfTest.Flight.cs:508-525`, `:554-588`). `--autotest` usa `DemoRocket`, que
  no lleva booster.
- **Por qué Jugable.** La ignición se ve antes, durante y después; el jugador no
  tiene que adivinar.

### 2. Tubería de combustible

- **Activación.** Solo colocarla en el editor: la paleta recorre todas las
  categorías (`Editor.cs:512-546`), la pieza está en `PartCatalog.cs:357-366` y se
  coloca por el mismo camino que el resto (`Editor.cs:1043-1063`). En vuelo no hay
  acción.
- **Señal.** Ninguna. `PartSystemsText` (`Hud.Telemetry.cs:193-612`) no tiene rama para la
  tubería, así que no hay línea que la nombre.
- **Efecto real.** `FuelPipeRules.ReachableThroughPipes`
  (`FuelPipeRules.cs:68-106`) solo desempata el orden de drenaje
  (`Vessel.cs:948-983`): la lista de tanques acepta todo lo unido y el motor
  dispara si hay cualquier tanque unido con combustible (`Vessel.cs:107-108`). El
  caso que la pieza dice resolver no puede ocurrir en este núcleo. Los textos ya
  lo declaran (`FuelPipeRules.cs:17-24`, `Vessel.cs:932-939`,
  `PartCatalog.cs:353-355`) y la decisión está registrada en `TODO.md:181`.
- **Autotest.** `--mixed-test` monta la tubería y verifica que
  `ReachableThroughPipes` no agrega tanques y que el drenaje sigue igual
  (`SelfTest.Flight.cs:660-683`).
- **Por qué Invisible.** El jugador la compra, la coloca y no percibe ningún
  cambio. No falta una señal: falta el efecto que esa señal describiría.

### 3. Ruedas

- **Activación.** Flechas ←/→ (`Main.cs:292-303`), aplicadas como `_sim.Drive`
  (`Main.cs:349`). Solo actúan con la nave apoyada (`Vessel.ApplyTraction`,
  `Vessel.cs:746-820`) y necesitan rueda unida (`Vessel.cs:773-778`) y batería con
  carga (`Vessel.cs:803-812`).
- **Efecto real.** La tracción no es un número fijo: es la fricción de la rueda
  contra el suelo, o sea el coeficiente 1,0 por la carga que le toca
  (`TractionRules.cs:56-71`). La carga reparte el peso de la nave —masa por
  gravedad local— por igual entre las ruedas unidas (`TractionRules.WheelLoad`,
  `TractionRules.cs:162-187`). Una nave de 40 t con una rueda dispone de unos
  40 tf; un vehículo ligero cuyo peso lo lleva la rueda sigue en 0,5 tf
  (`TractionRules.cs:194-209`). La pendiente cuenta: el paso de rodadura suma la
  componente tangencial de la gravedad (`FlightSimulator.cs:769-780`, `:826-833`)
  y el freno de 2 m/s² (`TractionRules.RollingBrake`, `TractionRules.cs:102-118`)
  sostiene la nave aparcada hasta unos 11,8° en un cuerpo de 1 g. La rodadura
  está topada a 20 m/s (`TractionRules.cs:90-100`, aplicado en
  `FlightSimulator.cs:847`).
- **Señal.** `Ruedas: bateria X/Y unidades   traccion N tf   {estado}`
  (`Hud.Telemetry.cs:328`), armada con `TractionRules.WheelLoad` y `WheelThrust` sobre
  las ruedas unidas (`Hud.Telemetry.cs:293-311`), con el motivo que devuelve
  `ApplyTraction` (`Hud.Telemetry.cs:313-329`). En el aire, el núcleo publica «la nave
  tiene que estar apoyada para rodar» (`FlightSimulator.cs:738-748`) y la escena
  lo anuncia una vez por transición (`Main.cs:358` sobre
  `FlightSimulator.TractionRejection`). Las flechas están en la franja
  (`Hud.cs:203`).
- **Autotest.** `--mixed-test` rueda con contacto, comprueba que sin contacto no
  hay empuje ni gasto y que el motivo se informa (`SelfTest.Flight.cs:527-551`);
  `--hud-test` exige la celda `traccion N tf` y la compara con la carga repartida
  en una nave apoyada (`SelfTest.Hud.cs:440-488`).
- **Por qué Jugable.** La acción existe, la nave se mueve y el estado y la
  tracción disponible se ven.
- **Nota.** Las flechas se leen también con un tripulante afuera
  (`Main.cs:292-303`), pero sin control el núcleo rechaza la tracción
  (`Vessel.cs:755-760`), el HUD muestra «sin mando» (`Hud.Telemetry.cs:315-323`) y el motivo
  sale por el aviso de `Main.cs:358`. Con una sonda unida el pedido sí llega a la
  rueda mientras el jugador camina afuera.

### 4. Globos

- **Activación.** La sustentación entra sola en el paso de física
  (`FlightSimulator` → `BalloonRules.Sustains`, `BalloonRules.cs:278-286`).
  Además, el globo ofrece zona de vuelo: Alt+clic lo infla o lo purga según su
  estado (`ActivationZone.cs:160-168`; el clic lo traduce `Main.cs:608-667`).
- **Señal.** `Globo: gas N s {estado}` (`Hud.Telemetry.cs:264`), con «sustentando», «sin
  sustentacion (hace falta atmosfera)» y «desinflado» (`Hud.Telemetry.cs:255-259`); la línea
  usa `BalloonRules.RemainingGas` y `Sustains` (`Hud.Telemetry.cs:249-250`). Desinflar no
  gasta reserva (`BalloonRules.cs:200-205`, `:252-268`), así que el globo se puede
  volver a inflar.
- **Hueco menor.** El estado no distingue «purgado» de «sin aire»: un globo
  desinflado con gas en atmósfera cae en «hace falta atmosfera», porque la línea
  mira `Sustains` y el gas y no `BalloonRules.IsInflated`
  (`BalloonRules.cs:193-198`). El detalle está en la sección de pendientes.
- **Autotest.** `--mixed-test` verifica la sustentación con aire, el gasto de gas
  y el cero en el vacío (`SelfTest.Flight.cs:590-611`), pero no el Alt+clic de
  inflar/desinflar.
- **Por qué Jugable.** La sustentación se ve en el gas y el estado, y el jugador
  puede inflar y desinflar el globo con Alt+clic.

### 5. LES / aborto de lanzamiento

- **Activación.** Retroceso (`Main.cs:433-435` → `AbortLaunch`, `:584-598`).
  Exige torre de escape unida (`src/Ors.Core/Parts/AbortRules.cs:144-150`,
  `:190-216`); la pieza está en `PartCatalog.cs:423-432`.
- **Señal.** Aviso con la cantidad de piezas sueltas (`Main.cs:596-597`), los
  escombros se dibujan sin que la escena haga nada (`WorldRenderer.cs:343-381`) y
  la tecla figura en la franja (`Hud.cs:204`).
- **Autotest.** `--abort-test` (`SelfTest.Flight.cs:200-289`) y `--mixed-test`
  (`:1182-1225`), que además comprueba el impulso de la torre sobre la cápsula.
  Ninguno recorre el tramo tecla → escena.
- **Por qué Jugable.** La acción, el aviso y la tecla en la franja son claros.

### 6. Superficies de control

- **Activación.** No hay interruptor de aleta: el par sale del mismo eje de giro
  A/D (`Main.cs:280-289`) y se aplica en el paso de física con densidad y
  velocidad (`FlightSimulator.cs:415-431`; regla en
  `src/Ors.Core/Parts/ControlSurfaceRules.cs:148-169`).
- **Señal.** `Aletas: {par} kNm {estado}` (`Hud.Telemetry.cs:361`). El número es el par que
  el paso ya aplicó (`FlightSimulator.cs:426`, borrado al empezar cada paso en
  `:334`), no un cálculo del HUD, y el estado separa «sin aire», «neutras» y el
  sentido del alabeo (`Hud.Telemetry.cs:353-359`). Con la pieza montada, el jugador ya
  distingue si el giro lo produce la aleta o el RCS.
- **Autotest.** `--mixed-test` comprueba el par con aire, el cero en el vacío y
  que el giro del paso coincida con el par esperado (`SelfTest.Flight.cs:614-657`).
  `--hud-test` mide la línea con una nave que lleva la aleta y el eje pedido
  (`SelfTest.Hud.cs:316-377`).
- **Por qué Jugable.** Pasó de Invisible a Jugable en esta pasada: la mecánica ya
  existía y la línea `Hud.Telemetry.cs:361` es la que la hace visible, incluida la
  distinción entre alabeo y giro neutro.

### 7. Actitud del EVA

- **Activación.** H para salir y volver (`Main.cs:441-443` → `ToggleEva`,
  `:865-913`); W/S empujan en el eje en que mira y A/D lo giran (`DriveEva`,
  `Main.cs:926-977`).
- **Señal.** `EVA Nombre: propelente X/Y rumbo Z°` (`Hud.Telemetry.cs:607-608`), la marca de
  rumbo en el dibujo (`WorldRenderer.cs:329-330`) y el oxígeno en el resumen de
  tripulación (`Main.cs:1041-1044`). La franja aclara que W/S/A/D pasan a la
  mochila (`Hud.cs:215`).
- **Rechazos.** Los dos de la mochila avisan por transición: empuje
  (`Main.cs:944-949`) y giro (`Main.cs:968-976`). No queda un rechazo mudo.
- **Autotest.** `--eva-test` (`SelfTest.Flight.cs:290-427`) llama a `EvaRules`
  directamente y no a `DriveEva`. `--hud-test` comprueba que la línea de la franja
  aparezca solo con el tripulante afuera (`SelfTest.Hud.cs:256-269`).
- **Por qué Jugable.** Salir, empujar y girar se ven, y la mochila y el rumbo
  tienen línea propia.
- **Nota.** La franja dice «la nave no responde» (`Hud.cs:215`), y eso se cumple
  cuando el único tripulante sale: `CrewControl.HasControl` exige alguien adentro
  de la pieza de mando (`src/Ors.Core/Crew/CrewControl.cs:26-47`) y sin control el
  empuje se descarta (`Vessel.cs:555-562`). El hueco aparece con una sonda unida o
  con otro tripulante adentro: ahí el control sigue y `Main.cs:347-349` aplica el
  último acelerador y giro guardados aunque `evaActive` sea verdadero.

### 8. Terreno por tramos

- **Activación.** Ninguna; es dibujo. `WorldRenderer.DrawTerrain` pide el tramo
  por ventana (`WorldRenderer.cs:171-235`, generación en
  `SolarSystem.cs:216-226`).
- **Señal.** El relieve se ve y la nave se apoya en él. La física no usa los
  tramos: `SurfaceRadiusAt` llama a la altura analítica
  (`SolarSystem.cs:189-192`, `:181-182`) y el contacto de `StepOnce` usa ese mismo
  radio (`FlightSimulator.cs:527-533`).
- **Autotest.** No de escena; el terreno figura entre las pruebas que faltan
  (`PRUEBAS.md:303`).
- **Por qué Automática.** No requiere acción y el efecto es visible.

### 9. Dificultad que escala el sistema

- **Activación.** Menú → «Dificultad» (`Menu.cs:79`, `:141-145`), cuatro botones
  que guardan la elección. Se aplica al construir el sistema (`Main.cs:198-216` →
  `src/Ors.Core/World/DefaultSolarSystem.cs:97-105`) y a las piezas nuevas del
  editor (`Editor.cs:1040-1041`, `:1056-1063`).
- **Señal.** El panel dice que la dificultad escala las piezas nuevas del editor y
  el sistema solar (`DifficultySelector.cs:64`), y `Describe` incluye la escala
  del sistema (`:203-206`). En vuelo no hay confirmación: la telemetría no tiene
  línea de dificultad (`Hud.Telemetry.cs:21-164`) y el editor tampoco la muestra en su
  estado (`Editor.cs:902-913`). Además, si existe un sistema propio
  (`Main.cs:202-210`) la escala no se aplica.
- **Autotest.** No de escena; el núcleo tiene `DifficultyTests.cs`,
  `SystemScaleTests.cs` y `SystemOverrideTests.cs`.
- **Por qué Invisible.** La elección se explica bien antes de jugar, pero una vez
  en vuelo no se puede comprobar qué preset está activo.

### 10. Overrides por cuerpo

- **Activación.** Ninguna directa. Se derivan de Difícil y Realista
  (`DifficultyPreset.cs:219-229`, asignados en `:361` y `:383`) y los consume la
  escala del sistema (`DefaultSolarSystem.cs:101-104`).
- **Señal.** Ninguna. No hay pantalla que diga que, por ejemplo, una luna crece
  con su factor propio; el panel de dificultad solo informa la escala global del
  sistema (`DifficultySelector.cs:173-211`, rama en `:203-206`).
- **Autotest.** No de escena; `tests/Ors.Core.Tests/SystemOverrideTests.cs` cubre
  la regla.
- **Por qué Automática.** No requiere acción y no tiene representación en
  pantalla.

### 11. Bases planetarias

- **Qué es.** Una nave apoyada (`FlightMode.Landed`), con un módulo de base unido
  e intacto y la bandera `Vessel.IsAnchored` encendida
  (`src/Ors.Core/Physics/BaseRules.cs:33-51`). Las condiciones del anclaje, en el
  orden en que se evalúan, son: no estar en el agua, estar apoyada, tener el
  módulo y tener módulo de mando (`BaseRules.cs:113-150`). La pieza es una sola,
  `base_core_2x2` (`PartCatalog.cs:613-622`), de categoría Utility, y se coloca
  en el editor como cualquier otra porque la paleta recorre todas las categorías
  (`Editor.cs:319`, `:512`).
- **Activación.** Alt+clic izquierdo sobre el módulo (`Main.cs:389-394`), que
  entrega el clic a `ActivatePartAtClick` (`Main.cs:608-667`); el toque tiene un
  alcance de 1,5 m sobre el centro de la pieza (`:622`). El módulo ofrece una sola
  acción por toque y la elige por estado: sin anclar ofrece «Anclar base»;
  anclada y con una visitante que `BaseRules.CanServe` acepte ahora ofrece
  reparar si tiene piezas dañadas y reabastecer si está sana; anclada sin
  visitante atendible ofrece «Soltar base» (`ActivationZone.cs:317-340`). Las
  cuatro ejecutan las reglas de `BaseRules` (`ActivationZone.cs:423-426`, con los
  manejadores en `:558-674`).
- **Señal.** El aviso de la acción ejecutada, con el nombre de la pieza y el de la
  acción (`Main.cs:666`), o el motivo de la regla cuando se rechaza
  (`Main.cs:660`); el aviso se borra a los cinco segundos (`Hud.cs:230-238`). La señal permanente es la marca de anclaje: `Hud.AnchorMark`
  devuelve `   [anclada]` sólo mientras `Vessel.IsAnchored` esté encendida
  (`Hud.Marks.cs:33-34`) y la línea de modo la anexa al lado del marcador del piloto
  (`Hud.Telemetry.cs:41-42`, `:151`), de modo que una nave anclada muestra «apoyada…
  [anclada]» y una nave suelta no lleva la marca. El reabastecimiento deja
  además rastro indirecto: el combustible de la visitante sube y el de la base
  baja (`ActivationZone.cs:600-649`), y el contador de combustible está en la
  telemetría (`Hud.Telemetry.cs:136`).
- **El anclaje no cambia la física.** `Vessel.IsAnchored` (`Vessel.cs:70`) solo lo
  leen la zona de activación (`ActivationZone.cs:323`), `CanServe`
  (`BaseRules.cs:257-261`) y el guardado (`SaveGame.cs:149`, `:369`, `:534`). El
  paso de física no lo consulta. Anclar, entonces, no inmoviliza la nave:
  habilita el servicio y sobrevive a F5/F9. Como ese estado no tiene correlato
  físico, la marca de la línea de modo es la única forma de leerlo después del
  aviso.
- **Reparto de acciones.** La pieza ofrece una sola zona a la vez, así que las
  cuatro acciones compiten por el mismo toque. El orden es por estado y no por
  presencia: sin anclar, anclar; anclada con una visitante servible, reparar o
  reabastecer; anclada sin visitante servible, soltar
  (`ActivationZone.cs:317-340`). `ServableVisitor` recorre la flota y descarta a
  toda candidata que `CanServe` rechace, así que una sonda en vuelo o en otro
  cuerpo ya no le quita el suelte a la base (`ActivationZone.cs:695-717`; los
  casos están en `BaseServeTests.cs:317-349` y `:352-389`). El precio declarado
  es que el Alt+clic ya no informa «está a N m y el máximo es 5 m» en esos casos,
  porque la zona ofrece soltar (`ActivationZone.cs:306-315`).
- **Reparación por la zona.** `BaseRules.Repair` (`BaseRules.cs:390-452`,
  `BaseRepairTests.cs`) se ofrece con `ActivationAction.RepairFromBase` cuando la
  visitante tiene piezas dañadas (`ActivationZone.cs:334-336`), y con la visitante
  sana la zona pasa a reabastecer (`:336`). Cada toque paga 10 s de servicio
  (`ActivationZone.cs:181`, `:671`).
- **Autotest.** `--base-test` (dispatcher en `SelfTest.cs:101-105`, cuerpo en
  `:1267-1542`) monta módulo, cápsula, tanque y batería en la Luna, deja caer la
  nave hasta el apoyo (`:1295-1299`), ancla por la acción del Alt+clic (`:1316`),
  guarda y carga con `SaveGameService` (`:1340-1342`), comprueba que el archivo
  lleve `IsAnchored: true` (`:137`), repara y después reabastece a una visitante
  apoyada a 3 m por la misma acción (`SelfTest.Base.cs:199-248`), comprueba que a 6 m la zona
  vuelva a ofrecer soltar (`SelfTest.Base.cs:266-274`) y suelta por la variante con flota
  (`SelfTest.Base.cs:294-304`). `--hud-test` cubre la señal: mide la marca con la nave anclada
  y el piloto emitiendo la suya, exige que las dos convivan
  (`SelfTest.Hud.cs:998-1012`), que la marca falte al soltar y publica el ancho del
  peor caso (`SelfTest.Hud.cs:1007-1012`).
- **Por qué Jugable.** La acción existe, el aviso confirma el resultado y el
  estado queda en pantalla en la línea de modo: `   [anclada]` mientras la
  bandera esté encendida (`Hud.Marks.cs:33-34`, `Hud.Telemetry.cs:151`), con el ancho medido contra
  el viewport (`SelfTest.Hud.cs:1007-1012`; 476/1280 en el peor caso). El jugador ya
  no depende de recordar el aviso de cinco segundos ni de inferir un anclaje que
  no cambia la física. La zona además conserva la salida: sin visitante
  atendible vuelve a ofrecer soltar (`ActivationZone.cs:328-339`).

## Lo que falta para que se pueda jugar

La lista baja a cuatro puntos: la tubería sigue sin efecto, la dificultad y los
overrides siguen sin indicador, y queda una decisión de interfaz para las
acciones del módulo de base. Las aletas ya tienen su línea, la franja de
controles está cerrada y probada (`SelfTest.Hud.cs:248-272`, `:262-272`) y el
anclaje ya tiene marca permanente (`Hud.Marks.cs:33-34`), así que no se reclaman.

### Pieza sin efecto

1. **Tubería de combustible.** No se arregla con una tecla ni un aviso: el
   drenaje acepta todo tanque unido (`Vessel.cs:948-983`) y la regla solo desempata
   el orden (`:968-971`); `PartSystemsText` tampoco tiene línea para ella
   (`Hud.Telemetry.cs:193-612`). O el drenaje usa el alcance calculado por `FuelPipeRules`
   (y arrastra al RCS y al flujo másico) o la pieza sale de la paleta
   (`src/Ors.Core/Parts/PartCatalog.cs:357-366`). Es la decisión abierta de
   `TODO.md:181`.

### Indicadores que faltan

2. **Dificultad activa.** Va en el armado de la telemetría
   (`game/Scripts/Hud.Telemetry.cs:21-164`) y en el estado del editor
   (`game/Scripts/Editor.cs:902-913`): una línea con el preset alcanza. El panel
   ya la describe (`DifficultySelector.cs:64`).
3. **Overrides por cuerpo.** Va en `DifficultySelector.Describe`
   (`game/Scripts/DifficultySelector.cs:173-211`): hoy solo nombra la escala
   global del sistema (`:203-206`) y no los factores por cuerpo que aplica
   `BodyScaleOverrides` (`DifficultyPreset.cs:219-229`).

### Reparto de acciones

4. **Menú de acciones por pieza.** El módulo elige una sola acción por estado
   (`ActivationZone.cs:317-340`) y la elección ya no pierde el suelte: con una
   visitante fuera de alcance o en otro cuerpo vuelve a ofrecer soltar (ítem 73,
   `TODO.md:210`; `BaseServeTests.cs:317-389`). Lo que queda es que el jugador no
   puede elegir: si la visitante está sana y el tanque lleno, el toque pide
   reabastecer y devuelve el motivo en vez de ofrecer otra acción
   (`ActivationZone.cs:290-297`). La salida es un menú de acciones por pieza o un
   gesto propio para soltar, no otra prioridad fija.

### Huecos menores

- **Globo purgado.** `Hud.Telemetry.cs:255-259` decide el estado con `Sustains` y el gas, sin
  consultar `BalloonRules.IsInflated` (`BalloonRules.cs:193-198`). Un globo
  desinflado con reserva en atmósfera muestra «hace falta atmosfera», que es falso.
  Se corrige en el mismo armado de la línea (`Hud.Telemetry.cs:253-264`).
- **La franja del EVA simplifica.** `Hud.cs:215` dice que la nave no responde con
  el tripulante afuera. Es cierto cuando no queda nadie adentro
  (`CrewControl.cs:26-47`) y sin control el empuje se descarta (`Vessel.cs:555-562`),
  pero con una sonda unida o con otro tripulante adentro el control sigue y
  `Main.cs:347-349` aplica el último acelerador y giro. Se corrige en
  `Main.cs:262-290` (poner el acelerador y el giro a cero al salir) o en el texto
  de la franja (`Hud.cs:200-219`).
- **Fusión sin señal.** El acople conserva batería, integridad, temperatura y gas
  (`VesselMerge.cs:91-123`) y avisa «Acoplado.» (`Main.cs:1238`), pero la
  telemetría no lo repite: la batería se lee en la línea de ruedas (`Hud.Telemetry.cs:328`),
  la temperatura en la térmica (`Hud.Telemetry.cs:65`) cuando corresponde, y la integridad
  no tiene línea en el HUD.

## Resumen

Conteo al 29/11/2026, sobre las once mecánicas auditadas: las diez de la pasada
anterior más las bases planetarias.

- **Jugables: 7** (booster sólido, ruedas, globos, LES/aborto, actitud del EVA,
  superficies de control y bases planetarias). La aleta pasó de Invisible a Jugable
  con su línea (`Hud.Telemetry.cs:361`); la base pasó de Invisible a Jugable con la marca
  permanente de anclaje (`Hud.Marks.cs:33-34`, `Hud.Telemetry.cs:151`), que `--hud-test` mide
  (`SelfTest.Hud.cs:984-1012`).
- **Invisibles: 2** (tubería de combustible y dificultad que escala el sistema).
  La tubería sigue sin señal porque tampoco tiene efecto; la dificultad sigue sin
  confirmación en vuelo (`Hud.Telemetry.cs:21-164`) ni en el editor
  (`Editor.cs:902-913`).
- **Automáticas: 2** (terreno por tramos, overrides por cuerpo).
- **Sin control: 0.** Las once tienen al menos una pieza colocable o una tecla; el
  problema pendiente es de señal y, en la tubería, de efecto. La reparación de la
  base no entra en este conteo porque no es una de las once mecánicas: ya tiene
  acción en la zona (`ActivationZone.cs:334-336`), anotada en el detalle.

## Key Learnings

- Un indicador cambia el veredicto sin tocar la simulación: la aleta pasó de
  Invisible a Jugable con una línea que lee `FlightSimulator.ControlTorque`
  (`Hud.Telemetry.cs:361`). La mecánica ya estaba bien; faltaba mostrarla.
- La línea de aletas solo vale porque el par viene del paso ya ejecutado
  (`FlightSimulator.cs:426`, borrado en `:334`) y no de un recálculo del HUD: si
  el HUD lo recalculara con la densidad y la velocidad, contaría un alabeo que
  quizá no ocurrió.
- Un veredicto también cambia cuando aparece una acción: el globo pasó de
  Automática a Jugable cuando la zona de vuelo expuso inflar y desinflar
  (`ActivationZone.cs:160-168`), y desinflar sin gastar reserva
  (`BalloonRules.cs:200-205`) hace que la acción sea reversible.
- La tubería es el caso más grave: además de no tener señal, no tiene efecto,
  porque `HasReachableFuel` ya considera cualquier tanque unido
  (`Vessel.cs:107-108`). Los textos corregidos (`FuelPipeRules.cs:17-24`,
  `Vessel.cs:932-939`) hacen que el documento y el juego digan lo mismo, pero no
  convierten la pieza en jugable.
- Un rechazo mudo se arregla en el núcleo: publicar el motivo en el paso
  (`FlightSimulator.cs:738-748`) y anunciarlo por transición en la escena
  (`Main.cs:358`) fue lo que le faltaba a la rueda en esa pasada; la línea del
  HUD ahora también publica la tracción disponible (`Hud.Telemetry.cs:328`).
- La fusión de naves dejó de perder estado con una sola lista de campos
  (`VesselMerge.cs:91-123`); el riesgo es que cualquier estado nuevo de
  `PartInstance` tiene que pasar por `CombineState` o se vuelve a perder.
- El marcador del autopiloto se apaga solo porque se deriva de la fase real
  (`Hud.Marks.cs:22-23`, `Main.cs:305-313`) y no de una bandera copiada: una bandera
  habría seguido encendida al llegar a órbita.
- El terreno por tramos es solo dibujo; la física sigue siendo analítica
  (`SolarSystem.cs:189-192`, `FlightSimulator.cs:527-533`).
- Una base no es una entidad nueva: es una bandera sobre la nave de siempre
  (`BaseRules.cs:33-51`). Por eso no hubo que tocar el paso de física para
  agregarla, y por eso también el anclaje no cambia nada de lo que el jugador
  siente al volar: solo habilita el servicio (`BaseRules.cs:257-261`).
- Un estado que no cambia la física solo se puede leer con una línea: mientras
  faltó, el jugador no tenía señal directa ni efecto del que inferirla. La marca
  `Hud.AnchorMark` (`Hud.Marks.cs:33-34`) cerró ese hueco y movió la base de
  Invisible a Jugable sin tocar la simulación. La señal indirecta —el combustible
  que sube al reabastecer— informaba del servicio, no del anclaje.
- Dos marcas condicionales en una línea se prueban juntas: `--hud-test` exige que
  `[anclada]` y `[piloto automatico]` convivan en el mismo texto
  (`SelfTest.Hud.cs:998-1012`), que la marca falte al soltar y que el ancho siga
  entrando en el viewport (`:1997-2002`); comprobar solo la aparición habría
  dejado pasar una marca que desplazara la línea fuera de pantalla.
- Una zona por pieza y cuatro significados sigue siendo una decisión con costo,
  pero el costo cambió: la prioridad por estado (`ActivationZone.cs:317-340`)
  recuperó soltar cuando no hay visitante atendible (ítem 73, `TODO.md:210`) y
  dejó el hueco en la elección: con una visitante sana y el tanque lleno el toque
  pide reabastecer y no deja elegir otra acción (`ActivationZone.cs:290-297`).
- Un autotest que recorre el ciclo puede cubrir las acciones: `--base-test` ahora
  ejerce anclar, guardar, reparar, reabastecer, el rechazo fuera de alcance y
  soltar por la variante con flota (`SelfTest.Base.cs:49-325`), y `--hud-test`
  cubre la señal (`SelfTest.Hud.cs:984-1012`). La cobertura de las acciones dejó de ser parcial.
- Una regla de núcleo sin llamador no es jugabilidad: `BaseRules.Repair` estuvo
  implementada y probada sin que ninguna acción la invocara
  (`BaseRules.cs:390-452`); la zona del módulo la expuso con `RepairFromBase`
  (`ActivationZone.cs:334-336`) y `--base-test` la ejerce
  (`SelfTest.Base.cs:199-248`). La prueba en verde no medía si el jugador llegaba.

