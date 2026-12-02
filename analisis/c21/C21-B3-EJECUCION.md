# C21-B3 · Estado de la medición del ítem 733

**Sí para las tres pérdidas según B2:** el `.bak` conservó la referencia en el primer guardado (12/12), ningún guardado exitoso quedó sin artefacto (0/20 rondas) y `.bak.1` conservó la referencia tras el segundo guardado (12/12).

**No si se exige también el canario C2 original:** los bytes *anteriores a ambas escrituras* no quedaron en ningún artefacto en 20/20 rondas. No se perdió la escritura de ninguno de los dos procesos; se perdió la generación previa. Además, **R2 cae**: desapareció el respaldo de versión futura.

## Evidencia del árbol

`powershell
Select-String -LiteralPath '<repo>-worktrees\ors-matriz-c21b3\src\Ors.Core\Persistence\PlayerFile.cs' -Pattern 'PreserveRescuedCopy','LiveFile' | Select-Object LineNumber,Line
`

`text
       359             PreserveRescuedCopy(target, backupText);
       408             live = LiveFile.Open(target);
       939             return LiveFile.Verified(stream, live);
`

## Comparación

Literales históricos: `C21-B-EJECUCION.md` §§1–9, `C21-B2-EJECUCION.md` §§1–9 y `C21-R-ADVERSARIAL.md` §§1–6. Columna derecha: arnés reconstruido con los fuentes del worktree, SDK 8.0.404, sin Godot.

| antes | 711 (tras 708/709/710) | ahora (tras 724/725) |
|---|---|---|
| Truncado, diseño: `El disenio guardado no es JSON valido.` | `resultado=nave='Buena' fromBackup=True` | `truncado recuperadas=12/12` |
| Corrupto, carrera: `El estado de carrera no es JSON válido.` | `resultado=fondos=100 fromBackup=True` | `corrupto recuperadas=12/12`; `semantico fondos=999999` |
| Vacío, teclas: `Load Editor='E'` | `resultado=zoom='2' fromBackup=True` | `vacio recuperadas=12/12` |
| Gigante, partida: `alloc=320 MiB` | `PlayerFileTooLargeException` | `64MiB PlayerFileTooLargeException: partida.json ocupa 67110343 bytes y el limite por archivo del jugador es 1048576 bytes (1 MiB); no se carga.`; `gigante/ajustes OK fromBackup=False valor=0.8 vivoIntacto=True` |
| Versión: `Version de partida 99 no soportada (se aceptan de 1 a 5).` | `Version de partida 99 no soportada (se aceptan de 1 a 6).` | `99/nave SaveGameException: Version de partida 99 no soportada (se aceptan de 1 a 6).`; `asimetria nave=True mundo=False tutoriales=False` (origen en respaldo) |
| Escritura: `inyectado: el movimiento del temporal falla` | `inyectado: el movimiento del temporal falla` | `movimiento resultado=IOException: inyectado: el movimiento del temporal falla vivoEsElOriginal=True bakEsElOriginal=False`; `tripleFallo fondos=3821 mejorasNuevas=True desafiosViejos=True` |
| Corte: `live_despues=806DBAE404D9 intacto=True` | `live_despues=196B:dfd005b3dd35 intacto=True` | `kill=700 matado=True exit=-1 tmp=26030080 intacto=True fondos=4321` |
| Dos instancias: `C2_contenido_inicial_conservado=NO EXISTE` | `exito_sin_artefacto=0/20` | `512KiB ambas_reportan_exito=20/20 exito_sin_artefacto=0/20`; estado inicial: `conservado=0/20` |
| Respaldo sano, carrera: `bak_es_el_roto=True` | `bak_es_el_roto=False` | `bak recuperadas=12/12`; `C4 bak1er_identico=12/12 bak.1_segundo_identico=12/12` |
| R1: `C2_copia_sana_en=NINGUN ARTEFACTO` | `watcher=FIN watcher wrote=1` | **sostiene en el punto medido**: `R1 IOException:` |
| R2, ajustes: `volumen=0.8 (fabrica 0.8)` | `volumen=0.8 fromBackup=False`; `la_copia_futura_en=NINGUN ARTEFACTO` | **cae**: `futuro primer=True`, `futuro segundo=False`, aunque los cuatro documentos vacíos recuperan |
| R3: `escrituras_ok=0 vivo_distinto_de_lo_escrito=0 errores=40` | `mismo_cerrojo=False` | **sostiene en la sesión medida**: `mismo_cerrojo=True`; `512KiB ambas_reportan_exito=20/20 exito_sin_artefacto=0/20` |
| R4: `vivo_es_A=False vivo_es_B=True` (no mide truncamiento externo) | `exito_sin_los_bytes=3` | **sostiene en el punto medido**: `R4 IOException:` |
| R5: `C4_copia_sana_sostenida=NINGUN ARTEFACTO` | `C4_copia_sana_sostenida=NINGUN ARTEFECTO` | **sostiene**: `bak.1_segundo_identico=12/12` |
| R6: `exit=-1` · `intacto=True` | `matado=True exit=-1` · `intacto=True` | **sostiene para un archivo ante muerte del proceso**: `kill=1200 matado=True exit=-1 tmp=41426944 intacto=True fondos=4321`; durabilidad ante pérdida eléctrica: **no verificable** |

## Sondas, concurrencia y cortes

R1: `FlushCompletedHook` (tras validar y antes de rotar); R4: `LiveVerifiedHook` (tras la lectura de vuelta y antes del retorno). Cada  esperó a que **otro proceso** terminara `FileMode.Open, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete`, sin escribir bytes. La denegación dentro del  demuestra exclusión en ese punto; una concesión demostraría una ventana, no pérdida. Una denegación fuera del  no contaría.

`text
R1 IOException: The process cannot access the file '%LOCALAPPDATA%\Temp\opencode\c21b3-733h\data\c0945926213649b9aac05aea7ee1d963\sonda\carrera.json' because it is being used by another process.
R4 IOException: The process cannot access the file '%LOCALAPPDATA%\Temp\opencode\c21b3-733h\data\c0945926213649b9aac05aea7ee1d963\sonda\carrera.json' because it is being used by another process.
{}/teclas OK fromBackup=True valor=1 vivoIntacto=True
{"Version":1}/teclas OK fromBackup=True valor=1 vivoIntacto=True
{}/ajustes OK fromBackup=True valor=0.25 vivoIntacto=True
{"Version":1}/ajustes OK fromBackup=True valor=0.25 vivoIntacto=True
junction real=Ors.PlayerFile.203048E59F8F84B5AAC09F5139AB4F51 alias=Ors.PlayerFile.203048E59F8F84B5AAC09F5139AB4F51 mismo_cerrojo=True
junction512 tag=A ok=40 errores=0 primero= | tag=B ok=40 errores=0 primero= legible=OK
misma512 tag=A ok=40 errores=0 primero= | tag=B ok=40 errores=0 primero= legible=OK
misma4M tag=A ok=0 errores=40 primero=IOException | tag=B ok=0 errores=40 primero=IOException legible=PlayerFileTooLargeException: carrera.json ocupa 4194304 bytes y el limite por archivo del jugador es 1048576 bytes (1 MiB); no se carga.
distintas512 tag=A ok=40 errores=0 primero= | tag=B ok=40 errores=0 primero= legible=OK
C2 inicial=DA83E8F9E9633EC773339B396F65338F2B8CA9B2D8A8A19A687AECA8CC25C592 conservado=0/20
kill=700 matado=True exit=-1 tmp=26030080 intacto=True fondos=4321
kill=900 matado=True exit=-1 tmp=33738752 intacto=True fondos=4321
kill=1200 matado=True exit=-1 tmp=41426944 intacto=True fondos=4321
tmp_sobrevive=False
tripleKill exit=-1
tripleKill fondos=3821 mejorasNuevas=True desafiosViejos=True
huerfano lectura=OK vivoIntacto=True
fallback resultado=OK vivoEsElOriginal=False bakEsElOriginal=True
`

## SHA-256 de `.bak.1` después del segundo guardado

Cada hash coincide con el `.bak` anterior a la recuperación. El primer guardado conservó ese hash en `.bak`; el segundo rotó `.bak`, no `.bak.1`.

`text
C4/nave partida.json.bak.1=93296F4226BD6F9590EB377971EE7CE906490598B4B870C6236AE8636CDC7A4C
C4/flota partida.json.bak.1=0BD5D9D3DE8D54C4C4929BE71AFCB08A61F30C9B3C500B97956120A27DD4039F
C4/mundo partida.json.bak.1=93296F4226BD6F9590EB377971EE7CE906490598B4B870C6236AE8636CDC7A4C
C4/tutoriales partida.json.bak.1=93296F4226BD6F9590EB377971EE7CE906490598B4B870C6236AE8636CDC7A4C
C4/diseno diseno.json.bak.1=05AB41B6DE305C24A3FA4781C87E380B8866017076B0C6DA8D3D4BB6B77E2725
C4/sistema sistema.json.bak.1=2A9B166EE4308917F9E32F605B5DC0AEB081A65A7631B6B0CAA951AC0E0A5FF2
C4/piezas piezas.json.bak.1=9851D5973AC984B481B0E365FE008D60CEFC8B68892C519FC42856E19D6EFF53
C4/teclas teclas.json.bak.1=6339FD2E01CEEEA5DF5BEAF910361FB0D7EB9D9603614826C2AF90A8308004D7
C4/ajustes ajustes.json.bak.1=A242D8459CCDE113BB7BBA178C98FA4C2A8962EBC04AAC101176DB72BC2D80EA
C4/carrera carrera.json.bak.1=DA83E8F9E9633EC773339B396F65338F2B8CA9B2D8A8A19A687AECA8CC25C592
C4/mejoras mejoras.json.bak.1=FD15B968A7F91F3A3821D618A7DCD0001AC4334B17AEECA114B666C359310F52
C4/desafios desafios.json.bak.1=D0B0DA430182BAB697315AC5FC9A9278ADD5170B3E57C47B73DB2AFAE75E5DD4
`

Arnés, copias, junction y salidas completas (`salida.txt`, `extra.txt`) quedan en `%LOCALAPPDATA%\Temp\opencode\c21b3-733h`. No se usaron archivos del jugador.

## Key Learnings

- Conservar ambas escrituras confirmadas no equivale a conservar la generación previa al incidente.
- `.bak.1` conserva lo que el lector pudo rescatar; no conservó la copia futura que el lector rechazó.
- Los tres cortes conservaron el vivo individual. Matar al escritor entre archivos dejó mejoras nuevas y desafíos viejos.
