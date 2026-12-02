# C13 · Revision adversarial del inventario (item 581)

Worktree auditado: `<repo>-worktrees\ors-c13-adversarial` (HEAD `0e687e3`).
Auditor: contexto fresco, no escribio el codigo auditado. Fecha: 1/12/2026.

Alcance: los cuatro P0 que el inventario dejo abiertos (R32, R20, R33, R38) y una
pasada sobre el nucleo con dos lentes: funcional/numerica y limites/estado/
recuperacion. No se modifico codigo, pruebas ni documentos: el unico archivo
escrito es este.

**No se ejecuto Godot ni `dotnet test`** (otras dos unidades corren la suite en
paralelo). Las cifras propias se midieron con lectura de archivos, `git show` y
`Select-String`; las que exigen corrida se citan de
linea. Convencion de conteo: lineas totales con `Get-Content`; los documentos del
proyecto cuentan **lineas no vacias** (el `26 179` del inventario es exactamente
el conteo no vacio de `game/Scripts`, medido: `30 190` totales).

---

## 1. Recuento

| gravedad | hallazgos nuevos | filas confirmadas con fila propia |
| --- | ---: | ---: |
| **P0** | 3 | 0 |
| **P1** | 4 | 1 |
| **P2** | 7 | 0 |
| **P3** | 8 | 2 |
| **total** | **22** | **3** |

**P0 = 3** (B1, C1, F1), **P1 = 4** (A2, B2, C2, C3), **P2 = 7**, **P3 = 8**.

A esas 25 filas se suman cuatro confirmaciones **a nivel de paquete** (§8): R32,
R20, R33 y R18, que son las filas del encargo y no llevan fila propia. Las tres
confirmaciones con fila (D1 = R38, E4 = R07/R41, F3 = R43) traen evidencia que el
inventario no tenia: no se cuentan como hallazgos nuevos.

---

## 2. Paquete A · R32 (`game/` sin pruebas de `dotnet test`)

La fila R32 se confirma (§8). Lo que sigue es **que logica concreta** vive
detras de esa cifra.

| id | gravedad | archivo:linea | que pasa | impacto | como reproducirlo | origen |
| --- | --- | --- | --- | --- | --- | --- |
| A1 | P2 | `game/Scripts/FlightIncome.cs:57-98` (`Observe`), `:30` (`TakeoffAltitude = 1_000.0`) | La economia de carrera (umbral de despegue, pestillo `_airborne` de `:74`, `_wasLanded` de `:96`, pago en `:82-94`) es una maquina de estado pura sobre tipos de `Ors.Core`, sin una sola dependencia de Godot, y vive en la capa que no compila a `tests/`. | Un doble pago o un pago perdido solo lo ve `--career-test`/`--world-test` con Godot instalado; la suite del nucleo no puede verlo ni por accidente. | Mover `FlightIncome` a `Ors.Core.Career` y afirmar en `dotnet test`: aterrizar sin despegue previo no paga; aterrizar, despegar y aterrizar paga una vez por vuelo. | nuevo |
| A2 | P1 | `game/Scripts/Hud.Telemetry.cs:347` | El HUD lee `Sim.CurrentBody.GravityAt(Sim.RigidBody.Position)` y lo pasa a `TractionRules.WheelLoad` (`:348`). Es el **tercer lector directo** que esquiva la puerta `FlightSimulator.GravityAt` (`:408-420`), despues de `FlightSimulator.cs:1038` y `EvaRules.cs:483`. | Corregir R18 (`T-C13-02`) en el paso de rodadura deja al HUD publicando una carga por rueda y una traccion que ya no son las que aplica el simulador; al reves, hoy el HUD es coherente con un paso que ignora `NoGravity`. Con la casilla encendida, la linea de ruedas miente en cualquiera de las dos configuraciones. | Con `NoGravity` encendido y una nave con ruedas apoyada: comparar `Hud.Telemetry.cs:347` con lo que resta `Vessel.ApplyTraction` (`Vessel.cs:829`); no hay prueba que los ate. | nuevo (familia R18) |
| A3 | P2 | `tests/Ors.Core.Tests/LocalizationTests.cs:755-763` frente a `game/Scripts/KeyMap.cs:152-170` | La prueba **re-deriva** `KeyMap.ActionKey` (`:759-763`, camelCase de `TimeWarpUp` a `keys.action.timeWarpUp`) porque `Ors.Core.Tests` no referencia `Ors.Game` (`Ors.Core.Tests.csproj:18`), y su propio comentario (`:755-757`) dice que detectaria una separacion. No la detecta: si `KeyMap.cs:169` cambia, `Localization.Has` devuelve falso y `ActionName` (`:158`) cae al nombre del enum. | La pantalla de teclas pasa a mostrar `TimeWarpUp` crudo en vez de la etiqueta traducida y la suite sigue verde. Es el mismo defecto de oraculo que G-08 del aceptador, con una prueba que declara cubrirlo. | Cambiar el prefijo en `KeyMap.cs:169` y correr la suite: `LocalizationTests` no cae; la escena muestra el enum. | nuevo |
| A4 | P2 | `game/Scripts/Main.cs:751-770` (`SpawnState`) | La politica de aparicion (720 muestras de `i*Tau/720` hasta el primer tramo sin agua, altura `Radius + terreno + 0.5`) es numerica y determinista, y no tiene equivalente en `tests/`. | Un barrido que no encuentre tierra deja `angle = 0` (`:754`) y la nave aparece en el mar sin que nada lo note; cambiar el paso de muestreo cambia el punto de aparicion de todas las partidas nuevas. | `new game`: la nave debe aparecer en tierra firme; hoy la unica comprobacion es visual y de escena. | nuevo |
| A5 | P3 | `game/Scripts/*.cs` (30 190 lineas totales; 26 179 no vacias) | De las 26 179 lineas que el inventario cuenta como capa sin prueba, **15 458 son `SelfTest.*`** (15 archivos), o sea pruebas que solo corre Godot. La superficie de produccion son **14 732 lineas en 22 archivos**. | La cifra del encargo sobreestima casi al doble la superficie realmente ciega, y a la vez la subestima como problema: 14 732 lineas de produccion sin una sola prueba ejecutable siguen siendo el hueco estructural numero uno. | `Get-ChildItem game/Scripts/*.cs` con y sin `SelfTest*`. | corrige cifra |

Funciones nombradas, con el defecto que podria pasar inadvertido (ademas de A1-A4):

- `Main.ApplySaveKey` (`Main.cs:2205-2300`) y `Main.HandleSaveOutcome` (`:4442`) / `ApplyLoadedFlight` (`:4482-4551`): reconstruyen la sesion (flota, renderer, HUD, perfil de vuelo, ancla de F4). Ver C1 y C3.
- `WorldRenderer.ClosureRadius` (`WorldRenderer.cs:345`) y `WaterRadius` (`:338-339`): el cierre del poligono es `0.9 * Radius`, una decision geometrica del renderer; hoy no contradice al nucleo porque el agua si se toma de `body.SeaLevel`, pero es la clase de constante que se copia y envejece.
- `Editor.cs:2499` (`Math.Floor(grid.X)`) y el resto del encaje de rejilla: el editor decide la celda y `PartStructure` decide si la union vale; la mitad barata no tiene prueba.
- `KeyMap.BuildIndex` (`KeyMap.cs:195-210`) usa `TryAdd`: si dos acciones quedaran con la misma tecla, una desaparece en silencio. `KeyBindings.Clamped` es quien debe impedirlo, y no hay prueba de que el indice del juego refleje esa garantia.

---

## 3. Paquete B · R20 (once lectores de version, ninguna politica comun)

Medido con `Select-String "const int CurrentVersion"` sobre `src/Ors.Core`: hay
**10 declaraciones** (`CareerState.cs:36`, `CareerUpgrades.cs:30`,
`ChallengeProgress.cs:36`, `PartLibraryFile.cs:101`, `SaveGame.cs:511`,
`VesselDesignStore.cs:31`, `GameSettings.cs:12`, `KeyBindings.cs:104`,
`TutorialProgress.cs:30`, `SolarSystemLoader.cs:146`) mas `FleetSave` que delega
en `SaveGameService` (`FleetSave.cs:292-293`, `:352-353`). El inventario dice
«nueve».

| archivo | constante | control | linea |
| --- | --- | --- | --- |
| `SaveGame.cs` | 5 | rango 1..5 | `:1033` |
| `VesselDesignStore.cs` | 2 | rango 1..2 | `:90` |
| `FleetSave.cs` | — (hereda) | rango 1..5 por nave | `:292-293`, `:352-353` |
| `SolarSystemLoader.cs` | 1 | **igualdad** | `:234` |
| `PartLibraryFile.cs` | 1 | **igualdad** | `:138` |
| `KeyBindings.cs` | 1 | **igualdad** | `KeyBindingsStore.cs:163` |
| `CareerState.cs` | 1 | **igualdad** | `:85` |
| `CareerUpgrades.cs` | 1 | **igualdad** | `:111` |
| `ChallengeProgress.cs` | 1 | **igualdad** | `:87` |
| `TutorialProgress.cs` | 1 | **igualdad** | `:76` |
| `GameSettings.cs` | 1 | **ninguno** | `:12` (ver B3) |

| id | gravedad | archivo:linea | que pasa | impacto | como reproducirlo | origen |
| --- | --- | --- | --- | --- | --- | --- |
| B1 | **P0** | `CareerState.cs:36` y `:85`; `Main.cs:720-725` y `:4386` | **La combinacion que rompe.** Subir `CareerState.CurrentVersion` a 2 (el uso natural de la constante) hace que todo `carrera.json` v1 sea «no soportada» (`:87-88`); `Main.LoadCareerProgress` atrapa y devuelve `CareerRules.NewCareer` con aviso (`:723-724`); el primer aterrizaje reescribe el archivo con la version nueva (`:4386`). No hay migracion ni copia. | Se pierden **fondos y desbloqueos** de toda carrera existente, y como `CareerUpgrades.CurrentVersion` sigue en 1, `mejoras.json` se sigue leyendo (`Main.cs:734`) sobre una carrera nueva: el jugador conserva las mejoras que ya pago y pierde el dinero con que las pago. El unico aviso es un mensaje del HUD. | Tomar un `carrera.json` v1 con fondos y piezas, cambiar solo `:36` a 2, recompilar y arrancar: el archivo se rechaza y a los pocos segundos queda reescrito en v2. | nuevo |
| B2 | P1 | `SolarSystemLoader.cs:234`; `Main.cs:507` y `:509-512`; `SaveGame.cs:1039-1040` | Subir `SolarSystemLoader.CurrentVersion` (o cualquier edicion que el lector rechace) hace que `Main.LoadSolarSystem` caiga al sistema de fabrica con un aviso, pero `partida.json` -cuya version **no cambio**- referencia `BodyCodeName` (`SaveGame.cs:231`) de un cuerpo que ya no existe; `Load` lo rechaza en `:1040`. | La partida sigue en disco y no se puede abrir: la rompe la version de **otro** archivo. En el arranque el fallo termina en `DemoRocket.Build` (`Main.cs:252`), asi que el jugador ve una nave de ejemplo y su flota no vuelve. | Guardar una partida con un `sistema.json` propio, cambiar `:146` a 2, abrir: la escena avisa «Sistema propio invalido» y F9 responde «La partida referencia el cuerpo X, que no existe». | nuevo |
| B3 | P2 | `GameSettings.cs:12`; `GameSettingsStore.cs:35-51`; `TutorialProgress.cs:30` y `:76`; `SaveGame.cs:392` | Dos versiones que no gobiernan ningun archivo del jugador. `GameSettings` declara `CurrentVersion` y **no tiene propiedad `Version`**: `ajustes.json` no lleva numero y `FromJson` (`:35-51`) no lo mira; una subida futura leeria 0. `TutorialProgress` valida su propia version (`:76`) pero el juego persiste tutoriales como `TutorialSave` dentro de la partida (`SaveGame.cs:392`, leido en `:944`), bloque que **no tiene version**. | El dia que alguien escriba `if (settings.Version != CurrentVersion) reset` con esa constante, **todos** los `ajustes.json` existentes caen a fabrica, porque el campo nunca se escribio. Y subir la version del tutorial no protege nada: el formato que si viaja no la tiene. | Inspeccionar cualquier `ajustes.json`: no contiene `Version`. | nuevo |
| B4 | P3 | `src/Ors.Core/**` | El inventario dice «nueve archivos con version propia»; hay 10 constantes + el sobre de flota = 11 lectores con politica. | La tabla de politica que R20 pide no puede construirse sobre una lista incompleta: faltan al menos `TutorialProgress` y uno de los de carrera. | `Select-String "const int CurrentVersion"` (§3). | corrige cifra |

**Por que la asimetria importa mas que el numero.** `SaveGame` documenta en
`:490-509` que la version «existe para negarse, no para adivinar» y que el piso
del rango no sube para no dejar ilegible una v1. Solo `VesselDesignStore`
(`:25-37`) repite esa doctrina; los seis archivos restantes con control propio
rechazan por igualdad, y alli subir el numero es directamente una invalidacion
sin retorno. B1 y B2 son las dos formas concretas de esa asimetria: una pierde
datos propios, la otra pierde la partida por culpa de un tercer archivo.

---

## 4. Paquete C · R33 (guardar y cargar solo se prueba con Godot)

| id | gravedad | archivo:linea | que pasa | impacto | como reproducirlo | origen |
| --- | --- | --- | --- | --- | --- | --- |
| C1 | **P0** | `Main.cs:2234-2241` frente a `SelfTest.Save.cs:243`, `:289`, `:302`, `:313`, `:337`, `:348`, `:369`, `:611`, `:626`, `:661-664` | La rama que decide el **formato del archivo** -`fleet.Vessels.Count > 1` escribe sobre de flota, si no `SaveGameService.Save(sim,...)`- no la aprieta ninguna prueba: nueve llamadas de `--save-test` pasan `fleet: null` y la unica que pasa una flota (`:661-664`) le entrega **una** nave (`:653-654`), asi que `Count > 1` nunca es verdadero. `--fleet-test` no llama `ApplySaveKey` (0 coincidencias). | Es la unica decision del producto que cambia el formato de `partida.json`, y la frontera `> 1` no se ejerce en ninguna direccion: podria escribir `sim` en vez de la flota, o un sobre donde el menu espera una partida, sin que caiga nada. | Pasar una `VesselFleet` de dos naves a `ApplySaveKey(Key.F5,...)` y comprobar que el archivo resultante es un sobre con las dos; y una de una sola nave, que debe producir una partida individual. Hoy no existe ninguno de los dos casos. | nuevo |
| C2 | P1 | `Main.cs:316` y `:323` (carga), `:1913` y `:4386` (escritura), `:4442-4458` (F9) | La carrera y los desafios **no viajan en la partida**: se leen una sola vez al arrancar (`:316`, `:323`) y F9 no los vuelve a leer (`HandleSaveOutcome` solo llama `ApplyLoadedFlight` y `ReloadTutorials`). El comentario de `:4353-4356` declara que la carrera se guarda solo al cobrar. | F9 rebobina la nave y el mundo pero **no el progreso**: el jugador aterriza, cobra, pulsa F9 sobre una partida anterior al aterrizaje y vuelve a aterrizar; el premio se cobra otra vez, sin tope. Los pasos de desafio cumplidos despues del guardado tambien sobreviven a la carga. | Aterrizar (fondos +premio y `carrera.json` escrito en `:4386`), F9, aterrizar de nuevo: el saldo sube dos veces por el mismo vuelo. | nuevo |
| C3 | P1 | `Main.cs:4442-4551` | `HandleSaveOutcome` y `ApplyLoadedFlight` no tienen llamador en `SelfTest.*` (0 coincidencias): la escena prueba `ApplySaveKey` y mira `loaded`, pero nunca aplica el resultado. Es ahi donde se reemplaza la flota (`:4515-4523`), se rehace el sistema (`:4491-4511`), se reaplica el perfil (`:4536`) y se reancla F4 (`:4549`). | Un `ApplyLoadedFlight` que no reemplace `_renderer.Fleet` o que se saltee `ApplySettings` deja la escena en verde y la partida cargada a medias; la fuga de `_fleet` nulo en `:4513` ni siquiera tiene sintoma. | Pulsar F9 en la escena y afirmar que `_renderer.Fleet`, `_hud.Sim` y `_world` son los cargados: hoy ninguna prueba lo hace. | nuevo |
| C4 | P2 | `Main.cs:4543-4550`, `:2727-2740`; `RevertStack.cs:57` | El ancla de F4 solo se rehace en dos casos: cuando **cambia el mundo** en la carga (`:4549`) y cuando la nave controlada despega del suelo (`:2740`). Un F9 que trae una nave **en vuelo y distinta** de la del ancla no la renueva, y `CanRevertToLaunch` sigue en verdadero porque `_launchJson` nunca se limpia (`RevertStack.cs:57`). | F4 despues de ese F9 devuelve el vuelo **anterior** -otra nave, otro punto- y la partida recien cargada se pierde sin haberse guardado. Es el hueco entre «revertir» y «cargar» que ninguna prueba mira. | Cargar en vuelo una partida de otra nave, pulsar F4: la escena vuelve al lanzamiento del vuelo previo. | nuevo |

---

## 5. Paquete D · R38 (`ESTADO.md` se contradice)

Confirmado. Las cifras del encargo son exactas y hay tres mas que no cuadran.

| id | gravedad | archivo:linea | que pasa | impacto | como reproducirlo | origen |
| --- | --- | --- | --- | --- | --- | --- |
| D1 | P1 | `ESTADO.md:82-89` | «129 de 129 suites» (`:82`) y, dos lineas despues, «las dos suites sin auditar son `CoRotationTests` y `RelativeImpactTests`» (`:84`). «397 de 1080 (35,8 %)» (`:83`): 397/1080 = **36,76 %**. El bloque cita al script con «127 / 129», «2» y «397 + 683 + 10 = 1080 [OK]» (`:87-89`), pero **397+683+10 = 1090**. | Es el documento de entrada del proyecto: un cierre que se apoye en estas cifras se apoya en un numero que el propio parrafo refuta. La suma publicada como «[OK]» no da 1080. | Aritmetica directa sobre `:83`, `:85` y `:89`; el script informa 129/129, 0 sin auditar y 36,8 % segun
| D2 | P2 | `ESTADO.md:43`, `:87`; `AUDITORIAS-POR-MUTACION.md:117-124`, `:154`, `:400-406` | Conviven **tres** recuentos incompatibles del mismo hecho: (a) 129/129 y 0 sin auditar (`AUDITORIAS:117`, `:154`); (b) 129/129 con dos sin auditar (`ESTADO:43`) y 127/129 con esas dos (`ESTADO:87`); (c) «la unica suite sin auditar es `SandboxTests`, con 13 pruebas» y «1 de 127» (`AUDITORIAS:400-403`). | No se puede decidir con el documento si queda una suite sin auditar, dos o ninguna; y `ESTADO:51` cita a `SandboxTests` como evidencia de lo cerrado mientras `AUDITORIAS:400` la declara la unica sin auditar. | Leer las tres lineas citadas en orden; ninguna remite a la otra. | nuevo |
| D3 | P3 | `ESTADO.md:70-71` frente a `:86-87` | «el indice de auditorias se actualiza a mano; falta el script que lo recalcule» (`:71`), y la misma pagina cita «el comando que lo regenera» (`:86-87`); `inventario.md:250-251` documenta que `tools/cerrar.ps1` corre `cobertura-mutacion.ps1 -Actualizar`. | El item 190 se lee como pendiente cuando la herramienta ya existe: alguien puede escribir un segundo script o cerrar mal el item. | Comparar `ESTADO.md:71` con `:87` y con `tools/cerrar.ps1`. | nuevo |
| D4 | P3 | `ESTADO.md:40`, `:42`, `:115`; `tools/verify.ps1:115`, `:134` | La misma pagina publica «28 unicas (29 coincidencias)» (`:40`), «27» autotests (`:42`) y «27 de 27» (`:115`), y `verify.ps1` habla dos veces de «las 26 escenas» (`:115`, `:134`). Medido con el comando que `ESTADO.md:40` declara: 29 coincidencias, **28 unicas**, y una de ellas es `--perfil`, que no es una escena sino el modificador de `--perf-test`. Las tres cifras son compatibles (27 banderas de escena + `--perfil`; 26 excluye la escena de perfil) y ninguna linea lo dice. | No es una contradiccion aritmetica sino una cifra sin rotular: quien compare 28 con 27 va a buscar una bandera fantasma, y quien compare 27 con 26, una escena perdida. | `Select-String -Path game/Scripts/*.cs -Pattern '"--[a-z0-9-]+"'` da 28 unicas, `--perfil` incluida. | nuevo (parcial) |

---

## 6. Paquete E · nucleo, funcional y numerica

| id | gravedad | archivo:linea | que pasa | impacto | como reproducirlo | origen |
| --- | --- | --- | --- | --- | --- | --- |
| E1 | P3 | `Vessel.cs:527-530` y `:533`; `FlightSimulator.cs:1223-1226` y `:1228` | Las dos copias del momento de placa intercambian `(w,h)` con `if (part.Rotation % 2 == 1)`, pero el termino que sigue es `m*(w*w+h*h)/12`, **simetrico**: el intercambio no puede cambiar el resultado. Es una rama muerta en las dos copias. | Una mutacion de `:529`/`:1225` sobrevive por construccion, y el comentario afirma una correccion que no existe. El dia que la formula pase a ser anisotropa, ese intercambio -hoy inutil- se vuelve fisica sin que nadie lo note. | Cualquier par `(w,h)` da el mismo valor con y sin la rama; la prueba `Inercia_EsPositivaYAumentaConLaDistancia` no la distingue. | nuevo |
| E2 | P3 | `Vessel.cs:538` frente a `FlightSimulator.cs:1229` | El tope `Math.Max(inertia, 1e-6)` se aplica **al total de la nave** en un caso y **a cada pieza** en el otro. Con las 30 piezas del catalogo (masa seca minima 0,05 t, ancho y alto minimos 1 m) el menor momento propio es 0,0083, muy por encima del tope: hoy no divergen. | Un `piezas.json` con `DryMass = 0` -`ScaledNumbers` admite 0 y rechaza solo negativos (`:86-92`)- produce una pieza de masa 0: el escombro recibe 1e-6 y la nave 0. El giro del escombro y el de la nave dejan de salir de la misma formula sin que ninguna prueba lo vea. | Pieza con `DryMass = 0`, separarla y comparar `Debris` con el termino de `Vessel.cs:533`. | nuevo |
| E3 | P3 | `RigidBody2D.cs:85-88` | El retorno temprano por `deltaTime <= 0 || Mass <= 0` sale **sin** `ClearForces` (`:104`). La fuerza acumulada sobrevive al paso salteado. | Hoy no es alcanzable: `Advance` filtra `realDeltaSeconds <= 0` (`FlightSimulator.cs:436`) y `AdvancePhysics` garantiza `dt > 1e-9` (`:514`), y los escombros usan `Math.Max(mass, 1e-6)` (`:1195`). Queda como trampa para el primer camino que llame `Step` con masa 0: la fuerza se aplica doble al volver. | Llamar `Step(0, g)` con una fuerza acumulada y luego `Step(dt, g)`: la fuerza se aplica una sola vez pero en el paso equivocado. | nuevo |
| E4 | P3 | `Vessel.cs:490-538` frente a `FlightSimulator.cs:1217-1230` | Confirmacion con matiz: hoy las dos copias son **identicas** (misma formula, mismo intercambio, misma tolerancia al 1e-6 salvo E2). R07/R41 hablan de divergencia posible, no observada. | El riesgo real no es que ya difieran, sino que nada las ata: una mutacion de `:533` o de `:1228` no cae por la otra. La prueba de inercia cubre la nave; `PartInertia` no tiene prueba propia (lo dice `matriz-riesgos.csv:42`). | Mutar `/12.0` por `/6.0` en `FlightSimulator.cs:1228` y correr `DebrisTests`: ninguna prueba de escombros afirma la inercia. | confirma R07/R41 |

Nota de unidades, comprobada: `Vessel.EffectiveIsp` (`:196-218`) divide empuje en
toneladas-fuerza por caudal en t/s sin `g0`, y es correcto en este sistema de
unidades (1 tf sobre 1 t da 9,8 m/s², de modo que `ISP[s] = F[tf]/ṁ[t/s]`); por
eso `DeltaV` (`:252`) si multiplica por `G0`. No es un defecto.

---

## 7. Paquete F · nucleo, limites, estado y recuperacion

| id | gravedad | archivo:linea | que pasa | impacto | como reproducirlo | origen |
| --- | --- | --- | --- | --- | --- | --- |
| F1 | **P0** | `SaveGame.cs:1012`; `FleetSave.cs:247`; `Main.cs:4341`, `:4386`; `Editor.cs:2035`, `:2122`, `:2151`; `GameSettingsStore.cs:31`; `KeyBindingsStore.cs:180`; `VesselDesignStore.cs:185`; `SolarSystemLoader.cs:390`; `PartLibraryFile.cs:238` | Los **doce** sitios de escritura de archivos del jugador usan `File.WriteAllText` directamente sobre la ruta viva: no hay archivo temporal, ni `File.Replace`, ni copia de seguridad, ni un solo `.bak` en el arbol. | Un corte de luz, un disco lleno o un cierre forzado a mitad de escritura deja el archivo truncado y **no queda la version anterior**: `Load` lanza (`SaveGame.cs:1023-1026`), el arranque cae a `DemoRocket` (`Main.cs:252`) y, en el caso de `carrera.json`, `Main.cs:720-725` reinicia la economia. Es el modo de perdida de datos mas caro del producto y no tiene recuperacion. | Truncar `partida.json` a la mitad y pulsar F9; no existe `partida.json.bak` para volver. | nuevo |
| F2 | P2 | `carrera.json`: `Main.cs:4386` y `Editor.cs:2035`; `desafios.json`: `Main.cs:4341` y `Editor.cs:2122` | Dos escritores independientes por archivo, sin coordinacion y sin escritura atomica: el vuelo guarda la carrera al cobrar y el editor al comprar; los desafios, al guardar la partida y al cerrar el editor. | Una compra en el editor y un aterrizaje simultaneos (dos instancias o un cambio de escena con el editor abierto) se pisan; con F1, el que pierde deja el archivo truncado. `CONTRATO-HANDOFF.md:90-98` ya documenta el caso entre worktrees, no dentro del juego. | Abrir el editor, comprar, volver al vuelo y aterrizar: el saldo depende de quien escribio ultimo, y ninguno relee antes de escribir. | nuevo |
| F3 | P3 | `GameSettings.cs:143-146`; `GameSettingsStore.cs:19-23`, `:25-32` | `Clamped` usa `Math.Clamp`, que recorta `±Infinity` pero **no filtra NaN**: `NaN < min` y `NaN > max` son falsos y el valor sale NaN. El camino del archivo esta cerrado por el parser, no por `Clamped`: `System.Text.Json` sin `AllowNamedFloatingPointLiterals` rechaza el literal `NaN` (`GameSettingsStore.cs:47-50` cae a fabrica) y `1e400` deserializa como `+Infinity`, que `Clamp` si recorta. | El NaN solo puede entrar desde memoria (la aritmetica de un control de la pantalla) y, una vez dentro, `ToJson` (`:19-23`) revienta al serializar un numero no finito: `Save` (`:25-32`) no atrapa esa excepcion, asi que **no se puede guardar ningun ajuste** hasta reiniciar. Es el reverso de la fila R43 (`T-C15-06`), que teme el NaN venido del archivo. | Asignar `GameFlow.Settings.MasterVolume = double.NaN` y llamar `GameSettingsStore.Save`: `JsonSerializer.Serialize` lanza y `Save` no la convierte en aviso. | confirma R43 |
| F4 | P3 | `CelestialBody.cs:196` | `GravityAtRadius(radius) => Mass / (radius*radius)` no tiene guarda en `r = 0`; su hermana `GravityAt` (`:202-211`) si la tiene (`sqr < 1e-12`). | Hoy no tiene llamadores (0 coincidencias fuera de su definicion), asi que es API publica sin uso y sin la proteccion de la funcion que la reemplaza. Cualquier HUD que la adopte con un radio derivado hereda division por cero. | `new CelestialBody{...}.GravityAtRadius(0)` devuelve `+Infinity`. | nuevo |

Comprobado y sin defecto (para que no se reabra):

- `GravityAt` acota `r` (`:205-208`), `ManoeuvreNode.BurnDuration` devuelve `+∞` con caudal 0 (`:115-118`) y `BurnAutopilot` aborta por empuje nulo (`:118-123`): la cadena del nodo no convierte infinito en vuelo.
- `TelemetryRecorder` rechaza capacidad y periodo no positivos (`:61-69`).
- `TimeWarpController.RailsSpeed` (`:101-110`) usa division entera a proposito: 10 pasos dan 5e6x, sin desborde desde `MaxIndex`.
- `RigidBody2D.Step` (`:94-95`) integra velocidad antes que posicion: es semi-implicito, como declara R12.

---

## 8. Confirmaciones de filas ya abiertas (evidencia nueva)

Siete filas del inventario se confirman; tres traen fila propia en las tablas
anteriores (D1 = R38, E4 = R07/R41, F3 = R43) y cuatro se confirman aqui a nivel
de paquete.

| fila | que confirma esta pasada | evidencia |
| --- | --- | --- |
| R32 | `game/` no compila a `tests/`: `Ors.Core.Tests.csproj:18` referencia solo `src/Ors.Core`. 30 190 lineas totales, 26 179 no vacias, 15 458 en `SelfTest.*` | conteo propio; §2-A5 |
| R20 | 10 constantes + `FleetSave`; 7 lectores por igualdad, 2 por rango, 1 heredado, 1 sin control | §3 |
| R38 | 35,8 % no cierra; 129/129 convive con dos y con una sin auditar; la suma citada da 1090 | §5 |
| R43 | El recorte de ajustes no filtra NaN porque `Math.Clamp` no lo hace | `GameSettings.cs:143-146` (F3) |
| R18 | Hay un tercer lector directo de gravedad, en el HUD, y no esta en la fila | `Hud.Telemetry.cs:347` (A2) |
| R07/R41 | Las dos copias de la inercia son hoy identicas; el riesgo es la deriva y el tope asimetrico | §6-E4, E2 |
| R33 | La unica rama de la tabla de guardado sin cobertura alguna es la de flota | §4-C1 |

---

## 9. Lo que NO se reviso

1. **Ningun comportamiento en pantalla.** No se ejecuto Godot ni `dotnet test`; todo lo de `game/` sale de leer el codigo, como el inventario declara en §13.
2. **R18/R25/R19/R44 y las otras 40 filas del CSV**: no se reabrieron una por una. Se revisaron los cuatro P0 del encargo y las dos lentes sobre el nucleo.
3. **`tools/` (R36, R37)**: el script de mutacion no se corrio ni se audito; las cifras de §5 se contrastan contra la salida registrada en
4. **La zona `SelfTest.Hud.cs` (4 798 lineas) y `SelfTest.Screens.cs`**: se leyo su estructura para C1, no su contenido caso por caso.
5. **Renombrado/movimiento de `FlightIncome`, `HandleSaveOutcome`**: se propone como salida de A1/C3, no se ejecuto (C13 no modifica codigo).
6. **Recuperacion real tras un corte de energia** (F1): el fallo se afirma por lectura del escritor, no se provoco.
7. **El material de referencia de referencia**  sigue fuera del worktree: ninguna comparacion con la referencia se revalido.

## Key Learnings

- Las versiones no fallan por estar duplicadas sino por tener dos doctrinas: `SaveGame` documenta el rango y el piso que no sube; los otros seis rechazan por igualdad y convierten una subida en borrado silencioso.
- La mitad de la deuda de `game/` es que su logica de estado (economia, rama de formato del guardado, reconstruccion de la sesion) no tiene ni prueba de nucleo ni caso de escena: es ciega por los dos lados.
- Un documento de cifras se contradice cuando la fuente de las cifras tambien lo hace: `ESTADO.md:87-89` copia un bloque que `AUDITORIAS-POR-MUTACION.md:154` ya habia reemplazado, y la suma que publica como valida da 1090.
