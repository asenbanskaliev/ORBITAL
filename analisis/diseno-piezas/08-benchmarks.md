# H · Banco de microbenchmarks de diseño

## Hipótesis

Conviene separar tres costes del núcleo en escenarios reproducibles antes de
evaluar cambios de catálogo o runtime: parsear y validar las 31 fichas en una
cadena ya preparada, recalcular propiedades de masa de una nave de ejemplo, y
avanzar un subpaso de física en el simulador del juego. El piloto instrumenta
la línea base `360097dce289d88679de4680df778fe7e7b8f0a7`: no cambia el
núcleo ni pretende que el juego sea más rápido por añadir un banco.

## Reproducción

```sh
dotnet build -c Release tools/DesignBenchmarks -m:1
dotnet run --no-build -c Release --project tools/DesignBenchmarks -- --check-fixtures
dotnet run --no-build -c Release --project tools/DesignBenchmarks -- --filter "*" --job short --artifacts ./bench-results
```

En el entorno Linux aislado, la primera compilación generada por
BenchmarkDotNet con el SDK 9 terminó sin diagnóstico y no produjo medidas. Se
repitió con `--cli /tmp/orb-design-serial-dotnet`, envoltorio externo que
añade `-m:1` solo a `dotnet build`; no cambia las operaciones medidas:

```sh
#!/bin/sh
if [ "$1" = "build" ]; then
  shift
  exec dotnet build "$@" -m:1
fi
exec dotnet "$@"
```

También se usó `--inProcess` para diagnosticar el arranque en el primer
prototipo; sus datos no se comparan con el proceso separado. En una copia
aislada, exigir deliberadamente 12 piezas en lugar de las 13 de la nave
provocó un fallo explícito del control. El ejecutable devuelve código 1 si
se solicitan mediciones y BenchmarkDotNet no devuelve resultados completos,
aunque el proceso generado de esa herramienta no termine con error visible.

## Qué mide cada fila

- **Catálogo:** `PartLibraryLoader.FromJson` sobre el catálogo completo preparado
  en memoria, resultado validado contra `PartCatalog.All`. No es tiempo
  de arranque, lectura de disco ni solo acceso al catálogo estático.
- **Nave:** `RecalculateMassProperties` ejecutado sobre la misma nave de
  servicio de 13 piezas, sin incluir creación, copia ni pintado.
- **Subpaso:** `AdvancePhysics(FlightSimulator.MaxPhysicsStep)` en modo Physics.
  Esa llamada incluye el coste que envuelve a `StepOnce`; no es una sonda de
  la función privada aislada. El banco divide cada lote por sus 16.384 pasos
  y recrea el vuelo fuera del cronómetro antes de cada iteración. El control
  verifica tiempo simulado, modo y permanencia en el mismo cuerpo virtual.

## Antes / después

| Métrica | Antes: línea base sin instrumento | Con el banco, mismo núcleo | Decisión |
| --- | --- | --- | --- |
| Carga del catálogo JSON | No medida por este protocolo | 64,767 µs; 22.644 B por carga | Referencia inicial |
| Recálculo de masa | No medido por este protocolo | 77,48 ns; sin asignación administrada medida | Referencia inicial |
| Subpaso público de física | No medido por este protocolo | 3,418 µs; 488 B por subpaso | Referencia inicial |

Entorno: Linux Debian 13, SDK 9.0.321, runtime .NET 8.0.34, Release, proceso
separado con BenchmarkDotNet 0.15.8 y diagnóstico de asignación administrada.
El informe recoge tres iteraciones y un proceso por caso; tardó 21,7 s
con compilación. BenchmarkDotNet advierte en el subpaso una iteración mínima
de 24,546 ms. Margen del intervalo del 99,9 % en carga, masa y subpaso: 50,165
µs, 12,47 ns y 39,186 µs respectivamente. La dispersión es real: ninguna de
las tres cifras sirve para decidir diferencias del 2 %.

El informe no mide picos de memoria del proceso, FPS, tiempo de fotograma,
Windows ni escenas. **No verificado en escenas.** Los intervalos de
`ShortRun` no acreditan por sí solos el límite de regresión del 2 %. Para
comparar candidatos, copiar el mismo banco a cada rama, repetir con la misma
máquina, runtime y configuración (varios procesos y más iteraciones), medir
ruido y conservar ambos CSV. No hay umbral de fusión en este piloto.

BenchmarkDotNet está fijado a 0.15.8 en el proyecto de herramientas
([paquete y licencia MIT](https://www.nuget.org/packages/BenchmarkDotNet/0.15.8),
[licencia en origen](https://github.com/dotnet/BenchmarkDotNet/blob/master/LICENSE.md)).
No se añadió a `Ors.slnx`, Ors.Core u Ors.Game y no viaja con el juego. No se
publica una segunda copia del catálogo legado. Se conserva intacto
`--perf-test`, con su digest independiente.
