# Ítem 332 — el piso de 20 m del relieve

El relieve tiene un piso de **20 m** que en el asteroide de 100 m es el **20 % del
radio**. La referencia **no tiene ese piso**: su amplitud es un dato absoluto por
cuerpo. Se decidió **declararlo límite** y no retirarlo, con el número que lo
justifica: por debajo de 3 333,33 m de radio es la única fuente de cuestas que le
ganan al freno de la rueda. El código no cambia de comportamiento.

## 1. El piso, con su cita

`text
src/Ors.Core/World/SolarSystem.cs:186   double maxHeight = System.Math.Max(20.0, body.Radius * 0.006);
`

Medido hoy con el código real (`TerrainGenerator` y `TerrainChunks` compilados
desde el worktree, fuera del mismo, sin Godot ni `dotnet test`):

| Cuerpo | Radio (m) | `MaxHeight` (m) | Relieve real máx. (m) | % del radio | Pendiente máx. (rad) | Ángulo |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Asteroide cercano | 100 | 20,0 | 17,651287 | **17,6513 %** | 1,185761 | 49,858° |
| Deimos | 600 | 20,0 | 17,216974 | 2,8695 % | 0,228488 | 12,870° |
| Fobos | 1 000 | 20,0 | 18,878536 | 1,8879 % | 0,155971 | 8,865° |
| Luna | 86 500 | 519,0 | 506,111401 | 0,5851 % | 0,037660 | 2,158° |
| Tierra | 314 970 | 1 889,82 | 1 641,609889 | 0,5212 % | 0,035485 | 2,033° |

«Relieve real máx.» es el máximo de `TerrainGenerator.HeightAtAngle` sobre la
vuelta entera (400 000 muestras), no el tope declarado: el generador nunca llega
a `MaxHeight` porque normaliza el ruido y lo recorta a `[0, 1]`. Los otros cinco
cuerpos con piso, con la misma barrida: Pan 18,072463 m (2,5635 %), Náyade
18,417460 (1,1162 %), Hidra 18,026349 (0,9488 %), Thebe 17,820338 (0,7229 %),
Nix 17,871490 (0,7177 %).

El piso manda mientras `0,006 · R < 20`, o sea **R < 3 333,33 m**: 8 de los 39
cuerpos con padre. En el asteroide son 33,33 veces la regla proporcional.

## 2. En la referencia: no hay piso

`text
\la base del mundo\
    maxTerrainHeight = data.terrain.GetMaxTerrainHeight(this) + 200.0;
\el mundo.PlanetModules\
    public double GetMaxTerrainHeight(Planet planet) {... TerrainSampler.GetTerrainSamples(planet, array, 0.0, Math.PI * 2.0).Max; }
\el mundo\TerrainSampler.cs:361
    double[] array = terrain.terrainSampler.Calculate(angles_Rad, data.basics.radius);
\el mundo\TerrainSampler.cs:44-56
    public double[] Calculate(...) {... return new double[angles_Rad.Length]; }
`

Tres cosas, en orden:

1. **La amplitud no se deriva del radio.** `Calculate` recibe el radio como
   `surfaceArea` y lo usa sólo como frecuencia del mapa
   (`TerrainSampler.cs:95`: `double num = sampler.surfaceArea / width;`). La
   altura entra como constante: `AddHeightMap` toma `height` en metros del
   archivo de cada cuerpo (`TerrainSampler.cs:82-124`).
2. **No hay mínimo.** Si el cuerpo no trae fórmula de terreno, `Calculate`
   devuelve ceros (`:44-56`) y el relieve es plano. No existe ningún
   `Max(...)` ni cota inferior.
3. **`maxTerrainHeight` no es la amplitud del terreno.** Es una cota derivada
   para el colisionador y el timewarp: el máximo muestreado de los datos más
   200 m de margen. La referencia nunca la usa para escalar el
   relieve.

Lo que el referencia **no** trae: `la plantilla de planetas/*.txt`. 
sólo contiene `src`, y
gravedad, `oceanDepth` y atmósfera, no `TERRAIN_DATA`. **La amplitud de relieve
del asteroide original no se puede leer**: no hay dato para decir si su relieve
es de 0,6 m o de 20 m.

## 3. La decisión: límite declarado

Retirar el piso está a una línea de distancia y el efecto medido es grande, en
las dos direcciones:

| | con piso | sin piso |
| --- | ---: | ---: |
| `MaxHeight` del asteroide | 20 m (20 % de R) | 0,6 m (0,6 % de R) |
| Relieve real del asteroide | 17,6513 m | 0,5295 m |
| Error de interpolación del tramo, zoom 0,25 | 0,289251 m = **1,2331 px** | 0,008678 m = **0,0370 px** |
| Relieve del asteroide en pantalla, zoom 0,25 | 85,26 px | 2,56 px |
| Pendiente máx. del asteroide | 1,185761 rad (49,858°) | 0,035573 rad (2,038°) |
| Cuerpos del sistema con pendiente > `RollingBrake/9,8` | **2** (asteroide, Deimos) | **0** |

`RollingBrake = 2.0` (`src/Ors.Core/Parts/TractionRules.cs:126`) y el tope de
pendiente que el freno de la rueda sostiene es `2,0 / 9,8 = 0,2041`
(`tests/Ors.Core.Tests/TractionTests.cs:488`). Sin el piso la pendiente máxima de
los 39 cuerpos queda en 0,049189 (Ganimedes, 2,817°,
`analisis/AUDITORIA-MANUAL-RESTO.md:124`): **ningún cuerpo del sistema tendría una
cuesta que le gane al freno**, y el paso de rodadura —con su tope, su rechazo y
su deslizamiento— se quedaría sin terreno donde actuar. Con el piso hay dos
cuerpos que sí.

Eso es lo que se midió al probar el retiro, no una conjetura: con
`Max(20.0, …)` reemplazado por `body.Radius * 0.006` la suite pasa de 713 a
**4 rojas** —`TractionTests.Pendiente_EsLaDerivadaDelPerfilDelTerreno`,
`TractionTests.EnUnaPendiente_LaGravedadEmpujaHaciaAbajo`,
`TractionTests.NormalDelTerreno_EsUnitariaYPerpendicularAlPerfil` y
`SystemOverrideTests.ElPresetNormal_NoAplicaNingunOverride`— y la primera de
ellas falla en su precondición «la cuesta tiene que existir»
(`TractionTests.cs:897`, exige pendiente > 0,05).

El piso **no es fiel a la referencia**: es una decisión nuestra, y por eso queda
declarada. Lo que suple no es un número de la referencia, sino las amplitudes
absolutas por cuerpo que la referencia recibe de sus datos y que este repositorio
no tiene. `0,006 · R` sola tampoco es fiel —también es una regla inventada— y
encima deja al asteroide con 0,53 m de relieve, más chico que la nave que se
posa sobre él.

**Costo aceptado, con número:** en el asteroide de 100 m el tramo que dibuja el
renderer interpola con 0,289251 m de error, **1,2331 px** a 4,2632 px/m (zoom
0,25, nave a 5 m). Es el peor del sistema y ya estaba declarado en
el piso no toca ningún cuerpo de radio ≥ 3 333,33 m, así que los 519 m de la Luna
y los 1 889,82 m de la Tierra siguen exactos.

## 4. Qué cambió

- `src/Ors.Core/World/SolarSystem.cs:176-177`: el comentario decía que la altura
  «escala con el radio para que los cuerpos chicos no queden cubiertos de
  montañas gigantes» — lo contrario de lo que hace el piso, que le da al
  asteroide el 20 % del radio. Ahora declara la regla, el piso y su motivo, y
  apunta a este informe. Mismo número de líneas: la fórmula sigue en `:186` y
  ninguna cita `archivo:línea` del repositorio se corrió.
- `tests/Ors.Core.Tests/SystemDataTests.cs`: una prueba nueva,
  `ElPisoDe20m_EsUnLimiteDeclaradoConSuCostoMedido`, que fija el 20 % del radio,
  el relieve real (17,6–17,7 m), el error de interpolación (0,289251 m), la
  Tierra intacta en 1 889,82 m y el contrafáctico del freno (1,185761 contra
  0,035573). La suite queda en **713**.
- `analisis/AUDITORIA-MANUAL-RESTO.md:102`: la cita del piso apuntaba a
  `SolarSystem.cs:174`, que es el `<summary>`; la fórmula está en `:186`.

## Cómo se reproduce

Sin Godot y sin `dotnet test`: se compilan `src/Ors.Core/Numerics/Vec2d.cs`,
`src/Ors.Core/Numerics/MathUtil.cs`, `src/Ors.Core/World/TerrainGenerator.cs` y
`src/Ors.Core/World/TerrainChunks.cs` (este último necesita un `CelestialBody`
mínimo para `TerrainChunkKey`, `TerrainChunks.cs:233`) en un proyecto de consola
fuera del worktree. Después: `new TerrainGenerator(codeName, max(20, R * 0,006))`,
barrido de `HeightAtAngle` y `SlopeAtAngle` sobre la vuelta entera, y
`TerrainChunks.For(terrain, 1.2345, 2 * 1.878543, 0.015625)` recorrido con 20 000
sondas contra `HeightAtAngle`. La escala 4,2632 px/m sale de
`WorldRenderer.cs:120` (`720 · 0,45 / (5 + 14) · 0,25`), el span de `:191` y el
paso de `:865-870`.

## Key Learnings

- Un piso sin motivo escrito no se puede evaluar: el comentario de arriba
  justificaba lo contrario de lo que hacía el código, y esa contradicción es la
  que valía la pena arreglar. El número lo puso alguien, pero nadie dejó por qué.
- La referencia no tiene mínimo de relieve porque su amplitud es dato por cuerpo:
  comparar una regla procedural nuestra contra «lo que hace la referencia» exige
  separar la amplitud (dato ausente) del tope de colisión, que
  no es lo mismo.
- Medir el contrafáctico antes de decidir convirtió una sospecha en un número:
  sin el piso, ningún cuerpo del sistema supera la pendiente de 0,2041 que el
  freno de la rueda sostiene.
