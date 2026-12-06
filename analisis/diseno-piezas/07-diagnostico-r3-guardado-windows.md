# Diagnóstico R3: guardado concurrente en Windows

**Conclusión:** el cambio a hilos dedicados no resuelve la repetibilidad al 2 %. No se modifica la prueba oficial ni se reabren A/B. No se toca `main`.

## Hipótesis y protocolo

En el [control A/A](https://github.com/asenbanskaliev/ORBITAL/actions/runs/47641653213), R3 duró de 23,484 a 69,578 s y representó entre el 79,49 % y el 94,73 % del tiempo total en las 12 corridas medidas. La correlación descriptiva entre su duración y la de la suite fue 0,9913; no identifica la causa.

En una [rama solo diagnóstica](https://github.com/asenbanskaliev/ORBITAL/commit/458e67b3de952389d667e5c6211faa885545bc4e) basada en `360097d`, se cronometró cada escritor antes de encolarlo, al empezar, al cruzar la barrera y al terminar `PlayerFile.Write`. Se mantienen la barrera, ambas escrituras, las 20 rondas y las aserciones originales. Se comparó `Task.Run` con hilos dedicados, primero una corrida focal por modo y luego cuatro suites con orden ABBA. No se toca el código de producción.

[Windows 47642953463](https://github.com/asenbanskaliev/ORBITAL/actions/runs/47642953463), trabajo 146061278668. Artefacto 15984957767 verificado por SHA-256 `667bf82853191fbbc5be4129d49cfdf3f89a28692b1fce181e4e60d3de1aae2b`: seis TRX con los totales esperados, cero fallos, cero omitidas y 40 muestras de escritor distintas por corrida.

```powershell
dotnet build tests/Ors.Core.Tests/Ors.Core.Tests.csproj -c Release --nologo
$env:ORS_R3_DIAGNOSTIC_WORKERS = "pool" # repetir con "dedicated"
$env:ORS_R3_DIAGNOSTIC_CSV = Join-Path (Get-Location) "r3.csv"
dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj -c Release --no-build --no-restore --nologo --logger trx
```

| Corrida | Casos | Suite pared (s) | R3 (s) | Máx. cola (ms) | Máx. barrera (ms) | Mediana escritura+cerrojos (ms) | Máx. escritura+cerrojos (ms) |
|---|---:|---:|---:|---:|---:|---:|---:|
| Focal, pool | 1 | 34,107 | 29,034 | 0,250 | 0,427 | 1081,070 | 1502,486 |
| Focal, dedicado | 1 | 31,101 | 29,323 | 0,532 | 0,994 | 1044,803 | 1517,307 |
| Completa, pool 1 | 1.631 | 37,725 | 28,179 | 79,364 | 79,031 | 1013,686 | 1406,535 |
| Completa, dedicado 1 | 1.631 | 38,771 | 36,280 | 6,157 | 5,461 | 1312,834 | 7170,515 |
| Completa, dedicado 2 | 1.631 | 38,446 | 35,207 | 0,515 | 4,228 | 1321,193 | 6946,618 |
| Completa, pool 2 | 1.631 | 38,836 | 33,906 | 494,140 | 479,467 | 1312,154 | 3752,485 |

**Interpretación:** en la suite completa, los hilos dedicados reducen los máximos observados de cola y barrera pero no la duración de R3. La llamada de guardado incluye espera de cerrojos, escritura y forzado a disco; esta medición no descompone esos elementos, ni permite sumar las esperas de dos escritores que se superponen. Muestra acotada de una VM: no atribuir los picos a un cambio concreto de almacenamiento o implementación.

**Siguiente comprobación:** control A/A de la suite intacta en un Windows dedicado con volumen local estable y sin carga concurrente; solo si resuelve el margen del 2 %, repetir A/B. No usar el experimento de hilos como sustituto de la comprobación acordada.
