# Pruebas dientes del respaldo y la cuarentena

Ítem 640. Las dos suites que `pwsh tools/cobertura-mutacion.ps1` dejaba sin
auditar: `PlayerFileBackupTests` (8 casos, ítem 626) y `PlayerFileQuarantineTests`
(5 casos, ítem 629). Una mutación por caso en `src/Ors.Core/Persistence/PlayerFile.cs`,
corrida filtrada de esa prueba, rojo literal, restitución del archivo y
recompilación. Ninguna prueba se modificó.

Método por fila: (1) reemplazo exacto de una sentencia de producción, (2)
`dotnet build` del proyecto de pruebas, (3) `dotnet test --no-build --filter
"FullyQualifiedName=Ors.Core.Tests.<suite>.<prueba>"`, (4) restitución byte a byte
y verificación por SHA-256 contra el archivo leído antes de mutar.

## Tabla

| # | suite | prueba | mutación (archivo:línea) | rojo observado | restitución | veredicto |
|---|-------|--------|--------------------------|----------------|-------------|-----------|
| 1 | PlayerFileBackupTests | `PlayerFileBackupTests.PartidaConArchivoVivoCorrupto_SeCargaDesdeElRespaldo` | `PlayerFile.cs:153` `TryReadAllText(target + BackupSuffix)` → `null` (no se intenta el respaldo) | `Con error...PartidaConArchivoVivoCorrupto_SeCargaDesdeElRespaldo [164 ms]`; `System.Text.Json.JsonException: 'e' is an invalid start of a property name`; `PlayerFile.cs:line 144` | SHA-256 idéntico | muerde |
| 2 | PlayerFileBackupTests | `PlayerFileBackupTests.FlotaConArchivoVivoCorrupto_SeCargaDesdeElRespaldo` | `PlayerFile.cs:153` `target + BackupSuffix` → `target + DamagedSuffix` (el respaldo se busca en el hermano equivocado) | `Con error...FlotaConArchivoVivoCorrupto_SeCargaDesdeElRespaldo [71 ms]`; `JsonReaderException: Expected depth to be zero at the end of the JSON payload`; `PlayerFileBackupTests.cs:line 118` | SHA-256 idéntico | muerde |
| 3 | PlayerFileBackupTests | `PlayerFileBackupTests.PartidaConArchivoVivoSano_NoLeeElRespaldo` | `PlayerFile.cs:140` `File.ReadAllText(target)` → respaldo primero si existe (el respaldo gana aunque el vivo valide) | `Con error...PartidaConArchivoVivoSano_NoLeeElRespaldo [83 ms]`; `Expected: "Vigente" Actual: "Vieja"`; `PlayerFileBackupTests.cs:line 147` | SHA-256 idéntico | muerde |
| 4 | PlayerFileBackupTests | `PlayerFileBackupTests.AvisoDelRespaldo_NombraElArchivoYElRespaldoCargado` | `PlayerFile.cs:95` `Se cargo` → `Se recupero` (el aviso deja de nombrar la carga desde el respaldo) | `Con error...AvisoDelRespaldo_NombraElArchivoYElRespaldoCargado [4 ms]`; `Assert.Equal Failure: Strings differ (pos 3)`; `PlayerFileBackupTests.cs:line 160` | SHA-256 idéntico | muerde |
| 5 | PlayerFileBackupTests | `PlayerFileBackupTests.VivoCorruptoYRespaldoConVersionNoSoportada_DaElErrorDelArchivoVivo` | `PlayerFile.cs:161` `if (!TryParse(parse, backupText, out T recovered))` → `... && false` (el respaldo no se valida: se acepta igual) | `Con error...VivoCorruptoYRespaldoConVersionNoSoportada_DaElErrorDelArchivoVivo [98 ms]`; `Assert.Throws Failure: No exception was thrown Expected: typeof(SaveGameException)`; `PlayerFileBackupTests.cs:line 184` | SHA-256 idéntico | muerde |
| 6 | PlayerFileBackupTests | `PlayerFileBackupTests.VivoConVersionNoSoportadaYRespaldoCorrupto_DaElErrorDelArchivoVivo` | `PlayerFile.cs:164` `ExceptionDispatchInfo.Capture(liveError).Throw` → `parse(backupText); throw;` (sale el error del respaldo en vez del vivo) | `Con error...VivoConVersionNoSoportadaYRespaldoCorrupto_DaElErrorDelArchivoVivo [91 ms]`; `Assert.Contains Failure: Sub-string not found Not found: "Version de partida 99"`; `PlayerFileBackupTests.cs:line 211` | SHA-256 idéntico | muerde |
| 7 | PlayerFileBackupTests | `PlayerFileBackupTests.VivoCorruptoSinRespaldo_DaElErrorDeHoyYConservaElArchivo` | `PlayerFile.cs:158` `throw;` del bloque sin respaldo → `return default!;` | `Con error...VivoCorruptoSinRespaldo_DaElErrorDeHoyYConservaElArchivo [72 ms]`; `Assert.Throws Failure: No exception was thrown Expected: typeof(SaveGameException)`; `PlayerFileBackupTests.cs:line 229` | SHA-256 idéntico | muerde |
| 8 | PlayerFileBackupTests | `PlayerFileBackupTests.ArchivoVivoAusente_NoSeRecuperaDesdeElRespaldo` | `PlayerFile.cs:140` `File.ReadAllText(target)` → `File.Exists(target) ?...: ""` (sin vivo también se recupera) | `Con error...ArchivoVivoAusente_NoSeRecuperaDesdeElRespaldo [85 ms]`; `Assert.Throws Failure: No exception was thrown Expected: typeof(System.IO.FileNotFoundException)`; `PlayerFileBackupTests.cs:line 253` | SHA-256 idéntico | muerde |
| 9 | PlayerFileQuarantineTests | `PlayerFileQuarantineTests.TrasRecuperarYGuardar_LaCopiaSanaSigueEnElRespaldoYElRotoQuedaApartado` | `PlayerFile.cs:170` se quita `BrokenLive[target] = 0;` (la lectura recuperada no marca la ruta) | `Con error...TrasRecuperarYGuardar_LaCopiaSanaSigueEnElRespaldoYElRotoQuedaApartado [104 ms]`; `Assert.Equal Failure: Collections differ` (el respaldo pasa a tener el texto roto); `PlayerFileQuarantineTests.cs:line 91` | SHA-256 idéntico | muerde |
| 10 | PlayerFileQuarantineTests | `PlayerFileQuarantineTests.GuardadoNormal_DejaUnSoloRespaldoYSinArchivoApartado` | `PlayerFile.cs:199` `BrokenLive.ContainsKey(target)` → `true` (todo guardado aparta como dañado) | `Con error...GuardadoNormal_DejaUnSoloRespaldoYSinArchivoApartado [72 ms]`; `System.IO.FileNotFoundException: Could not find file '...\partida.json.bak'`; `PlayerFileQuarantineTests.cs:line 118` | SHA-256 idéntico | muerde |
| 11 | PlayerFileQuarantineTests | `PlayerFileQuarantineTests.TrasLaCuarentena_ElSiguienteGuardadoVuelveARotarElRespaldo` | `PlayerFile.cs:218` se quita `BrokenLive.TryRemove(target, out _);` (la cuarentena no se consume) | `Con error...TrasLaCuarentena_ElSiguienteGuardadoVuelveARotarElRespaldo [102 ms]`; `Assert.Equal Failure: Collections differ`; `PlayerFileQuarantineTests.cs:line 150` | SHA-256 idéntico | muerde |
| 12 | PlayerFileQuarantineTests | `PlayerFileQuarantineTests.RecuperarUnArchivo_NoApartaElGuardadoDeOtroArchivo` | `PlayerFile.cs:199` `BrokenLive.ContainsKey(target)` → `BrokenLive.Count > 0` (la marca es de la puerta entera) | `Con error...RecuperarUnArchivo_NoApartaElGuardadoDeOtroArchivo [94 ms]`; `System.IO.FileNotFoundException: Could not find file '...\carrera.json.bak'`; `PlayerFileQuarantineTests.cs:line 178` | SHA-256 idéntico | muerde |
| 13 | PlayerFileQuarantineTests | `PlayerFileQuarantineTests.OtraLecturaQueAceptaElMismoTexto_NoDesarmaLaCuarentena` | `PlayerFile.cs:148-149` se inserta `BrokenLive.TryRemove(target, out _);` antes de `return value;` (una lectura válida desarma la cuarentena) | `Con error...OtraLecturaQueAceptaElMismoTexto_NoDesarmaLaCuarentena [19 ms]`; `Expected: "partida v5 que el vuelo entiende" Actual: "partida v6 que el vuelo no entiende"`; `PlayerFileQuarantineTests.cs:line 213` | SHA-256 idéntico | muerde |

Trece de trece muerden con la mutación elegida.

## Evidencia literal

Rojo de cada caso, tal como lo imprimió el runner (una corrida por fila):

`text
#01 Con error Ors.Core.Tests.PlayerFileBackupTests.PartidaConArchivoVivoCorrupto_SeCargaDesdeElRespaldo [164 ms]
  Mensaje de error:
---- System.Text.Json.JsonException: 'e' is an invalid start of a property name. Expected a '"'. Path: $ | LineNumber: 0 | BytePositionInLine: 2.
   at Ors.Core.Persistence.PlayerFile.Read[T](String path, Func`2 parse, Boolean& fromBackup) in...\src\Ors.Core\Persistence\PlayerFile.cs:line 144
   at Ors.Core.Tests.PlayerFileBackupTests.PartidaConArchivoVivoCorrupto_SeCargaDesdeElRespaldo in...\tests\Ors.Core.Tests\PlayerFileBackupTests.cs:line 82

#02 Con error Ors.Core.Tests.PlayerFileBackupTests.FlotaConArchivoVivoCorrupto_SeCargaDesdeElRespaldo [71 ms]
  Mensaje de error:
---- System.Text.Json.JsonReaderException: Expected depth to be zero at the end of the JSON payload. There is an open JSON object or array that should be closed. LineNumber: 0 | BytePositionInLine: 13.
   at Ors.Core.Persistence.FleetSaveService.FromJson(String json) in...\src\Ors.Core\Persistence\FleetSave.cs:line 173
   at Ors.Core.Tests.PlayerFileBackupTests.FlotaConArchivoVivoCorrupto_SeCargaDesdeElRespaldo in...\PlayerFileBackupTests.cs:line 118

#03 Con error Ors.Core.Tests.PlayerFileBackupTests.PartidaConArchivoVivoSano_NoLeeElRespaldo [83 ms]
  Mensaje de error:
   Assert.Equal Failure: Strings differ
Expected: "Vigente"
Actual:   "Vieja"
   at Ors.Core.Tests.PlayerFileBackupTests.PartidaConArchivoVivoSano_NoLeeElRespaldo in...\PlayerFileBackupTests.cs:line 147

#04 Con error Ors.Core.Tests.PlayerFileBackupTests.AvisoDelRespaldo_NombraElArchivoYElRespaldoCargado [4 ms]
  Mensaje de error:
   Assert.Equal Failure: Strings differ
              (pos 3)
Expected: "Se cargo partida.json.bak porque partida."...
Actual:   "Se recupero partida.json.bak porque parti"...
   at Ors.Core.Tests.PlayerFileBackupTests.AvisoDelRespaldo_NombraElArchivoYElRespaldoCargado in...\PlayerFileBackupTests.cs:line 160

#05 Con error Ors.Core.Tests.PlayerFileBackupTests.VivoCorruptoYRespaldoConVersionNoSoportada_DaElErrorDelArchivoVivo [98 ms]
  Mensaje de error:
   Assert.Throws Failure: No exception was thrown
Expected: typeof(Ors.Core.Persistence.SaveGameException)
   at Ors.Core.Tests.PlayerFileBackupTests.VivoCorruptoYRespaldoConVersionNoSoportada_DaElErrorDelArchivoVivo in...\PlayerFileBackupTests.cs:line 184

#06 Con error Ors.Core.Tests.PlayerFileBackupTests.VivoConVersionNoSoportadaYRespaldoCorrupto_DaElErrorDelArchivoVivo [91 ms]
  Mensaje de error:
   Assert.Contains Failure: Sub-string not found
Not found: "Version de partida 99"
   at Ors.Core.Tests.PlayerFileBackupTests.VivoConVersionNoSoportadaYRespaldoCorrupto_DaElErrorDelArchivoVivo in...\PlayerFileBackupTests.cs:line 211

#07 Con error Ors.Core.Tests.PlayerFileBackupTests.VivoCorruptoSinRespaldo_DaElErrorDeHoyYConservaElArchivo [72 ms]
  Mensaje de error:
   Assert.Throws Failure: No exception was thrown
Expected: typeof(Ors.Core.Persistence.SaveGameException)
   at Ors.Core.Tests.PlayerFileBackupTests.VivoCorruptoSinRespaldo_DaElErrorDeHoyYConservaElArchivo in...\PlayerFileBackupTests.cs:line 229

#08 Con error Ors.Core.Tests.PlayerFileBackupTests.ArchivoVivoAusente_NoSeRecuperaDesdeElRespaldo [85 ms]
  Mensaje de error:
   Assert.Throws Failure: No exception was thrown
Expected: typeof(System.IO.FileNotFoundException)
   at Ors.Core.Tests.PlayerFileBackupTests.ArchivoVivoAusente_NoSeRecuperaDesdeElRespaldo in...\PlayerFileBackupTests.cs:line 253

#09 Con error Ors.Core.Tests.PlayerFileQuarantineTests.TrasRecuperarYGuardar_LaCopiaSanaSigueEnElRespaldoYElRotoQuedaApartado [104 ms]
  Mensaje de error:
   Assert.Equal Failure: Collections differ
Expected: [123, 13, 10, 32, 32,...]   (el respaldo sano)
Actual:   [123, 32, 101, 115, 116,...] (el texto roto, ya en el respaldo)
   at Ors.Core.Tests.PlayerFileQuarantineTests.TrasRecuperarYGuardar_LaCopiaSanaSigueEnElRespaldoYElRotoQuedaApartado in...\PlayerFileQuarantineTests.cs:line 91

#10 Con error Ors.Core.Tests.PlayerFileQuarantineTests.GuardadoNormal_DejaUnSoloRespaldoYSinArchivoApartado [72 ms]
  Mensaje de error:
   System.IO.FileNotFoundException: Could not find file '%LOCALAPPDATA%\Temp\ors-danado629-42bde8cc44934195848bb4ed59e1b5e7\partida.json.bak'.
   at Ors.Core.Tests.PlayerFileQuarantineTests.GuardadoNormal_DejaUnSoloRespaldoYSinArchivoApartado in...\PlayerFileQuarantineTests.cs:line 118

#11 Con error Ors.Core.Tests.PlayerFileQuarantineTests.TrasLaCuarentena_ElSiguienteGuardadoVuelveARotarElRespaldo [102 ms]
  Mensaje de error:
   Assert.Equal Failure: Collections differ
Expected: [..., 58, 32, 54, 49, 52,...]
Actual:   [..., 58, 32, 52, 49, 52,...]
   at Ors.Core.Tests.PlayerFileQuarantineTests.TrasLaCuarentena_ElSiguienteGuardadoVuelveARotarElRespaldo in...\PlayerFileQuarantineTests.cs:line 150

#12 Con error Ors.Core.Tests.PlayerFileQuarantineTests.RecuperarUnArchivo_NoApartaElGuardadoDeOtroArchivo [94 ms]
  Mensaje de error:
   System.IO.FileNotFoundException: Could not find file '%LOCALAPPDATA%\Temp\ors-danado629-5e1cd6b7bc3d4834bd2aa90627941872\carrera.json.bak'.
   at Ors.Core.Tests.PlayerFileQuarantineTests.RecuperarUnArchivo_NoApartaElGuardadoDeOtroArchivo in...\PlayerFileQuarantineTests.cs:line 178

#13 Con error Ors.Core.Tests.PlayerFileQuarantineTests.OtraLecturaQueAceptaElMismoTexto_NoDesarmaLaCuarentena [19 ms]
  Mensaje de error:
   Assert.Equal Failure: Strings differ
Expected: "partida v5 que el vuelo entiende"
Actual:   "partida v6 que el vuelo no entiende"
   at Ors.Core.Tests.PlayerFileQuarantineTests.OtraLecturaQueAceptaElMismoTexto_NoDesarmaLaCuarentena in...\PlayerFileQuarantineTests.cs:line 213
`

Cierre de cada una de las trece corridas filtradas (idéntico en las trece):

`text
No se pudo ejecutar la serie de pruebas.
Pruebas totales: 1
     Incorrecto: 1
 Tiempo total: 0,7745 Segundos
`

Verde de cierre de las dos suites juntas, sin mutación, con el árbol ya restituido
y recompilado:

`text
Correctas! - Con error:     0, Superado:    13, Omitido:     0, Total:    13, Duración: 375 ms - Ors.Core.Tests.dll (net8.0)
`

Restitución: las 13 corridas más las tres de las secciones siguientes
restauraron `PlayerFile.cs` desde los bytes leídos antes de mutar y compararon su
SHA-256: **16 de 16 idénticos**.

`text
PlayerFile.cs, SHA-256 antes de la primera mutación: 17A3256C27D600B817CD7D265ED9F8C2F6DC38EB4855AE2ECE317789A50AA017
PlayerFile.cs, SHA-256 al cerrar el barrido:         17A3256C27D600B817CD7D265ED9F8C2F6DC38EB4855AE2ECE317789A50AA017
dotnet build Ors.slnx -t:Rebuild (cierre):   1 Advertencia(s) / 0 Errores  (Tiempo transcurrido 00:00:04.24)
`

## Lo que no muerde

Ningún caso quedó sin dientes: los trece caen con la mutación de su propia regla.

Sí quedaron dos guardas sin diente, medidas y no corregidas por estar fuera de
la superficie del ítem: las dos **restauraciones de la vuelta atrás** de la
puerta, que sólo corren cuando un `File.Move` del temporal falla.

- `PlayerFile.cs:273`, `File.Move(target + DamagedSuffix, target, overwrite: true)`
  dentro del `catch` de la rama `apartarDanado`.
- `PlayerFile.cs:301`, `File.Move(target + BackupSuffix, target, overwrite: true)`
  dentro del `catch` del camino sin reemplazo atómico.

Se borró una, después la otra, y las trece pruebas siguieron verdes las dos veces:

`text
La serie de pruebas se ejecutó correctamente.
Pruebas totales: 13
     Correcto: 13
`

**Estado posterior (ítem 646): cerrado.** Las dos guardas tenían el hueco medido;
el 646 las cerró con dos casos
(`PlayerFileQuarantineTests.SiElTemporalNoLlegaALaRutaViva_ElArchivoApartadoVuelveASuLugar`
y `PlayerFileTests.SinReemplazoAtomico_SiElTemporalNoLlega_ElAnteriorVuelveASuRuta`)
y dos puntos de inyección internos en la puerta. Ni un handle sobre la ruta viva
ni un directorio sin permiso de crear alcanzan: el bloqueo que frena el `Move` del
temporal frena antes el renombre que aparta el anterior (medido en
`analisis/cambios/646-vuelta-atras.md`). El hueco queda como historia de esta
auditoría, no como deuda abierta.

## Key Learnings

- Los trece casos tienen dientes y cada uno los pierde por su propia regla: las
  ocho del respaldo fijan la asimetría (el vivo manda, el respaldo sólo si el
  vivo no valida y el respaldo sí) y las cinco de la cuarentena fijan el ciclo
  completo marca → apartado → consumo.
- La cuarentena es la parte más fina: quitar la marca, no consumirla, hacerla
  global o desarmarla con una lectura válida son cuatro defectos distintos y los
  cuatro tienen su caso, ninguno redundante.
- Lo que las dos suites **no tocaban** era la **vuelta atrás** de la puerta: las
  dos restituciones viven detrás de fallos de `File.Move` que ninguna prueba
  provocaba. Ese fue el hallazgo de esta auditoría y lo cerró el ítem 646 con dos
  casos y dos puntos de inyección internos.
