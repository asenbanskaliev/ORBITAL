# B · Propiedades de masa, centro de masa e inercia

## Hipótesis medible

Una construcción sintética válida del editor tiene la misma masa, centro de
masa e inercia con tres órdenes de colocación. La masa y los momentos obtenidos
concuerdan con un cálculo independiente. El valor observado sale de `Vessel`;
el oráculo integra la geometría declarada desde sus bordes en `decimal` y
traslada el momento bruto al centro de masa una vez. No comparte `LocalCenter`
ni `CurrentMass` con el código probado. El núcleo sigue operando en `double`.

El generador produce columnas conectadas de placas sintéticas, con o sin
rotación, desplazamiento de rejilla y masa asimétrica; conserva un mando incluso
al reducir el contraejemplo. No se cargan cifras de vehículos externos. La
semilla fija es `123,457`; la tolerancia se declara en la prueba. El oráculo
decimal se usa solo en la prueba, no en la física jugable.

## Comandos y medida

Base de producto: `360097dce289d88679de4680df778fe7e7b8f0a7`.

```sh
dotnet build Ors.slnx -m:1
dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj --filter FullyQualifiedName~MassPropertyTests --logger "console;verbosity=detailed"
dotnet test --no-restore -m:1 --logger "trx;LogFileName=mass-full.trx"
git diff --exit-code -- src/
```

| Medida | Antes | Candidato |
| --- | ---: | ---: |
| Propiedad FsCheck con órdenes de inserción y oráculo de bordes | No había esta combinación | 1/1 xUnit, 200 muestras |
| Órdenes comparados por muestra | No medido en este banco | 3 (600 reconstrucciones) |
| Control rojo aislado | No aplica al banco nuevo | Retirar el sumando de traslación: 1/1 falla |
| Compilación local de la solución | Verde en la línea base | Verde: 0 avisos, 0 errores |
| Suite completa local (Debian) | 1522/1631, 109 fallos, 0 omitidas | 1523/1632, los mismos 109 nombres fallidos, 0 omitidas |
| Núcleo y datos en la diferencia Git | Base | Sin cambios |
| Rendimiento, puntuación global de mutación y escenas | Sin línea base de este banco | No verificados |

El control rojo se ejecutó antes de la corrida verde sobre la misma prueba, en
una copia aislada de `Vessel.cs` (sin incluirla en el cambio), sustituyendo
`inertia += own + m * distanceSqr;` por `inertia += own;`. FsCheck falló
tras 13 muestras, redujo el arreglo de `[63]` a `[0]` y obtuvo
`0.3333333333333333` en lugar de `0.46726190476190477` t·m². Repetición directa:
`11484347547169808908,5623896172495888039,7`. Al restaurar el archivo original,
la propiedad completó 200 muestras. Esto prueba que la propiedad nueva tiene
sensibilidad, no que la suite anterior ignorara necesariamente ese defecto.

La ejecución local negativa de suite completa no sustituye la puerta
Windows. Los fallos coinciden por nombre con la ejecución local de base;
el entorno tiene restricciones para mutex de persistencia y casos Windows.

## Licencia y alcance

`FsCheck.Xunit` 3.3.2 es BSD-3-Clause según el metadato del paquete y la
[licencia publicada para la etiqueta](https://github.com/fscheck/FsCheck/blob/3.3.2/License.txt).
La referencia está aislada en el proyecto no empaquetable de pruebas con
`PrivateAssets="all"`; no se incorpora al juego ni se copian binarios. La
integración sigue la [documentación de FsCheck](https://fscheck.github.io/FsCheck/RunningTests.html).

## Riesgos y decisión

No cubre configuraciones arbitrariamente anchas, masas dinámicas, naves reales,
migraciones o partidas guardadas. Se mantiene la cobertura previa
`PropertyInertiaTests` (integración numérica sobre muestras y escombros), que
este piloto no reemplaza. No verificado en escenas Godot. No fusionar sin
suite Windows exacta, comparación de naves de ejemplo y revisión cruzada
independiente; tampoco se acredita el límite de rendimiento del 2 %.
