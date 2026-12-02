# 603 — P1 nuevo de C18-bis: la inercia se acota por pieza y se suma sin cota

Unidad `ors-inercia-suma`, 01/12/2026. Cierra el hallazgo **P1** de
`analisis/C18BIS-VALIDACION.md` §6.1 y §7.1.

## Qué cambió

La cota del 597 (`PartCell.ErrorOf`) mide el producto `m · d²` de **una** pieza. La inercia que
se guarda es **la suma** de esos productos, y dos términos que pasan la puerta por separado la
desbordan juntos. La regla nueva es de **otra magnitud** y vive donde esa magnitud existe:

1. `src/Ors.Core/Parts/Vessel.cs:140` — `public const double MaxInertia = 1e307`, el tope de la
   magnitud compuesta. Nace de la representación: el vuelo divide el par por la inercia
   (`RigidBody2D.Step`), así que el invertido tiene que seguir siendo un `double` normal; el mayor
   divisor normal es `1 / 2,2250738585072014e-308 = 4,49e307` y `1e307` es la mayor potencia de
   diez por debajo, con `1e-307` todavía normal y ocho órdenes de margen bajo `1,7976931348623157e308`.
   Una nave real queda en `1,48e4` t·m² (medición de abajo), veintitrés órdenes por debajo.
2. `src/Ors.Core/Parts/Vessel.cs:157` — `InertiaError`, el motivo: no finita, o por encima del
   tope. El cálculo **no se recorta**: un desbordamiento sigue siendo infinito para que la puerta y
   la campaña de fuzzing lo vean.
3. `src/Ors.Core/Persistence/SaveGame.cs:1202` y `src/Ors.Core/Persistence/VesselDesignStore.cs:179`
   — las dos puertas consultan `InertiaError` sobre el valor que `RecalculateMassProperties`
   acaba de dejar. Se tocó Persistence porque la suma recién existe con la nave armada: es el único
   punto donde se puede rechazar el archivo.
4. `src/Ors.Core/Parts/Vessel.cs:570` — el comentario de `RecalculateMassProperties` deja escrito
   por qué la cota por pieza no alcanza a la suma y dónde se aplica el tope.

La cota por pieza del 597 queda **intacta**: `PartCell.ErrorOf` no se tocó. El borde de esa regla
(una celda de `1e150` con masa de catálogo, inercia `~1e300`) se sigue leyendo, y hay prueba nueva
que lo fija.

## Evidencia

Rojo, sonda del auditor sobre el árbol sin el arreglo (`inercia=Infinity`, aceptada y re-guardada):

`text
603 sonda partida: ACEPTADA  masa=2E+08 inercia=Infinity inercia finita=False reguardada=1114 bytes
603 sonda plano: ACEPTADO  masa=2E+08 inercia=Infinity inercia finita=False
`

Rojo de las pruebas nuevas (`UnaInerciaSumadaQueDesborda_SeRechaza`, partida y plano):

`text
Assert.Throws Failure: No exception was thrown
Expected: typeof(Ors.Core.Persistence.SaveGameException)
Expected: typeof(Ors.Core.Persistence.DesignException)
Con error! - Con error:     2, Superado:     1, Omitido:     0, Total:     3, Duración: 128 ms - Ors.Core.Tests.dll (net8.0)
`

Verde, la misma sonda sobre el árbol arreglado:

`text
603 sonda partida: RECHAZADA  SaveGameException: La partida queda con una inercia que no es un numero finito: la suma de los terminos de ejes paralelos desborda.
603 sonda plano: RECHAZADO  DesignException: El disenio queda con una inercia que no es un numero finito: la suma de los terminos de ejes paralelos desborda.
`

Verde, focalizadas (las cuatro nuevas más las del 597 y las dos campañas):

`text
Correctas! - Con error:     0, Superado:    21, Omitido:     0, Total:    21, Duración: 356 ms - Ors.Core.Tests.dll (net8.0)
`

Suite completa:

`text
Correctas! - Con error:     0, Superado:  1156, Omitido:     0, Total:  1156, Duración: 2 s - Ors.Core.Tests.dll (net8.0)
`

Escenas:

`text
  readme: 28 verificaciones sin ventana, coincide con las escenas
[verde] verificacion COMPLETA en verde: build, suite y 28 verificaciones de escena.
`

Ensamblado de la escena:

`text
Test-Path game\.godot\mono\temp\bin\Debug\Ors.Game.dll -> True   (628736 bytes, 01/12/2026 19:06:35)
`

## Mutación

| mutación | rojo observado |
|---|---|
| las dos puertas dejan de consultar `InertiaError` (`if (inertiaError.Length > 0 && false)`) | 3 en rojo, los tres con `Assert.Throws Failure: No exception was thrown`: `FuzzSaveGameTests.UnaInerciaSumadaQueDesborda_SeRechaza`, `FuzzSaveGameTests.UnaInerciaFinitaSobreElTope_SeRechaza` y `FuzzVesselDesignTests.UnaInerciaSumadaQueDesborda_SeRechaza`; `Con error: 3, Superado: 0, Omitido: 0, Total: 3` |

Restituido con `dotnet build tests/Ors.Core.Tests/Ors.Core.Tests.csproj -t:Rebuild`
(`Compilación correcta. 0 Errores`) y las ocho pruebas del frente, verdes.

## Rendimiento

`Vessel` no agrega recorrido: el tope se mira una vez por carga sobre el valor que la suma ya
produjo, no por pieza. Medido con una sonda de scratch fuera del worktree
(`%TEMP%\opencode\ors603-probe`, `ProjectReference` absoluto), 2000 lecturas de un plano de 30
piezas reales (`3429` bytes, inercia `14823,3` t·m²):

| árbol | ms por lectura (5 corridas, mediana) |
|---|---:|
| antes del cambio | `0,1550` (una corrida) |
| con la cota | `0,1569 / 0,1976 / 0,1621 / 0,1721 / 0,1584` → mediana `0,1621` |
| con `InertiaError` neutralizado (`return string.Empty`) | `0,2141 / 0,2867 / 0,1751 / 0,1757 / 0,1768` → mediana `0,1768` |

La diferencia entre las dos últimas filas va en contra de la cota y es ruido de la máquina
(±`0,02 ms` entre corridas): el arranque de 30 piezas no la nota.

## Fragmentos de cifras para la pasada única del padre

La unidad suma **4 casos**: `FuzzSaveGameTests` (`UnaInerciaSumadaQueDesborda_SeRechaza`,
`UnaInerciaFinitaSobreElTope_SeRechaza`, `UnaCeldaEnElTopeDeLaReglaDel597_SeSigueLeyendo`) y
`FuzzVesselDesignTests` (`UnaInerciaSumadaQueDesborda_SeRechaza`). Totales `1152 -> 1156`; suites
`149 -> 149`. **Orden de aplicación**: después de los del 597 (`analisis/cambios/597-celda.md`),
que llevan `1148` a `1152`. Este fragmento parte de `1152`.

`text
archivo: PRUEBAS.md
donde: todas las apariciones de la cifra que el 597 deja en 1152 (:23,:30,:34,:614,:671)
antes: 1152
despues: 1156
comando: dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj --list-tests
`

`text
archivo: PRUEBAS.md
donde: línea literal del runner (hoy:30)
antes: Correctas! - Con error: 0, Superado: 1152, Omitido: 0, Total: 1152
despues: Correctas! - Con error: 0, Superado: 1156, Omitido: 0, Total: 1156
comando: dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj
`

`text
archivo: PRUEBAS.md
donde: tabla de suites, fila `FuzzSaveGameTests` (columna «Casos», hoy:152)
antes: | `FuzzSaveGameTests` | 12 |
despues: | `FuzzSaveGameTests` | 15 |  (más, al final de la celda: «El ítem 603 sumó la cota de la inercia compuesta: dos piezas que pasan la cota de la celda por separado ya no dejan la suma en infinito, y una celda de `1e150` con masa de catálogo se sigue leyendo.»)
comando: dotnet test --list-tests
`

`text
archivo: PRUEBAS.md
donde: tabla de suites, fila `FuzzVesselDesignTests` (columna «Casos», hoy:153)
antes: | `FuzzVesselDesignTests` | 6 |
despues: | `FuzzVesselDesignTests` | 7 |  (más: «El ítem 603 sumó el mismo tope de la inercia compuesta que la partida.»)
comando: dotnet test --list-tests
`

`text
archivo: ESTADO.md
donde: fila «Casos de prueba» de la tabla «Cifras al día» (hoy:37)
antes: | Casos de prueba | 1152 | `dotnet test --list-tests` |
despues: | Casos de prueba | 1156 | `dotnet test --list-tests` |
comando: dotnet test --list-tests
`

`text
archivo: ESTADO.md
donde: fila «Resultado de la suite» (hoy:39)
antes: | Resultado de la suite | 1152 superadas, **0 omitidas**, 0 errores, 1152 en total | `dotnet test`: `Con error: 0, Superado: 1152, Omitido: 0, Total: 1152` |
despues: | Resultado de la suite | 1156 superadas, **0 omitidas**, 0 errores, 1156 en total | `dotnet test`: `Con error: 0, Superado: 1156, Omitido: 0, Total: 1156` |
comando: dotnet test
`

`text
archivo: ESTADO.md
donde: fila «Suites con auditoría por mutación» (hoy:44)
antes: **452 de 1152** pruebas auditadas, 39,2 %
despues: **452 de 1156** pruebas auditadas, 39,1 %; las 4 nuevas no tienen fila de mutación todavía
comando: pwsh -File tools/cobertura-mutacion.ps1
`

`text
archivo: README.md
donde: párrafo «Con prueba ejecutable» (hoy:115-117)
antes: (`dotnet test`, 1152 casos
despues: (`dotnet test`, 1156 casos
comando: dotnet test --list-tests
`

`text
archivo: PLAN.md
donde: cifras de control (hoy:50-56 y:447)
antes: 1152 casos en 149 suites
despues: 1156 casos en 149 suites
comando: dotnet test --list-tests
`

`text
archivo: ARQUITECTURA.md
donde: tabla de cifras, fila «Casos de prueba» (hoy:299)
antes: | Casos de prueba | 1152 casos en 149 suites |
despues: | Casos de prueba | 1156 casos en 149 suites |
comando: dotnet test --list-tests
`

`analisis/AUDITORIAS-POR-MUTACION.md` no se transcribe a mano: se regenera con
`pwsh tools/cobertura-mutacion.ps1 -Actualizar`.
