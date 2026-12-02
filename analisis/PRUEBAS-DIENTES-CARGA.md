# Dientes de `SaveSphereOfInfluenceTests`

Ítem 289. Es la suite que faltaba en el índice de auditoría por mutación
(**94 / 95**). Dos pruebas, tres afirmaciones: que la carga reancla al cuerpo que
hoy contiene la nave sin moverla, que con la esfera vigente conserva cuerpo y
estado, y que el cambio de marco no reexpresa mal la posición ni la velocidad.

Ocho mutaciones en `src/Ors.Core/`, compiladas y corridas con `--filter` sobre la
suite completa. **Siete muerden; la octava es una mutación equivalente y su fila declara `no muerde`.** Una aserción no mordía
(`Assert.Equal(posicion.Y, …)` comparaba contra un cero fijo): se corrigió el
fixture, no la aserción, y la mutación se repitió.

Ninguna corrida ejecutó la suite completa: sólo `dotnet build` sobre
`tests/Ors.Core.Tests/Ors.Core.Tests.csproj` y el `--filter` indicado. El
`--list-tests` final sigue dando **694** pruebas.

## Tabla

| # | suite | prueba | mutación (archivo:línea) | corrida | veredicto |
|---|---|---|---|---|---|
| 1 | `SaveSphereOfInfluenceTests` | `CargarPartidaConEsferaVieja_SubeAlAncestroQueLaContiene` | `Persistence/SaveGame.cs:558-566` se quita el bloque de reanclaje entero | FALLÓ en `SaveSphereOfInfluenceTests.cs:75`: `Expected: "Sol"` / `Actual: "Luna"` | muerde |
| 2 | `SaveSphereOfInfluenceTests` | `CargarPartidaConEsferaVieja_SubeAlAncestroQueLaContiene` | `Persistence/SaveGame.cs:563` se quita el guardia `&& !ReferenceEquals(contenedor, body)` | verde: `Superado: 2` | **no muerde** (mutación equivalente) |
| 2b | `SaveSphereOfInfluenceTests` | `CargarPartidaConEsferaVigente_ConservaElCuerpoYElEstado` | `SaveGame.cs:559` `FindContainingAncestor(body, …)` → `body.Parent ?? body` y `:563` sin guardia (reancla siempre hacia arriba) | FALLÓ en `SaveSphereOfInfluenceTests.cs:106`: `Expected: "Luna"` / `Actual: "Sol"` | muerde |
| 3a | `SaveSphereOfInfluenceTests` | `CargarPartidaConEsferaVieja_SubeAlAncestroQueLaContiene` | `Physics/FlightSimulator.cs:1280-1281` se quita `+ CurrentBody.SolarSystemPosition(Time)` de `relativePosition` | FALLÓ en `SaveSphereOfInfluenceTests.cs:82`: `la nave se movio 20000000 m al cargar` | muerde |
| 3b | `SaveSphereOfInfluenceTests` | `CargarPartidaConEsferaVieja_SubeAlAncestroQueLaContiene` | `Physics/FlightSimulator.cs:1282-1283` se quita `+ CurrentBody.SolarSystemVelocity(Time)` de `relativeVelocity` | FALLÓ en `SaveSphereOfInfluenceTests.cs:87`: `la velocidad cambio en 2236,068 m/s` | muerde |
| 4 | `SaveSphereOfInfluenceTests` | `CargarPartidaConEsferaVigente_ConservaElCuerpoYElEstado` | `Persistence/SaveGame.cs:545` `save.PositionX` → `save.PositionX * 2.0` en `RestoreState` | FALLÓ en `SaveSphereOfInfluenceTests.cs:107`: `Expected: 146734,75972900001` / `Actual: 293469,51945800002` | muerde |
| 5 | `SaveSphereOfInfluenceTests` | `CargarPartidaConEsferaVigente_ConservaElCuerpoYElEstado` | `Persistence/SaveGame.cs:545` `save.PositionY` → `save.PositionY * 2.0` en `RestoreState` | FALLÓ en `SaveSphereOfInfluenceTests.cs:108`: `Expected: 195646,34630500001` / `Actual: 391292,69261099998` | muerde |
| 6 | `SaveSphereOfInfluenceTests` | `CargarPartidaConEsferaVigente_ConservaElCuerpoYElEstado` | `Persistence/SaveGame.cs:546` `save.VelocityY` → `save.VelocityY * 2.0` en `RestoreState` | FALLÓ en `SaveSphereOfInfluenceTests.cs:109`: `Expected: 700` / `Actual: 1400` | muerde |

Las mutaciones 4, 5 y 6 también ponen en rojo la prueba 1 (`:82` y `:87`), porque
las dos pruebas comparten el camino de `RestoreState`; la columna cita el rojo de
la prueba que la regla nombra.

## La mutación equivalente

La mutación 2 es la lectura literal de «que el reanclaje siempre ocurra». No
muerde **porque no cambia nada observable**: cuando el contenedor es el mismo
cuerpo guardado, `FlightSimulator.EnterSphereOfInfluence` (`FlightSimulator.cs:1280-1288`)
recalcula `position + cuerpo - cuerpo` y `velocity + cuerpo - cuerpo`, o sea el
mismo estado. El guardia `!ReferenceEquals` no protege una observación, protege
el trabajo inútil. Ninguna aserción puede matarlo: no hay diferencia de estado
que observar. Por eso la afirmación «conserva el cuerpo» se probó con la
mutación 2b, que sí reancla a otro cuerpo.

## Por qué la equivalente se declara `no muerde`

`equivalente` describe la mutación, no lo que la fila acredita. La corrida quedó
**verde** (`Superado: 2`), y la regla de `Get-VerdictKind`
(`tools/cobertura-mutacion.ps1`) define `no muerde` como «la mutación dejó la
prueba en verde». Es exactamente lo observado, así que la fila se declara
`no muerde` y no se le inventa un quinto veredicto.

El argumento para no agregar la forma al script: un mutante equivalente **no
aporta evidencia sobre la prueba**, igual que un mutante que deja verde; sólo
cambia a quién se le atribuye la falta. Una quinta clase tendría que decidir si
la fila suma como prueba auditada, y la respuesta sería que no —mismo efecto que
`no muerde`—, así que separarla no mide nada nuevo y agrega una palabra que el
script tiene que reconocer. La distinción —mutación mal elegida, no prueba
floja— queda dicha acá, que es donde se lee.

El estado real de la prueba, entonces: **tiene diente**, con las otras
mutaciones de la tabla. La 1 (sin el bloque de reanclaje) rompe en `:75`; la 3a y
la 3b (sin los términos de posición y velocidad del cuerpo) rompen en `:82` y
`:87`; la 2b (reanclaje a otro cuerpo) rompe en `:106`. Lo que no queda
acreditado por mutación es el guardia `!ReferenceEquals`, y no puede estarlo:
quitarlo no cambia ningún estado observable.

## La aserción que no mordía

`SaveSphereOfInfluenceTests.cs:108` comparaba `posicion.Y` contra la Y cargada,
pero **las dos pruebas guardaban la nave sobre el eje X** (`new Vec2d(radio, 0)`),
así que la aserción comparaba `0` contra `0`: con `save.PositionY * 2.0` aplicada
la suite quedaba **verde**:

`text
# antes de tocar el fixture, con SaveGame.cs:545  save.PositionY * 2.0
  Correctas! - Con error:     0, Superado:     2, Omitido:     0, Total:     2, Duración: 97 ms
`

Se corrigió el fixture, no la aserción: el mismo radio, girado a un punto fuera
de eje con la terna 0,6 / 0,8 (magnitud exactamente igual, así que todos los
umbrales de la esfera siguen valiendo).

`csharp
// prueba 1, líneas 60-61
double radioViejo = lunaAntes.SphereOfInfluence * 0.9;
var posicion = new Vec2d(radioViejo * 0.6, radioViejo * 0.8);

// prueba 2, líneas 100-101
double radio = luna.SphereOfInfluence * 0.5;
var posicion = new Vec2d(radio * 0.6, radio * 0.8);
`

Con eso la mutación 5 muerde por la Y (fila 5 de la tabla) y la 4 por la X sigue
mordiendo. No se agregó ninguna aserción nueva: se dejó de alimentar una
comparación con una constante.

## Aserciones sin dientes que quedan

Ninguna. El ítem 294 reemplazó la tautología de la antigua `:76` (`Assert.False`
sobre la esfera del contenedor, siempre cierta porque `Sol` es la raíz y tiene
esfera infinita) por la afirmación de que el reanclaje no mueve la nave: el
estado relativo al cuerpo nuevo es el guardado corrido por el desplazamiento
entre marcos, con el desplazamiento afirmado distinto de cero
(`SaveSphereOfInfluenceTests.cs:92-101`). El bloque absoluto que decía lo mismo de
otra forma se retiró para no repetir la afirmación.

El límite declarado desapareció: el fixture guarda `new Vec2d(150, 700)`, con X
distinta de cero, y la prueba 2 afirma la X después de cargar
(`SaveSphereOfInfluenceTests.cs:122`). Con `RestoreState` mutado a
`-save.VelocityX` el rojo es `Expected: 150 / Actual: -150` en esa línea.

## Evidencia

El filtro de cada corrida fue `--filter "FullyQualifiedName~SaveSphereOfInfluenceTests"`,
abreviado abajo como `…~`. Cada mutación se compiló antes de correr; después de
revertir se recompiló también, para no leer el binario mutado.

`text
línea base, con el fixture corregido, antes de mutar:
dotnet test …~
  Correctas! - Con error:     0, Superado:     2, Omitido:     0, Total:     2, Duración: 55 ms

# 1  SaveGame.cs:558-566  sin reanclaje
  Con error Ors.Core.Tests.SaveSphereOfInfluenceTests.CargarPartidaConEsferaVieja_SubeAlAncestroQueLaContiene [1 ms]
  Mensaje de error:
   Assert.Equal Failure: Strings differ
           ↓ (pos 0)
Expected: "Sol"
Actual:   "Luna"
           ↑ (pos 0)
  Seguimiento de la pila:
     at Ors.Core.Tests.SaveSphereOfInfluenceTests.CargarPartidaConEsferaVieja_SubeAlAncestroQueLaContiene in …\SaveSphereOfInfluenceTests.cs:line 75
Con error! - Con error:     1, Superado:     1, Omitido:     0, Total:     2, Duración: 65 ms

# 2  SaveGame.cs:563  sin el guardia !ReferenceEquals(contenedor, body)
  Correctas! - Con error:     0, Superado:     2, Omitido:     0, Total:     2, Duración: 57 ms

# 2b SaveGame.cs:559  body.Parent ?? body  +:563 sin guardia
  Con error Ors.Core.Tests.SaveSphereOfInfluenceTests.CargarPartidaConEsferaVigente_ConservaElCuerpoYElEstado [55 ms]
  Mensaje de error:
   Assert.Equal Failure: Strings differ
           ↓ (pos 0)
Expected: "Luna"
Actual:   "Sol"
           ↑ (pos 0)
  Seguimiento de la pila:
     at Ors.Core.Tests.SaveSphereOfInfluenceTests.CargarPartidaConEsferaVigente_ConservaElCuerpoYElEstado in …\SaveSphereOfInfluenceTests.cs:line 106
Con error! - Con error:     1, Superado:     1, Omitido:     0, Total:     2, Duración: 57 ms

# 3a FlightSimulator.cs:1280-1281  sin el termino de posicion del cuerpo actual
  Con error Ors.Core.Tests.SaveSphereOfInfluenceTests.CargarPartidaConEsferaVieja_SubeAlAncestroQueLaContiene [1 ms]
  Mensaje de error:
   la nave se movio 20000000 m al cargar
  Seguimiento de la pila:
     at Ors.Core.Tests.SaveSphereOfInfluenceTests.CargarPartidaConEsferaVieja_SubeAlAncestroQueLaContiene in …\SaveSphereOfInfluenceTests.cs:line 82
Con error! - Con error:     1, Superado:     1, Omitido:     0, Total:     2, Duración: 65 ms

# 3b FlightSimulator.cs:1282-1283  sin el termino de velocidad del cuerpo actual
  Con error Ors.Core.Tests.SaveSphereOfInfluenceTests.CargarPartidaConEsferaVieja_SubeAlAncestroQueLaContiene [1 ms]
  Mensaje de error:
   la velocidad cambio en 2236,068 m/s
  Seguimiento de la pila:
     at Ors.Core.Tests.SaveSphereOfInfluenceTests.CargarPartidaConEsferaVieja_SubeAlAncestroQueLaContiene in …\SaveSphereOfInfluenceTests.cs:line 87
Con error! - Con error:     1, Superado:     1, Omitido:     0, Total:     2, Duración: 63 ms

# 4  SaveGame.cs:545  save.PositionX * 2.0
  Con error Ors.Core.Tests.SaveSphereOfInfluenceTests.CargarPartidaConEsferaVigente_ConservaElCuerpoYElEstado [55 ms]
  Mensaje de error:
   Assert.Equal Failure: Values are not within 6 decimal places
Expected: 146734,75972900001 (rounded from 146734,75972906608)
Actual:   293469,51945800002 (rounded from 293469,51945813216)
  Seguimiento de la pila:
     at Ors.Core.Tests.SaveSphereOfInfluenceTests.CargarPartidaConEsferaVigente_ConservaElCuerpoYElEstado in …\SaveSphereOfInfluenceTests.cs:line 107
  Con error Ors.Core.Tests.SaveSphereOfInfluenceTests.CargarPartidaConEsferaVieja_SubeAlAncestroQueLaContiene [1 ms]
  Mensaje de error:
   la nave se movio 264122,568 m al cargar
     at Ors.Core.Tests.SaveSphereOfInfluenceTests.CargarPartidaConEsferaVieja_SubeAlAncestroQueLaContiene in …\SaveSphereOfInfluenceTests.cs:line 82
Con error! - Con error:     2, Superado:     0, Omitido:     0, Total:     2, Duración: 58 ms

# 5  SaveGame.cs:545  save.PositionY * 2.0
  Con error Ors.Core.Tests.SaveSphereOfInfluenceTests.CargarPartidaConEsferaVigente_ConservaElCuerpoYElEstado [54 ms]
  Mensaje de error:
   Assert.Equal Failure: Values are not within 6 decimal places
Expected: 195646,34630500001 (rounded from 195646,34630542144)
Actual:   391292,69261099998 (rounded from 391292,69261084287)
  Seguimiento de la pila:
     at Ors.Core.Tests.SaveSphereOfInfluenceTests.CargarPartidaConEsferaVigente_ConservaElCuerpoYElEstado in …\SaveSphereOfInfluenceTests.cs:line 108
  Con error Ors.Core.Tests.SaveSphereOfInfluenceTests.CargarPartidaConEsferaVieja_SubeAlAncestroQueLaContiene [1 ms]
  Mensaje de error:
   la nave se movio 352163,423 m al cargar
     at Ors.Core.Tests.SaveSphereOfInfluenceTests.CargarPartidaConEsferaVieja_SubeAlAncestroQueLaContiene in …\SaveSphereOfInfluenceTests.cs:line 82
Con error! - Con error:     2, Superado:     0, Omitido:     0, Total:     2, Duración: 56 ms

# 6  SaveGame.cs:546  save.VelocityY * 2.0
  Con error Ors.Core.Tests.SaveSphereOfInfluenceTests.CargarPartidaConEsferaVigente_ConservaElCuerpoYElEstado [57 ms]
  Mensaje de error:
   Assert.Equal Failure: Values are not within 6 decimal places
Expected: 700 (rounded from 700)
Actual:   1400 (rounded from 1400)
  Seguimiento de la pila:
     at Ors.Core.Tests.SaveSphereOfInfluenceTests.CargarPartidaConEsferaVigente_ConservaElCuerpoYElEstado in …\SaveSphereOfInfluenceTests.cs:line 109
  Con error Ors.Core.Tests.SaveSphereOfInfluenceTests.CargarPartidaConEsferaVieja_SubeAlAncestroQueLaContiene [1 ms]
  Mensaje de error:
   la velocidad cambio en 700 m/s
     at Ors.Core.Tests.SaveSphereOfInfluenceTests.CargarPartidaConEsferaVieja_SubeAlAncestroQueLaContiene in …\SaveSphereOfInfluenceTests.cs:line 87
Con error! - Con error:     2, Superado:     0, Omitido:     0, Total:     2, Duración: 60 ms

# todas restauradas, recompiladas y corridas
dotnet test …~
  Correctas! - Con error:     0, Superado:     2, Omitido:     0, Total:     2, Duración: 83 ms

dotnet test … --list-tests  -> 694 pruebas
`

## `src/` idéntico

`text
src, 91 archivos fuente, SHA-256 agregado antes:   D68B9B4948CDFDDBBEEF34B610F9623470CB1274D851E0E1F56330AF54BDE490
src, 91 archivos fuente, SHA-256 agregado después: D68B9B4948CDFDDBBEEF34B610F9623470CB1274D851E0E1F56330AF54BDE490
`

El `dotnet build` deja tres `.cs` generados bajo `src/Ors.Core/obj/Debug/net8.0`
(`AssemblyAttributes`, `AssemblyInfo`, `GlobalUsings`); son salida de
compilación, no fuente, y quedan fuera del agregado. El agregado es SHA-256 de la
lista ordenada de `ruta + hash` de los 91 `.cs` fuente.

Un detalle que costó un falso verde: restaurar un archivo con `Copy-Item` le
devuelve la fecha del respaldo, y MSBuild lo da por compilado. Hay que tocar la
fecha antes de recompilar.

## Key Learnings

- La mutación equivalente enseña dónde está el diente real: el guardia
  `!ReferenceEquals` no lo ve ninguna prueba porque reanclar al mismo cuerpo
  recalcula el mismo estado; la regla «conserva el cuerpo» solo se prueba
  reanclando a otro cuerpo. Su fila se declara `no muerde`, no un veredicto
  propio: describe la mutación, no lo que la prueba acredita.
- Una comparación contra `Y = 0` es un `0 = 0` disfrazado de aserción: mientras el
  fixture ponga la nave sobre un eje, la mitad de la comparación de posición
  siempre está verde. El arreglo fue el fixture, no la aserción.
- Recompilar después de revertir no alcanza si la reversión conserva la fecha del
  archivo: MSBuild no recompila y el rojo que se lee es el del binario mutado.
