# Diseño de P16 — Física por pieza y choques entre naves

Documento de diseño, previo a la implementación. Hoy la nave vuela como un único
cuerpo rígido: `FlightSimulator` guarda un solo `_rigidBody` y todo se resuelve por
el centro de masa.

## Decisión: cuerpo rígido + daño por pieza + escombros con cuerpo propio

Se evaluaron dos alternativas.

**A. Un cuerpo rígido por componente conexo, unido por juntas.**
Parte la nave con la topología que ya existe (`PartStructure.Touches`) y da a cada
componente su propio cuerpo. El costo real aparece lejos de la física: el modo
rieles crea una órbita por cuerpo y el bloqueo de salto asume una sola trayectoria;
el guardado serializa una nave, una posición y una actitud. Con N cuerpos hacen
falta N órbitas y N estados antes de escribir una línea. Un solver de restricciones
a 0,05 s es propenso a vibración sin un iterador dedicado.

**B. La nave sigue siendo un cuerpo; se agrega integridad por pieza y, al romperse
una unión, la pieza sale como escombro con su propio cuerpo.**

Se elige **B**. No es un atajo: es A aplicado sólo donde hace falta. La nave
intacta es el caso de un componente, y los escombros son componentes libres con
juntas ya rotas. El modo rieles y el guardado de la nave activa no cambian.

El mecanismo ya existe y está probado: `Vessel.BurnOff` marca `Attached = false` y
conserva sólo el componente del módulo de mando, usando `PartStructure.ConnectedTo`.
Las piezas desprendidas ya conservan identidad, masa y posición local; sólo les
falta cuerpo. P16 es generalizar ese método, no reescribir la física.

## Ruptura

Se evalúa en el paso de simulación, después de integrar y antes del contacto con el
terreno. Tres reglas, en este orden:

1. **Impacto por pieza.** El centro de cada pieza en el mundo se compara contra el
   radio de superficie en su ángulo. La velocidad relevante es la del **punto**
   (incluye la rotación), no la del centro de masa, y se compara contra la
   tolerancia de impacto de la pieza.
2. **Sobrecarga estructural.** Si la aceleración soportada por la unión supera un
   umbral, la unión se rompe. Sin esto, un motor descentrado nunca arranca su
   soporte por más empuje que dé.
3. **Calor.** Sin cambios: ya existe.

La integridad se acumula, no se decide en un paso: daño proporcional al exceso
`(v / vTol)²`, de modo que dos golpes suaves rompen lo que uno fuerte rompería.

Un solo método nuevo en `Vessel`:

`
bool TryDetach(PartInstance part, DetachCause cause, out IReadOnlyList<PartInstance> detached)
`

`BurnOff` pasa a ser un envoltorio de una línea con `cause = Overheat`.

## Choques entre naves

Detección en dos fases: círculo envolvente primero, rectángulos de pieza después.

El contacto con el terreno es hoy un caso especial: un punto, sin normal explícita.
Se extrae a un resolutor común:

`
struct Contact { Vec2d Point; Vec2d Normal; double Penetration; RigidBody2D? Other; }
`

El terreno produce contactos con normal radial y `Other = null`; otra nave produce
contactos por solape de rectángulos. El terreno no se reescribe: se envuelve, y su
comportamiento actual queda como política del caso `Other == null`.

**Regla de oro:** los choques sólo se evalúan si ambos simuladores están en física.
Si uno está en rieles se corta el salto y se vuelve a física antes de resolver; sin
esa guarda, dos naves se atraviesan durante el salto y el contacto se detecta
cuando ya están superpuestas.

## Compatibilidad

| Elemento | Destino |
| --- | --- |
| `RigidBody2D` | Se conserva; sigue siendo el cuerpo de la nave y el de cada escombro |
| `RecalculateMassProperties` | Se conserva; se reutiliza para escombros |
| `PartStructure.ConnectedTo` | Se conserva; es el corazón del recorte |
| `BurnOff` | Se adapta: envoltorio de `TryDetach(..., Overheat)` |
| `SeparateStage` | Se adapta: la etapa descartada pasa a ser escombro con cuerpo |
| `VesselMerge` / `DockingRules` | Se conservan |
| Etapas | Se conservan; desprender no debe reordenar etapas |
| `CrashSpeed` | Se degrada a valor de respaldo: la nave ya no muere por su pieza más frágil |
| `SaveGame` | Se rompe: hay que versionar para guardar integridad y escombros |
| `VesselFleet` | Se conserva; los escombros no entran en la flota |

Dos roturas silenciosas a anticipar:

- El bloqueo de salto en rieles usa sólo el radio del origen del cuerpo. Con piezas
  que sobresalen metros, un salto puede terminar con una aleta dentro del terreno:
  hay que inflar el radio con un envolvente de la nave.
- `FlightMode.Landed` congela el cuerpo entero; con escombros, cada uno necesita su
  propio estado.

## Plan de pruebas

Ordenado para dejar el proyecto en verde en cada incremento.

| # | Caso | Criterio |
| --- | --- | --- |
| 1 | `ElContactoConElTerreno_NoCambiaElComportamientoActual` | Extraído el resolutor, las pruebas de impacto y aterrizaje siguen verdes sin editarlas |
| 2 | `UnaPiezaTieneIntegridadCompletaAlConstruirse` | Arranca en 1 y sobrevive a `Clone` |
| 3 | `ImpactarUnaAleta_RompeLaAletaYNoLaNave` | La aleta queda suelta, el mando sigue unido, la masa baja exactamente la aleta |
| 4 | `UnGolpeSuave_NoRompeNada` | A la mitad de la tolerancia baja la integridad y no hay desprendimientos |
| 5 | `DosGolpesSuaves_RompenLoQueUnoFuerte` | Dos al 60 % sueltan la pieza; uno solo al 60 % no |
| 6 | `LaPiezaDesprendida_ConservaLaVelocidadDelPunto` | Iguala la velocidad del punto, con término angular, tolerancia 1e-6 |
| 7 | `ElSobrecalentamiento_SigueSoltandoLaCola` | El camino térmico produce el mismo conjunto de piezas perdidas que antes |
| 8 | `UnEmpujeExcesivo_ArrancaElMotor` | Por encima del umbral desprende; por debajo, no |
| 9 | `DosNavesSeparadas_NoGeneranContacto` | Sin solape, sin contactos |
| 10 | `DosNavesQueSeCruzan_ConservanElMomentoTotal` | Momento total igual dentro de 1e-6 con masas 10:1 |
| 11 | `ChoqueAVelocidadBaja_NoDestruyeNada` | Ambas salen intactas |
| 12 | `ElSaltoEnRieles_NoAtraviesaLasPiezasSalientes` | Con una pieza de 3 m, el salto se corta igual que las pruebas actuales |
| 13 | `GuardarYCargar_ConservaIntegridadYEscombros` | Round-trip conserva integridad y escombros; una partida v1 se migra |

Incrementos: 1 → 2-5 → 6-7 → 8 → 9-11 → 12 → 13 (esta última conviene con P18).

## Riesgos

1. **Los escombros rompen el tiempo acelerado.** La flota sincroniza copiando el
   índice de warp; los escombros no están en la flota y quedarían integrando a otro
   ritmo. Mitigación: contenedor propio con paso fijo, tope de escombros vivos y
   regla explícita de congelarlos o propagarlos analíticamente en warp alto.
2. **El contacto por pieza degrada rendimiento y semántica de aterrizaje.** Hoy hay
   un solo test de terreno; pasar a uno por pieza multiplica el costo y hace ambiguo
   cuándo la nave está apoyada. Mitigación: un único contacto autoritativo para el
   estado de la nave, y piezas sólo para daño, limitadas al casco inferior.
3. **Cambiar `BurnOff` rompe el camino térmico ya probado.** Mitigación: no tocarlo
   por dentro; envolverlo, y escribir antes el caso 7 que fija el comportamiento.
