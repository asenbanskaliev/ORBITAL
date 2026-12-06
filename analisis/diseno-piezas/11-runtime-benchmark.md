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

La tabla antes/después se llenará a partir del artefacto del SHA exacto. Los
intervalos de dispersión entre bloques, la carga variable del agente remoto y
el tamaño de muestra pueden impedir confirmar el margen del 2 %. Un verde de
CI exige una medición completa, no demuestra una mejora. Esto no es un banco
de FPS, guardado ni exportación; no verificado en escenas.
