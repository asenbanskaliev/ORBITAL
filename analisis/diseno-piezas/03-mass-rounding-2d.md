# B — Pesos decimales y ensamblajes bidimensionales

## Hipótesis

La propiedad inicial de B ensambla una columna de masas diádicas. Puede pasar incluso si la aplicación redondea la masa de cada placa a tres decimales. Una geometría ramificada y masas sintéticas no diádicas detectan ese defecto sin cambiar producción, catálogo, dependencias, naves de ejemplo ni guardados.

El generador produce siempre un mando y dos ramas contiguas asimétricas. Expande el conjunto con hasta 16 filas de espina y brazo; alterna dimensiones rotadas y brazos a ambos lados según los datos. Prueba cuatro órdenes, incluidos los dos órdenes por masa, y valida cada montaje. La semilla `907,1259` ejecuta 200 muestras. El oráculo acumula centros y masas en decimal y calcula el término de traslación de inercia mediante diferencias por pares, sin tomar valores de la implementación. La tolerancia son 512 épsilon de doble precisión escalados según el observable; para el centro, 280 m acota las coordenadas generadas y evita un umbral ilusorio cerca de cero.

## Evidencia local, Linux

Base exacta de B: `f692631e492ebd8554294fbfb8fe6b689c92b874`. SDK 9.0.321, ejecución de las pruebas en .NET 8.0.34.

| Control | Antes (propiedad previa) | Después |
|---|---|---|
| Código original | 200 muestras pasan | 200 muestras previas y 200 nuevas pasan |
| Redondear ambas lecturas de masa a tres decimales en el recálculo | Pasa | Falla nueva propiedad tras 13 muestras y 8 reducciones; COM X 2,03968253968254 frente a 2,040880503144654 |
| Quitar la distancia horizontal del término de traslación | No medido en esta ejecución | Falla el nuevo caso mínimo; inercia 2,7125000000000004 frente a 0,24166666666666667 |

Ambas mutaciones temporales se ejecutaron por separado y se restauraron antes del verde final. El caso minimizado del redondeo es `([|32uy|], 0s, 0s)`; FsCheck devuelve replay directo `8777321894819770755,12091806390481318545,7`. El resultado es una mejora de detección medida, no un porcentaje global de mutación ni un benchmark.

```sh
dotnet test tests/Ors.Core.Tests --filter 'FullyQualifiedName~MassRounding2DTests|FullyQualifiedName~MassPropertyTests' --logger 'console;verbosity=detailed'
git diff --exit-code f692631e -- src/Ors.Core game
```

## Decisión y riesgos

Candidato aislado, no fusionar hasta completar Windows y auditoría independiente del SHA final, verificar el presupuesto global de rendimiento y la puntuación de mutación, y cerrar la compatibilidad solicitada. No verificado en escenas en esta ejecución.
