# Comparación de .NET 8 y .NET 11 en Windows

## Hipótesis y protocolo

Comparar la duración y asignación del catálogo JSON en memoria, recálculo de
masa y paso público del simulador de juego; mismos escenarios de #462, pero
cronómetro y cuotas fijas en lugar de su calibración automática. Las cifras
solo se comparan dentro de este banco. Un agente Windows compila ambos TFM con
el mismo SDK 11.0.100 y ejecuta procesos separados en orden 8, 11, 11, 8.
Ocho lotes de calentamiento por operación y 24 medidos en cada proceso,
con 1.024 lecturas, 200.000 recálculos y 16.384 pasos por lote, respectivamente.
Las comprobaciones de modo, reloj y orden del catálogo se hacen al margen de
la medición. Datos de runtime, cuotas, agente y muestras quedan como artefacto.

## Reproducción

`dotnet build tools/RuntimeBenchmarks -c Release` compila el control de manera
local. Además se puede lanzar el binario con argumento `8`; pasarlo como
`11` debe rechazarse si el host efectivo es .NET 8. El workflow crea dos copias
del proyecto para elegir el TFM, sin alterar los archivos de producción del
repositorio. El segundo destino se ejecuta con el argumento `11`. No se
añaden dependencias externas al núcleo, juego o banco.

## Decisión pendiente

Los
intervalos de dispersión entre bloques, la carga variable del agente remoto y
el tamaño de muestra pueden impedir confirmar el margen del 2 %. Un verde de
CI exige una medición completa, no demuestra una mejora. Esto no es un banco
de FPS, guardado ni exportación; no verificado en escenas.

## Ejecución inicial validada

[Windows 47633396274](https://github.com/asenbanskaliev/ORBITAL/actions/runs/47633396274), SHA
`7da23f8e10ec5fe2787f1c92627082717d0024b5`. Se verificó el SHA-256 del
[artefacto 15981200693](https://github.com/asenbanskaliev/ORBITAL/actions/runs/47633396274/artifacts/15981200693):
`cc5643126e38828637d4e8f32437805e347d7232184cc3b31c1e8e6aeb7f077f`.
El propio proceso confirmó .NET 8.0.34 y .NET 11.0.0 con sus TFM correctos y
72 muestras por bloque.

| Operación | .NET 8 | .NET 11 | Diferencia descriptiva | Asignación media |
|---|---:|---:|---:|---|
| Carga del catálogo en memoria | 66,76 µs | 56,16 µs | −15,9 % | 22.641,33 → 22.640 B |
| Recálculo de masa | 75,36 ns | 75,69 ns | +0,44 % | 0 → 0 B detectados |
| Subpaso del juego | 1,177 µs | 0,682 µs | −42,0 % | 488 → 288 B |

Las columnas de tiempo son el promedio de las dos medianas de bloque por
runtime, no una comparación de FPS. El recálculo de masa cambia de signo entre
los pares (+1,15 % y −0,27 %); además su p95 es sensible al bloque. No se
acredita un límite de regresión del 2 % con una sola campaña y un solo agente.
Se mantiene **sin fusionar**. El siguiente paso independiente es repetir en
Windows y comparar las escenas o binarios de interés, sin mezclar resultados
por agente ni reescribir los históricos.
