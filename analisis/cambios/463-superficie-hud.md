# 463 — superficie del cardán y recorrido único del HUD

Dos bloques para `PRUEBAS.md`, los dos del conteo de casos: la unidad agrega una
suite (`GimbalRulesSurfaceTests`) y no cambia ninguna salida de escena. La
telemetría sigue publicando las mismas líneas, así que las tablas de
`--hud-test`, `--mixed-test` y `--perf-test` no se tocan.

archivo: PRUEBAS.md
donde: línea 23, bloque «Total contado con el runner el 29/11/2026»
antes: Total: 916 casos en 114 suites
despues: Total: 966 casos en 121 suites
comando: dotnet test --list-tests | Select-String '^\s{4}Ors\.Core\.Tests\.'
nota: No aplicar sola. La tabla de «Suites existentes» (línea 80) y las dos menciones de la suma 860 (líneas 29 y 76) se regeneran con el comando de la sección, y ya estaban atrasadas antes de esta unidad: el runner daba 965 casos en 120 suites con la tabla en 916 y sin ninguna fila `Gimbal`. Las tres cifras quedan en 966 en la misma pasada.

archivo: PRUEBAS.md
donde: tabla «Suites existentes», en orden alfabético junto a `GimbalToggleTests`
antes: falta la fila
despues: | `GimbalRulesSurfaceTests` | 1 | Superficie del interruptor del cardán: `GimbalRules` no publica el recorrido de motores con cardán, así que el criterio de «motor con cardán» tiene un solo dueño y la presentación recibe la cuenta en `GimbalToggle.Parts`. |
comando: dotnet test --list-tests | Select-String '^\s{4}Ors\.Core\.Tests\.'
