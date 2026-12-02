# C21-B2 · La matriz de `C21-B` repetida contra el árbol corregido

Segunda ejecución de la matriz de interrupción y concurrencia, **con el mismo
método y las mismas copias desechables** que `C21-B-EJECUCION.md`, contra el árbol
con `708`, `709` y `710` integrados. Unidad de **medición**: no decide el
contrato. Nada del repositorio ni del jugador se tocó.

**Método.** Arnés de consola fuera del árbol (`%TEMP%\opencode\c21r`), ensamblado
`Ors.Core.Tests` solo para los ganchos `internal`, contra una copia byte a byte de
`src/Ors.Core` (SHA-256 de `PlayerFile.cs`:
`F5EB47882B4E2B253BE803A67ACC5ED25CA4D12540BDF004634CBD4612A1B462`). Doce familias
de lector, mismo escritor real de cada una, canarios C1..C4 por hash. Todo en
`%TEMP%\opencode\c21r\data\*`. `dotnet=8.0.11`, Windows NT 10.0.26200.0, x64. Sin
escenas Godot.

---

## Las tres pérdidas medidas del `C21-B`

| pérdida | antes (`C21-B`) | ahora (`C21-B2`) | veredicto |
| --- | --- | --- | --- |
| **(a)** los 8 archivos sin lector de `.bak` destruyen la copia sana en el primer guardado | `[bak/carrera] tras-guardado-1=carrera.json.bak:6B:29948630c923... bak_es_el_roto=True` (8 de 8) | `[bak/carrera] tras-guardado-1=partida.bak:193B:0079228e5f56 \|.danado:6B:29948630c923... bak_es_el_roto=False` (12 de 12) | **desapareció** |
| **(b)** dos instancias reportan éxito las dos en 6 de 20 rondas | `ronda 1: A ok=1 B ok=1... vivo_es_A=False vivo_es_B=True C2_contenido_inicial_conservado=NO EXISTE` — 6 de 20 | `ronda 1: A ok=1 B ok=1... bak_es_A=True vivo_es_B=True ambas_presentes=True` — `ambas_reportan_exito=20/20 exito_sin_artefacto=0/20` | **desapareció** (misma sesión, misma ruta) |
| **(c)** `C4` (copia sana sostenida) no existe en `partida.json` | `[bak/partida/nave] tras-guardado-2=... C4_copia_sana_sostenida=NINGUN ARTEFECTO` | `[bak/partida/nave] tras-guardado-2=.bak:1477B:8c485fd3ccec... C4_copia_sana_sostenida=NINGUN ARTEFECTO` | **sigue**, y ahora en los **12** archivos |

**La tercera no se movió: el arreglo no la tocó.** La copia sana sobrevive el
primer guardado en los doce archivos y muere en el segundo en los doce:

`text
[bak/partida/nave]       C4_copia_sana_sostenida=NINGUN ARTEFECTO
[bak/partida/flota]      C4_copia_sana_sostenida=NINGUN ARTEFECTO
[bak/partida/mundo]      C4_copia_sana_sostenida=NINGUN ARTEFECTO
[bak/partida/tutoriales] C4_copia_sana_sostenida=NINGUN ARTEFECTO
[bak/diseno]             C4_copia_sana_sostenida=NINGUN ARTEFECTO
[bak/sistema]            C4_copia_sana_sostenida=NINGUN ARTEFECTO
[bak/piezas]             C4_copia_sana_sostenida=NINGUN ARTEFECTO
[bak/teclas]             C4_copia_sana_sostenida=NINGUN ARTEFECTO
[bak/carrera]            C4_copia_sana_sostenida=NINGUN ARTEFECTO
[bak/mejoras]            C4_copia_sana_sostenida=NINGUN ARTEFECTO
[bak/desafios]           C4_copia_sana_sostenida=NINGUN ARTEFECTO
[bak/ajustes]            C4_copia_sana_sostenida=NINGUN ARTEFECTO
`

Con un solo `.bak` que rota en cada guardado, la copia que rescató al jugador dura
exactamente un guardado. Es estructural, no un defecto de esta corrida.

---

## Los nueve fallos, uno por uno

### 1 · Archivo truncado

| | literal |
| --- | --- |
| antes | `[truncado/partida/nave] resultado=OK (21 ms): nave='Buena' fromBackup=True` · `[truncado/diseno] EXCEPCION DesignException: "El disenio guardado no es JSON valido."` · `[truncado/teclas]... Load Editor='E' (personalizado 'F8', fabrica 'E')` — 4 recuperan, 8 no |
| ahora | `[truncado/partida/nave] resultado=nave='Buena' fromBackup=True` · `[truncado/diseno] resultado=nave='Buena' fromBackup=True` · `[truncado/teclas] resultado=zoom='2' fromBackup=True` · `[truncado/ajustes] resultado=volumen=0.33 fromBackup=True` — **12 de 12** |

El `.bak` queda intacto en los doce (`despues=carrera.json.bak:193B:0079228e5f56`).
Leer no escribe.

### 2 · Archivo corrupto

| | literal |
| --- | --- |
| antes | `[corrupto/partida/nave] -> partida.json:24B:7296b69acb19 resultado=OK... fromBackup=True` ×4 · `[corrupto/diseno] EXCEPCION DesignException` ×8 · `[corrupto/semantico-carrera] resultado=OK: fondos=999999` |
| ahora | `[corrupto/partida/nave] resultado=nave='Buena' fromBackup=True` · `[corrupto/carrera] resultado=fondos=100 fromBackup=True` — **12 de 12** · `[corrupto/semantico-carrera] resultado=OK: fondos=999999` |

La corrupción semántica sigue siendo invisible: el formato no lleva hash ni
checksum. Sin cambios y sin mecanismo posible sin cambiar el formato.

### 3 · Archivo vacío

| | literal |
| --- | --- |
| antes | `[vacio/partida/nave] vivo 0B -> resultado=OK (18 ms): nave='Buena' fromBackup=True` ×4 · `[vacio/teclas] FromJson=KeyBindingsException: "El archivo de teclas esta vacio." \| Load Editor='E' (fabrica)` · 8 excepciones o fábrica |
| ahora | `[vacio/partida/nave] vivo 0B -> partida.json:0B:e3b0c44298fc resultado=nave='Buena' fromBackup=True` · `[vacio/teclas] resultado=zoom='2' fromBackup=True` — **12 de 12** |

El archivo de 0 bytes ya no llega al lector: la puerta intenta el `.bak` antes.

### 4 · Archivo gigante

| | literal |
| --- | --- |
| antes | `[gigante-valido/partida/nave] 2878B -> 2100030B... resultado=OK (25 ms): nave='Buena' fromBackup=False alloc=10308 KiB` · `[gigante-64mib/partida/nave] resultado=OK (423 ms)... alloc=320 MiB picoWS=542 MiB` |
| ahora | `[gigante-valido/partida-nave] resultado=EXCEPCION PlayerFileTooLargeException: "partida.json ocupa 2097152 bytes y el limite por archivo del jugador es 1048576 bytes (1 MiB); no se carga."` · `[gigante-64mib/partida/nave] EXCEPCION PlayerFileTooLargeException: "... 67108864 bytes..."` |
| ahora (nuevo) | `[gigante-valido/teclas] 736B -> 2097152B resultado=zoom='Equal' fromBackup=False` · `[gigante-basura/ajustes] resultado=volumen=0.8 fromBackup=False` |

El límite del `713` cierra el gigante en `partida.json` y `sistema.json`, pero
**`teclas` y `ajustes` convierten el rechazo en fábrica en silencio**
(`KeyBindingsStore.cs:199-206`, `GameSettingsStore.cs:69-75` atrapan
`IOException`, y `PlayerFileTooLargeException` hereda de `IOException`,
`PlayerFile.cs:790`). Hallazgo nuevo, fuera de los nueve.

### 5 · Versión desconocida

| | literal |
| --- | --- |
| antes | `resultado99=EXCEPCION SaveGameException: "Version de partida 99 no soportada (se aceptan de 1 a 5)."` · `[version/partida/mundo] resultado99=OK... fromBackup=False` · `[version/teclas] FromJson=KeyBindingsException... \| Load Editor='E' (fabrica)` |
| ahora | `resultado99=EXCEPCION SaveGameException: "Version de partida 99 no soportada (se aceptan de 1 a 6)."` · `resultado00=EXCEPCION... "Version de partida 0 no soportada (se aceptan de 1 a 6)."` · `[version/partida/mundo] 99 -> resultado=dificultad=Normal semilla=0 fromBackup=False` · `[version/teclas] resultado99=zoom='Equal' fromBackup=False` |

Mismo reparto: seis lectores rechazan, `mundo` y `tutoriales` aceptan un documento
con `Version: 99` sin mirarla, `teclas` cae a fábrica. El rango soportado pasó de
1..5 a **1..6**.

### 6 · Escritura a medias

| | literal |
| --- | --- |
| antes (d) | `resultado=System.IO.IOException: "inyectado: el movimiento del temporal falla"` · `despues=carrera.json:194B:171667f58123 vivoEsElOriginal=True` |
| ahora (d) | `resultado=EXCEPCION System.IO.IOException: "inyectado: el movimiento del temporal falla"` · `despues=carrera.json:193B:71a5db58b665` (la referencia) |
| antes (e) | `carrera.fondos=3821 mejoras=2 desafios.entradas=1` — carrera y mejoras nuevos, desafíos viejos, sin error visible |
| ahora (e) | `carrera.fondos=3821` · `resultado=EXCEPCION UnauthorizedAccessException: "...\desafios.json.tmp is denied."` · `despues=carrera.json:194B:00148c2566a4 \| desafios.json:41B:d0b0da430182` |

(a), (b) y (c) iguales que antes (el vivo conserva sus bytes; sin reemplazo
atómico el movimiento funciona). **La escritura multiarchivo del editor sigue
quedando inconsistente**; ahora el fallo al menos sale como excepción en el tercer
archivo (`Editor.SaveProgress` no está en el árbol, se emuló la secuencia).

### 7 · Corte a mitad del guardado

| | literal |
| --- | --- |
| antes | `=== kill_700 ms: exit=-1 live_antes=806DBAE404D9 live_despues=806DBAE404D9 intacto=True` · `carrera.json.tmp:18968576B` · `[corte/b-ventana-sin-vivo] lectura=EXCEPCION FileNotFoundException` |
| ahora | `=== kill_700 ms: matado=True exit=-1 live_antes=196B:dfd005b3dd35 live_despues=196B:dfd005b3dd35 intacto=True` · `carrera.json.tmp:19845120B` · `[tras-corte] lectura=fondos=100000` · `tras-guardar=... tmp_sobrevive=False` · `[corte/b-ventana-sin-vivo] lectura=EXCEPCION FileNotFoundException: "Could not find file '...\partida.json'."` |

Igual que antes, tres kills: **ningún byte perdido, ningún archivo a medias**. Los
estados (b) y (c) siguen dejando el contenido anterior inalcanzable cuando el vivo
falta (`bak_intacto=True` al lado), y (c) sigue descartando el `.tmp` completo
(`contenidoDelTmpSobrevive=False`).

### 8 · Dos instancias a la vez

| | literal |
| --- | --- |
| antes | `ronda 1: A ok=1 B ok=1... vivo_es_A=False vivo_es_B=True C2_contenido_inicial_conservado=NO EXISTE` · `resumen: 6 de 20 las dos reportan exito y una se pierde` · `[instancias/misma-ruta] proceso B: escrituras_ok=0 errores=40` |
| ahora | `ronda 1:... bak_es_A=True vivo_es_B=True ambas_reportan_exito=True ambas_presentes=True` · `resumen: ambas_reportan_exito=20/20 una_fallo=0/20 exito_sin_artefacto=0/20` |
| ahora (512 KiB) | `proceso A: tag=A escrituras_ok=40 vivo_distinto_de_lo_escrito=0 errores=0` · `proceso B: tag=B escrituras_ok=40 vivo_distinto_de_lo_escrito=0 errores=0` · `lectura_final=fondos=100500` |
| ahora (4 MiB) | `proceso A: escrituras_ok=0 errores=40` · `EXC... PlayerFileTooLargeException... 4194304 bytes... 1048576` · `proceso B: escrituras_ok=0 errores=40` |

**La pérdida desapareció en el caso medido** (20 de 20, y 80 escrituras de 512 KiB
sin mezcla). Dos cosas que hay que registrar:

1. A 4 MiB las dos instancias fallan **40 de 40** no por la carrera sino porque
   `EnsureLiveComplete` lee de vuelta con el límite de 1 MiB
   (`PlayerFile.cs:651`, `:757-771`): **la puerta puede escribir un archivo que
   después no puede leer**, informa fallo sobre un archivo que sí está y lo marca
   para cuarentena. Es un defecto nuevo, interacción de `710` con `713`.
2. A 512 KiB queda `danado=524288B:b20494cd0aa6`: cada proceso ve el guardado del
   otro como «cambió fuera de la puerta» (`LastGood` es por proceso,
   `PlayerFile.cs:151`) y lo cuarentena en vez de rotarlo. El `.bak` se congela y
   el `.danado` se pisa a sí mismo (`PlayerFile.cs:539`, `overwrite: true`).

### 9 · `.bak` bueno con vivo roto

| | literal |
| --- | --- |
| antes | `[bak/carrera] tras-guardado-1=carrera.json.bak:6B:29948630c923... bak_es_el_roto=True` · `[bak/teclas] lectura=OK: movidas=0 (fabrica) \| bak_es_el_roto=True` · `[bak/partida/nave] C4_copia_sana_sostenida=NINGUN ARTEFECTO` |
| ahora | `[bak/carrera] lectura=fondos=100 fromBackup=True` · `tras-guardado-1=partida.bak:193B:0079228e5f56 \|.danado:6B:29948630c923` · `bak_es_el_roto=False` · `C1_vivo_intacto=True` · `C2_copia_sana_en=carrera.json.bak` — **12 de 12** |
| ahora | `tras-guardado-2=.bak:195B:5dc268ba20f6 · C4_copia_sana_sostenida=NINGUN ARTEFECTO` — **12 de 12** |

El fallo de la matriz («los 8 destruyen la copia sana al primer guardado»)
**desapareció**: el primer guardado aparta el vivo roto y no toca el `.bak`. La
copia sana se pierde en el segundo, que es el hallazgo (c).

---

## Lo que no se pudo ejecutar, con razón

| caso | razón |
| --- | --- |
| durabilidad del renombre tras un **corte de energía** | No hay costura entre `File.Replace` (`PlayerFile.cs:612`) y el retorno del sistema, y la puerta no vuelca el directorio (0 coincidencias de `FlushFileBuffers` en `src/Ors.Core`). Límite del sistema, no del método. |
| **dos sesiones de Windows** | Crear una segunda sesión interactiva exige credenciales y privilegios que esta corrida no tiene. Se midió el mismo invariante por otra vía: dos nombres de ruta para el mismo archivo dan `mismo_cerrojo=False` (junction). |
| **pérdida a través del alias de ruta** | 20 rondas de un guardado por proceso a través de un junction dieron `ambas_reportan_exito=20/20 exito_sin_artefacto=0/20`: sin cerrojo compartido, pero sin solapamiento en la ventana. Falta la corrida de 40 escrituras concurrentes por el alias. |
| **disco lleno / ACL denegada** | Igual que en `C21-B`: se usó el temporal ocupado por un directorio, que es el mismo camino. |
| **llamadores de la escena** | `Main.cs:811`, `Main.cs:827`, `Hub.cs:118`, `Main.cs:4424` requieren `Ors.Game`; el encargo prohíbe ejecutar escenas. Se citan como fuente. |
| **archivos reales del jugador** | Prohibido: todo en `%TEMP%`. |

## Key Learnings

- El `709` movió la frontera: los ocho archivos pasan de «excepción» a «recupera
  del `.bak`» en los tres escenarios, y el `.bak` sobrevive al primer guardado.
- La carrera de dos instancias se cierra con el cerrojo (20 de 20 y 80 escrituras
  de 512 KiB sin mezcla); lo que no se cierra es la copia sana, que muere al
  segundo guardado en los doce.
- Dos defectos nuevos aparecieron al medir: la puerta escribe archivos que su
  propia lectura de vuelta rechaza por el límite de 1 MiB, y `teclas`/`ajustes`
  convierten ese rechazo en valores de fábrica sin avisar.
