# 708 · la puerta de escritura (707-P1)

Cuatro requisitos del propietario caen en el mismo archivo y por eso son una sola
unidad: **R1** nunca sobrescribir una copia válida con datos corruptos, **R5**
conservar el último respaldo válido, **R6** integridad ante interrupciones y
**R3** escrituras simultáneas entre instancias. Superficie tocada:
`src/Ors.Core/Persistence/PlayerFile.cs` y `tests/Ors.Core.Tests/PlayerFileWriteGateTests.cs`.
No se tocó `game/`, `tools/` ni los ocho lectores (eso es el 709).

## Las reglas

1. **R1/R5. El vivo que cambió por fuera no llega al respaldo.** La puerta anota
   el texto exacto que entregó en cada lectura validada (`Read`, línea 255) y en
   cada guardado con éxito (310-351). Antes de mover el vivo al `.bak` comprueba
   que siga siendo ese texto (`ChangedOutsideTheGate`, 316-320). Si no lo es, se
   aparta como `nombre.json.danado` y el `.bak` no se toca. Un vivo que no se
   puede leer tampoco se defiende: se aparta, que es la acción que no destruye
   el respaldo.
2. **Sin constancia previa no hay veredicto.** Si la puerta nunca vio ese
   archivo (primer guardado de un archivo que nadie leyó por acá), rota como
   siempre. Es la frontera con el 709: los lectores que todavía no pasan por la
   puerta no le dan constancia, y con ellos la regla sigue dormida.
3. **R6. El temporal está completo y la referencia antes de cualquier paso
   destructivo.** `WriteThrough` ya hacía `Flush(flushToDisk: true)`;
   `EnsureTempComplete` verifica ahora que el temporal tenga exactamente los
   bytes del contenido antes del intercambio, y `FlushCompletedHook` deja medir
   el orden sin cortar la energía: en ese instante el temporal está entero en
   disco y el vivo sigue siendo el anterior.
4. **R3. Cerrojo con nombre por ruta destino.** `EnterWriteGate` toma un
   `Mutex` con nombre derivado de la ruta completa normalizada (SHA-256, sin
   prefijo de espacio de nombres, así que queda en la sesión de Windows) y lo
   sostiene durante toda la escritura, incluido el intercambio. Un cerrojo
   abandonado (la instancia anterior murió) se toma igual; una espera de 30 s
   sin cerrojo falla con `IOException` que nombra el archivo. El temporal sigue
   siendo uno solo por ruta, compartido a propósito: con el cerrojo ya no hay
   dos escritores que compitan por él.

## Evidencia

Rojos con el código anterior (`--filter "FullyQualifiedName~PlayerFileWriteGateTests"`):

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

La carrera del `C21-B` reproducida en veinte rondas: **20 de 20 pierden** con el
código anterior (cada ronda deja un escritor con `IOException` y el par
vivo/respaldo sin los dos guardados). Con el cerrojo: **0 de 20**.

Verde:

`text
Correctas! - Con error: 0, Superado: 4, Omitido: 0, Total: 4, Duración: 3 s
Correctas! - Con error: 0, Superado: 1224, Omitido: 0, Total: 1224, Duración: 11 s
[verde] verificacion COMPLETA en verde: build, suite y 28 verificaciones de escena.
`

Mutaciones (cada una restituida; la fuente vuelve al SHA-256
`8487CF59597C7AD4FDCF4DDB853B938A7073DF576892A99A06A1D0778E27E6B0` y la DLL a
`839094598DE7FCB19572E2071854A03CBB3701F60319A4D091A50CB45A4CB2AA` con
`dotnet build Ors.slnx -t:Rebuild`):

| mutación | rojo observado |
| --- | --- |
| quitar `ChangedOutsideTheGate` de `apartarDanado` | R1 y R5, `Expected: "{"version": 1}" / Actual: "{ roto"` |
| invocar `FlushCompletedHook` antes de `WriteThrough` | R6, `el temporal no estaba completo en disco cuando la puerta se dispuso a moverlo` |
| no esperar el cerrojo (`acquired = true`) | R3, `ronda 1: el primer escritor fallo con IOException \|...` |

## Lo que no se pudo medir

- **Durabilidad del renombre frente a un corte de energía**: no hay costura
  entre `File.Replace` y el regreso del sistema. Lo que la prueba fija es el
  orden (temporal completo y la referencia antes del paso destructivo), no el `fsync`
  del directorio, que la puerta sigue sin hacer (`C21-B` §10).
- **Dos procesos reales**: la carrera se mide con dos hilos sobre el mismo
  `Mutex` con nombre, que es la misma contención que entre procesos de la misma
  sesión. El caso de dos procesos de `C21-B` no se repitió acá.
- **Los ocho archivos sin lector de respaldo** siguen destruyendo el `.bak` en
  el primer guardado hasta que el 709 los cablee a la puerta: la regla existe,
  pero no tiene constancia del vivo si nadie lo leyó por acá.

## Fragmentos de documentación

### 1. `PRUEBAS.md` — cifras de la suite

El documento ya estaba desactualizado antes de esta unidad: decía 1213 casos en
172 suites y el árbol medía 1220 casos en 176 suites.

`text
archivo: PRUEBAS.md
donde: bloque de la corrida (línea 23 y fila «Casos y suites» de la tabla, línea 718)
antes: 1213 casos en 172 suites
despues: 1224 casos en 177 suites
comando: dotnet test <repo>-worktrees\ors-persistencia-p1\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --list-tests (agrupando por la clase del nombre completo)
`

`text
archivo: PRUEBAS.md
donde: línea 23 y bloque de la corrida
antes: Total: 1213
despues: Total: 1224
comando: dotnet test <repo>-worktrees\ors-persistencia-p1\tests\Ors.Core.Tests\Ors.Core.Tests.csproj
`

## Key Learnings

- El daño del `C21-B` no era la atomicidad: era no saber **qué** había en el
  vivo. Una puerta de escritura que no conoce el formato solo puede afirmar «el
  archivo es el que yo dejé», y eso alcanza para negarle el respaldo.
- La cuarentena del 629 y esta regla comparten el mismo destino (`.danado`), así
  que la marca aprendida en `Read` y la comprobación en `Write` conviven sin dos
  comportamientos distintos.
- El temporal compartido no era el problema del todo: era el síntoma de que dos
  instancias no tenían árbitro. Con el cerrojo, el temporal único sigue siendo
  correcto y no hizo falta un nombre por proceso.
