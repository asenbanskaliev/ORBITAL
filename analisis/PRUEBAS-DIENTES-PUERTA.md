# Pruebas dientes de la puerta de escritura

Ítem 717. Después del `708`, `PlayerFileWriteGateTests` (cuatro casos) era la
única suite del runner sin fila de auditoría: `178 / 179` en
`pwsh tools/cobertura-mutacion.ps1`. Este informe **transcribe** las mutaciones
ya observadas en `analisis/cambios/708-puerta-escritura.md` al formato que el
script cuenta. No se reprodujo ninguna mutación y no se editó ninguna prueba ni
`src/`.

Método: cada fila cita el renglón del `708` donde está el rojo literal
(`:43-58`), la mutación que lo produjo (`:78-82`) y la restitución medida al
cerrar esa unidad (`:73-76`). El `708` documenta **tres** mutaciones de código y
**cuatro** rojos: R1 y R5 caen con la misma mutación, cada uno con su propio
`[FAIL]` en el bloque de evidencia.

## Tabla

| suite | prueba | mutación | rojo | restitución | veredicto |
|---|---|---|---|---|---|
| `PlayerFileWriteGateTests` | `R1_VivoQueCambioFueraDeLaPuerta_NoLlegaAlRespaldo` | `PlayerFile.cs:316-320`: quitar la comprobación `ChangedOutsideTheGate` de `apartarDanado` (`708:80`) | `R1_VivoQueCambioFueraDeLaPuerta_NoLlegaAlRespaldo [FAIL]`; `Assert.Equal Failure: Strings differ`; `Expected: "{"version": 1}"`; `Actual: "{ roto"` (`708:43-46`) | fuente al SHA-256 `8487CF59597C7AD4FDCF4DDB853B938A7073DF576892A99A06A1D0778E27E6B0` y DLL a `839094598DE7FCB19572E2071854A03CBB3701F60319A4D091A50CB45A4CB2AA` con `dotnet build Ors.slnx -t:Rebuild` (`708:73-76`) | muerde |
| `PlayerFileWriteGateTests` | `R5_RespaldoValido_NoSePisaConElVivoCorrupto` | la misma: quitar `ChangedOutsideTheGate` de `apartarDanado` (`708:80` dice «R1 y R5») | `R5_RespaldoValido_NoSePisaConElVivoCorrupto [FAIL]`; `Assert.Equal Failure: Strings differ`; `Expected: "{"version": 1}"`; `Actual: "{ roto"` (`708:48-51`) | misma restitución: SHA-256 de la fuente y de la DLL idénticos a los de arriba (`708:73-76`) | muerde |
| `PlayerFileWriteGateTests` | `R3_VeinteRondasDeDosEscritoresEnLaMismaRuta_ConservanLosDosGuardados` | `EnterWriteGate`: no esperar el cerrojo (`acquired = true`) (`708:82`) | `R3_VeinteRondasDeDosEscritoresEnLaMismaRuta_ConservanLosDosGuardados [FAIL]`; `ronda 1: el segundo escritor fallo con IOException \|... \| ronda 20: el primer escritor fallo con IOException`; `Con error! - Con error: 3, Superado: 0, Omitido: 0, Total: 3` (`708:53-55`) | misma restitución: SHA-256 de la fuente y de la DLL idénticos a los de arriba (`708:73-76`) | muerde |
| `PlayerFileWriteGateTests` | `R6_AntesDeMoverElTemporal_EstaCompletoYElVivoSigueIntacto` | invocar `FlushCompletedHook` antes de `WriteThrough` (`708:81`) | `el temporal no estaba completo en disco cuando la puerta se dispuso a moverlo` (`708:81`) | misma restitución: SHA-256 de la fuente y de la DLL idénticos a los de arriba (`708:73-76`) | muerde |

Cuatro de cuatro muerden. Las dos primeras filas comparten mutación, no rojo:
el `708` imprime un `[FAIL]` por prueba.

## Evidencia literal

Bloque del `708` (`analisis/cambios/708-puerta-escritura.md:43-58`), transcrito
sin cambios:

`text
R1_VivoQueCambioFueraDeLaPuerta_NoLlegaAlRespaldo [FAIL]
Assert.Equal Failure: Strings differ
Expected: "{"version": 1}"
Actual:   "{ roto"

R5_RespaldoValido_NoSePisaConElVivoCorrupto [FAIL]
Assert.Equal Failure: Strings differ
Expected: "{"version": 1}"
Actual:   "{ roto"

R3_VeinteRondasDeDosEscritoresEnLaMismaRuta_ConservanLosDosGuardados [FAIL]
ronda 1: el segundo escritor fallo con IOException |... | ronda 20: el primer escritor fallo con IOException
Con error! - Con error: 3, Superado: 0, Omitido: 0, Total: 3

R6_AntesDeMoverElTemporal_EstaCompletoYElVivoSigueIntacto (prueba escrita antes del código)
PlayerFileWriteGateTests.cs(218,20): error CS0117: 'PlayerFile' no contiene una definición para 'FlushCompletedHook'
`

## Lo que no se transcribió

- **La cuarta mutación no existe en el `708`.** Su tabla (`708:78-82`) tiene tres
  filas: quitar `ChangedOutsideTheGate`, `FlushCompletedHook` antes de
  `WriteThrough` y no esperar el cerrojo. La cuarta fila de este informe es el
  cuarto rojo (R5), que el `708` produce con la primera mutación. No se inventó
  ninguna mutación para llegar a cuatro.
- **El rojo de compilación de R6** (`708:57-58`, `error CS0117`) es el rojo de la
  prueba escrita antes del código, no una mutación: no demuestra qué fija la
  prueba. Por eso la fila de R6 usa el rojo de la mutación (`708:81`) y no éste.
- **La durabilidad del renombre** y **los dos procesos reales** no tienen rojo en
  el `708` (`:84-95`) y quedan fuera de esta tabla.

## Key Learnings

- La fila de auditoría se resuelve por `suite` + `prueba` literales: el nombre
  del `[Fact]` sin la clase basta, porque el script lo combina con la suite
  cuando la columna `prueba` no trae `Suite.Prueba`.
- Un `|` crudo dentro de una celda desalinea la fila y la deja fuera del
  recuento; el único de estas cuatro filas está en el rojo de R3 y va escapado
  como `\|`.
- Una suite con cuatro pruebas y tres mutaciones necesita cuatro filas: el
  script cuenta filas y pruebas, no mutaciones distintas.
