# 646 · la vuelta atrás de la puerta

El 640 midió que las dos restituciones de `PlayerFile.Swap` no tenían diente:
borradas una y otra, las trece pruebas de `PlayerFileBackupTests` y
`PlayerFileQuarantineTests` seguían verdes. Esta unidad reproduce el hueco, lo
cierra con dos casos y declara por qué hubo que abrir un punto de inyección.

## 1. El hueco, reproducido

Método: se borra la restitución, se compila el proyecto de pruebas, se corre la
fila filtrada y se restituye el archivo byte a byte.

Sin la restitución del apartado (`PlayerFile.cs:273` antes de esta unidad), las
trece siguen verdes:

`text
Correctas! - Con error:     0, Superado:    13, Omitido:     0, Total:    13, Duración: 289 ms - Ors.Core.Tests.dll (net8.0)
`

Sin la restitución del camino sin reemplazo atómico (`PlayerFile.cs:301` antes de
esta unidad), igual:

`text
Correctas! - Con error:     0, Superado:    13, Omitido:     0, Total:    13, Duración: 246 ms - Ors.Core.Tests.dll (net8.0)
`

`PlayerFile.cs` volvió a su hash `17A3256C27D600B817CD7D265ED9F8C2F6DC38EB4855AE2ECE317789A50AA017`
y la recompilación con `-t:Rebuild` cerró en `1 Advertencia(s) / 0 Errores`.

## 2. Las tres opciones, medidas

Las dos restituciones solo corren cuando falla un movimiento concreto del
temporal. Se probó provocar ese fallo desde afuera antes de tocar el código.

### (a) Handle abierto sobre el destino — no alcanza

Sobre la ruta viva, `FileShare.Read` (sin permiso de borrado) bloquea **el
renombre que aparta el anterior**, que es el paso previo a la restitución del
apartado, no el movimiento del temporal:

`text
2 File.Move(vivo, vivo.danado) con handle FileShare.Read: System.Management.Automation.MethodInvocationException | Exception  "Move" with "3" argument(s): "The process cannot access the file because it is being used by another process."
2 interno: System.IO.IOException
`

Con `FileShare.Delete` el renombre pasa y el nombre liberado **acepta** el
movimiento del temporal, que es justo el que hay que hacer fallar:

`text
3a File.Move(vivo, vivo.danado) con handle FileShare.Delete: SIN ERROR
3b File.Move(temporal, ruta viva ya renombrada): SIN ERROR
`

Un handle no puede quedarse sobre un nombre que todavía no existe, y el lock que
bloquea el movimiento del temporal bloquea antes el apartado. Para la segunda
restitución el bloqueo no sirve en absoluto: la puerta solo llega ahí si
`File.Replace` lanza `PlatformNotSupportedException`, y en este volumen lanza
`IOException`, que no entra al camino de respaldo:

`text
1 File.Replace con.bak directorio: System.Management.Automation.MethodInvocationException | Exception  "Replace" with "4" argument(s): "No se puede quitar el archivo para ser reemplazado."
1 interno: System.IO.IOException
`

### (b) Directorio de sólo lectura donde va el destino — no alcanza

Con una entrada de denegación de `CreateFiles` en el directorio, el renombre que
aparta el vivo **también** falla, así que la prueba nunca llega al movimiento del
temporal; y la restitución (un renombre a un nombre libre) queda denegada por la
misma regla que el movimiento del temporal:

`text
b3 apartar el vivo al.danado: System.UnauthorizedAccessException
b4 el temporal toma la ruta viva: System.UnauthorizedAccessException
b5 la restitucion vuelve a su ruta: System.IO.FileNotFoundException
b2 FileMode.Create sobre el temporal existente: SIN ERROR
`

`b5` salió `FileNotFoundException` porque `b3` nunca movió el vivo y el `.danado`
no llegó a existir; el renombre hacia un nombre libre es el mismo caso que `b1`,
que devuelve `System.UnauthorizedAccessException`:

`text
b1 File.Move a nombre nuevo: System.UnauthorizedAccessException
`

Un directorio en la propia ruta viva tampoco sirve: `File.Exists` devuelve
`false` para un directorio y la puerta toma el camino sin vuelta atrás
(medido: `4 directorio en la ruta viva -> File.Exists: False`).

### (c) Punto de inyección — el mínimo

Queda (c), reducido a dos delegados internos con valor nulo por defecto, que en
producción hacen exactamente la llamada de antes:

- `PlayerFile.TempMoveHook` (`Action<string, string>`, nulo → `File.Move(temp, target)`):
  el único punto por el que el temporal entra a la ruta viva.
- `PlayerFile.AtomicReplaceHook` (`Action<string, string, string>`, nulo →
  `File.Replace(temp, target, backup, ignoreMetadataErrors: true)`): permite
  lanzar `PlatformNotSupportedException` sin esperar una plataforma que no la
  ofrece.

Los dos son `[ThreadStatic]` para que una prueba que los reemplaza no alcance a
otra que xUnit corre en paralelo, y cada prueba los repone en `finally`. Son
`internal` y el ensamblado de pruebas los ve por un
`InternalsVisibleTo("Ors.Core.Tests")` declarado en `PlayerFile.cs`, para no
sumar API pública de prueba.

Lo que **no** se movió: las dos restituciones siguen siendo dos `File.Move(...,
overwrite: true)` reales, en el mismo `catch` y en el mismo orden. El único
cambio de forma es que el movimiento que puede fallar pasó detrás de un
delegado.

## 3. Los dos casos

| # | suite | prueba | regla que fija | mutación | rojo observado |
|---|---|---|---|---|---|
| 1 | `PlayerFileQuarantineTests` | `SiElTemporalNoLlegaALaRutaViva_ElArchivoApartadoVuelveASuLugar` | tras apartar el dañado, si el temporal no llega a la ruta viva, el apartado vuelve a su lugar y el respaldo sano no se toca | se borra `PlayerFile.cs:311` (la restitución del apartado) | `System.IO.FileNotFoundException: Could not find file '...\partida.json'.`; `PlayerFileQuarantineTests.cs:line 261` |
| 2 | `PlayerFileTests` | `SinReemplazoAtomico_SiElTemporalNoLlega_ElAnteriorVuelveASuRuta` | sin reemplazo atómico, si el temporal no llega después de apartar el anterior al respaldo, el anterior vuelve a la ruta viva | se borra `PlayerFile.cs:339` (la restitución del camino sin reemplazo atómico) | `System.IO.FileNotFoundException: Could not find file '...\partida.json'.`; `PlayerFileTests.cs:line 184` |

Las dos suites ya estaban auditadas, así que no hay suite nueva:
`pwsh tools/cobertura-mutacion.ps1` sigue en **157 / 157**. Si se quieren las
filas en el informe de auditoría, son las dos de la tabla de arriba, en
`analisis/PRUEBAS-DIENTES-RESPALDO.md`, después de la fila 13.

Cada caso muerde por su propia regla y no por el hook: el hook solo hace fallar
el movimiento; lo que se afirma es el estado del disco después.

## 4. Evidencia de cierre

`text
Correctas! - Con error:     0, Superado:     2, Omitido:     0, Total:     2, Duración: 165 ms - Ors.Core.Tests.dll (net8.0)   (las dos nuevas)
corrida 1: Correctas! - Con error:     0, Superado:     2, Omitido:     0, Total:     2, Duración: 113 ms
corrida 2: Correctas! - Con error:     0, Superado:     2, Omitido:     0, Total:     2, Duración:  19 ms
corrida 3: Correctas! - Con error:     0, Superado:     2, Omitido:     0, Total:     2, Duración:  20 ms
corrida 4: Correctas! - Con error:     0, Superado:     2, Omitido:     0, Total:     2, Duración:  20 ms
corrida 5: Correctas! - Con error:     0, Superado:     2, Omitido:     0, Total:     2, Duración:  19 ms
Correctas! - Con error:     0, Superado:  1189, Omitido:     0, Total:  1189, Duración: 2 s - Ors.Core.Tests.dll (net8.0)
   suites con auditoria: 157 / 157
   pruebas auditadas: 483 de 1189 (40,6 %)
   483 auditadas + 706 en suites auditadas sin auditar + 0 en suites sin auditar = 1189   [OK]
`

## 5. Fragmentos de documentación

### 1. `analisis/PRUEBAS-DIENTES-RESPALDO.md` — «Lo que no muerde»

Ese documento es de sólo lectura para esta unidad. La sección describe el hueco
como abierto; después de esta unidad está cerrado, y las dos filas viven en su
tabla.

`text
archivo: analisis/PRUEBAS-DIENTES-RESPALDO.md
donde: sección «Lo que no muerde», párrafo final y viñeta de Key Learnings
antes: Sí quedaron dos guardas sin diente, medidas y no corregidas por estar fuera de la superficie del ítem: las dos restauraciones de la vuelta atrás de la puerta... Cerrarlas pide una prueba con la ruta viva retenida por un handle abierto entre el Move del dañado y el del temporal, o un punto de inyección en la puerta; ninguna de las dos existe hoy.
despues: Las dos guardas tenían el hueco medido; el ítem 646 las cerró con dos casos (`PlayerFileQuarantineTests.SiElTemporalNoLlegaALaRutaViva_ElArchivoApartadoVuelveASuLugar` y `PlayerFileTests.SinReemplazoAtomico_SiElTemporalNoLlega_ElAnteriorVuelveASuRuta`) y dos puntos de inyección internos en la puerta: ni un handle sobre la ruta viva ni un directorio sin permiso de crear alcanzan (medido en `analisis/cambios/646-vuelta-atras.md`).
`

### 2. `PRUEBAS.md` — cifras de la suite

`text
archivo: PRUEBAS.md
donde: bloque de la corrida (líneas 23, 30, 34, 41, 88, 629, 691, 692)
antes: 1187 casos en 157 suites / Superado: 1187, Omitido: 0, Total: 1187 / 1187/1187 / informa 1187 / cerrar en 1187
despues: 1189 casos en 157 suites / Superado: 1189, Omitido: 0, Total: 1189 / 1189/1189 / informa 1189 / cerrar en 1189
comando: dotnet test <repo>-worktrees\ors-vuelta-atras\tests\Ors.Core.Tests\Ors.Core.Tests.csproj
`

### 3. `PRUEBAS.md` — descripción de las dos suites

`text
archivo: PRUEBAS.md
donde: tabla de suites, filas de `PlayerFileQuarantineTests` y `PlayerFileTests`
antes: (las filas no nombran la vuelta atrás)
despues: agregar al final de la celda de descripción de las dos filas: «, y si el temporal no llega a la ruta viva la restitución deja la ruta como estaba antes del intento (ítem 646)».
`

### 4. `analisis/AUDITORIAS-POR-MUTACION.md` — bloque de recuento

El recuento sigue diciendo 1187. Lo reescribe el script, no esta unidad:

`text
comando: pwsh tools/cobertura-mutacion.ps1 -Actualizar
`

## Lo que queda fuera de este ítem

1. **`PlayerFileTests` no tiene un caso propio para el hook `TempMoveHook` en el
   camino sin archivo previo** (`Swap`, primera rama): esa rama no tiene vuelta
   atrás y no hay estado que observar, así que no se agregó un caso vacío.
2. **El camino sin reemplazo atómico no se puede recorrer en producción en esta
   plataforma**: el hook lo recorre con la misma excepción que un sistema sin
   reemplazo ofrecería. Si algún día Windows deja de ofrecer `File.Replace`, el
   caso 2 ya cubre la restitución sin cambios.
