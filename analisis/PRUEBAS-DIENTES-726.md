# Dientes de 726 — la guarda del 721 recién se muta ahora

Ítem 726. `ColeccionDeTextosLocalizadosTests` entró con el `721` y nadie la había
mutado: el índice la listaba como la única suite sin auditoría. Son dos pruebas y
vigilan dos objetos distintos: una la **fuente** de `tests/Ors.Core.Tests/` y otra el
**ensamblado**. Se auditan tal como están; no se rediseñan.

## Tabla de dientes

| # | unidad | archivo | prueba (`[Fact]` literal) | mutación | rojo observado | restitución | veredicto |
|---|---|---|---|---|---|---|---|
| 1 | 726 | `tests/Ors.Core.Tests/KeyBindingsTests.cs` | `ColeccionDeTextosLocalizadosTests.NingunArchivoDePrueba_TocaElIdiomaActivoFueraDeLaColeccion` | `:18` se borra la línea `[Collection("TextosLocalizados")]` de una clase real que nombra el estático | `Con error Ors.Core.Tests.ColeccionDeTextosLocalizadosTests.NingunArchivoDePrueba_TocaElIdiomaActivoFueraDeLaColeccion` / `Assert.Contains Failure: Sub-string not found` / `Not found: "[Collection("TextosLocalizados")]"` / `at...ColeccionDeTextosLocalizadosTests.cs:line 61` y, en la misma corrida, la de ensamblado cae en `line 93` con `KeyBindingsTests toca el idioma activo y no declara [Collection("TextosLocalizados")]` / `Con error: 2, Superado: 0, Total: 2` | se repone la línea y el SHA-256 de `KeyBindingsTests.cs` vuelve a `6483092EF888EC8F685142E738B8E9FE6783BD3654D8757574723ACB6A0913C5`, el de la corrida verde | muerde |
| 2 | 726 | `tests/Ors.Core.Tests/TextosConUnSoloDuenoTests.cs` | `ColeccionDeTextosLocalizadosTests.LaColeccionDeTextosLocalizados_CorreSolaYContieneATodosSusEscritores` | `:12` se quita `DisableParallelization = true` del `[CollectionDefinition]` | `Con error Ors.Core.Tests.ColeccionDeTextosLocalizadosTests.LaColeccionDeTextosLocalizados_CorreSolaYContieneATodosSusEscritores` / `TextosLocalizados tiene que correr sola: en paralelo con otra colección, una prueba cambia el idioma activo en medio de una lectura` / `at...ColeccionDeTextosLocalizadosTests.cs:line 79` / `Con error: 1, Superado: 1, Total: 2` | se repone el argumento y el SHA-256 de `TextosConUnSoloDuenoTests.cs` vuelve a `410E3384BB432D1D6AED463A97C4F8252CB86AAF867F8F8BAEF35A598947A1DD`, el de la corrida verde | muerde |

Dos de dos muerden. La mutación 2 aísla perfecto: la prueba de fuente siguió verde
(`Superado: 1`) porque el archivo mutado conserva el texto del atributo en la clase.
La mutación 1 pone rojas las dos, y no es un defecto: las dos leen la misma lista
`ArchivosQueTocanElIdioma`, así que el escritor escapado las alcanza por vías
distintas —la fuente por el texto del atributo (`line 61`) y el ensamblado por la
reflexión sobre la clase (`line 93`).

## Lo que estas pruebas no pueden morder

- **Que la colección efectivamente corra sola.** La prueba 2 lee el atributo del
  ensamblado; que xunit lo honre en cada corrida es del runner, no de esta guarda.
- **Un escritor del idioma en `src/` o `game/`.** Las agujas se buscan sólo en
  `tests/Ors.Core.Tests/*.cs` (`CarpetaDePruebas`, `line 132`).
- **Una clase en la lista que deje de nombrar el estático.** La lista está escrita a
  mano (`line 47-55`) justamente para que la guarda no se apague sola; una prueba que
  deje de tocar el idioma sigue exigiendo colección hasta que alguien la saque de la
  lista, y eso la guarda no lo detecta.

## Evidencia literal

VERDE de partida, árbol sin mutar (2026-12-02):

`text
dotnet test <repo>-worktrees\ors-guarda-textos\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~ColeccionDeTextosLocalizadosTests"
Correctas! - Con error:     0, Superado:     2, Omitido:     0, Total:     2, Duración: 128 ms - Ors.Core.Tests.dll (net8.0)
`

ROJO de la mutación 1 (atributo fuera de `KeyBindingsTests.cs`):

`text
dotnet test <repo>-worktrees\ors-guarda-textos\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~ColeccionDeTextosLocalizadosTests"
  Con error Ors.Core.Tests.ColeccionDeTextosLocalizadosTests.LaColeccionDeTextosLocalizados_CorreSolaYContieneATodosSusEscritores [22 ms]
  Mensaje de error:
   KeyBindingsTests toca el idioma activo y no declara [Collection("TextosLocalizados")]
  Seguimiento de la pila:
   at Ors.Core.Tests.ColeccionDeTextosLocalizadosTests.LaColeccionDeTextosLocalizados_CorreSolaYContieneATodosSusEscritores in <repo>-worktrees\ors-guarda-textos\tests\Ors.Core.Tests\ColeccionDeTextosLocalizadosTests.cs:line 93
  Con error Ors.Core.Tests.ColeccionDeTextosLocalizadosTests.NingunArchivoDePrueba_TocaElIdiomaActivoFueraDeLaColeccion [23 ms]
  Mensaje de error:
   Assert.Contains Failure: Sub-string not found
  String:    "using Ors.Core.Settings;\r\nusing Ors.Core."···
  Not found: "[Collection("TextosLocalizados")]"
  Seguimiento de la pila:
   at Ors.Core.Tests.ColeccionDeTextosLocalizadosTests.NingunArchivoDePrueba_TocaElIdiomaActivoFueraDeLaColeccion in <repo>-worktrees\ors-guarda-textos\tests\Ors.Core.Tests\ColeccionDeTextosLocalizadosTests.cs:line 61

Con error! - Con error:     2, Superado:     0, Omitido:     0, Total:     2, Duración: 42 ms - Ors.Core.Tests.dll (net8.0)
`

ROJO de la mutación 2 (`DisableParallelization` fuera):

`text
dotnet test <repo>-worktrees\ors-guarda-textos\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~ColeccionDeTextosLocalizadosTests"
  Con error Ors.Core.Tests.ColeccionDeTextosLocalizadosTests.LaColeccionDeTextosLocalizados_CorreSolaYContieneATodosSusEscritores [2 ms]
  Mensaje de error:
   TextosLocalizados tiene que correr sola: en paralelo con otra colección, una prueba cambia el idioma activo en medio de una lectura
  Seguimiento de la pila:
   at Ors.Core.Tests.ColeccionDeTextosLocalizadosTests.LaColeccionDeTextosLocalizados_CorreSolaYContieneATodosSusEscritores in <repo>-worktrees\ors-guarda-textos\tests\Ors.Core.Tests\ColeccionDeTextosLocalizadosTests.cs:line 79

Con error! - Con error:     1, Superado:     1, Omitido:     0, Total:     2, Duración: 25 ms - Ors.Core.Tests.dll (net8.0)
`

Restitución por hash, los tres archivos del frente intactos:

`text
TextosConUnSoloDuenoTests.cs = 410E3384BB432D1D6AED463A97C4F8252CB86AAF867F8F8BAEF35A598947A1DD
KeyBindingsTests.cs = 6483092EF888EC8F685142E738B8E9FE6783BD3654D8757574723ACB6A0913C5
ColeccionDeTextosLocalizadosTests.cs = FAE6805A594FD6F60DBD7797DF9B333158A5D8B8C7A114BA2994E296F9D73AAF
`

Los dos primeros son los mismos que antes de la primera mutación; el tercero no se
tocó en ningún momento. VERDE sobre el árbol restituido, recompilado en limpio:

`text
dotnet build <repo>-worktrees\ors-guarda-textos\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --no-incremental
    2 Advertencia(s)
    0 Errores
dotnet test <repo>-worktrees\ors-guarda-textos\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --no-build --filter "FullyQualifiedName~ColeccionDeTextosLocalizadosTests"
Correctas! - Con error:     0, Superado:     2, Omitido:     0, Total:     2, Duración: 147 ms - Ors.Core.Tests.dll (net8.0)
`

Suite completa, sin cambio de cifra:

`text
dotnet test <repo>-worktrees\ors-guarda-textos\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --no-build
Correctas! - Con error:     0, Superado:  1276, Omitido:     0, Total:  1276, Duración: 8 s - Ors.Core.Tests.dll (net8.0)
`

## Recuento

| veredicto | mutaciones | filas |
|---|---:|---:|
| detectadas (al menos un rojo observado) | 2 | 2 |
| supervivientes | 0 | 0 |
| inválidas (no compilan o rompen el arnés) | 0 | 0 |
| **total** | **2** | **2** |

## Key Learnings

- La prueba de fuente y la de ensamblado comparten `ArchivosQueTocanElIdioma`: sacar
  el atributo de una clase real las pone rojas a las dos, y por eso la de ensamblado
  necesita su propia mutación (`DisableParallelization`) para demostrar que muerde.
- Una guarda que se audita a sí misma no puede escribir la aguja entera: las agujas se
  arman por concatenación (`ColeccionDeTextosLocalizadosTests.cs:28-32`) o el archivo
  se acusa solo en la primera corrida.
- La lista de archivos vigilados está escrita a mano a propósito: si se derivara del
  contenido, la guarda se apagaría sola el día que el último escritor dejara de tocar
  el estático, y ese día nadie se enteraría.
