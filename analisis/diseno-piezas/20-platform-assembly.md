# 20. Apoyos por separado y suelta en conjunto

**Hipótesis.** Cada apoyo debe tocar lateralmente el montaje sin penetrarlo y poder retirarse. Dos confirmaciones válidas en momentos distintos tampoco prueban que ambas piezas estén abiertas en el instante de soltar.

| Banco | Control anterior | Resultado |
| --- | ---: | ---: |
| Adaptador inicial acepta la primera confirmación o evalúa sólo cajas válidas | 0/9 | Corregido: contacto y barrido de cada apoyo, rechazo de acuses ajenos y ambos apoyos obligatorios |
| Dos confirmaciones guardadas, pero un apoyo ya volvió a cerrarse | 11/12 | Corregido: ambas posiciones actuales han de estar abiertas en el mismo paso |
| Geometría, estados, fuzzing, colisión y vuelo, incluido montaje asimétrico | No aplica | 53/53, 0 omitidas |

Cada intento tiene identidad propia, incluso si se abre otra plataforma. Las confirmaciones de un intento cancelado no se reciclan. Un corte, invalidación del montaje, guardado en marcha o pérdida de condiciones se resuelve antes de soltar. El banco individua qué apoyo no pasa. La prueba asimétrica usa carreras distintas en las cajas de apoyo; no obliga a espejar carriles.

```sh
dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj --filter 'FullyQualifiedName~PlatformSupport|FullyQualifiedName~LaunchPad|FullyQualifiedName~PropertyCollision|FullyQualifiedName~FlightTests'
```

**Límite.** Banco del núcleo, no verificado en escenas. No desplaza una nave ni aplica fuerzas. Los apoyos se trasladan en línea recta, sin bisagra; el contacto geométrico no certifica resistencia ni una zona estructural. Al cablear Godot: leer posición de ambos apoyos en el mismo paso, invalidar si cambia el casco o el montaje, y coordinar una sola transición con el estado del simulador. Faltan comparar posición, velocidad, masa y combustible justo antes/después, y ensayar el corte con el usuario real en Windows. El arte viene después. No fusionar por este resultado solo.
