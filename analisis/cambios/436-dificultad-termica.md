# Unidad 436 — dificultad térmica cableada

Fragmentos para aplicar en una sola pasada al cerrar la tanda. Las cifras nuevas
salen de `dotnet test` (`Superado`/`Total`) y de `dotnet test --list-tests`:
**892 casos en 113 suites** (antes del ítem, 887 en 112).

`text
archivo: README.md
donde: sección "Qué está verificado y qué no", línea 109
antes: **Con prueba ejecutable** (`dotnet test`, 886 casos —`dotnet test --list-tests`
despues: **Con prueba ejecutable** (`dotnet test`, 892 casos —`dotnet test --list-tests`
comando: dotnet test
`

`text
archivo: PRUEBAS.md
donde: bloque "Total contado con el runner el 29/11/2026", línea 23
antes: Total: 886 casos en 112 suites
despues: Total: 892 casos en 113 suites
comando: dotnet test --list-tests
`

`text
archivo: PRUEBAS.md
donde: tabla "Suites existentes", después de la fila `DifficultyTests` (línea 111)
antes: falta la fila
despues: | `DifficultyHeatTests` | 5 | Dificultad térmica cableada: dos dificultades calientan en la proporción del preset en el mismo régimen (Difícil ×0,8 de Normal), el ajuste del jugador se multiplica con el preset, en Normal el ajuste del jugador llega solo, un nivel fuera del enum cae en Normal y el multiplicador derivado no agrega un campo a `ajustes.json`. |
comando: dotnet test --list-tests; dotnet test
`

`text
archivo: PRUEBAS.md
donde: tabla "Fuentes de verdad", fila "Casos y suites", línea 539
antes: | Casos y suites | 886 casos en 112 suites |
despues: | Casos y suites | 892 casos en 113 suites |
comando: dotnet test --list-tests (el resto de la fila no cambia)
`

## Decisión pendiente: el MANUAL nombra la magnitud como umbral, no como calor

`docs/MANUAL.md:629` llama a la fila «Umbral de velocidad de calentamiento» y
`src/Ors.Core/Career/DifficultyPreset.cs:58-63` define el campo como
multiplicador de esa velocidad (mayor que 1 tolera más calor). Este cableado, en
cambio, aplica el valor como **multiplicador directo del calor**, que es lo que
dice la etiqueta del selector (`Localization.cs:297`, «calor de reingreso ×1.5») y
lo que propone
0,8× el de Normal»). Es la lectura que hace verdadera la línea que el jugador lee.

Consecuencia medida: Fácil (1,5) calienta 1,5× Normal y Difícil (0,8) calienta
0,8×. La dirección del preset queda invertida contra su comentario
(`DifficultyPreset.cs:311-312`, «tolera más calor»). Hay dos cierres posibles y
los dos tocan superficies que esta unidad no podía editar:

- **Opción A (mantener este cableado):** corregir `docs/MANUAL.md:629-635` (la
  fila pasa a «Calor de reingreso» y Difícil «calienta menos»), el comentario de
  `DifficultyPreset.cs:58-63` y los valores de Fácil/Difícil (`:313` y `:352`),
  intercambiándolos para que Fácil sea el que calienta menos.
- **Opción B (semántica del MANUAL):** dejar `EffectiveHeatMultiplier` solo con
  el ajuste del jugador y alimentar `ThermalModel.Equilibrium` por
  `el multiplicador de velocidad minima` en `FlightSimulator.cs:555` con el multiplicador
  del preset; entonces cambia la etiqueta del selector
  (`Localization.cs:297`, «calor de reingreso» → «umbral de calentamiento») y la
  prueba de dos dificultades mide el corrimiento del techo, no una proporción
  directa.
