# Línea base del diseño de piezas

Origen exacto: `360097dce289d88679de4680df778fe7e7b8f0a7`. Esta línea
base no incorpora ningún experimento ni cambia el producto, valores, planos o
guardados. Se contrastaron AGENTS.md, PRUEBAS.md, analisis/PROCEDENCIA.md y
el panel y las entradas pertinentes de TODO.md.

## Compilación y pruebas

| Entorno | Comando o evidencia | Resultado |
| --- | --- | --- |
| Linux aislado, SDK 9.0.321, destino .NET 8 | `dotnet build Ors.slnx -m:1 -v normal` | Verde; 0 avisos, 0 errores; MSBuild 20,56 s. Un primer intento paralelo terminó con código 1 sin diagnóstico; no se descartó del registro. |
| Mismo Linux, runtime 8.0.34 | `dotnet test --logger "trx;LogFileName=baseline.trx" --results-directory <dir> -m:1` | 1.522/1.631, 109 fallos, 0 omitidas. Duración del runner 4 s; real 7,207 s. 105 mensajes de error del grupo mutex/dispositivo; otros 4 incluyen rutas esperadas de Windows, `cmd.exe` ausente y diario no creado. No usar este entorno como aceptación integral de guardado. |
| Windows CI, mismo SHA | [Suite completa](https://github.com/asenbanskaliev/ORBITAL/actions/runs/47629464138/artifacts/15979401893) | TRX con 1.631/1.631, 0 fallos, 0 omitidas; intervalo TRX de 65,819 s. SHA-256 del ZIP `72ac02a63d36131ffc5e37a110eb60040bfad8c0aef9e6f6ee8669e5a5718e61`. |
| Windows CI, mismo SHA | [Juego y exportación](https://github.com/asenbanskaliev/ORBITAL/actions/runs/47629464143) | Verde. No sustituye una campaña visual o una medición comparativa de cada candidato. |

Las duraciones de Linux y Windows miden ámbitos distintos: no sirven para
comparar rendimiento. No verificado en escenas para este informe de línea
base. No se ejecutó el script PowerShell localmente: no hay `pwsh` disponible.

## Datos congelados

```text
dotnet run --project tools/DesignBaseline -- <dir>
```

- `catalog-baseline.csv`: 31 filas, masa seca, combustible, razón húmeda/seca,
  TWR de ficha (seca y llena), ISP, empuje por celda, masa llena y combustible
  por celda y tarifa de Carrera. Vacío donde no aplica. La tarifa no equivale
  a poder comprar una pieza cerrada por una mejora.
  SHA-256 `8eafa07e8278e3347ddd982ce6bc5997d3bc17706905939fb5bc2d215f0824c5`.
- `examples-baseline.csv`: las dos naves de `ExampleVessels`, en estado
  original y en una copia que recibe el mando de encendido del juego, sin
  avance de tiempo. Congela Δv estimado del modelo, TWR en Tierra, masa,
  centro de masa, inercia, número de piezas y validez. En reposo el juego
  informa Δv/TWR cero porque no hay motor activo. El control de mando no
  representa una trayectoria ni una misión.
  SHA-256 `a2c1487dd9dcf7b5880a498537122205d5490040971cffc46b810183bff2ef30`.

Los dos CSV salieron iguales en ejecuciones consecutivas; el segundo se
regenera desde la API y conserva la configuración inicial del catálogo. Los
CSV se guardan como evidencia privada hasta revisar procedencia de los datos
heredados. No se añade copia numérica del catálogo al repositorio.

## Regla de aceptación

Cada experimento registra hipótesis, rojo o control negativo, antes/después,
comandos, compatibilidad y auditor independiente. No fusionar por tener solo
el núcleo verde ni porque un piloto visual externo sea reproducible. El
límite de regresión del 2 % se comprueba en medición comparativa, no en la
duración de la suite. No se decide aquí la tubería, el guardado multiarchivo,
la licencia del proyecto ni una migración global del catálogo.
