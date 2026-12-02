# Changelog

Cambios relevantes de Orbital Rocket Simulator (ORS). Formato inspirado en Keep a Changelog; versionado semántico.

## [Sin publicar]

Unidades posteriores al cierre de 0.1.0. Esa entrada queda como retrato de su
cierre —646 casos en 92 suites, traslado del RCS solo en el vertical— y lo de
después va acá. Al día de hoy el núcleo suma 654 casos en 93 suites, de
`dotnet test --list-tests`; lo abierto está en `TODO.md`.

### Added

- **RCS traslacional en los dos ejes:** la flecha arriba empuja hacia el morro y
  la de abajo hacia la cola, sin girar la nave; con `Shift`, la izquierda y la
  derecha empujan de costado. Los dos pedidos entran al mismo eje local, que gira
  con la nave, y cobran propelente y batería por el mismo drenaje del giro, con
  la apertura a fondo. Con `Shift` apretado la rueda no recibe pedido: la misma
  pulsación no empuja de costado y rueda a la vez
  (`Main.cs:322-371,1294-1350`; `Vessel.cs:672-702`).
- **Pruebas del cableado:** `CatalogoAlVueloTests` fija que el empuje, el ISP, la
  masa seca y la capacidad de un tanque salen del catálogo y llegan al vuelo
  (`tests/Ors.Core.Tests/CatalogoAlVueloTests.cs:64,100,131,164`);
  `BalanceMarginTests` vigila el margen del banco con su valor y su banda, no
  solo con el signo (`:166-214`); `SystemMapFrameTests` cubre el borde del
  cuerpo, el margen y las ventanas ancha y alta (`:44,68,116,140`); y
  `SolarSystemLoaderTests` afirma relieve y nivel del mar de ida y vuelta
  (`:76-87`).
- **Autotests de escena:** tres de los cuatro caminos por los que una nave deja
  de tener el mando —cambio de nave, salida a pie y carga de partida— se miden
  sobre el paso de la flota, no sobre el campo (`SelfTest.Fleet.cs:82-100,197-202,268-273`),
  más la comprobación de que a bordo la copia sigue siendo transparente
  (`:295-297`), y `--mixed-test` arma el eje lateral por la misma vía que el
  jugador y confirma que sin `Shift` la rueda conserva sus dos flechas
  (`SelfTest.Flight.cs:880-895`).

### Changed

- **Mapa del sistema:** se mantiene una sola escala, medida con el lado menor de
  la ventana, y la decisión queda escrita en el código: así un círculo se dibuja
  como círculo y las franjas vacías son el precio. La alternativa —una escala por
  eje— daba elipses de 2,67 a 1 en una ventana de 1920x720, es decir, un dato
  falso sobre la forma de la órbita (`SystemMapFrame.cs:5-21,65-70`).
- **Una guarda por regla:** el trasvase acoplado rechaza «no hay espacio en el
  destino» en un solo lugar, en vez de tres copias que se tapaban entre sí
  (`DockedTransfer.cs:119-129`), y el RCS comprueba propulsores y batería en una
  única función que usan el giro y el traslado (`Vessel.cs:861-904`). Los motivos
  que muestra el Alt+clic son los de esas guardas.
- **Motivo del trasvase:** la zona de servicio ya no anuncia «no hay nada que
  mover», un texto que la guarda única eliminó; quedan los dos motivos reales
  (`ActivationZone.cs:613-615`).

### Fixed

- **Ejes colgados en la nave que se deja el mando:** cambiar de nave, salir a
  pie, revertir y cargar partida dejan el acelerador, el giro, la tracción y el
  traslado en cero en la nave abandonada. Antes seguía acelerando, girando,
  rodando o empujando con el RCS mientras el jugador pilotaba la otra o
  maniobraba a pie (`Main.cs:997-998,1702-1716,1971-1976`). La limpieza queda en
  un solo punto —la escena copia los cuatro ejes en un único lugar y los olvida
  con `ForgetManualAxes`, `Main.cs:429,1360-1370`—, en lugar de un eje por
  camino: limpiar solo el acelerador dejaba los otros tres a bordo.
- **Limpieza deshecha en dos caminos:** la salida a pie y la carga de partida
  reaplicaban sobre la nave recién soltada los ejes que el jugador tenía
  apretados, y limpiaban un solo eje cada una (`Main.cs:320-329,423-429`).

### Conocido / abierto

- **Persistencia, sin arreglar (TODO 235):** `AtmosphereModel.ParachuteMultiplier`
  no se escribe ni se lee al guardar: tras guardar y cargar, Marte pasa de 1,8 a
  1 y Júpiter, Saturno, Urano y Neptuno de 3,0 a 1
  (`CelestialBody.cs:26`; `DefaultSolarSystem.cs:147,156,165,174,183`).
- **Persistencia, sin arreglar (TODO 236):** el cargador escribe campos del
  cuerpo que ninguna prueba afirma (`DisplayName`, `Eccentricity`,
  `ArgumentOfPeriapsis`, `Direction`, `RotationPeriod`, `Color`, entre otros),
  así que perderlos no rompe ninguna prueba.
- **Datos de catálogo sin efecto (TODO 241):** `AtmosphereModel.UpperAtmosphere`
  y `AtmosphereModel.ShockwaveIntensity` se escriben y se leen del archivo de
  sistema, pero ninguna regla de vuelo los consume: cambiar el valor no altera
  la densidad, el corte de atmósfera ni el calentamiento (`CelestialBody.cs:36,39`;
  afirmados como dato en `SolarSystemLoaderTests.cs:315-330`). Se declaran datos
  de catálogo a propósito. Cablearlos rompe la calibración: con `UpperAtmosphere`
  como corte, la Tierra terminaría su atmósfera a 9 990 m en vez de los 30 000 m
  declarados y su densidad a 20 000 m pasaría de 6,1×10⁻⁶ a cero, que es el
  valor que usa `PhysicsTests.cs:228`; Marte cortaría a 3 000 m en vez de 20 000
  (`,142,145`). Con `ShockwaveIntensity` como
  multiplicador del calor, Marte calentaría un 65 % menos y los gigantes un 50 %
  menos, contra la calibración de `ThermalModel.cs:22-26`.

## [0.1.0] - 2026-11-29

Primera versión jugable. La fecha es la del cierre del 29/11/2026 registrado en
`PROGRESO.md`; sin historial de Git a mano, no se consultó ningún commit.

### Added

- **Núcleo de vuelo:** órbitas keplerianas en doble precisión, esferas de
  influencia, sistema solar de 40 cuerpos, terreno determinista y rieles que se
  cortan al entrar en la atmósfera o en la superficie.
- **Predicción y maniobras:** el mapa encadena órbitas al cruzar una esfera de
  influencia; nodos de maniobra y `BurnAutopilot`, que corta al Δv pedido.
- **Transferencias:** Hohmann con ventana de fase y transferencia automática
  completa (salida, costeo, apuntado del periapsis y captura).
- **Flota multi-nave:** varias naves en el mismo cuerpo, reglas de atraque y
  fusión con ajuste a la rejilla.
- **Física por pieza:** integridad, desprendimiento por impacto, escombros con
  cuerpo propio, choque inelástico entre naves, reingreso térmico con escudo,
  daño parcial y enfriamiento en el vacío.
- **Mecánicas de la referencia:** booster sólido, globo, LES con impulso de escape,
  superficies de control, ruedas con tracción por carga, paracaídas de dos fases,
  agua y amerizaje, electricidad y recursos.
- **Bases planetarias:** una base es una nave anclada (`base_core_2x2`); anclar,
  soltar, reabastecer y reparar por Alt+clic, con anclaje persistente y servicio
  a la visitante atendible.
- **Carrera y economía:** fondos, precios por categoría y masa, desbloqueo desde
  la paleta, seis mejoras con tienda (`F7`), desafíos y tutoriales.
- **HUD:** telemetría, franja de controles y una línea por sistema de la nave
  (booster, globo, ruedas, EVA, paracaídas, torre, carenado, acople y daño), con
  anchos medidos con la fuente del tema.
- **Editor y datos:** rejilla, paleta, rotación, simetría y validación por el
  núcleo; piezas y sistemas solares cargables desde JSON.
- **Persistencia:** partida y flota en JSON, formato versión 2 con recursos por
  pieza y estado por pieza (gas, batería, cardán, integridad, anclaje).
- **Verificación:** dieciocho autotests de escena sin ventana (vuelo, órbitas,
  captura, bases, HUD, carrera, editor y rendimiento, entre otros),
  `tools/verify.ps1` y `tools/cerrar.ps1`, más el índice de auditorías por
  mutación. El núcleo suma 646 casos en 92 suites.

### Changed

- **Identidad:** el producto pasa a Orbital Rocket Simulator (ORS), con namespaces `Ors.*`.
- **Catálogo:** crece a 30 piezas; empujes, ISP, masas y tolerancias se
  transcriben de la referencia, y la apertura parcial del paracaídas pasa a 0,10.
- **Tracción:** la rueda reparte el peso de la nave y aplica fricción sobre esa
  carga, con la pendiente como freno y un tope de 20 m/s.
- **HUD:** el empuje se publica en toneladas-fuerza, el descenso lleva unidad por
  cifra y las fases de los pilotos se muestran en español.
- **Editor:** `Enter` guarda el diseño antes de lanzar; el editor abre con el último.
- **Presentación:** `SelfTest.cs` y `Hud.cs` se parten en parciales por mecánica.

### Fixed

- Namespace `Ors.Core.Math` y miembro `System` tapaban `System.Math`; un motor sin
  tanque propio nunca empujaba; el área frontal sumada frenaba el cohete en la
  atmósfera baja.
- La anomalía devolvía tiempos negativos; entrar en una esfera de influencia no se
  detectaba y los rieles propagaban la órbita anterior a la quema; el delta-v del
  piloto se contaba en tiempo real.
- Cargar con piloto activo lanzaba `ArgumentException` y no reseteaba calor, nodo
  ni dificultad; un archivo con campos nulos tumbaba el editor o el juego.
- Fusionar naves perdía batería, integridad, temperatura y gas del globo; la
  batería tampoco se guardaba y volvía llena.
- El carenado desaparecía sin escombros, una pieza caliente no se enfriaba en el
  vacío y la etapa nueva encendía un motor tapado.
- La base perdía «Soltar» con solo existir otra nave en la flota.
- La franja de controles medía 2452 px sobre 1280 y el HUD anunciaba toda
  destrucción como impacto; `tools/verify.ps1` omitía escenas en silencio.

### Conocido / no incluido

- **Tubería de combustible:** solo reordena el drenaje porque la conectividad ya
  alcanza todo tanque unido; no agrega combustible alcanzable ni tiene línea de
  HUD. Es una decisión de producto no tomada (`TODO.md` 167).
- **Traslación del RCS sin eje lateral** al cierre de esta versión: las flechas
  laterales eran de las ruedas, así que el traslado iba solo en el vertical. Se
  resolvió después del cierre, en [Sin publicar].
- **Mapa del sistema:** el encuadre usa el lado menor de la ventana
  (`SystemMapFrame.cs:65-70`) y los radios son logarítmicos (`:98-104`), así que
  una ventana angosta atenúa todo el mapa. La escala única es deliberada; la
  decisión y su motivo están en el código y en [Sin publicar].
- **Transferencias aproximadas:** órbitas tratadas como circulares y coplanares;
  el plan orienta, no garantiza, en órbitas muy excéntricas (`PROGRESO.md`).
- **Sin `LICENSE`** y con un correo personal versionado; falta decidir qué
  documentos internos se publican (`TODO.md` 173).
- **Sin prueba ejecutable:** aspecto visual del terreno, clics reales de ratón y
  rieles largos; los autotests de escena exigen Godot 4.7.2 mono.
