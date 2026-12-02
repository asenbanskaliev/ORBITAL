# Pruebas con dientes: la puerta no informa exito cuando fallo (item 710)

Verificacion por mutacion de las dos pruebas de `PlayerFileLostWriteTests`, que
cubren el cuarto requisito del propietario para el item 707: **no informar de un
guardado exitoso cuando haya fallado**. Una prueba **muerde** si falla al
neutralizar la regla que declara verificar; si sigue verde con la regla
desactivada, existe, compila y no mide nada.

## Metodo

Por cada prueba:

1. Se leyo la prueba y la regla que declara verificar en `PlayerFile`
   (`EnsureLiveComplete`, `src/Ors.Core/Persistence/PlayerFile.cs:645`) y en los
   servicios (`SaveGameService.Save`, `FleetSaveService.Save`, que solo delegan
   en la puerta).
2. Se neutralizo la regla con el cambio minimo, sin tocar las aserciones.
3. Se corrio **solo esa prueba**, con
   `dotnet test <repo>-worktrees\ors-no-exito-falso\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~<Metodo>"`,
   una corrida por mutacion.
4. Se restauro el codigo y se recompilo con
   `dotnet build <repo>-worktrees\ors-no-exito-falso\Ors.slnx -t:Rebuild`.
5. Se repitio la corrida para confirmar que vuelve a verde.

## Resumen

**Dos de dos pruebas muerden.**

| # | Prueba | Regla mutada | Mutacion aplicada | Corrida | Veredicto |
|---|--------|--------------|-------------------|---------|-----------|
| 1 | `Escritura_QueNoQuedaEnElArchivoVivo_Lanza` | La puerta comprueba el archivo vivo despues de publicarlo (`EnsureLiveComplete`, `PlayerFile.cs:645`, llamada en `PlayerFile.cs:373`) | `return;` como primera linea de `EnsureLiveComplete`: exito incondicional | `FALLO` (`Assert.Throws Failure: No exception was thrown`, esperado `System.IO.IOException`, linea 79 de `PlayerFileLostWriteTests.cs`) | **Muerde** |
| 2 | `Guardado_QueNoQuedaEnElArchivoVivo_LanzaEnPartidaYFlota` | `SaveGameService.Save` propaga el fallo de la puerta (`src/Ors.Core/Persistence/SaveGame.cs:1067`) | `try` y `catch (System.IO.IOException)` vacio alrededor de `PlayerFile.Write`: el servicio se traga el fallo | `FALLO` (`Assert.Throws Failure: No exception was thrown`, esperado `System.IO.IOException`, linea 128 de `PlayerFileLostWriteTests.cs`) | **Muerde** |

Con la mutacion 1 las dos pruebas caen: la verificacion es la unica razon por la
que la escritura puede fallar cuando el contenido no queda publicado. Con la
mutacion 2 cae la prueba que recorre la puerta de las teclas `F5` y del menu de
pausa, que es la que demuestra que el fallo llega hasta `Main.ApplySaveKey`
(`game/Scripts/Main.cs:2339-2345`), el unico punto que decide el mensaje.

## Detalle

### 1. `Escritura_QueNoQuedaEnElArchivoVivo_Lanza` — muerde

**Regla declarada.** Con el contenido escrito en el temporal y el temporal
movido a la ruta viva, la puerta lee de vuelta el archivo vivo y lo compara con
el contenido. Si el movimiento termina sin error pero la ruta no tiene los
bytes, `Write` lanza `IOException` y no deja el temporal del intento.

**Como se provoca.** `PlayerFile.TempMoveHook` borra el temporal en lugar de
moverlo: el movimiento «sale bien» y el contenido se pierde. Es el punto de
inyeccion del item 646, porque un sistema de archivos que acepta el movimiento y
no publica los bytes no se puede provocar desde afuera.

**Mutacion.** `return;` como primera linea de `EnsureLiveComplete`. La prueba
cae con `No exception was thrown`: sin la comprobacion, la escritura vuelve como
si hubiera guardado y en la ruta no hay nada.

### 2. `Guardado_QueNoQuedaEnElArchivoVivo_LanzaEnPartidaYFlota` — muerde

**Regla declarada.** `SaveSlotService.Save` — la puerta que usan las teclas
`F5` y el boton del menu de pausa — escribe la partida individual por
`SaveGameService` y el sobre de flota por `FleetSaveService`. Si el archivo vivo
no queda escrito, las dos formas propagan el fallo en vez de devolver exito, y
la version anterior sigue en el respaldo.

**Como se provoca.** `PlayerFile.AtomicReplaceHook` mueve el archivo vivo al
respaldo y borra el temporal: el reemplazo «sale bien», la ruta queda vacia y el
respaldo conserva la version anterior. La prueba comprueba las dos cosas: que
sale la excepcion con el nombre del archivo y que el respaldo no perdio el
contenido previo.

**Mutacion.** `try` y `catch (System.IO.IOException)` vacio en
`SaveGameService.Save`. La prueba cae en la primera asercion: el servicio
devuelve exito y el mensaje que decide `Main.ApplySaveKey` seria «Partida
guardada en...» sobre un archivo que no esta.

## Corrida que confirma la restitucion

`text
dotnet test... --filter "FullyQualifiedName~PlayerFileLostWriteTests"
Correctas! - Con error:     0, Superado:     2, Omitido:     0, Total:     2
`

El arbol no conserva ninguna mutacion: la unica diferencia respecto del codigo
base son la comprobacion de `EnsureLiveComplete`, sus tres usos documentados y
el archivo de pruebas.
