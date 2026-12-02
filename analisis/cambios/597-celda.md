# 597 — H2 de C18: la celda finita que desborda la inercia

Unidad `ors-h2-celda`, 01/12/2026. Cierra el hallazgo **H2 (P1)** de
`analisis/C18-VALIDACION.md` §5.

## Qué cambió

`PartCell.ErrorOf` dejó de mirar sólo la finitud de la celda. Ahora mira el resultado que
la celda produce en `Vessel.RecalculateMassProperties` (`m * d^2`, teorema de ejes
paralelos):

1. la coordenada tiene que ser finita (regla del 584, sin cambios);
2. la coordenada no puede pasar de `PartCell.MaxCoordinate = 1e150`, que es el mayor
   orden de diez cuyo cuadrado (1e300) sigue siendo representable: `double.MaxValue` es
   1,7976931348623157e308 y su raíz cuadrada, 1,3407807929942596e154, es el borde real
   por eje;
3. el producto de ese cuadrado por la **masa de la pieza** tiene que ser finito.

La masa que entra en la regla es la de la pieza ya cargada (`PartInstance.CurrentMass`):
en la partida incluye el combustible del archivo y en el plano las capacidades del
catálogo, que es exactamente el factor que la inercia multiplica. Por eso las dos puertas
comprueban la celda después de `AddPart` y no antes: antes no existe la masa real.

## Evidencia

Rojo, antes del arreglo (dos campañas y dos casos reducidos):

`text
celda-finita-enorme: 1 problema(s); muestra: celda-finita-enorme: la nave quedó con inercia ∞
celda-finita-enorme: 1 problema(s); muestra: celda-finita-enorme: la inercia cargada no es finita (∞)
Assert.Throws Failure: No exception was thrown
`

Verde, después:

`text
linea final: Correctas! - Con error:     0, Superado:  1152, Omitido:     0, Total:  1152, Duración: 2 s - Ors.Core.Tests.dll (net8.0)
[verde] verificacion COMPLETA en verde: build, suite y 28 verificaciones de escena.
`

## Mutación

| mutación | rojo observado |
|---|---|
| `PartCell.ErrorOf` vuelve a comprobar sólo finitud (cota y producto quitados) | 4 en rojo: `CampanaDePartidas_DejaEstadoFinito` y `CampanaDeDisenos_DeLaNaveFinita` con `inercia ∞`, más los dos casos reducidos `UnaCeldaFinitaEnorme_SeRechaza` con `No exception was thrown` |

Restituido con `dotnet build tests/Ors.Core.Tests/Ors.Core.Tests.csproj -t:Rebuild`
(`Compilación correcta. 0 Errores`). No hay cambios de física: la inercia de toda nave que
hoy se puede construir no se toca, porque su celda está a millones de órdenes de la cota.

## Fragmentos de cifras para la pasada única del padre

La unidad suma **4 casos** (`FuzzSaveGameTests`: `UnaCeldaFinitaEnorme_SeRechaza`,
`UnaCeldaLejanaPeroUsable_SeSigueLeyendo`; `FuzzVesselDesignTests`:
`UnaCeldaFinitaEnorme_SeRechaza`, `UnPlanoConPiezasSeparadas_SeSigueLeyendo`) y **ninguna
suite**. Los totales pasan de `1148` a `1152`; las suites siguen en `149`.

**Orden de aplicación**: estos fragmentos van **después** de los del 596
(`analisis/cambios/596-c18-validacion.md`), que llevan `1145/148` a `1148/149`. Este
fragmento parte de `1148` y no de `1145`.

`text
archivo: PRUEBAS.md
donde: todas las apariciones de la cifra que el 596 deja en 1148
antes: 1148
despues: 1152
comando: dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj --list-tests
`

`text
archivo: PRUEBAS.md
donde: línea literal del runner (hoy:30)
antes: Correctas! - Con error:     0, Superado:  1148, Omitido:     0, Total:  1148
despues: Correctas! - Con error:     0, Superado:  1152, Omitido:     0, Total:  1152
comando: dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj
`

`text
archivo: PRUEBAS.md
donde: tabla de suites, filas `FuzzSaveGameTests` y `FuzzVesselDesignTests` (columna «Casos»)
antes: las dos filas suman los casos del 583 más los de C15
despues: suman dos casos más cada una; la suma de la columna tiene que cerrar en 1152
comando: dotnet test --list-tests
`

`text
archivo: ESTADO.md
donde: fila «Casos de prueba» de la tabla «Cifras al día» (hoy:37)
antes: | Casos de prueba | 1148 | `dotnet test --list-tests` |
despues: | Casos de prueba | 1152 | `dotnet test --list-tests` |
comando: dotnet test --list-tests
`

`text
archivo: ESTADO.md
donde: fila «Resultado de la suite» (hoy:39)
antes: | Resultado de la suite | 1148 superadas, **0 omitidas**, 0 errores, 1148 en total |
despues: | Resultado de la suite | 1152 superadas, **0 omitidas**, 0 errores, 1152 en total |
comando: dotnet test
`

`text
archivo: ESTADO.md
donde: fila «Suites con auditoría por mutación» (hoy:44) y cierre del bloque de auditoría
antes: **449 de 1148** pruebas auditadas, 39,1 %
despues: **449 de 1152** pruebas auditadas, 39,0 %; las 4 nuevas no tienen fila de mutación
todavía y entran en «en suites auditadas sin auditar» (696 -> 700)
comando: pwsh -File tools/cobertura-mutacion.ps1
`

`text
archivo: README.md
donde: párrafo «Con prueba ejecutable» (hoy:115-117)
antes: (`dotnet test`, 1148 casos
despues: (`dotnet test`, 1152 casos
comando: dotnet test --list-tests
`

`text
archivo: PLAN.md
donde: nota del número histórico (hoy:50) y cifras de control (hoy:447)
antes: hoy son 1148 casos en 149
despues: hoy son 1152 casos en 149
comando: dotnet test --list-tests
`

`text
archivo: ARQUITECTURA.md
donde: tabla de cifras, fila «Casos de prueba» (hoy:299)
antes: | Casos de prueba | 1148 casos en 149 suites |
despues: | Casos de prueba | 1152 casos en 149 suites |
comando: dotnet test --list-tests
`

`analisis/AUDITORIAS-POR-MUTACION.md` no se transcribe a mano: se regenera con
`pwsh tools/cobertura-mutacion.ps1 -Actualizar`.
