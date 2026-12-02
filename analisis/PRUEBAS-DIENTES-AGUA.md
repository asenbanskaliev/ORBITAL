# Pruebas con dientes: agua, flotación y colisión

Verificación por mutación de las pruebas de las reglas de agua, flotación,
escombros, choque entre naves y corte del paracaídas: seis reglas físicas donde
un falso verde cuesta caro, porque el error no se ve hasta que la nave se hunde
donde debía flotar o sobrevive un golpe que debía destruirla.

Una prueba **muerde** si falla al neutralizar la regla que dice verificar. Si
sigue verde con la regla desactivada, existe, compila y no mide nada.

## Método

Por cada prueba:

1. Se leyó la prueba y la regla que declara verificar, en `FlightSimulator`,
   `Buoyancy`, `SolarSystem`, `CelestialBody`, `VesselCollision` o
   `ParachuteRules`.
2. Se neutralizó la regla con el cambio mínimo: una constante en uno, una
   condición anulada, el factor de agua en 1, el tope en infinito, la
   restitución en 1. Sin tocar ninguna aserción.
3. Se corrió **sólo esa prueba**, con
   `dotnet test tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~<Clase>.<Método>"`,
   una corrida por caso. La suite completa no se ejecutó.
4. Se restauró el código y se verificó la restauración con SHA-256 del archivo
   (el árbol no se versiona con `git` en este worktree, así que el hash reemplaza
   a `git status`). Al final, las seis pruebas volvieron a correr juntas: 6 de 6
   verdes.

Cinco de los seis archivos tocados quedaron idénticos byte a byte al hash
registrado antes de empezar: `FlightSimulator.cs`, `Buoyancy.cs`,
`SolarSystem.cs`, `ParachuteRules.cs` y `VesselCollision.cs`. De
`CelestialBody.cs` no se registró el hash previo; la restauración fue textual
(3.0 → 1.0 → 3.0 sobre la misma línea) y el mismo mecanismo de edición devolvió
los otros archivos a su hash exacto, lo que respalda la simetría.

## Resumen

**Las seis muerden** contra la mutación directa de su regla: ninguna quedó verde
con la regla desactivada. Pero dos tienen el diente corto —la 5 y la 6— y una
—la 1— deja sin cubrir una rama que sí existe en el código.

| # | Prueba | Regla mutada | Mutación aplicada | Resultado | Veredicto |
|---|--------|--------------|-------------------|-----------|-----------|
| 1 | `WaterTests.EnElMar_UnImpactoQueDestruiriaEnTierraAmeriza` | El agua tolera `WaterImpactMultiplier` (3) veces el impacto del terreno: umbral catastrófico en `FlightSimulator.cs:567` y daño por pieza en `FlightSimulator.cs:902`, ambos desde `CelestialBody.cs:115` | `WaterImpactMultiplier = 3.0` → `1.0` | `FALLÓ` en `WaterTests.cs:100` (`Assert.False(seaResult.Crashed)`; `Expected: False`, `Actual: True`) | **Muerde** por el daño por pieza; **no fija** el umbral catastrófico |
| 2 | `BuoyancyTests.UnaNaveLigera_FlotaYNoSeHunde` | Empuje de Arquímedes: `volumen sumergido × densidad × gravedad` (`src/Ors.Core/Physics/Buoyancy.cs:176`) | `... * density * gravity * 0.0`: empuje nulo, la nave sólo siente su peso | `FALLÓ` en `BuoyancyTests.cs:92` (`Assert.InRange(-2, 1)`, `Actual: -125,24302134654135`) | **Muerde** |
| 3 | `WaterTests.LaSuperficieDelMarTapaElTerreno` | `SurfaceRadiusAt` toma el mayor entre el terreno y el nivel del mar (`src/Ors.Core/World/SolarSystem.cs:189-192`) | Se quitó el `System.Math.Max`: la superficie es sólo el terreno | `FALLÓ` en `WaterTests.cs:148` (`Expected: 100700`, `Actual: 100313,873175`) | **Muerde**; fija el dato del que depende el dibujo, no el orden de dibujo |
| 4 | `DebrisTests.MasEscombrosQueElTope_DescartanLosMasViejos` | Tope duro de `MaxDebris` = 32 con descarte del más viejo (`src/Ors.Core/Physics/FlightSimulator.cs:967-970`) | `if (false && _debris.Count >= MaxDebris)`: nunca se descarta nada | `FALLÓ` en `DebrisTests.cs:250` (`Expected: 32`, `Actual: 33`) | **Muerde** |
| 5 | `VesselCollisionTests.DosNavesQueSeCruzan_ConservanElMomentoTotal` | Impulso inelástico ponderado por masa inversa (`src/Ors.Core/Physics/VesselCollision.cs:136-138`) | Impulso igual para las dos: `bodyA.Velocity -= normal * impulse; bodyB.Velocity += normal * impulse;` (sin `* inverseMass`) | `FALLÓ` en `VesselCollisionTests.cs:116` (`Expected: 380`, `Actual: -2515,2380950000002`) | **Muerde** contra la conservación del momento; **no fija** la restitución |
| 6 | `ParachuteTests.AVelocidadExcesiva_NoDespliega` | Corte de despliegue en `MaxDeploySpeed` = 250 m/s (`src/Ors.Core/Physics/ParachuteRules.cs:64`, consultado en `:225`) | `MaxDeploySpeed = double.PositiveInfinity` | `FALLÓ` en `ParachuteTests.cs:112` (`Assert.False(check.CanDeploy)`; `Expected: False`, `Actual: True`) | **Muerde** contra la existencia del corte; **no fija el valor** |

La mutación del tope de escombros no fue sobre la constante sino sobre la
condición que la aplica: la propia prueba arma la fila con
`for (int i = 0; i < FlightSimulator.MaxDebris + 1; i++)`, así que subir
`MaxDebris` hace explotar el arnés de la prueba en lugar de medir la regla. La
regla es el descarte, y eso es lo que se anuló.

## Segunda vuelta: mutaciones finas

Una mutación que conserva la forma de la regla pero cambia su contenido. Son las
que separan un diente de verdad de una aserción que sólo se parece.

| # | Prueba | Mutación fina | Resultado | Lectura |
|---|--------|---------------|-----------|---------|
| 1 | `EnElMar_UnImpactoQueDestruiriaEnTierraAmeriza` | Sólo el umbral catastrófico con factor 1: `double tolerance = isWater ? CrashSpeed * 1.0: CrashSpeed;` (`FlightSimulator.cs:567`) | `SIGUIÓ VERDE` | `CrashSpeed` es 5,5 (el motor Hawk es la pieza más frágil unida), así que el umbral catastrófico vale 5,5 × 4 = 22 m/s y el impacto de ~15,9 m/s nunca lo alcanza. La nave se salva porque el daño por pieza de la línea 902 usa el factor 3, no por el umbral |
| 5 | `DosNavesQueSeCruzan_ConservanElMomentoTotal` | Restitución en 1: `double impulse = -2.0 * relativeNormalSpeed / inverseMassSum;` | `SIGUIÓ VERDE` | Un choque elástico también conserva el momento. Las dos aserciones finales (`pesada < 5`, `liviana > -5`) se cumplen igual: la pesada de 80 t recibe poco, la liviana se acelera más que antes. La prueba no distingue un choque inelástico de uno elástico |
| 6 | `AVelocidadExcesiva_NoDespliega` | `MaxDeploySpeed = 251.0` | `SIGUIÓ VERDE` | La prueba entra a 900 m/s, así que cualquier constante por debajo de 900 pasa |
| 6 | `AVelocidadExcesiva_NoDespliega` | `MaxDeploySpeed = 400.0` (la calibración anterior que el propio comentario de la constante declara rechazada) | `SIGUIÓ VERDE` | La regresión documentada en `ParachuteRules.cs:59-63` no la detecta esta prueba |

El único guardián del número 250 es
`PartCatalogDataTests.ElParacaidas_DespliegaHastaLos250MetrosPorSegundoDeLasFilas487y488`,
que afirma `Assert.Equal(250.0, ParachuteRules.MaxDeploySpeed, 9)`: compara la
constante consigo misma. Con `251.0` esa prueba falló y
`AVelocidadExcesiva_NoDespliega` no. Es un eco del literal, no una medición de
comportamiento.

### Qué aserción las volvería significativas

No se aplicó ninguna: quedan propuestas.

**5. `DosNavesQueSeCruzan_ConservanElMomentoTotal`.** Falta fijar que el choque
es inelástico, que es la otra mitad de la regla. Después del impulso, las dos
naves comparten la velocidad del centro de masa:

`csharp
double common = (massFirst * heavyVelocity.X + massSecond * lightVelocity.X)
                / (massFirst + massSecond);

Assert.Equal(common, first.RigidBody.Velocity.X, 6);
Assert.Equal(common, second.RigidBody.Velocity.X, 6);
`

o, en la forma que no depende de la geometría:
`Assert.Equal(0.0, Vec2d.Dot(second.RigidBody.Velocity - first.RigidBody.Velocity, outcome.Normal), 6)`.
Con restitución 1 la velocidad relativa sobre la normal no se anula, así que la
mutación fina dejaría de pasar. La aserción actual sólo comprueba que las
velocidades se movieron en la dirección esperada.

**6. `AVelocidadExcesiva_NoDespliega`.** El corte tiene que probarse en el
borde, no a cinco veces el valor. Con el arnés que ya existe:

`csharp
var justoDebajo = EnVuelo(system, earth, ConParacaidas, AlturaEnAtmosfera, new Vec2d(0, -249));
var justoArriba = EnVuelo(system, earth, ConParacaidas, AlturaEnAtmosfera, new Vec2d(0, -251));

Assert.True(ParachuteRules.CanDeploy(justoDebajo).CanDeploy);
Assert.False(ParachuteRules.CanDeploy(justoArriba).CanDeploy);
`

Eso hace fallar tanto `400.0` como `251.0`, y deja de depender del eco de la
constante. Ojo con la rotación del cuerpo: la velocidad que cuenta es la relativa
al aire, y la Tierra gira, así que la velocidad inyectada hay que componerla con
el viento como ya hace `PorDebajoDeLaVelocidadMinima_NoSeDespliega`.

**1. `EnElMar_UnImpactoQueDestruiriaEnTierraAmeriza`.** No hace falta cambiar
esta prueba: mide lo que dice medir y falla si se quita el factor de agua. La
observación es que la rama catastrófica de `FlightSimulator.cs:567` no tiene
prueba propia: con el factor de agua intacto y el umbral en 1 la prueba sigue
verde, así que un cambio en ese umbral —o en `CatastrophicImpactFactor`— pasaría
inadvertido. Cubrirlo pide una nave cuya tolerancia por pieza sobreviva al daño
de la línea 902 pero no al umbral catastrófico, y ninguna prueba arma ese caso.

## Notas

**Sobre el orden de dibujo del mar.** La regla de dibujo vive en
`game/Scripts/WorldRenderer.cs:212-233`: el mar se dibuja antes que el suelo, y
el terreno lo tapa donde está más alto. Ese código no tiene prueba: `Ors.Game`
no tiene proyecto de pruebas y nada en `tests/` menciona `WorldRenderer` más que
un comentario. Lo auditado acá es la regla del núcleo de la que depende ese
dibujo (`SurfaceRadiusAt` = mayor entre terreno y mar), que sí está cubierta por
`LaSuperficieDelMarTapaElTerreno`. El orden de las dos llamadas de dibujo sigue
sin dientes.

**Sobre la duplicación de la regla del mar.** `RailsWaterTests.cs:75` repite la
misma cuenta (`Assert.Equal(body.Radius + Math.Max(terreno, SeaLevel), superficie, 6)`),
así que la mutación del `Max` también la haría fallar. Queda fuera de esta
tanda.

## Key Learnings

- Las seis pruebas muerden su regla directa. Ninguna es un adorno, y las tres
  reglas de agua se defienden bien: el factor de agua, el empuje de Arquímedes y
  el mar tapando el terreno tienen cada una su prueba que falla al desactivarlas.
- Un solo sitio de mutación no implica un solo sitio de decisión. En la prueba
  de amerizaje, el factor de agua del umbral catastrófico puede valer 1 sin que
  nada se note: quien decide si la nave vive es el daño por pieza, con el mismo
  factor aplicado en otra línea. Mutar la propiedad compartida fue lo que
  encontró el diente; mutar el umbral, no.
- "Conserva el momento" y "choque inelástico" son dos reglas y la prueba sólo
  fija una. El momento se conserva con cualquier restitución, así que la prueba
  pasa con restitución 1 sin moverse. La mitad inelástica de la regla —que las
  dos naves terminen con la misma velocidad— no está escrita en ninguna parte.
- Una prueba de borde vale más que cinco pruebas de exceso. El corte del
  paracaídas se prueba a 900 m/s contra un límite de 250; el día que alguien
  vuelva a los 400 m/s de la calibración anterior, esa prueba sigue verde. El
  número sólo lo sostiene una aserción que copia el literal de la constante,
  que detecta el cambio pero no explica el comportamiento.
- Cuando la propia prueba usa la constante para armarse, mutar la constante no
  es una mutación válida: el arnés crece con ella y la corrida deja de medir la
  regla. Hay que mutar la condición que la aplica.
- Una regla de presentación sin proyecto de pruebas no tiene dientes por
  definición. El orden de dibujo del mar existe, está comentado y es correcto,
  pero nada lo ejecuta en una prueba.
