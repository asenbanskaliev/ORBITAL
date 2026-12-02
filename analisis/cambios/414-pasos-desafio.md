# 414 · pasos de desafío

## Declarado: `AnyLandmarks` no se implementa

El paso equivalente exige marcadores de superficie (etiquetas con nombre y arco
angular) y ORS no tiene ese dato:
`Landmark`/`LandmarkData` como hueco y
como «contenido nuevo, no defecto». Un paso que se cumple al alcanzar cualquier
marcador no se puede medir sobre datos que no existen, y escribir los 31 cuerpos
de nombres y ángulos de la referencia sería inventar contenido, no paridad.

## Declarado: los pasos alternativos (`MultiStep`) no se implementan

El avance guardado es un prefijo exacto y ordenado de identificadores
(`ChallengeProgress.BuildEntry` rechaza cualquier lista que no sea el prefijo del
catálogo; `Challenge.TryRestore` sólo acepta ese prefijo). Un paso con varias
formas de cumplirse exigiría un identificador por rama, es decir otro formato de
progreso guardado, y el ítem no lo autoriza. Además ningún desafío del catálogo
tiene dos caminos para el mismo objetivo: implementarlo hoy sería código muerto.

archivo: PRUEBAS.md
donde: bloque «Total contado con el runner el 29/11/2026», línea del total
antes: Total: 868 casos en 111 suites
despues: Total: 873 casos en 112 suites
comando: dotnet test --list-tests

archivo: PRUEBAS.md
donde: párrafo «Salió de `dotnet test --list-tests`», línea que nombra la cifra del runner
antes: la suma de la tabla se regenera con el comando de abajo y el runner informa 856. La
despues: la suma de la tabla se regenera con el comando de abajo y el runner informa 873. La
comando: dotnet test --list-tests

archivo: PRUEBAS.md
donde: tabla «Suites existentes», entre `GravityRingTests` e `IntegritySaveTests` (falta la fila)
antes: falta la fila
despues: | `ImpactStepTests` | 5 | Paso de impacto: una caída real de un metro (4,4 m/s) cumple una tolerancia de 5 m/s y no cumple una de 1 m/s, el mismo vuelo con la tolerancia por encima de la velocidad medida sí cumple, un vuelo en el aire o apoyado sin impacto registrado no cumple aunque la tolerancia sea enorme, amerizar no cumple aunque el número esté dentro de la tolerancia, y una tolerancia nula o negativa se rechaza. |
comando: dotnet test --list-tests --filter "FullyQualifiedName~ImpactStepTests"

archivo: PRUEBAS.md
donde: tabla «Fuentes de verdad», fila «Casos y suites»
antes: | Casos y suites | 868 casos en 111 suites | `dotnet test --list-tests`, agrupando por la clase del nombre completo (el comando de «Suites existentes»); la tabla se regenera, no se edita a mano |
despues: | Casos y suites | 873 casos en 112 suites | `dotnet test --list-tests`, agrupando por la clase del nombre completo (el comando de «Suites existentes»); la tabla se regenera, no se edita a mano |
comando: dotnet test --list-tests

archivo:
donde: tabla de diferencias, fila 7 («Desafíos por pasos»), columna de ORS
antes: 3 desafíos (`src/Ors.Core/Challenges/ChallengeCatalog.cs:34`) y 4 clases de paso: altitud, distancia, órbita y aterrizaje (`ChallengeStep.cs:63`, `:103`, `:158`, `:200`). Sin `Impact` ni `Any_Landmarks`, sin dificultad ni icono. El avance por progreso guardado ya funciona (`Main.cs:1231`)
despues: 3 desafíos (`src/Ors.Core/Challenges/ChallengeCatalog.cs:34`) y 5 clases de paso: altitud, distancia, órbita, impacto y aterrizaje (`ChallengeStep.cs:63`, `:103`, `:158`, `:211`, `:248`). Sin `Any_Landmarks` (no hay marcadores de superficie que medir), sin pasos alternativos (el progreso guardado es un prefijo exacto) y sin dificultad ni icono. El avance por progreso guardado ya funciona (`Main.cs:1231`)
comando: no aplica (recuento de tipos, ver `ChallengeStep.cs`)

archivo:
donde: tabla de diferencias, fila 7, columna de veredicto
antes: **Diferencia declarada**, con el vocabulario de pasos más corto de lo que el documento dice
despues: **Diferencia declarada**, con `Any_Landmarks` y los pasos alternativos fuera de alcance; el resto del vocabulario de pasos está cubierto
comando: no aplica
