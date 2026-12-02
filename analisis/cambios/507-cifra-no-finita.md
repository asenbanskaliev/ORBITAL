# 507 — la cifra no finita sí llega desde un archivo (por desbordamiento)

## Medición

Dos archivos escritos a mano con `"Isp"` y `"DryMass"` no finitos, cargados con
`VesselDesignStore.FromJson` y `SaveGameService.Load`:

| valor escrito | rechazo observado | de dónde sale |
|---|---|---|
| `1e400` | `La pieza 'engine_hawk' tiene un ISP propio que no es un numero finito y no negativo.` | `ScaledNumbers.ErrorOf` (`ScaledNumbers.cs:81`) |
| `-1e400` | el mismo mensaje | `ScaledNumbers.ErrorOf` |
| `NaN` | `El disenio guardado no es JSON valido.` / `La partida guardada no es JSON valido.` | el lector (`VesselDesignStore.cs:170`, `SaveGame.cs:921`), con `JsonException` interno |
| `Infinity` | el mismo mensaje de JSON inválido | el lector |

`1e400` es un número JSON válido y.NET lo convierte en `+infinito`
(`double.Parse` no desborda desde.NET Core 3.0), así que el desbordamiento sí
atraviesa el lector y llega a la guarda. Sólo los literales `NaN` e `Infinity`,
que no son JSON, se rechazan antes.

## Decisión

**La rama se queda.** El hallazgo #8 de `REVISION-501.md` sólo miró los
literales, que no son el único camino: el mensaje prometido no es inalcanzable,
lo alcanza un desbordamiento. Retirarla habría dejado pasar un `1e400` editado a
mano hasta el vuelo, que es justo lo que la guarda evita.

Se documenta la distinción en el comentario de `ScaledNumbers.ErrorOf` y se fija
con pruebas: el desbordamiento da el mensaje prometido y el literal no finito da
el rechazo del lector.

## Pruebas

Ocho casos nuevos en `EscalaPersistidaTests` (la clase pasa de 11 a 19 casos):

- `UnDisenioConIspPropioDesbordado_ProduceErrorClaro` (`1e400`, `-1e400`).
- `UnaPartidaConMasaPropiaDesbordada_ProduceErrorClaro` (`1e400`, `-1e400`).
- `UnDisenioConLiteralNoFinito_SeRechazaComoJsonInvalido` (`NaN`, `Infinity`).
- `UnaPartidaConLiteralNoFinito_SeRechazaComoJsonInvalido` (`NaN`, `Infinity`).

Mutación que las muerde: `(!double.IsFinite(storedIsp) || storedIsp < 0.0)` →
`(storedIsp < 0.0)` y lo mismo en la masa seca. Rojo observado:

`text
Ors.Core.Tests.EscalaPersistidaTests.UnDisenioConIspPropioDesbordado_ProduceErrorClaro(literal: "1e400") [FAIL]
Ors.Core.Tests.EscalaPersistidaTests.UnaPartidaConMasaPropiaDesbordada_ProduceErrorClaro(literal: "1e400") [FAIL]
Assert.Throws Failure: No exception was thrown
`

Las variantes `-1e400` siguen verdes con esa mutación porque el signo las atrapa
igual; por eso el caso que la prueba necesita es el positivo.

## Fragmentos de documentacion

`text
archivo: PRUEBAS.md
donde: linea del total, en la seccion "Como ejecutar" (reemplaza los fragmentos pendientes de la misma linea: 481, 482, 486, 492, 493, 494, 502)
antes: Total: 986 casos en 122 suites
despues: Total: 1023 casos en 124 suites
comando: dotnet test
`

`text
archivo: PRUEBAS.md
donde: tabla "Suites existentes", fila de EscalaPersistidaTests (reemplaza el fragmento de 494-escala-persistida.md para esta fila)
antes: falta la fila
despues: | `EscalaPersistidaTests` | 19 | Pieza escalada por la dificultad en el archivo: un diseno y una partida Realista vuelven con el mismo ISP y la misma masa seca con la que se guardaron, una nave mixta conserva las cifras de cada pieza, una pieza sin escala no agrega campos al archivo (plano y partida de Normal o Dificil ocupan lo mismo que antes), una partida guardada sin esos campos abre con las cifras del catalogo, una nave del catalogo en un mundo Realista no cambia al recargar, una cifra propia negativa se rechaza con su mensaje, un desbordamiento (`1e400`) se rechaza con el mensaje de cifra no finita y los literales `NaN` e `Infinity` los rechaza el lector como JSON invalido. |
comando: dotnet test --list-tests
`
