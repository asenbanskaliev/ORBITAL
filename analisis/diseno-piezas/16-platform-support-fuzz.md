# 16. Fuzzing de secuencias de la plataforma

**Hipótesis.** Enumerar estados y entradas de un paso no comprueba que las órdenes produzcan una sola acción durante una secuencia. Medir eventos de borde a lo largo de intentos completos, sin Godot ni dependencias nuevas. Base de juego `e157fadc10e9a0eb651bcbccc9b20c3cb8dcba0c`; la secuencia pura se mantiene sin conectar a escenas ni cambiar partidas.

| Comprobación | Antes | Con campaña |
| --- | ---: | ---: |
| Casos específicos de la secuencia | 13 | 17 |
| Trazas generadas de varios pasos | 0 | 4096 |
| Pasos generados | 0 | 393216 |
| Mutación temporal: duplicar evento de encendido con orden repetida mientras ya está solicitado | 13/13 pasan, no detectada | Detectada: 4/4 semillas fallan |

Resultado tras retirar la mutación: **61/61, cero omitidas**, contando los casos existentes de suites Fuzz más las pruebas de secuencia. Salida de la campaña limpia:

| Semilla | Trazas | Pasos | Sueltas | Abortos | Pasos tras soltar | Peticiones repetidas |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 22103 | 1024 | 98304 | 801 | 7616 | 43122 | 21559 |
| 31907 | 1024 | 98304 | 802 | 7788 | 42236 | 21541 |
| 47421 | 1024 | 98304 | 796 | 7840 | 42137 | 21593 |
| 60181 | 1024 | 98304 | 805 | 8129 | 40661 | 21224 |

**Oráculo y reproducción.** El saldo de eventos admite como máximo un intento activo; no puede haber suelta sin apertura anterior, ni acciones después de soltar. Se mezclan rachas estables y bloqueos, cortes, comandos repetidos y cambios de tiempo. xUnit imprime semilla, índice de traza, paso y lectura en el primer fallo. Control rojo observado con semilla 47421, traza 0, paso 2, por un evento de encendido duplicado. La mutación no está en esta rama.

```sh
dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj --filter 'FullyQualifiedName~Fuzz|FullyQualifiedName~PlatformSupportSequence' --logger 'console;verbosity=detailed'
```

**Límite y decisión.** Útil como corte de pruebas. No verificado en escenas; no demuestra colisión real, continuidad de pose/velocidad ni consumo en una partida. El adaptador aún debe probar que un aviso de apertura completada de un intento cancelado no se aplica al siguiente. Mantener separado de la corrección del arranque; no fusionar por este resultado solo.
