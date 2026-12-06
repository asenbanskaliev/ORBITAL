# PROGRESO.md — Bitácora de avance

## 06/12/2026 — Banco aislado de recuperación

- [#472](https://github.com/asenbanskaliev/ORBITAL/pull/472) integrado en `1c4a0e4a7d2954b1735a4d439510dd9ed7399def`. Aperturas parcial/completa de las tres velas, amerizaje y reapertura de la misma sesión en 720p ES y 1080p EN, a partir de una entrada preparada a 1.000 m. Banco optativo, no ejecutable comercial ni vuelo de jugador desde la plataforma.
- [Núcleo posterior](https://github.com/asenbanskaliev/ORBITAL/actions/runs/47649200987) y [juego/exportación](https://github.com/asenbanskaliev/ORBITAL/actions/runs/47649200955) verdes. `pwsh -File tools/verify.ps1 -SoloNucleo`: 1631 verdes, 0 fallos, 0 omitidas. CSV del catálogo y naves de ejemplo idénticos.

## 06/12/2026 — Anclajes del editor y medición de referencia

- [#468](https://github.com/asenbanskaliev/ORBITAL/pull/468) integrado en `f8803d5501fe6cbf6a4f70e465c7c7efbdadf049`. Auditoría nativa del montaje simétrico a 720p ES y 1080p EN con positivo y control desplazado. El banco solo se añade en una copia de QA; no entra en el ejecutable normal.
- Verificación posterior a la fusión: [núcleo](https://github.com/asenbanskaliev/ORBITAL/actions/runs/47643685831), [juego y exportación](https://github.com/asenbanskaliev/ORBITAL/actions/runs/47643685834), y `pwsh -File tools/verify.ps1 -SoloNucleo`: 1631 casos, cero fallos y cero omitidas. CSV del catálogo y naves de ejemplo idénticos a la línea base.
- [Windows Server 2022](https://github.com/asenbanskaliev/ORBITAL/actions/runs/47642951303): cinco de seis pares con el mismo binario superan el 2 %. A y B no se fusionan; el siguiente criterio es demostrar que un equipo dedicado puede resolver ese margen con la suite completa.

## 05/12/2026 — Persistencia: primeras dos megatandas

- [#395](https://github.com/asenbanskaliev/ORBITAL/pull/395): fusión confirmada en `401e9a640ff1b0cc12ed8443ad1e862942e5256f`. Conservación byte a byte de versiones futuras del archivo vivo y respaldo, incluidas flotas. [Núcleo](https://github.com/asenbanskaliev/ORBITAL/actions/runs/47561253260) y [juego/exportación](https://github.com/asenbanskaliev/ORBITAL/actions/runs/47561253286) superados.
- [#396](https://github.com/asenbanskaliev/ORBITAL/pull/396): fusión confirmada en `3d0161488c58313d2209c18e8a44bd9bb2afb046`. Diario de compras con SHA-256, recuperación previa al acceso, cerrojo compartido y pruebas de interrupciones inyectadas. [Núcleo](https://github.com/asenbanskaliev/ORBITAL/actions/runs/47561761609) y [juego/exportación](https://github.com/asenbanskaliev/ORBITAL/actions/runs/47561761642) superados.
- Alcance pendiente: guardado conjunto de vuelo y desafíos, cierre real de procesos, política completa de formatos, ranuras, autoguardado y revisión independiente. Las pruebas de excepción no sustituyen un corte eléctrico; la migración de versiones futuras no se promete.


## 05/12/2026 — Persistencia: integración posterior

- #397: metadatos de mundo y tutoriales validan la versión, incluyendo flotas antiguas; pruebas sintéticas de versiones 1–6 y culturas.
- #398: el archivo temporal se comprueba byte a byte antes de publicarlo y se rechazan escrituras excesivas.
- #400: guardado conjunto de vuelo y desafíos, diario v2 compatible con v1. [Núcleo](https://github.com/asenbanskaliev/ORBITAL/actions/runs/47563568516) y [juego](https://github.com/asenbanskaliev/ORBITAL/actions/runs/47563568508) superados.
- #401: [diez terminaciones reales](https://github.com/asenbanskaliev/ORBITAL/actions/runs/47563847371) de procesos escritores, con comprobación de generaciones, respaldo e idempotencia. No es una prueba de corte de electricidad.
- #402: ranuras de vuelo independientes, SHA-256, importación/exportación y autoguardado opcional cada 1, 3 o 5 minutos. [Núcleo](https://github.com/asenbanskaliev/ORBITAL/actions/runs/47564758777) y [juego](https://github.com/asenbanskaliev/ORBITAL/actions/runs/47564758743) superados.
- #404: importación y exportación de diseños sin modificar el borrador ni sobrescribir el destino. [Núcleo](https://github.com/asenbanskaliev/ORBITAL/actions/runs/47565199865) y [juego](https://github.com/asenbanskaliev/ORBITAL/actions/runs/47565199873) superados.
- Decisiones: conservar economía y desafíos globales al cargar una ranura; autoguardado inicialmente desactivado; límite individual de 1 MiB. No se garantiza lectura por versiones anteriores ni resistencia física a cortes de alimentación.
- Pendientes de acreditación: revisión independiente, archivos históricos reales, interacción específica con el selector de ranuras en ventana y validación de alarmas v7 y rendimiento/mutaciones (#403 y #405).

## 28/11/2026 — Sesión 1

### Entorno verificado

- `dotnet --list-sdks`: 10.0.301 y 8.0.404. El proyecto apunta a `net8.0`, que
  es lo que soporta Godot 4 con C#.
- `git` configurado con el autor del proyecto. Repositorio `<repo>`
  inicializado en la rama `master`.
- Godot 4.7.2 stable mono instalado en
  `%LOCALAPPDATA%\Programs\Godot\Godot_v4.7.2-stable_mono_win64\`.
  Se verificó la presencia de `Godot_v4.7.2-stable_mono_win64.exe` y del
  ejecutable de consola. Antes de esta sesión Godot no estaba instalado.
- Herramientas auxiliares disponibles: `ilspycmd` 10.1.1.8388, `codegraph`,
  `gentle-ai`.

### Análisis dla referencia medida

- Build el motor Unity 6000.1.17f1. `el ensamblado de referencia` contiene 1505 tipos y 7889
  métodos; la descompilación produjo 736 archivos `.cs` en un directorio
  temporal **fuera del repositorio**, para no incorporar código derivado.
- Se extrajo la tabla completa de planetas: 40 cuerpos con radio, gravedad,
  padre, semieje mayor, excentricidad, argumento del periapsis, sentido de giro,
  multiplicador de esfera de influencia y parámetros de atmósfera.
- Se documentaron las fórmulas de gravedad, atmósfera, arrastre, calentamiento,
  Kepler, esfera de influencia, empuje, flujo másico, masa y centro de masa.
  Están resumidas en

### Implementación

Núcleo `Ors.Core` (sin dependencias de motor):

| Módulo | Contenido |
| --- | --- |
| `Numerics` | `Vec2d`, `MathUtil` |
| `Orbital` | `KeplerSolver`, `ConicOrbit`, `OrbitalState` |
| `World` | `CelestialBody`, `AtmosphereModel`, `SolarSystem`, `DefaultSolarSystem`, `TerrainGenerator` |
| `Parts` | `PartDefinition`, `PartCatalog`, `PartInstance`, `VesselStage`, `Vessel` |
| `Physics` | `RigidBody2D`, `DragModel`, `TimeWarpController`, `FlightSimulator`, `AscentGuidance` |

### Errores encontrados y corregidos

1. **Namespace `Ors.Core.Math`**: tapaba `System.Math` en todos los archivos con
   `using Ors.Core.Math;`. Se renombró a `Ors.Core.Numerics`.
2. **Propiedad `FlightSimulator.System`**: un miembro llamado `System` también
   tapa el namespace de.NET. Se renombró a `World`.
3. **Nombre de motor sin combustible**: `PartInstance.EffectiveThrust` exigía
   `Fuel > 0` en la propia pieza, pero los motores no llevan tanque. Ningún motor
   habría empujado nunca. Ahora la pieza decide por estado y la nave decide por
   combustible disponible en su etapa (`HasFuelInActiveStage`).
4. **Área frontal sumada**: `Vessel.DragArea` sumaba el área de todas las piezas,
   dando 8 m² para un cohete de 2 m de diámetro y frenándolo a 300 m/s en la
   atmósfera baja. Ahora usa la sección de la pieza más ancha con factor de forma
   circular (π/4).
5. **Ascenso sin guiado**: con 2855 m/s de delta-v el cohete supera la velocidad
   de escape en superficie (2484 m/s) y se iba de la Tierra antes de circularizar.
   Se implementó `AscentGuidance`: corta el motor al alcanzar el apoapsis
   objetivo, costea, y quema prograde para levantar el periapsis.
6. **Propagación de anomalía**: `NextTimeAtTrueAnomaly` devolvía tiempos
   negativos por operar con diferencias angulares en lugar de anomalías medias.
   Se reescribió sobre anomalía media y se normalizó `TrueAnomalyAt`.

### Evidencia de pruebas

`
dotnet test
Correctas! - Con error: 0, Superado: 79, Omitido: 0, Total: 79
`

Archivos de prueba: `MathTests` (15), `OrbitalTests` (14), `VesselTests` (15),
`PhysicsTests` (13), `WorldTests` (15), `FlightTests` (7).

La prueba más costosa de sostener es
`FlightTests.Ascenso_CoheteDeDosEtapas_AlcanzaOrbita`: simula el vuelo completo
a 50 pasos por segundo, separa la primera etapa automáticamente y verifica que
el periapsis quede por encima de la atmósfera.

### Capa de presentación (Godot 4)

- Proyecto `game/` con `Godot.NET.Sdk/4.7.2`, `net8.0`, referencia a `Ors.Core`.
- `NuGet.config` declara los paquetes que la instalación mono trae en disco, así
  que la solución compila sin red.
- `project.godot` con escena principal mínima; el resto del árbol (renderizador y
  HUD) se construye por código.
- `WorldRenderer`: terreno por muestreo angular con la altura del generador,
  nave dibujada pieza por pieza con la transformación del cuerpo rígido, estrellas
  fijas, tinte de atmósfera según densidad, y modo mapa con la órbita completa.
- `Hud`: altura, velocidad vertical y horizontal, apoapsis, periapsis,
  combustible, masa, delta-v, etapa, empuje, TWR, modo y tiempo.
- `Main`: entrada del jugador (acelerador, giro, etapa, lanzamiento, tiempo,
  piloto automático, mapa, zoom) y bucle de simulación.

Verificación sin ventana:

`
Godot... --headless --path game -- --autotest
AUTOTEST nave=Demostracion piezas=7...
AUTOTEST fase=Done etapa=1 altura=98871 velocidad=1628
AUTOTEST apoapsis=227037 periapsis=91755 periodo=2082
AUTOTEST OK
`

### Reingreso térmico

- `ThermalModel` reproduce la estructura de `la formula aerodinamica.GetTemperature` del
  original: potencia de la velocidad y de la densidad, reducción al ascender,
  techo lineal en la velocidad mínima de calentamiento y suavizado sobre 2000.
- El calor se aplica solo a la cara frontal de la nave (proyección de las piezas
  sobre el eje del aire); lo que va detrás se enfría. Por eso un escudo térmico
  adelante protege de verdad.
- Calentar usa τ = 4 s y enfriar τ = 30 s: sube rápido, baja lento.
- Pieza nueva en el catálogo: `heat_shield_2x1`, tolerancia 6000.
- Al superar su tolerancia, la pieza destruye la nave con `Overheated`, distinto
  de `Crashed`, para no confundir sobrecalentamiento con impacto.
- El HUD muestra temperatura y tolerancia solo cuando hay calor.

Evidencia: 12 pruebas nuevas. Reingreso a 1200 m/s sin escudo destruye por calor;
con escudo sobrevive; ascenso a 800 m/s no se confunde con reingreso; descenso a
200 m/s no calienta.

Dos expectativas iniciales estaban mal y se corrigieron en las pruebas, no en el
modelo: usé velocidad tangencial para simular ascenso (el ascenso es radial) y
calculé mal cuánto sube la temperatura en un segundo con τ = 4.

### Editor visual y guardado en juego

- `game/Scenes/Editor.tscn` + `Editor.cs`: rejilla de un metro por celda, paleta
  de piezas, colocación con clic izquierdo, borrado con clic derecho, rotación con
  R, simetría con X y validación en vivo. Lanzar con Enter pasa la nave a la
  escena de vuelo por `BuildSession`.
- El editor no reimplementa la validación: consulta `PartStructure`, la misma
  clase que usan las pruebas.
- En vuelo, F5 guarda la partida y F9 la carga; la ruta es la carpeta de usuario
  que Godot provee para el proyecto.

### Cierre: P8 y auditoría final

- **P8** La escena vuela una flota: `Main` usa `VesselFleet`, el renderizador dibuja
  todas las naves del mismo cuerpo (la activa a color, las demás atenuadas), `C`
  alterna la nave activa y `Y` suelta un módulo de prueba a 25 m. El acople se
  comprueba cada fotograma con las reglas del núcleo y, al fusionar, la nave
  absorbida sale de la flota.
- El audio de impacto y aterrizaje ahora se dispara por transición de estado, no
  por el resultado de un paso: con una flota no hay un único resultado.
- **Auditoría final**: 268 pruebas del núcleo y 8 autotests de escena en verde,
  incluidos menú, vuelo, nodo, transferencia, quema, Luna, sistema, diseño y
  rendimiento. Las cifras de las piezas siguen declaradas como calibradas y no
  extraídas de los assets.

### P10, P12 y auditoría

- **P10** `TelemetryRecorder` muestrea una vez por segundo en un buffer circular, y
  el HUD muestra el resumen de la misión: altura y velocidad máximas, calor máximo
  y combustible inicial y final.
- **P12** `Localization` vive en el núcleo para que la paridad entre idiomas sea un
  test y no una cadena vacía en pantalla. Menú y ajustes ya leen de ahí; el HUD y
  el editor siguen con literales.
- **Auditoría parcial**: 268 pruebas y 8 autotests en verde. No se declara completa
  porque P8 sigue abierto: el núcleo simula varias naves y sabe acoplarlas, pero la
  escena de vuelo todavía vuela una sola.

> **Corrección del 29/11/2026.** Hoy es falso que la escena vuele una sola nave:
> `Main.cs:36` declara `private VesselFleet? _fleet`, `Main.cs:157` lo construye con
> `_fleet = new VesselFleet(_system)` y `Main.cs:1194` rota la nave activa con
> `CycleFleet`. P8 figura `[x]` en `PLAN.md:352`.

### P7 y P11: flota multi-nave y piezas desde datos

- **P7** `VesselFleet` simula varias naves con un único tiempo acelerado. El reloj
  no se comparte: cada simulador suma el mismo delta y quedan sincronizados, así
  que no hace falta un reloj global. `DockingRules` exige puerto en ambas naves,
  menos de una celda entre puertos, menos de 2 m/s relativos y ejes a menos de 10°.
  `VesselMerge` lleva las piezas del invitado al marco del anfitrión, **las ajusta
  a la rejilla** y rechaza solapamientos antes de mutar nada.
- **P11** `PartLibrary` expone el catálogo como instancia en vez de estado
  estático, y `PartLibraryLoader` lo guarda y carga en JSON con once validaciones
  tipadas. `PartCatalog.Default` publica el catálogo de fábrica con el mismo tipo.
- El catálogo tiene **22** piezas, no 23: el worker lo contó y usó
  `PartCatalog.All.Count` en vez de un literal, así que no inventó un número.

Dos errores propios en el camino, ambos de marcos de referencia: una propiedad
llamada `System` que tapaba el namespace (el mismo error que ya estaba documentado
en `AGENTS.md`) y un helper de prueba que mezclaba celdas de rejilla con
coordenadas de mundo.

Evidencia: 255 pruebas en verde.

### P5 a P13: física fina, datos y medida

- **P5** Separación con impulso real y RCS que consume. `SeparateStage` reparte el
  impulso por masas: la etapa descartada se lleva velocidad hacia atrás y la nave
  recibe el empuje contrario. El control de actitud exige propulsores RCS y drena
  combustible; girar en el vacío dejó de ser gratis.
- **P6** Daño térmico parcial. La pieza que excede su tolerancia se desprende con
  lo que quede desconectado del módulo de mando. Un reingreso se lleva la cola y
  la cápsula sigue viva hasta que el calor la alcanza. Se bajó la tolerancia de la
  cápsula a 900° para que el escudo térmico sea una decisión de diseño.
- **P9** Sistemas solares desde archivo. `SolarSystemLoader` lee y escribe el
  sistema completo en JSON con validación tipada, y el juego carga `sistema.json`
  de la carpeta de usuario si existe. Un archivo roto avisa y cae al de fábrica.
- **P13** Perfil de rendimiento medido, no supuesto: 0,3 µs por paso de física en
  atmósfera, 23,7 µs por salto en rieles y 1,01 ms por predicción de trayectoria
  con 40 cuerpos. El autotest falla si se sale del presupuesto.

Evidencia: 231 pruebas y 8 autotests en verde.

### Revisión independiente y corrección

Se corrió el review nativo (`gentle-ai`, RDD activo) sobre el tramo `588346a..HEAD`
con el lente `review-reliability`. Un revisor con contexto fresco leyó las 35
rutas y encontró siete defectos, dos severos, con pruebas de reproducción.

| # | Severidad | Defecto | Corrección |
| --- | --- | --- | --- |
| 1 | CRITICAL | El salto en rieles solo miraba el punto final: una nave con periastro bajo la superficie atravesaba el planeta sin arrastre, calor ni choque (530 órbitas a 5 000 000×, todas «sanas») | Se muestrea el salto y se corta en la primera entrada a la atmósfera o al terreno |
| 2 | BLOCKER | Cargar partida con un piloto activo producía un paso de tiempo negativo y `Math.Clamp` lanzaba `ArgumentException` | El piloto resincroniza si el reloj retrocede; cargar limpia pilotos, nodo y predicción |
| 3 | WARNING | Tras cargar, el simulador nuevo nacía con `HeatMultiplier=1` y warpH por defecto | `ApplySettings` también se aplica al cargar |
| 4 | WARNING | Un `diseno.json` con `Parts: null` producía `NullReferenceException` y tumbaba el editor | Validación con `DesignException` |
| 5 | WARNING | Igual en partidas: `Vessel: null` mataba el juego en vez de mostrar el error | Validación con `SaveGameException` |
| 6 | WARNING | El HUD anunciaba toda destrucción como «IMPACTO A 0 m/s», incluso la térmica | Distingue sobrecalentamiento de impacto |
| 7 | SUGGESTION | Cargar no limpiaba el nodo: ejecutarlo después quemaba en el lugar equivocado | Se limpia todo el estado del vuelo anterior |

El harness cerró la revisión en `stop / native_stop_required`: no autocorrige
porque la causalidad de un hallazgo severo quedó sin corroborar, y la acción es
del mantenedor. Los defectos se corrigieron igual, que es el punto.

Evidencia: 214 pruebas y 7 autotests en verde. Tres pruebas nuevas solo para el
punto 1, más las de reloj retrocedido y validación de archivos corruptos.

### Predicción de trayectoria multi-cuerpo

- `TrajectoryPredictor` devuelve los tramos encadenados: la órbita actual, el
  instante en que cambia de cuerpo y la órbita siguiente, ya en el marco del
  cuerpo nuevo. El mapa deja de dibujar una elipse que deja de ser cierta al
  cruzar una esfera de influencia.
- Dos búsquedas separadas porque tienen escalas distintas: salir de una esfera
  grande tarda días; cruzar la esfera de una luna puede durar minutos. Un único
  muestreo con paso fijo se saltaba lo segundo — el test lo destapó con un paso
  de 5000 s contra un cruce de 1200 s.
- La búsqueda devuelve el cuerpo destino junto con el instante. Deducirlo
  después desde el borde es ambiguo: la bisección cae justo en la frontera y no
  se puede decidir si fue entrada o salida.
- En el mapa, los tramos siguientes se dibujan en azul claro con un punto en el
  cambio de cuerpo.

Evidencia: 7 pruebas. Una órbita circular es un solo tramo; una trayectoria de
escape encadena con el padre; entrar en la Luna se anticipa como segundo tramo;
los tramos son continuos en el tiempo.

### Ajustes del jugador

- `GameSettings` guarda volumen, silencio, límite de física del tiempo acelerado
  y dificultad térmica. Los valores se recortan a rango al guardar y al cargar.
- Un archivo de preferencias roto **no impide jugar**: se devuelven los valores de
  fábrica en vez de lanzar.
- Los ajustes cambian cosas verificables: el límite de física recorta el escalón
  actual (`SetMaxPhysicsIndex`), y la dificultad térmica multiplica la
  temperatura de equilibrio del reingreso (`HeatMultiplier`).
- En el menú, `Ajustes` abre un panel con tres deslizadores y silencio. Cada
  control guarda al moverse; no hay botón de confirmar porque nada de esto puede
  dejar el juego en un estado inválido.

Evidencia:

`
MENUTEST botones=5 titulo="ORBITAL ROCKET SIMULATOR"
MENUTEST OK

Correctas! - Con error: 0, Superado: 197, Omitido: 0, Total: 197
`

### Sonido propio por síntesis

- `SoundBank` genera todo el audio en código: bucle de motor (ruido filtrado),
  golpe de aterrizaje, explosión, pitido de alarma y golpe de separación. No hay
  un solo archivo de audio en el repositorio.
- El bucle del motor se filtra de forma circular —dos pasadas sobre el mismo
  buffer— para que el estado al final coincida con el del principio y el
  empalme no haga clic.
- `AudioSystem` convierte las muestras a PCM de 16 bits en memoria y las
  reproduce: el motor sigue al acelerador en volumen y tono, los golpes usan un
  pool de cuatro reproductores para poder solaparse, y la alarma suena cada
  medio segundo por encima del 80% de la tolerancia térmica.
- `F2` silencia. El juego arranca con audio.

Evidencia: 10 pruebas sobre las señales mismas, no sobre «no falló».

`
Correctas! - Con error: 0, Superado: 187, Omitido: 0, Total: 187
`

Se verifica que las señales sean finitas y acotadas, que el motor tenga energía,
que el bucle no salte al empalmar, que los golpes decaigan, y que el pitido
tenga **la frecuencia pedida** contando cruces por cero.

### Transferencia automática completa

- `CapturePlanner` resuelve las dos maniobras de llegada. La primera sube el
  periapsis con una quema **transversal**: una transferencia bien apuntada llega
  al centro del destino, así que sin esto la nave impacta antes de poder frenar.
  La segunda frena en ese periapsis para cerrar la órbita.
- El apuntado se resuelve por bisección sobre el Δv: la relación entre empuje y
  periapsis resultante no es lineal, y 60 pasos son exactos a efectos prácticos.
- `TransferAutopilot` encadena todo: ventana, salida, costeo, apuntado y
  captura, y elige el escalón de tiempo acelerado en cada fase.
- Podría haberse hecho solo con prograde/radial, pero esas dos direcciones no
  son ortogonales cuando la velocidad no es perpendicular al radio. Para apuntar
  el periapsis de una aproximación casi radial hacía falta un nodo que acepte un
  vector, y eso es `ManoeuvreNode.FromVelocityChange`.

Evidencia:

`
MOONTEST fase=Done cuerpo=Moon altura=191229 excentricidad=0,0045 viaje_h=10,7
MOONTEST OK
`

Llegada a la Luna en órbita cerrada, sin intervención manual, en 10,7 h.

### Persistencia del diseño del cohete

- `VesselDesignStore` guarda el **plano**, no el vuelo: qué pieza va en cada
  celda, con su rotación. Nada de combustible, motores encendidos ni etapas
  separadas.
- Al cargar, el plano se materializa con los tanques llenos y los motores
  apagados, igual que en la plataforma. El Δv aparece recién al encender.
- El editor abre con el último diseño guardado, y `Enter` lo guarda antes de
  lanzar: si el vuelo sale mal, el cohete sigue ahí.
- `F5` guarda y `F9` carga dentro del editor.

Evidencia:

`
DESIGNTEST piezas=7/7 masa=10,28/10,28 etapas=2/2 valida=True
DESIGNTEST OK
`

Antes de esto, construir un cohete y salir del editor lo borraba para siempre.
Para un juego que se presenta como *Rocket Builder*, no era una mejora
pendiente: era un agujero en el bucle central.

### Vista del sistema completo

- `SystemMapFrame` calcula el encuadre: centro en el cuerpo actual y escala para
  que sus hijos directos entren en pantalla. En órbita terrestre encuadra Tierra
  y Luna; en órbita heliocéntrica, los diez planetas.
- Los tamaños de los cuerpos son logarítmicos y esquemáticos: en un cuadro de
  10¹¹ metros el Sol y un asteroide de 100 m no comparten escala lineal. Las
  posiciones sí son reales.
- En el juego, `V` alterna la vista del sistema; `Tab` sigue eligiendo destino y
  el destino se marca con un anillo.

Evidencia:

`
SYSTEMTEST foco_tierra_hijos=2 luna_px=150 foco_sol_hijos=10 pluton_px=330
SYSTEMTEST OK
`

La cuenta vive en el núcleo y no en el renderizador porque tiene casos incómodos
—sistemas de un solo cuerpo, escalas de 10¹¹ m, viewport de 0×0— que conviene
poder verificar sin abrir una ventana.

### Llegar a otro cuerpo: entrada en la esfera de influencia

La prueba de viaje a la Luna destapó dos defectos que hacían imposible llegar a
cualquier parte:

1. **Solo se detectaba salir de una esfera de influencia, nunca entrar.** La nave
   pasaba de largo junto a la Luna sin que su gravedad hiciera nada: la
   transferencia te apuntaba y el simulador no te recibía. Ahora
   `FlightSimulator.ResolveBodyChange` resuelve las dos direcciones, con margen
   de entrada (0.999) para no oscilar en el borde.
2. **Al pasar de física a rieles se propagaba la órbita vieja.** `RailsOrbit`
   quedaba congelada desde el último `SetOrbit` y no se reconstruía tras una
   quema: acelerar el tiempo después de quemar devolvía la nave a la órbita
   anterior. Ahora la órbita de rieles se congela del estado real en el momento
   de entrar, y el modo `OnRails` se refleja en el estado del simulador.

Evidencia, con el circuito completo: planificar, esperar la ventana, quemar,
costear y quedar capturado.

`
MOONTEST salida=595 m/s quema=22,5s viaje_previsto=12,4h viaje_real=7,8h cuerpo=Moon altura=2350393
MOONTEST OK
`

El viaje real es menor que el previsto porque la captura ocurre al entrar en la
esfera de influencia (2,48 Mm de radio), antes de llegar al apoapsis nominal.

Un detalle que también importa: quemar unos minutos después de la ventana no
sirve. Con un período orbital de ~1700 s, 300 s de retraso son media vuelta de
fase y la Luna ya no está donde llega la nave. Por eso el nodo se coloca en
`NextWindowTime` y el piloto espera, en lugar de quemar de inmediato.

### Tiempo acelerado correcto y usable

Dos defectos encontrados al revisar el piloto de maniobra, no adivinados:

1. **El delta-v se contaba en tiempo real, no simulado.** `Advance` multiplica por
   la velocidad de warp, pero el piloto recibía el delta del fotograma. A 2× la
   nave avanzaba el doble de lo que el piloto registraba y el corte llegaba
   tarde. Ahora el piloto deduce el paso de `sim.Time`, así que el resultado no
   depende de la aceleración.
2. **Se podía acelerar en rieles dentro de la atmósfera.** En rieles no se
   calculan fuerzas: un reingreso entero se podía atravesar sin arrastre ni
   calentamiento. `FlightSimulator.Advance` ahora detecta la atmósfera y vuelve a
   física y tiempo real.

Además, `BurnAutopilot` pide tiempo real durante alineación y quema, y
`TimeWarpController.IndexThatDoesNotOvershoot` elige el escalón más alto que no
se pasa del instante del encendido en un solo fotograma.

Evidencia: tres pruebas nuevas, y el autotest de quema sigue dando 0,06% de error.

### Ejecución automática de maniobras

- `BurnAutopilot` ejecuta un nodo: espera su momento, orienta la nave a velocidad
  de giro limitada, enciende solo cuando el error de puntería es menor a 0.01 rad
  y corta al llegar al Δv pedido.
- La quema se centra en el instante del nodo: arranca media duración antes,
  porque una quema real no es instantánea.
- El Δv aplicado se acumula integrando `F/m·dt` de cada paso, no contando
  segundos. Ese detalle es lo que hace que el corte sea correcto aunque la masa
  baje y la aceleración suba mientras se quema.
- En el juego, `X` ejecuta el nodo planificado y fuerza tiempo real.

Evidencia:

`
BURNTEST fase=Done aplicado=150/150 m/s apoapsis_plan=314798 apoapsis_real=314403 error=0,06 %
BURNTEST OK
`

La órbita real queda a 0,06% del plan. Ese número es el que importa: no prueba
que el piloto encienda, prueba que el plan se cumple.

### Identidad del producto: Orbital Rocket Simulator (ORS)

- Nombre oficial: **Orbital Rocket Simulator** (ORS). Eslogan: *Build. Launch.
  Explore.* / *Construye. Despega. Explora.*
- Se renombraron los identificadores internos: `Ors.Core`, `Ors.Core.Tests`,
  `Ors.Game`, `Ors.slnx` y los namespaces `Ors.*`. Las 134 pruebas siguen en
  verde después del renombre, y los cinco autotests de escena también.
- `project.godot` publica el nombre y la descripción con las palabras clave de
  posicionamiento (Rocket Simulator, Space Simulator, Rocket Builder, Orbital
  Mechanics, 2D Space Simulator, Realistic Rocket Physics, Space Exploration).
- La carpeta del repositorio sigue siendo `<repo>` para no romper rutas del
  trabajo en curso. El nombre del producto no depende de ella.
- Consecuencia a tener en cuenta: Godot deriva la carpeta de datos de usuario
  del nombre del proyecto, así que las partidas guardadas con el nombre anterior
  quedan en otra ruta. No hay migración automática; las partidas nuevas van a la
  carpeta de ORS.

### Transferencias entre cuerpos

- `TransferPlanner` calcula un Hohmann entre dos órbitas del **mismo cuerpo
  central**: Δv de salida (negativo si hay que frenar), Δv de llegada, duración,
  ángulo de fase requerido y próxima ventana.
- La ventana se busca muestreando la diferencia de fase y afinando por bisección,
  con guarda para no confundir un cruce de ±π con una ventana real.
- La elipse de transferencia se construye como cónica, así que se puede dibujar y
  propagar con el mismo código que todo lo demás.
- En el juego: `Tab` recorre los cuerpos que orbitan el cuerpo actual, dibuja el
  destino en verde suave y la elipse de transferencia en amarillo.
- Solo se ofrecen destinos que orbitan el cuerpo actual. Ir a Marte desde la
  Tierra exige primero salir de la esfera de influencia terrestre; ofrecerlo como
  si fuera un solo encendido sería mentir.

Evidencia:

`
TRANSFERTEST destinos=2 dv=811 salida=595 viaje_h=12,4 espera_h=0,3
TRANSFERTEST OK
`

Aproximaciones declaradas: órbitas tratadas como circulares y coplanares, y se
parte del radio actual de la nave. Para órbitas casi circulares el error es
chico; para una muy excéntrica el plan orienta, no garantiza.

### Nodos de maniobra

- `ManoeuvreNode` guarda una órbita de referencia congelada, un instante de
  encendido y un Δv en dos ejes: prograde y radial. De ahí deriva la dirección de
  la quema, la órbita resultante y el combustible necesario.
- La duración de la quema se calcula invirtiendo la ecuación del cohete, no
  dividiendo Δv por una aceleración constante: la masa baja mientras se quema.
- En el juego: `N` crea el nodo en el próximo apoapsis y abre el mapa; `J`/`L`
  ajustan prograde en ±50 m/s; `I`/`K` radial en ±25; `B` lo borra. La órbita
  planificada se dibuja en magenta sobre la actual.
- El nodo **no se ejecuta solo**. Describe la maniobra; el jugador la vuela.

Evidencia:

`
NODETEST dv=400 apoapsis_antes=100000 apoapsis_despues=1298998 quema=15,6s en 87s
NODETEST OK
`

> **Corrección del 29/11/2026 — ítem 310.** El 15,6 s de la evidencia es falso: el
> comando de hoy imprime `NODETEST dv=400 apoapsis_antes=100000
> apoapsis_despues=1298998 quema=21,4s en 87s`. Los 21,4 s son los correctos. La nave
> de la partida rápida (`SampleVessel.Demo`, 68,42 t cargadas) quema en la etapa 0
> con el Hawk: 120 tf y 240 s de ISP, o sea 0,5 t/s de consumo. La ecuación del
> cohete da una masa final de 68,42 / e^(400 / (240 · 9,8)) = 57,72 t, se queman
> 10,70 t y a 0,5 t/s son 21,40 s. El 15,6 pertenece a otra nave: a 0,5 t/s quemaría
> 7,80 t y exigiría una ISP de 337 s, más que los 290 del Frontier, el mayor del
> catálogo.
> La cifra queda clavada en `ManoeuvreTests.DuracionDeQuema_SigueLaEcuacionDelCohete`.

### Menús y flujo de juego

- `Menu.tscn` es la escena principal: construir, partida rápida, continuar
  partida o salir.
- `GameFlow` transporta entre escenas lo único que tiene que sobrevivir al
  cambio: la nave construida y la orden de cargar la partida guardada.
- `PauseMenu` reemplaza al cierre directo. Antes `Esc` terminaba el juego sin
  avisar: un toque accidental borraba el vuelo. Ahora abre una pausa con
  continuar, guardar, cargar, volver al editor y menú principal.
- La entrada discreta (etapa, lanzar, tiempo, mapa, guardar) pasó de sondeo por
  fotograma a eventos con `_UnhandledInput`. Antes, mantener `Espacio` separaba
  todas las etapas de golpe y mantener `T` saltaba al tiempo máximo.

Evidencia: `MENUTEST botones=4 titulo="ORBITAL ROCKET SIMULATOR"` y el autotest de vuelo sigue
pasando desde la escena de menú.

### Estado al cerrar P16-a (noviembre de 2026)

Este documento cuenta cómo se llegó hasta acá; el estado vivo está en `TODO.md`.
Lo que se agregó después de la sección anterior, con su evidencia:

- **Electricidad** (P15): baterías que almacenan, generación que carga y RCS que
  no gira sin energía.
- **Recursos** (P17): el combustible es un recurso con nombre; se transfiere
  entre tanques y entre naves acopladas con `U`, sin mover más de lo que cabe en
  el destino ni más de lo que hay en el origen, y sin cambiar la masa total.
- **Guardado de la flota** (P18): una partida con dos naves devuelve las dos, con
  su modo de vuelo y su tiempo acelerado; un archivo del formato viejo se lee
  como flota de una nave.
- **Paracaídas** (P19): reglas de altura y velocidad, despliegue parcial y corte.
- **Agua** (P20 y P20-bis): cada cuerpo puede declarar nivel del mar; donde el
  terreno queda por debajo, la superficie que detiene la nave es el agua. La
  Tierra tiene relieve y océano, y una partida nueva arranca en tierra firme.
- **Integridad por pieza** (P16-a): cada pieza acumula daño con el cuadrado de la
  velocidad del punto contra su tolerancia. Impactar una aleta rompe la aleta y
  la nave sigue volando; la nave sólo se destruye con un golpe cuatro veces mayor
  o al quedarse sin módulo de mando.

Evidencia:

`
dotnet test            319 pruebas en verde
AUTOTEST OK / NODETEST OK / TRANSFERTEST OK / BURNTEST OK
MOONTEST OK / SYSTEMTEST OK / DESIGNTEST OK / MENUTEST OK
`

### Estado actual (cierre de P16, P22 y P24)

- Veintitrés de los 24 puntos están cumplidos en código y con pruebas; P13 sigue
  `[~]` en `PLAN.md` porque mide contra un presupuesto y no imprime el par antes
  y después (hoy es el ítem 62 de `TODO.md`). Cuando se escribió esta entrada, la
  columna de estado de `PLAN.md` todavía decía «Pendiente» en P21, P22 y P24;
  hoy esos tres ya están `[x]` (ver la tabla de P1–P24).

> **Corrección del 29/11/2026.** Hoy es falso: `PLAN.md:357` marca P13 `[x]`, la
> tabla de P1–P24 tiene sus 21 filas en `[x]` y el ítem 62 de `TODO.md` está `[x]`
> (`TODO.md:200`). El par antes y después se imprime en la misma corrida:
> `SelfTest.World.cs:248` emite `PERFTEST fisica29=… simple_descenso=…`.
- `dotnet test` da 372 pruebas en verde; las suites del tramo son
  `FuelFeedTests` (4), `UpgradeTests` (5), `VesselCollisionTests` (5),
  `FleetCollisionTests` (3) e `IntegritySaveTests` (3).
- El catálogo ya no es calibración a ciegas: empuje e ISP de los cinco motores y
  la masa húmeda de los tanques son de la referencia; las masas secas de motor y las tolerancias
  siguen siendo propias.
- El giro del ascenso por defecto termina a 20 km, el paracaídas tiene dos fases
  (0,06 del área y apertura total bajo el 20 % de la altura máxima) y el motor
  toma combustible de todo tanque unido, prefiriendo la etapa activa.

> **Corrección del 29/11/2026.** Hoy es falso el 0,06: la fase parcial usa
> `PartialAreaFraction = 25.0 / 250.0` (`ParachuteRules.cs:110`), o sea 0,10, con
> las filas 487, 488 y 853 de la referencia. Los 20 km del giro y el drenaje desde
> cualquier tanque unido siguen vigentes (`AscentGuidance.cs:49`).
- El `switch` de colores duplicado se unificó en `PartColors`; P22 sumó el árbol
  de 6 mejoras en 3 ramas con guardado propio.

Deudas vigentes:

- La revisión nativa sigue en `stop / native_stop_required` sobre
  `review-6063a4168b5a9a78`; los siete defectos se corrigieron, la línea no está
  cerrada y la decisión es del mantenedor.
- Los recursos no viajan al guardado: el formato escribe el combustible como
  escalar por pieza y el segundo recurso obligará a subir la versión.
- En rieles, el bloqueo de salto mide contra el terreno y no contra el agua.
- Masas secas de motor sin resolver: el referencia las guarda como expresión
  `mass`.
- Tolerancias térmicas y de impacto, capacidades eléctricas, áreas de paracaídas
  y ángulos de cardán: calibración propia.
- Correspondencia tanque↔pieza inferida por tamaño: el referencia trae las masas
  húmedas pero no las dimensiones.
- Nivel del mar y tolerancia de impacto en agua: elegidos, no extraídos.
- Cifras de `PRUEBAS.md` verificadas por ejecución local, no por el revisor.

> **Corrección del 29/11/2026.** De esta lista, cuatro deudas ya no rigen y una
> cambió a medias. Los recursos **sí** viajan al guardado: `SaveGame.cs:28` expone
> `Dictionary<string, double>? Resources` y `SaveGame.cs:379` lo llena por pieza.
> El bloqueo de salto en rieles **sí** mira el agua: `FlightSimulator.cs:1110` usa
> `SurfaceRadiusAt`. Las masas secas de motor **están resueltas**: `PartCatalog.cs:170`
> fija 0,5 / 3,5 / 2 / 6 / 12 t con sus filas y `PartCatalog.cs:184` las aplica.
> Las tolerancias térmicas y de impacto **no son calibración propia**:
> `PartCatalog.cs:14` las transcribe de la referencia. El nivel del mar **se deriva** de
> la profundidad de océano de la referencia (`DefaultSolarSystem.cs:396`), aunque el
> multiplicador de impacto en agua sigue elegido (`CelestialBody.cs:115`). Siguen
> vigentes la deuda de la revisión nativa, la correspondencia de tanques asignada
> por tamaño (`PartCatalog.cs:102`) y las capacidades eléctricas, áreas de
> paracaídas y ángulos de cardán (`PartCatalog.cs:25`).

### 29/11/2026 — Paridad, catálogo y cifras

**Nueve mecánicas de paridad cerradas.** Estaban en la referencia y no en ORS.
Cada una tiene módulo y prueba; la tabla completa está en

| Mecánica | Módulo | Prueba |
| --- | --- | --- |
| Booster sólido | `Parts/BoosterRules.cs`; pieza `booster_solid_1x2` | `BoosterTests` (6) |
| Tubería de combustible | `Parts/FuelPipeRules.cs`; pieza `fuel_pipe_1x1` | `FuelPipeTests` (4) |
| Ruedas y tracción | `Parts/TractionRules.cs`, `Vessel.ApplyTraction` | `TractionTests` (9) |
| Globo | `Parts/BalloonRules.cs`, aplicado en `FlightSimulator` | `BalloonTests` (4) |
| LES / aborto con impulso | `Parts/AbortRules.cs` | `AbortTests` (6) y `AbortImpulseTests` (4) |
| Superficies de control | `Parts/ControlSurfaceRules.cs`; pieza `fin_small` | `ControlSurfaceTests` (4) |
| Actitud del EVA | `Crew/EvaRules.cs`, cableado en `Main` | `EvaAttitudeTests` (4) y `EvaBackpackTests` (4) |
| Terreno por tramos | `World/TerrainChunks.cs` | `TerrainChunkTests` (6) |
| Overrides de dificultad por cuerpo | `Career/DifficultyPreset.cs` | `SystemOverrideTests` (4) |

El catálogo pasó de 22 a 29 piezas; el conteo sale de
`Select-String -Path src/Ors.Core/Parts/PartCatalog.cs -Pattern '^\s+Id = "'`,
que da 29 coincidencias. La tubería conserva la salvedad ya documentada: hoy sólo
reordena el drenaje, porque la conectividad alcanza todo tanque unido.

**Nueve valores del catálogo corregidos contra el referencia.** Cuatro contradecían
la fuente que el propio código citaba: empuje e ISP del RCS (1,5 tf y 120 s,
fila 783), velocidad máxima del paracaídas (250 m/s, filas 487 y 488), masa seca
de la cápsula (4 t, fila 712) y masa húmeda del tanque 2×8 (40 t por densidad
implícita, en vez de las 50 t de la fila 904). Los otros cinco eran las masas
secas de motor que seguían sin resolver: Kolibri 0,5 t, Hawk 3,5 t, Valiant 2 t,
Frontier 6 t y Titan 12 t (filas 225, 155, 224, 198 y 165). `PartCatalogDataTests`
fija esos valores en 9 casos.

**Gas del globo en el guardado.** El formato sigue en versión 2 y escribe
`GasRemaining` sólo en los globos, en segundos de sustentación. Un globo a medio
gastar vuelve con lo que le quedaba, uno agotado no revive al cargar y una
partida escrita sin el campo abre con el globo lleno
(`BalloonRules.InflationSeconds` = 90 s). `BalloonSaveTests` (3 casos).

**HUD de las mecánicas nuevas.** `Hud.PartSystemsText` agrega cuatro líneas,
cada una sólo si la nave lleva la pieza: booster sólido (segundos de combustión
restantes y estado sin encender / encendido / agotado), globo (gas en segundos y
sustentando o sin atmósfera), ruedas (batería y estado sin contacto, sin mando,
sin energía, traccionando o detenidas) y EVA (propelente y rumbo del tripulante
que está afuera).

> **Nota del 29/11/2026.** Esas cuatro eran las de aquel día. Hoy
> `Hud.PartSystemsText` (`game/Scripts/Hud.Telemetry.cs:209`) publica hasta doce
> líneas: booster (`:248`), globo (`:280`), energía (`:293`), ruedas (`:344`),
> aletas (`:377`), paracaídas (`:415` o `:434`), torre (`:474` o `:486`),
> carenado (`:522` o `:527`), sonda (`:553`), RCS (`:589`), anillo (`:614`) y EVA
> (`:622`), cada una sólo si la nave lleva la pieza.

**Autotests de escena.** `game/Scripts` define 12: diez flags en `SelfTest.cs`
(`--autotest`, `--node-test`, `--transfer-test`, `--burn-test`, `--abort-test`,
`--eva-test`, `--moon-test`, `--system-test`, `--design-test` y `--perf-test`)
más `--menu-test` en `Menu.cs` y `--editor-test` en `Editor.cs`. El conteo sale
de los `HasFlag("--[a-z-]+")` de esos archivos más el `Array.IndexOf` del editor.
En ese momento `--mixed-test` y `--hud-test` todavía no existían; hoy son
catorce banderas (ver «Cifras», al final).
`--editor-test` suma tres líneas: cobertura del catálogo por la paleta
(`catalogo/paleta/seleccionadas/faltan/repetidas/texto`), una nave armada con el
catálogo entero (`nave_catalogo`) y la ida y vuelta del diseño (`diseno`). La
primera línea de ese autotest, `piezas=10`, cuenta la nave del autotest con la
simetría activa, no el catálogo.

> **Corrección del 29/11/2026.** Hoy no son catorce banderas: `SelfTest.cs` tiene
> quince `HasFlag`, de `--autotest` (`SelfTest.cs:29`) a `--mar-test`
> (`SelfTest.cs:113`), más `--menu-test` (`Menu.cs:118`) y `--editor-test`
> (`Editor.cs:85`), o sea 17 distintas. También quedó vieja la frase «diez flags en
> `SelfTest.cs`»: hoy son quince. La cifra de doce y la enumeración de arriba
> describen el estado de aquel día, no el de hoy.

> **Nota del 29/11/2026 — ítem 283, líneas del autotest.** «Suma tres líneas» quedó
> corta en una: a las tres de la cobertura del catálogo (`Editor.cs:281`, `:307` y
> `:335`, intactas) se sumó la de la ficha de la pieza, `ficha_deltav`
> (`game/Scripts/Editor.cs:836`), que llegó con el ítem 277. Son cuatro líneas de
> reporte, y hoy el autotest imprime quince con prefijo `EDITORTEST` en `Editor.cs`:
> catorce incondicionales más `tienda fallo` (`:537`), que sólo sale cuando una
> comprobación de la tienda no cierra. Tampoco rige ya que «la primera línea de ese
> autotest» sea `piezas=10`: la primera es `catalogo_saldo` (`:145`) y `piezas` es
> la segunda (`:174`).

> **Nota del 29/11/2026 — ítem 283, banderas.** La cifra de 17 quedó vieja: hoy son
> 19 distintas. `SelfTest.cs` tiene diecisiete `HasFlag`, de `--autotest` (`:29`) a
> `--mar-test` (`:125`), más `--menu-test` (`Menu.cs:118`) y `--editor-test`, que
> `Editor.cs` busca con `Array.IndexOf` en `:93-94`. El conteo bruto de
> `"--[a-z-]+"` sobre `game/Scripts/*.cs` da 20 coincidencias y 19 distintas, porque
> `--editor-test` aparece dos veces. Las menciones posteriores de «17 banderas» en
> este archivo repiten el mismo conteo vencido.

> **Corrección del 29/11/2026 — ítem 290, banderas.** La nota anterior también
> venció: hoy el mismo comando da **22 coincidencias y 21 banderas únicas**.
> `SelfTest.cs` tiene diecinueve `HasFlag`, de `--autotest` (`:29`) a
> `--teleport-test` (`:137`), más `--menu-test` (`Menu.cs:118`) y `--editor-test`
> (`Editor.cs:93-94`, dos líneas). Frente a la enumeración de 17 faltaban cuatro:
> `--save-test` (`:107`), `--fleet-test` (`:113`), `--revert-test` (`:119`) y
> `--teleport-test` (`:137`). La lista completa vive en `ARQUITECTURA.md`
> §«Cifras verificadas».

**Cifras verificadas.** `dotnet test --list-tests` daba 516 casos en 76 suites el
29/11/2026, antes del tramo que sigue. La última ejecución completa registrada
entonces dio 512, anterior a `BalloonSaveTests` (3 casos) y al caso
`ToleranciasTermicas_AnclanLosNivelesDelVolcado` de `ThermalTests`. El total
vigente está en «Cifras», al final de este archivo, y en `PRUEBAS.md`.

### Próximo paso

Ninguno planificado: la próxima tanda sale de `PLAN.md` ampliado. El estado vivo
y las deudas están en `TODO.md`.

### 29/11/2026 — Acción de vuelo, guardado y verificación

La entrada anterior quedó en `298159b`. Entre ese commit y el cierre de la
sesión hay 28 commits sin merge (`git log --oneline --no-merges 298159b..HEAD`).
Lo que sigue es lo que esa entrada no registraba.

#### Mecánicas: de la regla a la acción

- **Globo con acción de vuelo.** Inflar y desinflar pasan a ser dos operaciones
  distintas de la reserva de gas. Desinflar ya no gasta la reserva: antes la
  purgaba y el globo no tenía vuelta. `BalloonRules.TryInflate` y `TryDeflate`
  devuelven cinco motivos (no es un globo, ya está inflado, no tiene gas, vacío,
  no está inflado) y no mutan nada al rechazar. El gas se mira antes que el aire,
  así que un globo agotado en el vacío informa falta de gas. El globo recién
  construido nace inflado. La acción se pide con Alt+clic sobre la pieza, el
  mismo camino que el carenado y el anillo de gravedad.
  `BalloonActionTests` (4 casos).
- **Aviso de tracción.** Pedir ruedas sin contacto no decía nada porque el
  simulador ni consultaba la rueda fuera del apoyo. `FlightSimulator` publica un
  motivo por paso sólo cuando hay mando, hay ruedas y la nave está en vuelo
  físico, y lo reemplaza en cada paso, tanto en física como en rieles.
  `TractionTests` cubre el motivo con y sin apoyo y la regresión de la propiedad
  (9 casos en la suite).
- **Escombros del aborto contados en escena.** `--mixed-test` verifica diez
  escombros con su impulso y la cápsula volando después del corte.
- **Techo del cache de terreno.** `TerrainCacheTests` (4 casos): 300 claves
  distintas producen 300 construcciones y quedan 8 vivas; el superviviente se
  afirma por identidad y el desalojado por regeneración, sin depender del orden
  interno de la lista.

#### Datos contra el referencia

- **Curva del paracaídas.** `ParachuteRules.PartialAreaFraction` pasa de 0,06 a
  0,10 (25/250). En la referencia da 25 en las tres piezas (filas 487, 488 y 853); el
  0,06 se apoyaba en `as-mono2/el txt del modulo de paracaidas`, un archivo que el
  repositorio no conserva y que contradice a la pieza principal. Medido con el
  simulador: a 1000 m la velocidad baja de 129,6 a 110,7 m/s y el descenso entra
  en régimen casi terminal; la apertura total no cambia. `ParachuteCurveTests`
  (3 casos) ancla los tres puntos con literales, porque la prueba anterior
  comparaba contra la constante y por eso no avisaba.
- **Tolerancias transcriptas** (ítem 32 de `TODO.md`): 13 térmicas y 18 de
  impacto. 400 °C por defecto, 6000 en el escudo y 2,5 / 5,5 / 12,5 / 50,5 m/s
  por nivel de impacto. El nivel de 50,5 m/s no lo usa ninguna pieza del
  catálogo; rueda (12,0 m/s), aleta (8,0) y anillo (6,0) siguen sin origen en el
  la referencia (`analisis/PROCEDENCIA.md`). El balance de vuelo no se movió: en el
  ascenso no se quema ninguna pieza.

#### Guardado (formato versión 2, sin subir la versión)

- **Globo.** Además de `GasRemaining` viaja `BalloonVented`. Un globo plegado
  conserva su reserva y puede volver a inflarse; uno agotado no revive.
- **Batería y cardán.** `Power`, `GimbalOn` y `GimbalAngle` viajan opcionales con
  el patrón del gas: sólo los escribe la pieza que tiene esa capacidad y, si el
  campo falta, vale el valor del constructor. Lo finito fuera de rango se
  recorta; lo no finito se rechaza.
- **Defecto encontrado por la prueba de las 29 piezas**: la carga de la batería
  no se guardaba, así que una batería drenada volvía llena. De ahí sale el commit
  de guardado de carga y cardán.
- `SaveAllPartsTests` (4 casos) hace la ida y vuelta de las 29 piezas comparando
  id, rejilla, rotación, unión y combustible; `PartStateSaveTests` (5 casos)
  cubre los campos nuevos y su ausencia.

#### Capa de juego

- **Franja de controles.** Era una línea de 470 caracteres. Medida con la fuente
  del tema daba 2452 px sobre 1280: el jugador veía menos de la mitad de las
  teclas. Ahora son cinco líneas por tema ancladas al borde inferior con el alto
  real de la etiqueta, más una sexta cuando hay un tripulante afuera que aclara
  que W/S/A/D pasan a la mochila y la nave no responde.
- **Cinco etiquetas corregidas**: T y R no son simétricos porque no hay tecla
  que baje el tiempo; P es el ascenso automático, que además enciende la etapa y
  despega; F necesita aire; Y crea otra nave (sonda, puerto y tanque) a 25 m;
  F6 salta a una órbita de 100 km y descarta el vuelo. No se agregó ninguna
  tecla.
- **Avisos de rechazo.** La tracción y el giro del EVA avisan una vez por
  transición, no por fotograma, y el Alt+clic muestra el nombre de la acción.
- **`--hud-test`.** Mide la franja con la fuente del tema en dos estados, sin y
  con tripulante afuera: exige que entre en 1280 px, que el bloque de EVA no
  aparezca sin tripulante y que el alto crezca cuando aparece. Mide
  `Hud.MeasureControls`, la misma etiqueta que ve el jugador.
- **`--mixed-test`.** Una nave de 11 piezas y siete verificaciones en un vuelo:
  booster que no se apaga, rueda con y sin contacto, globo que sustenta y que no
  sustenta en vacío, aleta medida por diferencial de dos pasos con el estado
  restaurado, tubería montada sin romper el drenaje, aborto con diez escombros e
  impulso, y la cápsula volando después. La primera corrida fue roja: la
  velocidad radial del booster depende de la actitud; la prueba mide cambio de
  velocidad menos gravedad.
- **Cobertura de las piezas nuevas.** Carrera: las cinco se compran con créditos,
  sin mejora previa, a 420 / 41 / 45 / 104 / 55; el precio es la base de
  categoría más 10 por tonelada seca, así que la cápsula de 4 t pasa de 510 a 540
  (`NewPartsCareerTests`, 4 casos). Editor: `--editor-test` recorre el catálogo
  entero por la paleta real.

#### Verificación y documentos

- **`tools/verify.ps1`**: build, suite y los 14 autotests de escena con límite
  de 120 s cada uno; decide por código de salida y no por texto, mata el árbol
  del proceso que no termina y no toca git. `--editor-test` va aparte con
  `res://Scenes/Editor.tscn`, porque sobre la escena principal el proceso no
  termina. Modo `-SoloNucleo` para build y suite. El script corre las 14
  banderas, `--hud-test` incluida.

> **Corrección del 29/11/2026.** Hoy son 17, no 14: `tools/verify.ps1:168-184`
> lista dieciséis banderas (con `--base-test`, `--mar-test` y `--career-test`) y
> `tools/verify.ps1:237` corre `--editor-test` aparte. El resto de la entrada
> sigue siendo cierto.
- **Banco de margen de balance** (`BalanceMarginTests`, 2 casos): la pila mínima
  de la carrera llega a 22 872 m de apogeo con 1 591 m/s de delta-v, y el bietapa
  de referencia supera 2,55 veces el requisito orbital de la Tierra por defecto.
  Los «8 m» del reporte anterior eran el sobretiro del primer paso de 0,1 s, no
  el techo de la nave.
- **Pruebas con dientes** (`analisis/PRUEBAS-DIENTES.md`): seis pruebas
  verificadas por mutación. Dos no mordían: la del aborto, porque todas las
  piezas que apagaba eran las que desprendía (ahora hay un motor sobre la
  cápsula, que sobrevive al corte), y la térmica, que usaba «tolerancia más uno»
  (ahora ancla 400, 1000 y 6000 con su fila citada).
- **Documentos**: `analisis/JUGABILIDAD.md` (311 líneas, las diez mecánicas),
  `analisis/PROCEDENCIA.md` (433 líneas, con la revisión contra el referencia),
  `docs/MANUAL.md` (538 líneas), `README.md` con siete afirmaciones corregidas y
  `PRUEBAS.md` regenerado contra el runner. Los conteos de líneas son la medida
  del 29/11/2026 y cambian con cada edición: se recuentan con
  `(Get-Content archivo).Count`, no se copian de otro documento.

#### Cifras

`
dotnet test --list-tests    548 casos en 84 suites   (registrado en PRUEBAS.md)
`

> **Corrección del 29/11/2026 — ítem 290.** Hoy el runner da **694 casos en 95
> suites** (`dotnet test --list-tests`, agrupando por clase como en `PRUEBAS.md`
> §«Suites existentes»); 548 y 84 son las cifras de aquel día. Las 14 banderas
> que siguen también son de aquel día: hoy son **21**, con la enumeración de
> `ARQUITECTURA.md` §«Cifras verificadas».

Banderas de autotest: 14, que son 12 en `game/Scripts/SelfTest.cs`
(`--autotest`, `--node-test`, `--transfer-test`, `--burn-test`, `--abort-test`,
`--eva-test`, `--moon-test`, `--system-test`, `--mixed-test`, `--design-test`,
`--hud-test`, `--perf-test`) más `--menu-test` en `Menu.cs` y `--editor-test` en
`Editor.cs`. `Select-String -Path game/Scripts/*.cs -Pattern
'HasFlag\("--[a-z-]+"\)'` da 13 coincidencias (las 12 de `SelfTest.cs` y la de
`Menu.cs`); `--editor-test` se busca con `Array.IndexOf` en `Editor.cs`. La tabla
de `PRUEBAS.md` tiene las 14 filas.

#### Dónde estamos

- **Cerrado en este tramo**: los ítems 45 a 56 de `TODO.md` (auditoría de
  cableado, documentos con cifras de comando, procedencia por mecánica, pruebas
  con dientes, catálogo contra el referencia, documentos de análisis, dibujo de la
  actitud del EVA, decisión sobre la tubería, cuatro valores del catálogo, dos
  pruebas sin dientes, aviso de tracción y su regresión). La cola de paridad 33 a
  44 ya estaba cerrada antes de este tramo.
- **Abierto**: los ítems 60, 61 y 62 de `TODO.md`, los únicos `[ ]` del panel
  (etiquetas del HUD, bases planetarias y perfil de rendimiento con par antes y
  después).
- **Cerrado después de esta entrada**: el ítem 57. `DragModel.TerminalVelocity`
  arma el área con `EffectiveArea(area, parachuteArea, el multiplicador de paracaidas)`, la
  misma función que usa `Compute` (`DragModel.cs:92` y `:58`), así que la
  terminal del paracaídas abierto coincide con la integrada; `DragModelTests` lo
  fija con tres casos y `TODO.md` lo marca `[x]`.
- Los ítems 12 y 13 de la cola de auditoría ya están en `[x]`: `Main.cs:658` llama
  `ActivationZones.TryActivate` y `UpgradeShop.Buy` llama `UpgradeRules.Buy`.

> **Corrección del 29/11/2026.** Cita vieja: `Main.cs:658` es hoy un comentario y
> la llamada está en `Main.cs:710`. La afirmación sigue siendo cierta.
- **Próximo paso**: los ítems abiertos del panel; el 57 ya está cerrado y el 61
  pide diseño escrito antes del código.

### 29/11/2026 — Defectos corregidos, diseño de bases y documentos

Tramo posterior a la entrada anterior. Lo que sigue es lo que esa entrada no
registraba, con el commit que lo respalda.

#### Defectos encontrados y corregidos

- **La fusión de naves perdía estado.** `VesselMerge.TryMerge` copiaba
  combustible, motor encendido y paracaídas, y dejaba la batería llena, la
  integridad de fábrica, la temperatura en cero y el gas del globo sin copiar.
  La causa es que una pieza recién creada no está vacía: nace llena y entera.
  Ahora todo pasa por un único punto de copia: la batería se topa en la
  capacidad de la pieza, la integridad toma la menor, la temperatura la mayor y
  el gas se suma conservando el plegado. Cinco pruebas; `DockingTests` pasa a 15
  casos. El defecto ya existía y lo destapó el diseño de bases (ítem 64,
  `1e6a179`).
- **La línea de descenso no tenía salto de línea final.** Se pegaba a la de
  órbita y, medida como una sola línea, parecía entrar en pantalla; ninguna
  prueba de ancho lo veía. Siete etiquetas del HUD tampoco se entendían sin leer
  el código: `Descenso: 38/52 m/s` daba dos números con una sola unidad, `TWR`
  medía un empuje distinto del que la palabra `empuje` de la misma línea
  informaba y `t` significaba masa en el resto de la pantalla. Ahora cada cifra
  de descenso lleva su unidad y el estado (`frenando`), el empuje va en
  toneladas-fuerza y los dos números de la línea hablan del máximo de la etapa;
  el piloto y la transferencia imprimen sus fases en español. El autotest del
  HUD recorre los dos enum de fases y rechaza texto en inglés y acentos, además
  de medir el ancho con la fuente del tema (`2316fb8`).
- **El par de las aletas existía sólo dentro del paso de física.**
  `Vessel.ControlTorque` lo publica con signo y con el mismo contrato que el
  motivo de tracción: describe el último paso y se borra en las siete ramas que
  no consultan las aletas, para que un valor viejo no se lea como un alabeo que
  no ocurre. El HUD lo muestra en valor absoluto y el signo pasa a estado de
  teclado. Tres pruebas nuevas en `ControlSurfaceTests` (7 casos) y el autotest
  del HUD vuela una nave con aleta: la línea mide 590 de 1280 px de ancho y 213
  de 720 de alto, en vez de estimarse por caracteres (`c53521e`, `0a0e1f3`).
- **El carenado no está cerrado.** La zona de activación lo separa
  (`ActivationZone.cs:251` llama `FairingSplit.Split`) y la regla tiene prueba,
  pero los fragmentos se marcan desprendidos, la lista se descarta y `AddDebris`
  no se llama; `SeparationSpeed` no tiene consumidor. Los fragmentos desaparecen
  sin escombros, que es lo que `docs/MANUAL.md:348` todavía describe. Es el ítem
  67 de `TODO.md`, abierto.

#### Diseño e inicio de bases (M7)

- **Decisión de forma: una base es una nave apoyada que se ancla.** No es un
  objeto nuevo del mundo ni una pieza que se despliega: es la misma `Vessel` en
  `FlightMode.Landed`, con la bandera `IsAnchored` encendida y un módulo de base
  unido. Convierte un sistema nuevo en una bandera, una regla y un campo de
  guardado, y reutiliza cuerpo rígido, rejilla, apoyo, flota y persistencia tal
  como están probados. Las dos alternativas descartadas y sus motivos están en
  `analisis/DISENO-BASES.md` (340 líneas, al 29/11/2026), junto con nueve exclusiones
  declaradas, seis criterios medibles y siete unidades de implementación.
- **Pieza `base_core_2x2`** en el catálogo: categoría `Utility`, 2×2, id con
  prefijo `base_core_`, precio 118 tomado de la tabla de carrera y no de un
  literal.
- **Regla de anclaje** (`src/Ors.Core/Physics/BaseRules.cs`): `CanAnchor` evalúa
  cuatro condiciones en orden —no estar en el agua, estar apoyada, tener un
  módulo de base unido e intacto, tener un módulo de mando— y devuelve el motivo
  del primer rechazo; el agua va primero para que su motivo sea observable.
  `Anchor` y `Release` no mutan nada al rechazar. Seis pruebas:
  `BaseAnchorTests` (4) y `BasePartTests` (2), más `SaveAllPartsTests` con el
  tamaño nuevo del catálogo.
- **Todavía no hay acción de vuelo** _(estado de la unidad 1; superado al final
  de esta misma fecha, ver «Bases de punta a punta, tracción por carga y
  documentos»)._ Nada lee `IsAnchored`: la unidad 1 la deja sin consumidor y no
  se inventó el lector. Las unidades 2 y 3 del diseño (persistencia y acción de
  anclar) son las siguientes. La pieza es inerte y ningún comportamiento
  existente cambió (`386b779`).

#### Documentación

- **Diecisiete contradicciones entre documentos** resueltas (`3666cc6`). La más
  cara no fue de cifras sino de estado: el ítem 57 figuraba abierto y estaba
  cerrado, y una partida a medias se contaba como terminada. La regla que quedó
  es verificar contra el código y no contra el documento vecino. `PRUEBAS.md`
  gana la sección «Fuentes de verdad», que fija el origen de cada cifra y
  declara que `PROGRESO.md` es bitácora y no estado vivo.
- **Auditoría de comentarios de piezas** (`c0d9b5c`): 22 comentarios corregidos
  en `PartCatalog.cs`, seis falsos y dieciséis que prometían más de lo que el
  código hace. Los de fórmula envejecen peor que los de intención: el área de
  arrastre confundía π·d²/4 con d²/4 y la prueba ya fijaba el segundo. La
  auditoría encontró tres defectos reales, que quedaron abiertos como ítems y no
  se tocaron en esa unidad: temperatura que no se disipa en el vacío (65),
  motores que se encienden sin consultar la cobertura al cambiar de etapa (66) y
  fragmentos del carenado sin escombros (67).
- **Las siete etiquetas del HUD** quedaron corregidas y el manual reescrito
  (`docs/MANUAL.md` §1.8, 25 filas en el orden real del apilado). Seis filas
  pasaron a la forma actual y una prosa prometía un paréntesis que ya no existe.
  El manual decía que el empuje era el del acelerador actual; el HUD muestra el
  máximo de la etapa, que es otra cosa, y la etiqueta lo dice. `PRUEBAS.md`
  documenta los diez campos que imprime el autotest del HUD y qué grupo vigila
  cada uno: el caso con aleta es el único que mide esa línea (`f5301f1`,
  `1a97dc1`, `23e1a36`).

#### Verificación

- **Perfil de rendimiento ampliado** (ítem 62, `33a95e9`). Tres mediciones nuevas
  con presupuesto: el paso con el catálogo entero contra el cohete simple en el
  mismo vuelo, las ramas nuevas del paso (booster, globo, aleta y rodadura) y la
  generación de cien tramos de terreno con consulta de altura y dos
  comprobaciones del cache. Los techos son tres veces lo medido en tres
  corridas, porque en una corrida con la máquina cargada todos los números
  subieron 1,7 veces: un techo ajustado al valor típico fallaría por el
  procesador y no por el código. Cada medición informa si midió lo que dice
  medir, así una que se corte no pasa por buena. En la corrida que cerró el
  ítem: 39 µs/paso con la nave de 29 piezas contra 10 del cohete simple, sobre
  un techo de 115. Repetido el 29/11/2026 con las 30 piezas del catálogo actual:
  41,3 contra 10,9, con `piezas=30/30` y `pasos=1000/1000`.
- **Citas de documentos validadas por script.** `analisis/AUDITORIA-CABLEADO.md`
  tiene 78 citas `archivo:línea`; se revalidaron contra el árbol el 29/11/2026 y
  37 estaban vencidas y se corrigieron (`d4b9e9f`). `analisis/JUGABILIDAD.md`
  tiene 201 citas del mismo tipo, contadas con
  `Select-String -Pattern '[A-Za-z0-9]+\.cs:\d+' -AllMatches`.

#### Cifras

`
dotnet test --list-tests     562 casos en 86 suites
Select-String -Path src/Ors.Core/Parts/PartCatalog.cs -Pattern '^\s+Id = "'     30 piezas
Select-String -Path game/Scripts/*.cs -Pattern 'HasFlag\("--[a-z-]+"\)'     13 banderas
`

La bandera catorce es `--editor-test`, que `Editor.cs` busca con
`Array.IndexOf`. Los casos y las suites salen de las líneas
`Ors.Core.Tests.<Clase>.<Método>` agrupadas por la clase;
`BaseAnchorTests` (4) y `BasePartTests` (2) son las dos suites nuevas de este
tramo.

#### Dónde estamos

- `dotnet test --list-tests`: 562 casos en 86 suites.
- Catálogo: 30 piezas.
- Autotests de escena: 14 banderas.
- Abierto en `TODO.md`: los ítems 60, 61, 65, 66 y 67.
  - **60** (etiquetas del HUD): el código y el autotest ya lo cumplen; el panel
    todavía lo lista como pendiente.
  - **61** (bases): en ese tramo, diseño escrito y unidad 1 de 7 hecha; las
    unidades 2 a 7 seguían pendientes. Al 29/11/2026 las siete están
    implementadas: lo abierto es la acción de reparar y la decisión de reparto
    (ver la última entrada).
  - **65**: la temperatura no se disipa fuera de la atmósfera.
  - **66**: `Vessel.AdvanceStage` enciende motores sin consultar la cobertura.
  - **67**: los fragmentos del carenado desaparecen sin escombros.
- `TODO.md` y `PRUEBAS.md` siguen con 556 casos, 84 suites y 29 piezas.
  Actualizarlos queda fuera de esta entrada.

### 29/11/2026 — Bases de punta a punta, tracción por carga y documentos

Cierra la bitácora del día y corrige dos afirmaciones que quedaron viejas: la
unidad 1 de bases («todavía no hay acción de vuelo») y la lista de abiertos de
«Dónde estamos».

#### Bases planetarias, de la regla a la partida

- **Anclar y soltar funcionan por Alt+clic.** «Anclar base» y «Soltar base» son
  acciones de vuelo (`src/Ors.Core/Parts/ActivationZone.cs`), con la escena
  pasando la nave y el vuelo reales (`game/Scripts/Main.cs:655,658`).
  `BaseActionTests` (4), `BaseAnchorTests` (4) y `BaseSaveTests` (3) cubren
  acción, regla y persistencia.

> **Corrección del 29/11/2026.** Cita vieja: `Main.cs:655` y `:658` son hoy
> comentarios del método. La zona se resuelve en `Main.cs:707` y la acción se
> ejecuta en `Main.cs:710`.
- **Reabastecer también: «Reabastecer desde base».** La zona elige la visitante
  más cercana de la flota y `BaseRules.CanServe` exige mismo cuerpo, visitante
  apoyada y hasta 5 m; `Refuel` mueve un tanque por toque, recortado a lo que la
  base tenga. `BaseServeTests` (7) incluye los rechazos por otro cuerpo y por
  visitante en vuelo.
- **Reparar también es acción de vuelo (corregido el 29/11/2026).**
  `ActivationAction.RepairFromBase` existe (`src/Ors.Core/Parts/ActivationZone.cs:51`)
  con el nombre «Reparar desde base» (`:168`), la zona del módulo lo ofrece
  cuando la visitante tiene piezas dañadas (`:319-321`) y `TryActivate` lo
  despacha a `TryRepairFromBase` (`:411,636`); el Alt+clic llega por
  `game/Scripts/Main.cs:707,710`. `BaseRepairTests` (4) fija la regla y
  `BaseRepairZoneTests` (3) la oferta. Texto viejo: «**Reparar sigue sin acción
  de vuelo.** `BaseRules.Repair` existe y está probado (`BaseRepairTests`, 4),
  pero `ActivationAction` no tiene una acción de reparar: el jugador no puede
  reparar todavía (`TODO.md` 69).»

> **Corrección del 29/11/2026.** La afirmación sigue siendo cierta, pero la cita
> del Alt+clic quedó vieja: `Main.cs:389` es el piloto de quema y `Main.cs:608` un
> `break`; el camino es `Main.cs:707` y `Main.cs:710`. En `ActivationZone.cs` el
> despacho está hoy en `:438` y la oferta en `:347`.
- **Reparto por estado, decidido (`TODO.md` 71, el 29/11/2026).** Una pieza
  ofrece una sola zona: con una visitante cerca el módulo anclado repara si hay
  piezas dañadas y reabastece si la nave está sana, así que deja de ofrecer
  «Soltar base» hasta que la visitante se aleje (`ActivationZone.cs:308-324`).
  El menú de acciones por pieza queda como trabajo futuro. Texto viejo:
  «**Abierto por decisión, no por código (`TODO.md` 71).** Una pieza ofrece una
  sola zona, así que con una visitante cerca el módulo anclado reabastece y deja
  de ofrecer «Soltar base». Reparto por estado o menú de acciones por pieza: sin
  decidir.»
- **`--base-test` cubre servicio y rechazo (corregido el 29/11/2026).**
  `RunBaseTest` (`game/Scripts/SelfTest.Base.cs:49`) recorre anclar, guardar y
  cargar, servicio y soltar con la acción real. En el servicio la visitante
  entra con piezas dañadas: la zona ofrece primero «Reparar desde base», repara
  hasta dejarla sana y solo entonces ofrece «Reabastecer desde base», que mueve
  el tanque sin cambiar la masa del par (`:1410-1456`); a 6 m la misma acción
  no corre, devuelve el motivo de la regla y no mueve ningún tanque
  (`:1458-1488`). Texto viejo: «**`--base-test`** recorre anclar, guardar y
  cargar, y soltar con la acción real (`game/Scripts/SelfTest.Base.cs:49`); no
  cubre el reabastecimiento, que se prueba en el núcleo.»

> **Corrección del 29/11/2026.** La cobertura descrita es cierta, pero las citas
> quedaron viejas: `RunBaseTest` está en `SelfTest.Base.cs:49`, el servicio con
> reparación previa en `SelfTest.Base.cs:206-248` y el rechazo a 6 m en
> `SelfTest.Base.cs:270-283`.

#### Tracción por carga

- La rueda ya no entrega 0,5 tf fijas: `TractionRules.WheelLoad` reparte el peso
  de la nave entre las ruedas unidas y `WheelThrust` aplica el coeficiente de
  fricción (1,0) sobre esa carga, así que una nave pesada arrastra más y la misma
  rueda rinde distinto donde cambia la gravedad. Se suman la gravedad de la
  pendiente como freno y un tope de 2 m/s² para la rueda quieta. `TractionTests`
  pasa de 9 a 15 casos: crece con la carga, un vehículo ligero rinde igual que
  antes, sin ruedas unidas no hay tracción, en una cuesta hace falta más y en
  llano no cambia nada.
- Queda abierto el ítem 70: el HUD de ruedas sigue publicando la tracción de
  referencia en lugar de la de la carga.

> **Corrección del 29/11/2026.** Hoy es falso: el ítem 70 está cerrado y el HUD
> calcula la carga real (`Hud.Telemetry.cs:300` llama `TractionRules.WheelLoad` y
> `Hud.Telemetry.cs:309` pasa esa carga a `WheelThrust`). La entrada «Las siete
> unidades de bases…» lo registra, con la cita `Hud.cs:607` que la partición dejó
> vieja.

#### Cifras

`
dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj --list-tests     595 casos en 90 suites
Select-String -Path src/Ors.Core/Parts/PartCatalog.cs -Pattern '^\s+Id = "'     30 piezas
Select-String -Path game/Scripts/*.cs -Pattern '"--[a-z-]+"' -AllMatches     15 autotests
`

`BaseServeTests` (7) es suite nueva y `TractionTests` subió de 9 a 15; con eso
`PRUEBAS.md` pasa de 582 a 595 casos y de 89 a 90 suites. El comando de banderas
devuelve dieciséis coincidencias y quince únicas (`--editor-test` aparece dos
veces).

#### Dónde estamos

- M7 sigue `[~]`: la base se usa en la partida (anclar, soltar, reabastecer);
  faltan la acción de reparar (69) y la decisión del reparto (71).
- Abierto en `TODO.md`: 61 (bases, implementado y sin marcar), 69, 70 y 71.

### 29/11/2026 — Las siete unidades de bases, tracción medida y física corregida

Tramo posterior a «Bases de punta a punta, tracción por carga y documentos». No
repite lo que esa entrada registra: cierra las unidades que faltaban, agrega las
cifras que no estaban y corrige las afirmaciones que quedaron viejas.

#### Bases planetarias: las siete unidades

El inventario completo, con el conteo real de cada suite. La pieza, la regla y la
acción ya estaban descritas en las entradas anteriores; lo nuevo es el cierre y
las cifras.

- **Unidad 1, pieza y regla.** `base_core_2x2` (Utility 2×2, 1,8 t, 400 °C,
  12,5 m/s), la bandera `Vessel.IsAnchored` —copiada por `Clone`— y
  `BaseRules.CanAnchor/Anchor/Release`. `BasePartTests` (2) y `BaseAnchorTests`
  (4).
- **Unidad 2, anclaje con persistencia.** `VesselSave.IsAnchored` es un campo
  aditivo y no sube la versión del formato: se escribe en `SaveGame.cs:369` y se
  carga en `:534`. El archivo guardado contiene `"IsAnchored": true`, una partida
  sin el campo abre con la nave sin anclar y la flota conserva el anclaje de cada
  nave. `BaseSaveTests` (3). La posición, el modo y el cuerpo se comparan con
  tolerancia 1e-6 en el autotest de la unidad 7.
- **Unidad 3, acción por Alt+clic.** `ActivationAction.AnchorBase` y
  `ReleaseBase`, ofrecidas por la zona del módulo; `Main` pasa la nave y el vuelo
  reales. `BaseActionTests` (4). El Alt+clic con la flota pasó a ser explícito
  para no arrastrar una advertencia de nulabilidad (`cd364db`).
- **Unidad 4, primitiva de trasvase.** `DockedTransfer.Move` recorta la cantidad
  a lo disponible y al hueco del destino, y recalcula la masa de las dos naves.
  `Refuel` la reusa: no hay una segunda cuenta. `DockedTransferTests` pasa de 5 a
  7 casos.
- **Unidad 5, reabastecimiento por cercanía.** `BaseRules.CanServe` exige base
  anclada, mismo cuerpo, visitante apoyada y hasta 5 m; `Refuel` mueve el llenado
  del cliente. `BaseServeTests` (7) incluye los rechazos por otro cuerpo y por
  visitante en vuelo, cada uno con su motivo exacto.
- **Unidad 6, reparación con batería.** `BaseRules.Repair` devuelve 0,02 de
  integridad por segundo y cobra 10 unidades de batería por punto de integridad,
  de la pieza más dañada a la menos dañada y sin tocar las desprendidas. Diez
  segundos devuelven 0,2 y cuestan 2 unidades. `BaseRepairTests` (4). **Está
  cableada al jugador (corregido el 29/11/2026):** `ActivationAction.RepairFromBase`
  la ofrece desde la zona del módulo (`src/Ors.Core/Parts/ActivationZone.cs:51,320`),
  con `BaseRepairZoneTests` (3) sobre la oferta; el Alt+clic la dispara
  (`game/Scripts/Main.cs:707,710`) y `--base-test` la ejecuta antes de
  reabastecer (`game/Scripts/SelfTest.Base.cs:206-222`). Texto viejo: «Sigue sin
  acción de vuelo: ítem 69.»
- **Unidad 7, autotest `--base-test`.** `RunBaseTest` (`SelfTest.Base.cs:49`) arma
  la nave, la apoya en la Luna, ancla por la acción real, guarda y carga por
  `SaveGameService`, comprueba la bandera, el modo, el cuerpo y la posición
  (< 1e-6), suelta y termina en `BASETEST OK`. Desde `bc27add` cubre
  también el servicio, con estas cifras: la visitante se apoya a 3 m con 0,50 t
  de combustible sobre una capacidad de 4,50 t; la acción pide el llenado, así
  que la base entrega 4,00 t y queda con 0,50 t; la masa del par no cambia
  (tolerancia 1e-9) y la base sigue anclada. Después la visitante se reubica a
  6 m: la acción no corre, devuelve el motivo `está a 6.0 m y el máximo es 5 m`
  y no mueve ningún tanque.

> **Corrección del 29/11/2026.** `RunBaseTest` no está en `SelfTest.cs:1250`: vive
> en `SelfTest.Base.cs:49`, y `SelfTest.cs` hoy tiene 132 líneas y solo despacha
> banderas (`SelfTest.cs:101` es `--base-test`). Lo que la entrada afirma del
> autotest —3 m, 0,50 t sobre 4,50 t de capacidad— coincide con
> `SelfTest.Base.cs:165-166`.

Eso corrige la entrada anterior, que decía que `--base-test` no cubría el
reabastecimiento.

#### Tracción

- **Fricción por carga, no empuje fijo.** `TractionRules.WheelLoad` reparte el
  peso de la nave entre las ruedas unidas (`masa × gravedad local / G0 / ruedas`)
  y `WheelThrust` aplica el coeficiente μ = 1,0 sobre esa carga; sin contacto
  devuelve cero. Una nave de 40 t con una rueda ofrece 40 tf en un cuerpo de 1 g
  y un vehículo que solo carga su rueda sigue en 0,5 tf.
  `LaTraccionCreceConLaCarga` fija `μ × carga` y la relación exacta de masas;
  `UnVehiculoLigero_RindeIgualQueAntes` fija el otro extremo.
- **La rueda sufre la pendiente.** `SlopeAcceleration` suma la componente
  tangencial de la gravedad en el paso de rodadura, que solo corre con la nave
  apoyada. `EnUnaPendiente_LaGravedadEmpujaHaciaAbajo` y
  `EnUnaPendiente_LaRuedaNecesitaMasTraccionParaSubir` miden que subir cuesta
  más y bajar rinde más; `EnLlano_LaRodaduraNoCambia` deja el llano igual. El
  freno de la rueda quieta es otro número: 2,0 m/s² (`RollingBrake`).
- **Tope de 20 m/s, con prueba.** `MaxRollingSpeed = 20,0` se aplica en
  `FlightSimulator.cs:847`. `LaNaveNoSuperaElTopeDeRodadura` mide la convergencia
  en dos fases y el máximo por paso; `ElTopeNoAfectaAlVuelo` comprueba que el
  tope vive solo en la rodadura: el vuelo conserva sus 30 m/s. `TractionTests`
  pasa a 17 casos; ítem 72 cerrado.
- **El HUD muestra la tracción real.** `Hud.Telemetry.cs:300` llama a `WheelLoad` con
  `TotalMass` y la gravedad local, y `:309` pasa esa carga a `WheelThrust`, las
  mismas funciones del simulador. El autotest del HUD apoya una nave con rueda en
  la Luna y exige la celda exacta, distinta de los 0,5 tf de la rueda suelta
  (`SelfTest.Hud.cs:440-488`). La muestra del manual con una nave de 40 t es
  `traccion 40.00 tf` (`docs/MANUAL.md:181`). Ítem 70 cerrado.

> **Corrección del 29/11/2026.** Citas viejas por la partición: `Hud.cs:607` es hoy
> `Hud.Telemetry.cs:300` (`TractionRules.WheelLoad`) y `Hud.cs:616` es
> `Hud.Telemetry.cs:309` (`WheelThrust`); la celda del autotest está en
> `SelfTest.Hud.cs:474-488`. El ítem 70 sigue cerrado.

#### Física

- **Una pieza caliente se enfría en el vacío.** El calentamiento estaba
  condicionado a que hubiera aire y la evaluación de sobrecalentamiento no, así
  que fuera de la atmósfera la única salida era desprenderse. `CoolInVacuum` usa
  `VacuumCoolingTau = 150 s`, cinco veces la constante del enfriamiento con aire
  (30 s) y 37,5 veces la del calentamiento de reingreso (4 s); la rama corre solo
  con densidad cero, así que con aire la curva no se cuenta dos veces.
  `EnElVacio_UnaPiezaCalienteSeEnfria`, `EnElVacio_UnaPiezaFriaNoSeCalienta` y
  `EnLaAtmosfera_ElEnfriamientoNoSeCuentaDosVeces` en `ThermalTests` (22). Ítem
  65 cerrado.
- **El carenado deja escombros con 2 m/s.** Los fragmentos se marcaban
  desprendidos y la lista se descartaba, así que desaparecían y
  `SeparationSpeed` no tenía consumidor. Ahora el simulador los crea como
  escombros antes de resincronizar la masa, con `BaseSeparationSpeed = 2,0 m/s`
  por el multiplicador de fuerza. `AlSepararElCarenado_QuedanEscombros` y
  `LosFragmentosSalenConVelocidadDeSeparacion` en `FairingSplitTests` (5). Ítem
  67 cerrado.
- **La etapa nueva respeta la cobertura.** `AdvanceStage` repetía el recorrido de
  encendido con su propio filtro y no consultaba la cobertura; ahora delega en
  `SetEngines`, que ya era el punto único de encendido.
  `AlAvanzarDeEtapa_NoSeEnciendeUnMotorTapado` y
  `AlAvanzarDeEtapa_UnMotorDescubiertoSiEnciende` en `CoverageTests` (6). Ítem
  66 cerrado.
- **Fusionar naves conserva estado.** Ya quedó registrado en «Defectos
  encontrados y corregidos» (`1e6a179`, `DockingTests` 15). Este tramo no lo
  volvió a tocar.

#### Verificación

- **Pruebas con dientes de bases: seis de seis muerden.** Cada regla se
  neutralizó y se restauró byte a byte, y cada prueba falló con su mutación:
  `UnaNaveApoyadaConBaseYMandoSeAncla`, `AlAnclar_LaNaveQuedaAncladaYLaZonaOfreceSoltar`,
  `UnaNaveAnclada_SeGuardaAncladaYSeCargaAnclada`,
  `LaNaveVisitanteEnOtroCuerpo_EsRechazada`, `NoSeReparaUnaPiezaDesprendida` y
  `LaZonaOfreceReabastecerConBaseAncladaYCercana`. La mutación del rechazo por
  otro cuerpo devuelve `está a 141.0 m y el máximo es 5 m` en lugar del motivo
  propio; la de reparación demuestra que mirar solo el total de integridad
  recuperada no habría visto nada (`analisis/PRUEBAS-DIENTES-BASES.md`).
- **Auditoría de cableado.** La tabla pasó de nueve a catorce módulos y se
  revalidaron 121 citas `archivo:línea` contra el árbol actual (`746894b`).
  Resultado: un solo huérfano, `BaseRules.Repair`; `BaseRules` sí llega al
  jugador por anclaje y servicio. Clasificar por módulo escondía justo ese hueco:
  un módulo cableado puede tener miembros huérfanos.
- **Runner.** 607 casos en 91 suites, cinco más que en la entrada anterior: dos
  del tope de rodadura y tres de `BaseRepairZoneTests`, la suite de la oferta de
  reparación (cifra reverificada el 29/11/2026 con
  `dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj --list-tests`). Texto
  viejo: «597 casos en 90 suites, dos más que en la entrada anterior por las dos
  pruebas del tope de rodadura.»

#### Cifras

`
dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj --list-tests     607 casos en 91 suites
Select-String -Path src/Ors.Core/Parts/PartCatalog.cs -Pattern '^\s+Id = "'     30 piezas
Select-String -Path game/Scripts/*.cs -Pattern '"--[a-z-]+"' -AllMatches     15 autotests
`

Los casos y las suites salen de las líneas `Ors.Core.Tests.<Clase>.<Método>`
agrupadas por clase. Las siete suites de bases suman 27 casos: `BasePartTests`
(2), `BaseAnchorTests` (4), `BaseSaveTests` (3), `BaseActionTests` (4),
`BaseServeTests` (7), `BaseRepairTests` (4) y `BaseRepairZoneTests` (3). Texto
viejo: «Las seis suites de bases suman 24 casos» con las seis primeras.

#### Dónde estamos

- **El jugador puede** anclar, soltar, reabastecer y reparar una base por
  Alt+clic (corregido el 29/11/2026: `ActivationAction.RepairFromBase` en
  `src/Ors.Core/Parts/ActivationZone.cs:51,320` y el Alt+clic en
  `game/Scripts/Main.cs:707,710`).

> **Corrección del 29/11/2026.** La afirmación sigue siendo cierta, pero las
> líneas se movieron: el Alt+clic se resuelve en `Main.cs:707` (`ActivationZones.Zones`)
> y se ejecuta en `Main.cs:710` (`TryActivate`); `Main.cs:389` es el piloto de
> quema y `Main.cs:608` un `break`. En `ActivationZone.cs` la enumeración sigue en
> `:51`, la oferta de reparación está en `:347` y el nombre en `:162`, no en `:320`.
- **Con una visitante cerca el reparto está decidido**: la zona repara si la
  visitante tiene piezas dañadas, reabastece si está sana y ofrece soltar cuando
  no hay visitante (`ActivationZone.cs:308-324`); para soltar hay que alejarla
  (`TODO.md:206`, decidido el 29/11/2026).

> **Corrección del 29/11/2026.** Hoy es falso que haya que alejar la visitante:
> `BaseZone` ofrece «Soltar base» siempre que no haya una visitante atendible
> (`ActivationZone.cs:340-351`), y la última entrada de este archivo ya lo había
> corregido. Las citas de `TODO.md` también se corrieron: el ítem 71 está en
> `TODO.md:209`, no en `:206`.
- **M7 está cerrado.** `PLAN.md:48` lo marca `[x]` y el ítem 61 de `TODO.md`
  también (`TODO.md:196`).
- **Los ítems de bases de `TODO.md` están cerrados:** 61, 69 y 71 el 29/11/2026,
  junto con 65, 66, 67, 70 y 72 (`TODO.md:196,200-207`); un grep de
  `^\- \[ \] (61|69|71)\.` devuelve 0 líneas. Texto viejo: «**No puede reparar**:
  `BaseRules.Repair` existe y está probada, pero no hay acción de vuelo (ítem
  69). **Tampoco puede elegir entre reabastecer y soltar con una visitante
  cerca**: una pieza ofrece una sola zona y el reparto de acciones sigue sin
  decidir (ítem 71). **M7 sigue `[~]`.** Las siete unidades están implementadas
  y con prueba, pero el ítem 61 continúa `[ ]` en `TODO.md`. **Abierto en
  `TODO.md`:** 61, 69 y 71.»

> **Corrección del 29/11/2026.** La afirmación sigue siendo cierta —los ítems
> están en `[x]`—, pero las líneas de `TODO.md` se corrieron: el 61 está en
> `TODO.md:199`, el 62 en `:200` y los 65 a 72 en `:203-210`, no en `:196` y
> `:200-207`. El grep de `^\- \[ \] (61|69|71)\.` sigue dando 0 líneas.

### 29/11/2026 — La zona de base exige una visitante en condiciones

Tramo posterior a «Las siete unidades de bases, tracción medida y física
corregida». No repite esa entrada: cierra el ítem 73, corrige lo que allí decía
sobre soltar y registra el trade-off del arreglo.

#### Zona de servicio por estado

- **La zona ofrece servicio solo si `BaseRules.CanServe` acepta a la visitante.**
  `BaseZone` elige al cliente con `ServableVisitor`, que devuelve la visitante
  más cercana del mismo cuerpo, apoyada y a 5 m o menos, o `null`
  (`src/Ors.Core/Parts/ActivationZone.cs:316-339,694`). Con cliente válido ofrece
  reabastecer o reparar (`:333-335`); sin cliente válido ofrece «Soltar base»
  (`:338`); con la nave sin anclar ofrece «Anclar base» (`:324`). El defecto:
  `ClosestVisitor` devolvía la nave más cercana de cualquier cuerpo aunque la
  regla la rechazara, con tal de que el motivo llegara al jugador, así que
  existir otra nave en la flota bastaba para perder soltar.
- **Una sola función elige al cliente de las tres acciones de servicio.**
  `TryRefuelFromBase` (`:612`) y `TryRepairFromBase` (`:663`) usan
  `ServableVisitor`, así que la acción ofrecida y la nave servida no pueden
  divergir. `ClosestVisitor` ya no existe.
- **Tres pruebas nuevas de la zona** en `BaseServeTests` (10 casos):
  `ConLaVisitanteFueraDeAlcance_LaZonaVuelveAOfrecerSoltar` (a 6 m),
  `ConLaVisitanteEnOtroCuerpo_LaZonaVuelveAOfrecerSoltar` y
  `ConLaVisitanteEnAlcance_LaZonaOfreceServicio` (repara con pieza dañada,
  reabastece con la sana y mueve la capacidad exacta). Las pruebas de rechazo
  `LaNaveVisitanteEnOtroCuerpo_EsRechazada` y `LaNaveVisitanteEnVuelo_EsRechazada`
  ahora ejercen el motivo por `BaseRules.Refuel`, que es la primitiva.

#### El autotest de escena codificaba el defecto

`RunBaseTest` (`game/Scripts/SelfTest.Base.cs:49`) afirmaba que a 6 m la zona
ofreciera servicio y que `TryActivate` devolviera el motivo de distancia: fijaba
el comportamiento que quitaba soltar. Ahora pide la zona que ve el jugador y exige
`Soltar base` con `CanServe` en falso (`:1480-1489`), ejerce el motivo de
distancia por `BaseRules.CanServe` (`:1481`) y cierra el ciclo soltando por la
acción con la flota a la vista (`:1499`), que antes no la recibía.

> **Corrección del 29/11/2026.** Citas viejas por la partición de `SelfTest.cs`:
> `RunBaseTest` vive en `SelfTest.Base.cs:49`; la zona que ve el jugador y
> `CanServe` se exigen en `SelfTest.Base.cs:270-279`, el motivo por `BaseRules` en
> `SelfTest.Base.cs:276` y la suelta por la flota en `SelfTest.Base.cs:302-317`.
> `SelfTest.cs` tiene hoy 132 líneas y solo despacha banderas.

> **Nota del 29/11/2026.** El conteo de `SelfTest.cs` cambió: hoy tiene 166 líneas.
> El despacho de banderas ocupa `:27-132` y el archivo incluye además `DryAngle`
> (`:138`), `HasFlag` (`:154`) y `Quit` (`:159`). La misma cifra de 132 aparece en
> la corrección anterior.

#### Trade-off declarado

El Alt+clic ya no muestra sobre el módulo los motivos «está a N m y el máximo es
5 m» ni «la nave visitante está en otro cuerpo», porque en esos casos la zona
ofrece soltar. Los dos textos siguen saliendo de `BaseRules.CanServe` para quien
llame a la regla, y las pruebas los fijan ahí. Se descartó una segunda zona de
servicio que no compitiera con soltar: `ActivationZones` expone una zona por
pieza y el toque de la escena resuelve con la primera (`FirstOrDefault`), así que
esa zona sería inalcanzable sin tocar la capa de presentación
(`ActivationZone.cs:296-314`).

#### Cifras

`
dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj --list-tests     607 casos en 91 suites
Select-String -Path src/Ors.Core/Parts/PartCatalog.cs -Pattern '^\s+Id = "'     30 piezas
Select-String -Path game/Scripts/*.cs -Pattern '"--[a-z-]+"' -AllMatches     16 coincidencias, 15 banderas
Select-String -Path TODO.md -Pattern '^- \[ \]'     0 líneas
`

> **Corrección del 29/11/2026.** Las cifras de este bloque y de los dos párrafos
> que siguen son de ese momento. Hoy: 693 casos en 95 clases (`[Fact]` 618 más
> `[InlineData]` 14 en `tests/Ors.Core.Tests/*.cs`, el mismo total que registra
> `PRUEBAS.md:23`),
> 30 piezas (`Select-String` sobre `PartCatalog.cs` da 30 coincidencias de
> `Id = "`), 17 banderas distintas (15 `HasFlag` en `SelfTest.cs`, de `:29` a
> `:113`, más `Menu.cs:118` y `Editor.cs:85`) y 6 ítems abiertos en `TODO.md`, no 0.

> **Corrección del 29/11/2026 — ítem 290.** Las dos cifras de esta corrección
> también vencieron: el runner da **694 casos** (no 693) y el comando de banderas
> da **22 coincidencias y 21 únicas** (no 17, y no 15 `HasFlag` en `SelfTest.cs`
> sino diecinueve, de `:29` a `:137`; `--editor-test` vive en `Editor.cs:93-94`).

Las suites se agrupan por el primer segmento del nombre después de
`Ors.Core.Tests.`: 603 casos repartidos en 91 clases. La suma por el penúltimo
segmento da 92 porque el nombre de presentación de un `Theory` de
`PartLibraryTests` lleva puntos y JSON dentro del parámetro.

La cifra de autotests no coincide con el conteo bruto: el comando devuelve 16
coincidencias porque `--editor-test` aparece dos veces en `Editor.cs:85-86`, una
por cada lista de argumentos; las banderas distintas son 15.

Corrección de la entrada anterior: al subir el total de 600 a 603, la frase
«cinco más que en la entrada anterior: dos del tope de rodadura y tres de
`BaseRepairZoneTests`» quedó sin ajustar. El delta de este arreglo es tres casos,
de 600 a 603, todos de la zona de servicio; y `BaseServeTests` pasó de 7 a 10.

#### Dónde estamos

- **La cola de ítems está vacía:** `Select-String -Path TODO.md -Pattern
  '^- \[ \]'` devuelve 0 líneas. El ítem 73 se cerró con este arreglo.

> **Corrección del 29/11/2026.** Hoy es falso: el mismo comando devuelve 8 líneas
> abiertas (125, 127, 131, 135, 139, 140, 142 y 143), y la 142 es justamente esta
> revisión de `PROGRESO.md`. El ítem 73 sigue cerrado; lo que cambió es que la cola
> volvió a tener ítems.
- **Corregido lo que decía la entrada anterior:** «para soltar hay que alejar la
  visitante» ya no rige. Soltar se ofrece siempre que `CanServe` no acepte a
  ninguna visitante, así que alejarla no es requisito y su presencia en otro
  cuerpo tampoco cuesta la acción.
- **Sigue en pie el resto del reparto:** con una visitante en condiciones, una
  pieza ofrece una sola zona y el toque repara si hay pieza dañada y reabastece
  si está sana. El menú de acciones por pieza continúa sin decidir.

## Correcciones del 29/11/2026

Revisión del ítem 142 de `TODO.md`. No se borró ninguna entrada ni se cambió
ninguna cifra histórica: cada corrección va fechada junto al texto que la originó,
y el estado vivo sigue en `TODO.md` y `PRUEBAS.md`.

- **Sesión 1, «Auditoría parcial»:** P8 no sigue abierto; la escena vuela la flota
  (`Main.cs:157`, `PLAN.md:352`).
- **«Estado actual (cierre de P16, P22 y P24)»:** P13 no está `[~]` (`PLAN.md:357`),
  los 24 puntos están `[x]`, el paracaídas usa 0,10 del área (`ParachuteRules.cs:110`)
  y cinco de las ocho «Deudas vigentes» ya no rigen.
- **«Paridad, catálogo y cifras»:** las banderas no son catorce, son 17
  (`SelfTest.cs:29-113`, `Menu.cs:118`, `Editor.cs:85`).
- **«Acción de vuelo, guardado y verificación»:** `tools/verify.ps1` corre 17
  banderas (`tools/verify.ps1:168-184,237`) y `Main.cs:658` ya no llama a
  `TryActivate`; hoy es `Main.cs:710`.
- **«Bases de punta a punta, tracción por carga y documentos»:** las citas de
  `Main.cs` y `SelfTest.cs` se reubicaron en `Main.cs:707,710` y
  `SelfTest.Base.cs:49`.
- **«Las siete unidades de bases, tracción medida y física corregida»:** el ítem 70
  está cerrado (`Hud.Telemetry.cs:300,309`), la suelta ya no exige alejar a la
  visitante (`ActivationZone.cs:340-351`), las líneas de `TODO.md` se corrieron
  (`TODO.md:199,203-210`) y las citas de `Hud.cs`, `SelfTest.cs` y `Main.cs` se
  reubicaron en `Hud.Telemetry.cs`, `SelfTest.Base.cs`, `SelfTest.Hud.cs:474-488`
  y `Main.cs:707,710`.
- **«La zona de base exige una visitante en condiciones»:** las citas de
  `SelfTest.cs` se reubicaron en `SelfTest.Base.cs:49,270-279,302-317`; las cifras
  del tramo son 693 casos en 95 suites, 30 piezas, 17 banderas y 6 ítems abiertos
  en `TODO.md`.

> **Corrección del 29/11/2026 — ítem 290.** El cierre del tramo quedó corto: hoy
> son **694 casos en 95 suites** y **21 banderas**, no 693 y 17. La enumeración
> completa, con su comando, está en `ARQUITECTURA.md` §«Cifras verificadas».

## Correcciones del 1/12/2026

Revisión del ítem 546 de `TODO.md`. Ninguna entrada anterior se borró ni se
reescribió: lo que sigue es el estado vivo medido hoy, con su comando.

- **Runner.** `dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj` cierra en
  `Correctas! - Con error: 0, Superado: 1063, Omitido: 0, Total: 1063`;
  `--list-tests` agrupado por clase da **1063 casos en 127 suites**. Faltaban en
  la tabla de `PRUEBAS.md` dos suites: `SandboxTests` (13 casos) y
  `TelemetryEventTests` (17); con ellas la tabla cierra en 1063.
- **Las cifras «al 29/11/2026» que este documento repetía como vivas** (694 casos
  en 95 suites y 21 banderas) quedaron vencidas: hoy son **1063 casos en 127
  suites**, **27 escenas** (`pwsh -File tools/verify.ps1 -ListarEscenas`) y **28
  banderas únicas** en 29 coincidencias
  (`Select-String -Path game/Scripts/*.cs -Pattern '"--[a-z0-9-]+"' -AllMatches`).
- **Auditorías por mutación.** `pwsh -File tools/cobertura-mutacion.ps1` informa
  `suites con auditoria: 126 / 127`, `suites sin auditoria: 1` (`SandboxTests`) y
  `375 auditadas + 675 en suites auditadas sin auditar + 13 en suites sin
  auditar = 1063   [OK]`; el porcentaje baja de 35,7 % a 35,3 % porque el
  denominador creció.
- **Pantallas nuevas que el tramo dejó sin enumerar:** el sandbox de vuelo
  (cinco casillas y relleno de tanques, `SandboxOptions` +
  `game/Scripts/SandboxPanel.cs`) y el hub de carrera
  (`game/Scenes/Hub.tscn` + `game/Scripts/Hub.cs`, bandera `--hub-test`).

## 02/12/2026 — Sesión de consolidación y traspaso

- **Incidente de copia accidental.** La salida de un `bash -lc` de Git Bash se concatenó al
  destino de un `robocopy` y creó un árbol de 98.872 entradas dentro del repositorio. Se
  trasladó a una cuarentena fuera del árbol, sin borrar contenido, y se añadió
  `tools/copia-aislada.ps1` con las protecciones permanentes (sección 19 de
  `analisis/COLA-UNIDADES.md`).
- **Integridad verificada.** `git fsck --full` sin errores ni objetos perdidos; `dotnet test`
  1289/1289 con 0 fallidas y 0 omitidas; `Ors.Core` y `Ors.Game` compilan. El build completo
  sin red sigue bloqueado por la caché NuGet local incompleta (MSB3030), no por el proyecto.
- **Consolidación.** Ocho commits independientes con mensajes en español, sin mezclar tareas;
  los identificadores quedan en `analisis/REGISTRO-COMMITS.md`.
- **Traspaso.** Se prepara un historial limpio para GitHub bajo la identidad ORBITAL ROCKET
  SIMULATOR, conservando íntegro este repositorio como archivo local.


## 05/12/2026 — Integración aislada de agua física y visual

Se porta el arte `1e0330ce` sobre la física `74540958` basada en main `6d25a202`. Se elimina el doble movimiento visual, se usa el mismo campo de altura y se conecta el volumen desplazado al pulso mediante una muestra de pico del núcleo. El banco anterior comprueba las esquinas pintadas contra la posición y el giro reales; no se afirma aceptación hasta superar Windows y revisar capturas. Bolsas de recuperación pendientes.


## 05/12/2026 — Flotadores de recuperación visuales

El candidato de agua 416e07fc superó Windows: 1362 pruebas de núcleo, 720p y 1080p, volumen 6,9041 m³. Sobre él se añade el despliegue de cinco bolsas originales inspirado en Orion, con reloj de simulación y anclaje al morro. Es una unidad visual, no adrizamiento físico. Se exige el banco de tres orientaciones, pausa y carga antes de integrar.

### Primer vuelo: encuentro de la guía en cabina (candidato)

La cabina compacta muestra el paso activo sin exigir abrir Datos → Misión.
La primera instrucción nombra los controles de ratón que aparecen en pantalla.
El banco `--primer-vuelo-test` arranca con perfil vacío y usa el menú y
controles de juego: partida rápida, guardar en la plataforma, despegar,
alcanzar 1 km, cortar empuje, comprobar el impacto y que no cuenta como
regreso, y reintentar tras F9. El flujo no modifica el esquema de guardado
ni prueba una sesión con un jugador humano. La puerta de Windows pide el
ejecutable exportado, el registro y las cuatro imágenes nativas.
