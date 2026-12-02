# C21-B · Ejecución de la matriz de interrupción y concurrencia

Unidad de **medición**, no de aceptación. Este documento registra qué pasa **hoy**
en el árbol `<repo>-worktrees\ors-c21-b` cuando se provocan de verdad los
nueve fallos de `C21-MATRIZ.md` §1. **No decide el contrato**: qué se acepta y qué
se rechaza son D1..D8 y no se responden acá.

Lo que se ejecutó, y lo que no:

- Un arnés de consola **fuera del árbol** (`%TEMP%\opencode\c21b-harness`) que
  llama a la API pública de `Ors.Core` y escribe solo en
  `%TEMP%\opencode\c21b-data\*`. No se tocó `src/`, `game/`, `tools/` ni un
  archivo del jugador. No se usó `git`. No se ejecutó ninguna escena Godot.
- El arnés se llama `Ors.Core.Tests` **solo para ensamblado**: `PlayerFile` declara
  `InternalsVisibleTo("Ors.Core.Tests")` (`PlayerFile.cs:8`) y los ganchos del
  ítem 646 (`TempMoveHook`, `AtomicReplaceHook`) son `internal`. Sin ese nombre no
  había forma de ejercer la rama sin `File.Replace` desde fuera del proyecto. El
  ensamblado no se agregó al repositorio.
- Entorno medido: `dotnet=8.0.11`, `Microsoft Windows NT 10.0.26200.0`, `x64=True`.
- Comando por fallo: `dotnet bin\Debug\net8.0\Ors.Core.Tests.dll <modo> <dir>`.
  El `dir` de cada caso está en la línea `antes=` de su bloque, debajo de
  `...\c21b-data\<modo>\<caso>\`.

## Tabla resumen

| pregunta | respuesta |
| --- | --- |
| fallos ejecutados | **9 de 9** |
| cubiertos por una prueba que afirma el resultado | **2** (escritura a medias de un archivo; `.bak` bueno con vivo roto **solo en `partida.json`**) |
| sin ninguna prueba | **2** (corte a mitad; dos instancias) |
| con cobertura parcial (fuzz que admite carga o error, o solo algunos lectores) | **5** (truncado, corrupto, vacío, gigante, versión) |
| **con pérdida de datos medida** | **3** (ver §9 y §8; y C4 en `partida.json`) |
| fallos que tumbaron el proceso | **0** del arnés; los **3 kills reales** fueron deliberados y solo mataron al escritor de scratch |
| fallos que dejaron el proceso colgado | **0** |

Pérdida de datos, con su condición exacta:

1. **Los 8 archivos sin lector de respaldo**: con un `.bak` sano y el vivo roto,
   el **primer** guardado mete el vivo roto en el `.bak` y la copia sana
   desaparece de todos los artefactos (`bak_es_el_roto=True`).
2. **Dos instancias**: un proceso reporta «guardado» y su contenido se pierde
   cuando el otro escribe después; el estado previo al incidente puede no quedar
   en ningún artefacto (`C2_contenido_inicial_conservado=NO EXISTE`).
3. **`partida.json` con `.bak` sano y vivo roto**: la copia sana sobrevive el
   primer guardado (cuarentena) y se pierde en el segundo (`C4`), que es la
   trampa que la matriz ya había señalado.

---

## 1. Archivo truncado

**Qué se hizo.** Dos guardados con el escritor real de cada lector, para que quede
un `.bak` válido; después se recortó el vivo al 60 % de sus bytes, sobre el
archivo, y se leyó con el lector de producción.

`text
[truncado/partida/nave]  recortar el vivo al 60% -> partida.json:1726B:b64ec270f7db
  resultado=OK (21 ms): nave='Buena' fromBackup=True
  despues=partida.json.bak:2878B:fd3c62d18022 | partida.json:1726B:b64ec270f7db
[truncado/partida/flota] resultado=OK (3 ms): naves=1 fromBackup=True
[truncado/partida/mundo] resultado=OK (3 ms): dificultad=Normal semilla=0 fromBackup=True
[truncado/partida/tutoriales] resultado=OK (1 ms): tutoriales=0 fromBackup=True
[truncado/diseno]  EXCEPCION Ors.Core.Persistence.DesignException: "El disenio guardado no es JSON valido."
  (inner System.Text.Json.JsonException: "Expected depth to be zero at the end of the JSON payload.
   There is an open JSON object or array that should be closed. Path: $.Parts[4] | LineNumber: 28 | BytePositionInLine: 6.")
[truncado/sistema] EXCEPCION Ors.Core.World.SolarSystemException: "El archivo del sistema no es JSON valido."
  (inner... Path: $.Bodies[22].SphereOfInfluenceMultiplier | LineNumber: 468 | BytePositionInLine: 37.)
[truncado/piezas]  EXCEPCION Ors.Core.Parts.PartLibraryException: "El archivo de piezas no es JSON valido."
  (inner... Path: $.Parts[18].Id | LineNumber: 437 | BytePositionInLine: 23.)
[truncado/teclas]  FromJson=Ors.Core.Settings.KeyBindingsException: "El archivo de teclas no es JSON valido."
  | Load Editor='E' (personalizado 'F8', fabrica 'E')
[truncado/carrera] EXCEPCION Ors.Core.Career.CareerException: "El estado de carrera no es JSON válido."
[truncado/mejoras] EXCEPCION Ors.Core.Career.CareerException: "El progreso de mejoras no es JSON válido."
[truncado/desafios] EXCEPCION Ors.Core.Challenges.ChallengeException: "El progreso de desafíos no es JSON válido."
[truncado/ajustes] resultado=OK (1 ms): volumen=0.8 (fabrica 0.8)
`

- **Cobertura actual.** Parcial. El truncado solo vive en el corpus de fuzz
  (`FuzzCorpus.cs:54-55`, cortes al 60 % y 50 %) y esas campañas **admiten carga
  o excepción controlada**, así que no afirman el veredicto. El rechazo dedicado
  existe para contenido **corrupto**, no truncado: `VesselDesignTests.cs:122`,
  `SolarSystemLoaderTests.cs:496`, `PartLibraryTests.cs:242`,
  `KeyBindingsTests.cs:445`, y la puerta en `PlayerFileBackupTests.cs:68`.
- **Efecto en los datos.** Ninguno: leer no escribe. El vivo queda con los bytes
  recortados y el `.bak` con el guardado anterior íntegro en los 12 casos.
- **Prueba que falta.** Una por lector de `ReadWorld` y `ReadTutorials` con el
  archivo truncado en disco y aserción de rechazo; hoy solo los toca el fuzz.

## 2. Archivo corrupto

**Qué se hizo.** Igual que §1, escribiendo `{ esto no es una partida` (24 B) como
vivo, y además un caso de **corrupción semántica**: `Funds` 4321 → 999999, que
sigue siendo JSON válido.

`text
[corrupto/partida/nave]  -> partida.json:24B:7296b69acb19  resultado=OK (20 ms): nave='Buena' fromBackup=True
[corrupto/partida/flota] -> naves=1 fromBackup=True
[corrupto/partida/mundo] -> dificultad=Normal semilla=0 fromBackup=True
[corrupto/partida/tutoriales] -> tutoriales=0 fromBackup=True
[corrupto/diseno]  EXCEPCION... DesignException: "El disenio guardado no es JSON valido."
  (inner... "'e' is an invalid start of a property name. Expected a '\"'. Path: $ | LineNumber: 0 | BytePositionInLine: 2.")
[corrupto/sistema] EXCEPCION... "El archivo del sistema no es JSON valido."
[corrupto/piezas]  EXCEPCION... "El archivo de piezas no es JSON valido."
[corrupto/teclas]  FromJson=KeyBindingsException: "El archivo de teclas no es JSON valido." | Load Editor='E' (personalizado 'F8', fabrica 'E')
[corrupto/carrera] EXCEPCION... "El estado de carrera no es JSON válido."
[corrupto/mejoras] EXCEPCION... "El progreso de mejoras no es JSON válido."
[corrupto/desafios] EXCEPCION... "El progreso de desafíos no es JSON válido."
[corrupto/ajustes] resultado=OK (0 ms): volumen=0.8 (fabrica 0.8)
[corrupto/semantico-carrera] accion=cambiar un digito: Funds 4321 -> 999999 (sigue siendo JSON valido)
  resultado=OK (0 ms): fondos=999999
`

- **Cobertura actual.** Parcial. El contenido corrupto sí está probado en
  `PersistenceTests.cs:177` (texto, no archivo), `PlayerFileBackupTests.cs:68` y
  `:98` (archivo real), y en los cinco lectores de arriba. La **corrupción
  semántica** no tiene mecanismo ni prueba: el formato no lleva hash ni checksum,
  y `SaveGame.Load` valida rangos y finitud (`SaveGame.cs:1031-1048`), no
  integridad.
- **Efecto en los datos.** Ninguno por bytes. Pero el archivo válido con
  `Funds: 999999` **se acepta**: la pérdida no es de bytes, es de verdad del
  contenido, y ningún lector puede detectarla.
- **Prueba que falta.** Ninguna puede probar integridad sin cambiar el formato;
  sí falta la prueba por lector del rechazo de texto corrupto en `ReadWorld` y
  `ReadTutorials` (hoy solo campañas de fuzz).

## 3. Archivo vacío

**Qué se hizo.** Dos guardados, después el vivo a **0 bytes** sobre el disco
(mismo nombre, archivo existente), y lectura con el lector real.

`text
[vacio/partida/nave]  vivo 0B -> resultado=OK (18 ms): nave='Buena' fromBackup=True
[vacio/partida/flota] -> OK (4 ms): naves=1 fromBackup=True
[vacio/partida/mundo] -> OK (3 ms): dificultad=Normal semilla=0 fromBackup=True
[vacio/partida/tutoriales] -> OK (1 ms): tutoriales=0 fromBackup=True
[vacio/diseno]  EXCEPCION... DesignException: "El disenio guardado no es JSON valido."
  (inner... "The input does not contain any JSON tokens. Expected the input to start with a valid JSON token,
   when isFinalBlock is true. Path: $ | LineNumber: 0 | BytePositionInLine: 0.")
[vacio/sistema] EXCEPCION... "El archivo del sistema no es JSON valido." (inner: mismo mensaje de STJ)
[vacio/piezas]  EXCEPCION... "El archivo de piezas no es JSON valido." (inner: mismo mensaje de STJ)
[vacio/teclas]  OK (1 ms): FromJson=KeyBindingsException: "El archivo de teclas esta vacio." | Load Editor='E' (personalizado 'F8', fabrica 'E')
[vacio/carrera] EXCEPCION... "El estado de carrera no es JSON válido." (inner: mismo mensaje de STJ)
[vacio/mejoras] EXCEPCION... "El progreso de mejoras no es JSON válido." (inner: mismo mensaje de STJ)
[vacio/desafios] EXCEPCION... "El progreso de desafíos no es JSON válido." (inner: mismo mensaje de STJ)
[vacio/ajustes] resultado=OK (0 ms): volumen=0.8 (fabrica 0.8)
`

- **Cobertura actual.** Parcial, y débil. Solo `KeyBindingsTests.cs:856` y `:866`
  afirman el mensaje «está vacío», y lo hacen pasando **texto** (`"   "` y
  `"null"`), no un archivo de 0 bytes: `grep` de `WriteAllBytes|Array.Empty<byte>`
  en `tests/` da **0 coincidencias**. Ningún lector abre hoy un archivo de 0 bytes
  en una prueba.
- **Efecto en los datos.** Ninguno: leer no escribe y el `.bak` queda intacto.
  Solo `teclas` mostró un mensaje propio de «vacío» con el archivo de 0 bytes; la
  flota tiene el suyo (`FleetSave.cs:161-164`) pero la puerta recuperó del `.bak`
  antes de exponerlo, y los demás dan el mensaje de JSON inválido.
- **Prueba que falta.** Un archivo de 0 bytes real por lector, con el mensaje que
  corresponda.

## 4. Archivo gigante

**Qué se hizo.** Tres variantes sobre disco: (a) archivo válido + 2 MiB de
espacios de cola; (b) 2 MiB de `x`; (c) `partida.json` válido + 64 MiB de
espacios.

`text
[gigante-valido/partida/nave] 2878B -> 2100030B (2 MiB de espacios de cola)
  resultado=OK (25 ms): nave='Buena' fromBackup=False  alloc=10308 KiB
[gigante-valido/sistema] 21841B -> 2118993B  resultado=OK (14 ms): cuerpos=40
[gigante-valido/teclas] 741B -> 2097893B  resultado=OK (20 ms): FromJson=OK Editor='F8' | Load Editor='F8' (personalizado 'F8', fabrica 'E')
[gigante-valido/ajustes] 261B -> 2097413B  resultado=OK (13 ms): volumen=0.33 (fabrica 0.8)
[gigante-basura/partida/nave] 2097152B de 'x'
  EXCEPCION (11 ms) SaveGameException: "La partida guardada no es JSON valido."
  (inner... "'x' is an invalid start of a value. Path: $ | LineNumber: 0 | BytePositionInLine: 0.")  alloc=10294 KiB
[gigante-basura/ajustes] 2097152B de 'x'  resultado=OK (7 ms): volumen=0.8 (fabrica 0.8)
[gigante-64mib/partida/nave] semilla=2878B -> 67111742B (64 MiB de espacios de cola)
  resultado=OK (423 ms): nave='Buena' fromBackup=False  alloc=320 MiB  picoWS=542 MiB
`

- **Cobertura actual.** Parcial. Las familias `gigante-valido` y
  `gigante-basura` existen en todas las campañas (`FuzzCorpus.cs:58-59`) pero el
  tope del corpus es **1 MiB** (`FuzzCorpus.cs:30`), y la campaña no afirma un
  veredicto. No hay ninguna prueba con un archivo mayor a 1 MiB.
- **Efecto en los datos.** Ninguno: no hay tope y el archivo válido se acepta; el
  inválido se rechaza por JSON, no por tamaño. Medido: 64 MiB cuestan **320 MiB
  de asignación** y **542 MiB de pico de working set** para un `partida.json` de
  2878 B reales.
- **Prueba que falta.** Decidir el tope (D6) y probarlo; hoy no hay ningún límite
  en producción (`PlayerFile.cs:178` lee con `File.ReadAllText`).

## 5. Versión desconocida

**Qué se hizo.** Un guardado solo (sin `.bak` a propósito) y `"Version"` reescrita
a **99** y a **0**, más el caso de asimetría con `.bak` válido.

`text
[version/partida/nave]   resultado99=EXCEPCION SaveGameException: "Version de partida 99 no soportada (se aceptan de 1 a 5)."
                         resultado00=EXCEPCION... "Version de partida 0 no soportada (se aceptan de 1 a 5)."
[version/partida/flota]  resultado99=EXCEPCION FleetSaveException: "La flota guardada tiene la version de partida 99, no soportada (se aceptan de 1 a 5)."
[version/partida/mundo]  resultado99=OK (4 ms): dificultad=Normal semilla=0 fromBackup=False
[version/partida/tutoriales] resultado99=OK (1 ms): tutoriales=0 fromBackup=False
[version/diseno]  EXCEPCION DesignException: "Version de disenio 99 no soportada (se aceptan de 1 a 2)."
[version/sistema] EXCEPCION SolarSystemException: "Version de sistema 99 no soportada (se esperaba 1)."
[version/piezas]  EXCEPCION PartLibraryException: "Version de piezas 99 no soportada (se esperaba 1)."
[version/teclas]  FromJson=KeyBindingsException: "Version de teclas 99 no soportada (se esperaba 1)." | Load Editor='E' (personalizado 'F8', fabrica 'E')
[version/carrera] EXCEPCION CareerException: "Versión de carrera 99 no soportada (se esperaba 1)."
[version/mejoras] EXCEPCION CareerException: "Versión de mejoras 99 no soportada (se esperaba 1)."
[version/desafios] EXCEPCION ChallengeException: "Versión de progreso de desafíos 99 no soportada (se esperaba 1)."
[version/ajustes] el archivo no declara Version; no hay nada que reescribir
[version/tutorialprogress] EXCEPCION TutorialException: "Versión de progreso de tutoriales 99 no soportada (se esperaba 1)."
[version/asimetria] vivo Version=99 (300000 no soportada) y.bak valido (v5)
  nave=OK (3 ms): nave='Vieja' fromBackup=True
  mundo=OK (0 ms): dificultad=Normal semilla=0 fromBackup=False
  tutoriales=OK (0 ms): tutoriales=0 fromBackup=False
`

- **Cobertura actual.** Parcial. Rechazo dedicado en seis lectores:
  `PersistenceTests.cs:227`, `FleetSaveTests.cs:616`, `VesselDesignTests.cs:141`,
  `SolarSystemLoaderTests.cs:504`, `PartLibraryTests.cs:258`,
  `KeyBindingsTests.cs:411-418`. **Carrera, mejoras y desafíos solo aparecen como
  familia de fuzz** (`FuzzCareerTests.cs:70` trae `version-cero`) y la campaña
  admite carga o excepción; **tutoriales y ajustes no tienen control** dedicado.
- **Efecto en los datos.** En la asimetría medida, el vuelo sale del `.bak`
  (`nave='Vieja'`) y el mundo y los tutoriales del archivo rechazado
  (`fromBackup=False`): un solo incidente con dos fuentes. Eso es estado
  inconsistente, no pérdida de bytes.
- **Prueba que falta.** Rechazo dedicado de carrera, mejoras y desafíos; la
  asimetría de §1.2 con una prueba que la recorra.

## 6. Escritura a medias

**Qué se hizo.** Cuatro fallos reales de la puerta y la secuencia multiarchivo del
editor.

`text
[escritura/a-temporal-ocupado].tmp ocupado por un directorio
  antes=carrera.json:194B:7a25ee82fbfa  dir=carrera.json.tmp/ | carrera.json:194B:7a25ee82fbfa
  resultado=EXCEPCION (1 ms) System.UnauthorizedAccessException:
    "Access to the path '...\carrera.json.tmp' is denied."
  despues=carrera.json.tmp/ | carrera.json:194B:7a25ee82fbfa
[escritura/b-vivo-bloqueado] el vivo abierto con FileShare.None
  antes=carrera.json.bak:194B:171667f58123 | carrera.json:194B:e8dc05fafe3c
  resultado=EXCEPCION (2 ms) System.IO.IOException:
    "The process cannot access the file because it is being used by another process."
  despues=carrera.json.bak:194B:171667f58123 | carrera.json:194B:e8dc05fafe3c
[escritura/c-sin-reemplazo-atomico] AtomicReplaceHook lanza PlatformNotSupportedException
  resultado=OK: escrito
  despues=carrera.json.bak:194B:171667f58123 | carrera.json:194B:e8dc05fafe3c  bakEsElOriginal=True
[escritura/d-sin-reemplazo-y-movimiento-roto] PNSE + el movimiento del temporal falla
  resultado=System.IO.IOException: "inyectado: el movimiento del temporal falla"
  despues=carrera.json:194B:171667f58123  vivoEsElOriginal=True
[escritura/e-multiarchivo] secuencia de Editor.SaveProgress cortada tras mejoras
  carrera.fondos=3821 mejoras=2 desafios.entradas=1
  despues=carrera.json.bak:194B:7a25ee82fbfa | carrera.json:194B:50e19e85fb1a
        | desafios.json:178B:77db7a61312a | mejoras.json.bak:71B:8c9853787021 | mejoras.json:95B:3ce6d6d9092e
`

- **Cobertura actual.** **Cubierto para el archivo único**, contra lo que dice la
  matriz: la rama sin `File.Replace` **sí** tiene prueba hoy en
  `PlayerFileTests.cs:159-188` (PNSE + `TempMoveHook` que falla), y además
  `:111-129` (temporal ocupado), `:132-150` (intercambio que falla) y `:344-359`
  (carrera). El hueco real es la **escritura multiarchivo**: `grep` de
  `SaveProgress` en `tests/` da 0 coincidencias.
- **Efecto en los datos.** Ninguno en (a), (b), (c) y (d): el vivo conserva sus
  bytes. En (d) el `.bak` se consume al restituir el anterior, así que después del
  fallo hay vivo y no hay respaldo. En (e) el estado queda inconsistente **sin
  error visible**: carrera y mejoras nuevos, desafíos viejos.
- **Prueba que falta.** La secuencia de `Editor.SaveProgress`
  (`Editor.cs:2125-2130`) cortada entre la segunda y la tercera escritura.

## 7. Corte a mitad del guardado

**Qué se hizo.** Cuatro estados post-corte armados sobre disco y **tres kills
reales** del proceso escritor a mitad de `PlayerFile.Write`.

Estados post-corte:

`text
[corte/a-tmp-huerfano] vivo valido +.tmp parcial de 31 bytes
  antes=partida.json.tmp:31B:b4aa9e0f03ec | partida.json:2878B:fd3c62d18022
  lectura=OK (23 ms): nave='Buena' fromBackup=False
  tras-leer=... vivo_intacto=True
  tras-guardar=partida.json.bak:2878B:fd3c62d18022 | partida.json:2882B:917b6aee358d  tmpSobrevive=False
[corte/b-ventana-sin-vivo] vivo ausente +.bak valido (la ventana que documenta PlayerFile.cs:322-341)
  antes=partida.json.bak:2878B:f2abc989ca8a
  lectura=EXCEPCION (2 ms) System.IO.FileNotFoundException: "Could not find file '...\partida.json'."
  tras-leer=partida.json.bak:2878B:f2abc989ca8a  bak_intacto=True
[corte/c-tmp-completo-sin-vivo] vivo ausente +.tmp completo y valido
  lectura=EXCEPCION (0 ms) System.IO.FileNotFoundException: "Could not find file '...\partida.json'."
  tras-leer=...  tmp_intacto=True
  tras-guardar=partida.json:2882B:917b6aee358d  contenidoDelTmpSobrevive=False
[corte/d-danado-acumulado] recuperar del.bak y guardar tres veces
  tras-guardado-1=partida.json.bak:2878B:fd3c62d18022 | partida.json.danado:6B:29948630c923 | partida.json:2876B:15aa3b008a92
  tras-guardado-3=partida.json.bak:2877B:7a8fc368ef74 | partida.json.danado:6B:29948630c923 | partida.json:2865B:d1ddd7811911
`

Kill real (tres corridas, vivo válido de 196 B, escritura de 128 MiB
interrumpida con `Process.Kill`):

`text
=== kill_700 ms: exit=-1 live_antes=806DBAE404D9 live_despues=806DBAE404D9 intacto=True
  carrera.json:196B
  carrera.json.tmp:18968576B
[tras-corte] lectura=OK (34 ms): fondos=100001
  tras-leer=... tmp_intacto=True
  tras-guardar=carrera.json.bak:196B:806dbae404d9 | carrera.json:194B:512dc25c2261  tmp_sobrevive=False
=== kill_900 ms:... carrera.json.tmp:26726400B   intacto=True
=== kill_1200 ms:... carrera.json.tmp:39559168B  intacto=True
`

Kill real de la secuencia multiarchivo (corte entre `PASO2` y `PASO3`):

`text
=== triple kill_1200 ms matado=True exit=-1
  log: BASE carrera.json:194B:7a25ee82fbfa | desafios.json:178B:77db7a61312a | mejoras.json:71B:8c9853787021
  log: PASO1 carrera
  log: PASO2 mejoras
  carrera=OK (29 ms): fondos=3821 misiones=7
  mejoras=OK (3 ms): mejoras=2
  desafios=OK (7 ms): entradas=1
`

- **Cobertura actual.** **Sin prueba.** `grep` de `TempSuffix` en `tests/` solo
  encuentra el temporal usado como **bloqueo** (`PlayerFileTests.cs:120`, `:352`),
  nunca un `.tmp` huérfano preexistente. La ventana sin vivo no tiene prueba más
  que `PlayerFileBackupTests.cs:240`, que afirma que la ausencia **no** recupera.
- **Efecto en los datos.** Ninguno por bytes, y el mecanismo funciona: el vivo
  **nunca** se trunca, la lectura posterior es OK y el siguiente guardado reusa el
  temporal. Pero los estados (b) y (c) dejan el contenido anterior
  **inalcanzable** cuando el vivo falta: los dos dan `FileNotFoundException` con el
  `.bak` intacto al lado, y (c) además pierde el `.tmp` completo en el guardado
  siguiente. `.danado` no se acumula: se sobrescribe (`overwrite: true`) y nunca
  se borra.
- **Prueba que falta.** Destino del `.tmp` huérfano (adoptar, borrar o ignorar) y
  la ventana sin vivo; la durabilidad del renombre no se mide acá (§10).

## 8. Dos instancias a la vez

**Qué se hizo.** Dos procesos reales del arnés contra la misma ruta: (a) 40
escrituras de ~4 MiB cada uno; (b) **10 rondas** de un solo guardado por proceso,
que es el caso del incidente del 01/12; (c) control con rutas distintas.

`text
[instancias/misma-ruta] dos procesos, misma ruta, 40 escrituras de ~4 MiB cada uno   (corrida i5)
  proceso A: FIN tag=A escrituras_ok=16 vivo_distinto_de_lo_escrito=0 errores=24
    EXC escritura i=2 System.IO.IOException: "The process cannot access the file
      '...\carrera.json.tmp' because it is being used by another process."
  proceso B: FIN tag=B escrituras_ok=0 vivo_distinto_de_lo_escrito=0 errores=40
  despues=carrera.json.bak:4194501B:17ffa7a84ce7 | carrera.json:4194501B:4fc013104b98
  lectura_final=OK (27 ms): fondos=100040 misiones=40
  C2_contenido_inicial_conservado=NO EXISTE EN NINGUN ARTEFACTO
[instancias/misma-ruta] la corrida i4 dio A ok=19/err=21 y B ok=0/err=40, mismo desenlace
[instancias/un-guardado ronda 1]   (corrida i5: las dos reportan exito)
  proceso A: FIN tag=A escrituras_ok=1... errores=0
  proceso B: FIN tag=B escrituras_ok=1... errores=0
  despues=carrera.json.bak:196B:806dbae404d9 | carrera.json:196B:a92760ae0fb2
  vivo_es_A=False vivo_es_B=True  C2_contenido_inicial_conservado=NO EXISTE
[instancias/un-guardado ronda 2]   (corrida i5: una falla)
  proceso A: FIN tag=A escrituras_ok=1... errores=0
  proceso B: FIN tag=B escrituras_ok=0... errores=1
    EXC escritura i=1 System.IO.IOException: "The process cannot access the file
      '...\carrera.json.tmp' because it is being used by another process."
  vivo_es_A=True vivo_es_B=False  C2_contenido_inicial_conservado=...\carrera.json.bak
[instancias/un-guardado ronda 10]  (corrida i5: la excepcion no nombra la ruta)
  proceso A: FIN tag=A escrituras_ok=0... errores=1
    EXC escritura i=1 System.IO.IOException: "The process cannot access the file
      because it is being used by another process."
  proceso B: FIN tag=B escrituras_ok=1... errores=0
[instancias/rutas-distintas] control
  proceso A: FIN tag=A escrituras_ok=40... errores=0
  proceso B: FIN tag=B escrituras_ok=40... errores=0
`

Veinte rondas en dos corridas completas (i4 e i5): en **6** las dos instancias
reportaron éxito y en **14** una recibió `IOException` sobre el temporal
compartido. En ninguna el vivo quedó mezclado ni ilegible: siempre fue
exactamente el contenido de uno de los dos procesos.

- **Cobertura actual.** **Sin prueba.** `grep` de `Mutex|SingleInstance` en `src/`
  y `game/` da **0 coincidencias**; la única exclusión es `FileShare.None` sobre
  el temporal (`PlayerFile.cs:270`), que dura lo que dura la escritura. En
  `tests/` no hay ninguna prueba con dos procesos.
- **Efecto en los datos.** **Pérdida medida.** De las 20 rondas de un guardado por
  proceso, en **6 las dos instancias reportaron éxito** y aun así el vivo quedó con
  el contenido de una y el `.bak` con el de la otra: el guardado de un proceso
  nunca se lee de vuelta aunque ese proceso lo dio por bueno, y el contenido previo
  al incidente **no quedó en ningún artefacto**
  (`C2_contenido_inicial_conservado=NO EXISTE`). En las otras **14**, una instancia
  recibió `IOException` sobre el temporal compartido, la otra ganó y el `.bak`
  conservó el estado previo. En la prueba de 40 escrituras, el proceso B no publicó
  ninguna en las dos corridas (0 de 40) y el vivo final fue legible
  (`fondos=100040`), sin contenido mezclado.
- **Prueba que falta.** Todas: no hay árbitro (D5) ni reproducción.

## 9. `.bak` bueno con vivo roto

**Qué se hizo.** Por cada una de las 12 familias de lector (11 archivos; cuatro
familias comparten `partida.json`): v1 válido con el escritor real, v2 = el mismo
documento con un espacio de cola por la puerta (para que los bytes difieran y el
`.bak` sea identificable), vivo corrompido con `{ roto`, y después la lectura real
y dos guardados. Canario C1..C4 por hash.

`text
[bak/partida/nave] archivo=partida.json
  antes: vivo=e930043fff51 bak=75761e04e797 (bak==v1: True)
  lectura=OK (18 ms): nave='Nueva' fromBackup=True
  C1_vivo_intacto=True  C2_copia_sana_en=partida.json.bak
  tras-guardado-1=partida.json.bak:2880B:75761e04e797 | partida.json.danado:6B:29948630c923 | partida.json:2882B:3261e301efeb
    C2_copia_sana_en=partida.json.bak  bak_es_el_roto=False
  tras-guardado-2=partida.json.bak:2882B:3261e301efeb | partida.json.danado:6B:29948630c923 | partida.json:2883B:df3397ed09ea
    C4_copia_sana_sostenida=NINGUN ARTEFACTO
[bak/carrera] archivo=carrera.json
  lectura=EXCEPCION (1 ms) Ors.Core.Career.CareerException: "El estado de carrera no es JSON válido."
  C1_vivo_intacto=True  C2_copia_sana_en=carrera.json.bak
  tras-guardado-1=carrera.json.bak:6B:29948630c923 | carrera.json:196B:209a3d13dd53
    C2_copia_sana_en=NINGUN ARTEFACTO  bak_es_el_roto=True
[bak/diseno] lectura=EXCEPCION DesignException... | bak_es_el_roto=True tras el primer guardado
[bak/sistema] lectura=EXCEPCION SolarSystemException... | bak_es_el_roto=True
[bak/piezas] lectura=EXCEPCION PartLibraryException... | bak_es_el_roto=True
[bak/teclas] lectura=OK: movidas=0 (fabrica) | bak_es_el_roto=True
[bak/mejoras] lectura=EXCEPCION CareerException... | bak_es_el_roto=True
[bak/desafios] lectura=EXCEPCION ChallengeException... | bak_es_el_roto=True
[bak/ajustes] lectura=OK: volumen=0.8 (fabrica) | bak_es_el_roto=True
`

- **Cobertura actual.** **Cubierto en `partida.json`**: `PlayerFileBackupTests.cs:68`,
  `:98`, `:133`, `:172`, `:196`, `:219`, `:240` y `PlayerFileQuarantineTests.cs:72`,
  `:109`, `:135`, `:164`, `:196`. **Sin prueba en los otros 8**, que además no
  tienen lector de respaldo.
- **Efecto en los datos.** **Pérdida medida en los 8.** La lectura rechaza (o cae
  a fábrica en `teclas` y `ajustes`) y el `.bak` está sano, pero el **primer**
  guardado mete el vivo roto en el `.bak`: `bak_es_el_roto=True` y
  `C2_copia_sana_en=NINGUN ARTEFACTO`. No hay cuarentena posible porque la marca
  `BrokenLive` solo la pone `PlayerFile.Read` (`PlayerFile.cs:208`), y esos ocho
  lectores no pasan por la puerta. En `partida.json` la copia sobrevive el primer
  guardado (`.danado` aparta el roto) y se pierde en el segundo (`C4`).
- **Prueba que falta.** El veredicto por hash para los ocho archivos sin lector de
  respaldo, y la regla de cuarentena fuera de `partida.json` si D2 la extiende.

---

## 10. Lo que no se pudo ejecutar, con razón

| caso | razón |
| --- | --- |
| durabilidad del renombre tras un **corte de energía** (flush del directorio) | No hay costura de inyección entre `File.Replace` y el regreso del sistema: sin cortar la energía no se puede observar. `PlayerFile.cs` no hace `Flush` del directorio y ninguna prueba lo cubre. |
| **disco lleno** o **permiso denegado** de punta a punta | No se llenó el volumen ni se cambió una ACL. Se usó el temporal ocupado por un directorio, que es el mismo camino que ya usa `PlayerFileTests.cs:120`. |
| degradación del **llamador de juego** para carrera, mejoras, desafíos, sistema y diseño | Vive en `Main.cs:788-816`, `Editor.cs:2063-2070`, `Hub.cs:118-129` y `Main.cs:580-586`, que requieren Godot y ensamblado de `Ors.Game`. El encargo prohíbe ejecutar escenas; se midió el lector del núcleo y se cita el `catch` del llamador. |
| la **ventana sin archivo vivo** de la rama no atómica *en producción* | En Windows `File.Replace` existe y esa rama no corre; se midió el estado equivalente (vivo ausente + `.bak` válido) armado sobre disco. |
| dos instancias sobre el **archivo real del jugador** | Prohibido por el encargo: se usó `%TEMP%`. Un `.danado` de 6 B y un `.tmp` parcial de 39 MB son de scratch. |
| `.bak` escrito por una **compilación más nueva** | Requiere una segunda compilación con otro `CurrentVersion`; no se compiló una copia alternativa. La matriz lo deja en R20. |

## Key Learnings

- La recuperación del 626 resolvió **un archivo**, no el contrato: en los ocho
  lectores que no pasan por la puerta, el `.bak` sano se destruye en el **primer**
  guardado, medido por hash y no por lectura del código.
- El fuzz no mide veredictos: truncado, vacío y gigante existen como familias pero
  la campaña admite carga o error, así que ninguno de esos tres fallos tiene una
  prueba que falle si el lector cambia de opinión.
- Los estados post-corte no pierden bytes y aun así dejan al jugador sin partida:
  con el vivo ausente, el `.bak` intacto al lado no se abre, y el `.tmp` completo
  se descarta en el guardado siguiente.
