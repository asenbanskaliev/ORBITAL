# 721 - Carrera preexistente en `Localization.Current`

Fragmentos para `PRUEBAS.md`. No se edito ningun documento: los aplica el padre
en una sola pasada al cerrar la tanda.

`text
archivo: PRUEBAS.md
donde: bloque «Total contado con el runner», linea `Total: 1213 casos en 172 suites`
antes: Total: 1213 casos en 172 suites
despues: Total: 1260 casos en 183 suites
comando: dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj --list-tests (agrupado por la clase del nombre completo)
`

`text
archivo: PRUEBAS.md
donde: linea final de ese mismo bloque, `Correctas! - Con error:     0, Superado:  1213, Omitido:     0, Total:  1213`
antes: Correctas! - Con error:     0, Superado:  1213, Omitido:     0, Total:  1213
despues: Correctas! - Con error:     0, Superado:  1260, Omitido:     0, Total:  1260
comando: dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj
`

`text
archivo: PRUEBAS.md
donde: tabla «Suites existentes», orden alfabetico entre `ClavesUsadasEnElJuegoTests` y `DockingTests`
antes: falta la fila
despues: | `ColeccionDeTextosLocalizadosTests` | 2 | Coleccion compartida de los textos localizados: los seis archivos de prueba que leen o fijan el idioma activo declaran la misma coleccion -con la lista escrita a mano, para que la guarda no se apague sola el dia que el ultimo deje de tocarlo- y la definicion existe y corre sola (`DisableParallelization`), asi que una clase no puede cambiar el idioma en medio de la lectura de otra. |
comando: dotnet test --filter "FullyQualifiedName~ColeccionDeTextosLocalizadosTests"
`

## Lo que cambio en la practica

`LocalizationTests` y `KeyBindingsTests` escriben `Localization.Current` y
corrian en colecciones paralelas distintas. Entraron en `TextosLocalizados`, la
coleccion que el item 450 ya habia declarado con `DisableParallelization`. La
fila de `LocalizationTests` (17 casos) y la de `KeyBindingsTests` (57 casos) no
cambian: esta unidad no agrego ni quito casos en esas suites.
