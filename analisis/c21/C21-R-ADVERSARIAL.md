# C21-R · Revisión adversarial de las correcciones de persistencia (711 = 707-R)

Unidad de **revisión**, no de aceptación. Revisa el árbol corregido de
`<repo>-worktrees\ors-adversarial-711` con `708` (puerta de escritura), `709`
(los ocho lectores) y `710` (no informar éxito) integrados. Quien escribe no
escribió esas tres unidades. No se modificó una línea de `src/`, `tests/`,
`game/`, `tools/` ni de los archivos del jugador.

**Método.** Arnés de consola fuera del árbol
(`%TEMP%\opencode\c21r\harness`, ensamblado `Ors.Core.Tests` solo para alcanzar
los ganchos `internal` de `PlayerFile.cs:189-217`), contra una copia **byte a
byte** de `src/Ors.Core` (SHA-256 de `PlayerFile.cs`
`F5EB47882B4E2B253BE803A67ACC5ED25CA4D12540BDF004634CBD4612A1B462`, igual en la
copia y en el worktree). Todas las pruebas escriben en
`%TEMP%\opencode\c21r\data\*`. Entorno: `dotnet=8.0.11`,
`Microsoft Windows NT 10.0.26200.0`, x64. No se ejecutó ninguna escena Godot.

**Resultado en una línea.** El `708` cierra el caso secuencial y el `709` cierra
los ocho lectores, pero **el requisito 1 cae bajo carrera**, **el 4 cae ante un
escritor ajeno** y **el 5 cae en los doce archivos**. Lo que sigue es el detalle,
con el literal de cada corrida.

---

## 1 · R1 «nunca sobrescribir una copia válida» — **CAE**

### 1.1 Lo que sí sostiene (caso secuencial)

Vivo roto + `.bak` sano, en las doce familias: el primer guardado **no** toca el
`.bak`; aparta el vivo roto como `.danado`.

`text
[bak/carrera] archivo=carrera.json
  lectura=fondos=100 fromBackup=True
  tras-guardado-1=partida.bak:193B:0079228e5f56 |.danado:6B:29948630c923 | vivo:195B:5dc268ba20f6
    bak_es_el_roto=False  copia_sana_en=carrera.json.bak
[bak/sistema] lectura=cuerpos=2 fromBackup=True   bak_es_el_roto=False
[bak/diseno]  lectura=nave='Buena' fromBackup=True bak_es_el_roto=False
[bak/ajustes] lectura=volumen=0.33 fromBackup=True bak_es_el_roto=False
`

`bak_es_el_roto=False` en **12 de 12**; `.danado:6B:29948630c923` es `{ roto`.
La comprobación de `PlayerFile.cs:351` (`ChangedOutsideTheGate`) y la cuarentena
de `PlayerFile.cs:537-551` hacen lo que declaran.

### 1.2 Lo que la rompe: la ventana entre la comprobación y el reemplazo

**La ventana queda abierta entre `ChangedOutsideTheGate(target)` (`PlayerFile.cs:351`,
cuerpo en `:486-495`) y `File.Replace` (`PlayerFile.cs:612`).** Entre esas dos
operaciones la puerta escribe el temporal entero (`:359`), lo fuerza a disco, lo
verifica (`:363`) y llama al gancho de orden (`:366`). Nada impide que otro
proceso escriba el archivo vivo en ese intervalo: el `Mutex` solo excluye a los
otros usuarios de la puerta, no a un escritor ajeno (compilación vieja, editor,
sincronizador de carpeta).

Reproducción con un observador que escribe `{ roto` en el vivo en cuanto aparece
`partida.json.tmp` (es decir, después de la comprobación y antes del reemplazo):

`text
[adv1-toctou] ronda 1: write=escrito... bak_antes=1477B:fe1a1ac97159 bak_despues=6B:29948630c923 bak_es_el_roto=True
  watcher=FIN watcher wrote=1
[adv1-toctou] ronda 2:... bak_es_el_roto=True
[adv1-toctou] ronda 3:... bak_es_el_roto=True
[adv1-toctou] ronda 4:... bak_es_el_roto=True
[adv1-toctou] ronda 5:... bak_es_el_roto=True
`

**5 de 5.** La copia válida de 1 477 B quedó reemplazada por 6 B de basura. El
guardián de `:351` miró un archivo que ya no era el que se movió a `.bak`.

**Confusión declarada y no oculta:** en estas cinco corridas el contenido de
prueba fue de 8 MiB, y el mismo `EnsureLiveComplete` (`:373`) rechaza ese tamaño
por el límite de 1 MiB (`ReadAllTextLimited`, `:757-771`), así que el guardado
termina en `IOException`. **Eso no cambia el hallazgo:** el daño al `.bak` ocurre
en el `File.Replace` (`:368`), **antes** de la lectura de vuelta, y es
independiente de su resultado. Con 900 KiB y 1 000 KiB el observador no llegó a
entrar (`watcher wrote=0`, 5 de 5): **la ventana existe, se reprodujo, y el tamaño
necesario para abrirla la confunde con otro defecto**. Es un hallazgo, no un
fallo del método.

### 1.3 La otra cara: la cuarentena se sobrescribe

`File.Move(target, target + DamagedSuffix, overwrite: true)` (`PlayerFile.cs:539`)
guarda **una sola** copia apartada. Un tercero escribe `v3`, la puerta guarda
`v4`, y `v3` se aparta; un tercero escribe `v5`, la puerta guarda `v6`, y `v3`
desaparece:

`text
[adv6-danado] un tercero escribe v3 y la puerta guarda v4
  v3_esta_en=carrera.json.danado  v1_intacta=True  v2_en=NINGUN ARTEFACTO
[adv6-danado] otro tercero escribe v5 y la puerta guarda v6
  v3_esta_en=NINGUN ARTEFACTO  v5_esta_en=carrera.json.danado
`

`v3` era un documento **válido**. La regla lo niega como «versión anterior» y lo
borra en la cuarentena siguiente. Con dos instancias de larga vida el mismo camino
se dispara con el guardado legítimo de la otra ventana: **esa consecuencia no se
midió** (la corrida de 512 KiB solo muestra que la cuarentena se dispara y que el
`.danado` se pisa), pero la secuencia de arriba es exactamente la que produciría.

### 1.4 Qué haría falta para cerrarla (propuesta del revisor; la decisión no es mía)

1. **Validar y rotar bajo el mismo cerrojo del archivo vivo**, no del nombre:
   abrir el vivo una vez, desde la comprobación hasta el reemplazo, con un modo
   que niegue la escritura ajena (`FileShare.Read` sin `Write`), y mover a `.bak`
   **ese** objeto ya validado en vez de volver a resolver la ruta en `:612`.
2. **O copiar los bytes validados a `nombre.json.bak.tmp` desde el handle validado
   y renombrarlo**, y recién entonces renombrar el temporal sobre el vivo. El
   `.bak` deja de depender de qué haya en la ruta en el instante del reemplazo.
3. **Canonicalizar la clave del cerrojo por identidad de archivo** (volumen +
   índice de archivo), no por el texto de la ruta, y decidir el ámbito
   (`Global\`) — ver R3.
4. **No sobrescribir `.danado`**: numerarlo o fecharlo. Hoy la segunda
   cuarentena destruye la primera, que puede ser el único guardado de la otra
   instancia.

---

## 2 · R2 «recuperación segura en los ocho lectores» — **CAE**

### 2.1 Lo que sostiene

Los ocho pasan por la puerta y recuperan del `.bak` en los tres escenarios de la
matriz. Doce de doce, con el `.bak` intacto después de leer:

`text
[truncado/carrera] recortar el vivo al 60% -> carrera.json:116B:74810624fce3
  resultado=fondos=100 fromBackup=True
  despues=carrera.json.bak:193B:0079228e5f56 | carrera.json:116B:74810624fce3
[truncado/sistema] resultado=cuerpos=2 fromBackup=True
[vacio/piezas]     resultado=piezas=1 fromBackup=True
[corrupto/teclas]  resultado=zoom='2' fromBackup=True
[corrupto/ajustes] resultado=volumen=0.33 fromBackup=True
`

Bajo el `C21-B` esto era 4 recuperaciones y 8 excepciones. **Ese fallo
desapareció.**

### 2.2 Lo que la rompe (a): un `.bak` que valida pero es de una versión futura

Downgrade: el `.bak` lo dejó una compilación más nueva (`Version: 99`), el vivo
está roto. La compilación vieja **no puede** leerlo (correcto), pero tampoco lo
protege:

`text
[adv1-bakfuturo] vivo roto +.bak sano de una version futura (Version 99)
  lectura=EXCEPCION CareerException: "El estado de carrera no es JSON v�lido."
  tras-leer: bak_intacto=True
  tras-guardado-1: bak=194B:fc52731d52a3  bak_es_la_futura=True
  tras-guardado-2: bak=193B:1606339d857c  la_copia_futura_en=NINGUN ARTEFACTO
`

El primer guardado aparta el vivo roto (`.danado`) y respeta el `.bak`; el
**segundo** lo pisa con un guardado de esta compilación. La única copia que el
jugador podría abrir después de volver a actualizar **no queda en ningún
artefacto**. `BrokenLive` (`PlayerFile.cs:308`) solo se marca cuando la
recuperación **tuvo éxito**; un respaldo ilegible para esta compilación no marca
nada y entra en la rotación normal.

### 2.3 Lo que la rompe (b): el lector que valida y devuelve fábrica (defecto del 630)

Dos de los ocho conservan el patrón que el `630` señaló: el validador acepta un
documento sintácticamente válido y **sin contenido**, devuelve fábrica, y el
`.bak` con los datos del jugador no se abre nunca.

`text
[adv2-fabrica/ajustes] vivo={} (JSON valido, sin campos) +.bak con volumen 0.25
  lectura=volumen=0.8 fromBackup=False
  bak_intacto=True (la puerta ni lo abrio)
[adv2-fabrica/teclas] vivo={"Version":1} (JSON valido, sin filas) +.bak con ZoomIn='1'
  lectura=zoom='Equal' fabrica='Equal' fromBackup=False
  bak_intacto=True (la puerta ni lo abrio)
`

`GameSettingsStore.ParseStrict` (`GameSettingsStore.cs:84-95`) rechaza el vacío y
el JSON roto, pero `{}` deserializa a un `GameSettings` con todos los valores por
defecto y valida. `KeyBindingsStore.FromJson` (`KeyBindingsStore.cs:150-172`)
hace lo mismo con `{"Version":1}` + `Clamped` (`:171`). El `.bak` sano existe y
la recuperación no se intenta: **es la mitad del defecto del `630` que el `709`
no cerró** (el `709` solo lo cerró para el texto que *lanza*).

### 2.4 Lo que la rompe (c): tres de los ocho no están cableados en la escena

Los lectores existen y están probados, pero tres llamadores siguen leyendo con
`File.ReadAllText` + `FromJson`, sin puerta:

| archivo | llamador | literal |
| --- | --- | --- |
| `carrera.json` | `game/Scripts/Main.cs:811` | `career = CareerState.FromJson(System.IO.File.ReadAllText(careerPath));` |
| `mejoras.json` | `game/Scripts/Main.cs:827` | `CareerUpgrades.FromJson(System.IO.File.ReadAllText(upgradePath), career);` |
| `desafios.json` | `game/Scripts/Hub.cs:118-119` y `Main.cs:4424-4425` | `ChallengeProgress.FromJson(System.IO.File.ReadAllText(GameFlow.ChallengePath))` |

En la escena, esos tres siguen sin abrir el `.bak`. Es el ítem **716**, declarado
bloqueado; se registra acá porque el requisito dice «en los ocho», y en el juego
son cinco.

---

## 3 · R3 «proteger escrituras simultáneas» — **SOSTIENE en el caso del incidente; CAE como invariante**

### 3.1 Lo que sostiene (misma sesión, misma ruta)

Veinte rondas de un guardado por proceso, dos procesos reales, `Process.Start`,
sin hilos simulados:

`text
[instancias/un-guardado] veinte rondas de un guardado por proceso
  ronda 1: A[... escrituras_ok=1... errores=0] B[... escrituras_ok=1... errores=0]
    vivo_es_A=False bak_es_A=True vivo_es_B=True bak_es_B=False ambos_reportan_exito=True ambas_presentes=True
  ronda 20:... ambas_reportan_exito=True ambas_presentes=True
  resumen: ambas_reportan_exito=20/20  una_fallo=0/20  exito_sin_artefacto=0/20
`

**20 de 20 sin pérdida.** Bajo el `C21-B` eran 6 de 20 con éxito reportado y sin
el contenido en ningún artefacto. El `Mutex` con nombre
(`EnterWriteGate`, `PlayerFile.cs:407-431`) serializa de verdad.

**El número que faltaba, a 512 KiB** (por debajo del límite de 1 MiB, que a 4 MiB
tapaba la carrera):

`text
proceso A: tag=A escrituras_ok=40 vivo_distinto_de_lo_escrito=0 errores=0
proceso B: tag=B escrituras_ok=40 vivo_distinto_de_lo_escrito=0 errores=0
despues=carrera.json.bak:524288B:b20494cd0aa6 | carrera.json:524288B:5f728c03a8d6
lectura_final=fondos=100500
danado=524288B:b20494cd0aa6 tmp=AUSENTE
`

80 escrituras concurrentes de 512 KiB, **0 errores y 0 contenido mezclado**. Pero
aparece un `.danado` de 512 KiB: cada proceso ve el guardado del otro como
«cambió fuera de la puerta» (`LastGood` es **por proceso**, `PlayerFile.cs:151`) y
lo cuarentena en vez de rotarlo al `.bak`. Con dos instancias de larga vida esos
guardados dejan de llegar al `.bak` y el `.danado` se pisa a sí mismo (ver §1.3):
un guardado que reportó éxito puede desaparecer de todos los artefactos.

### 3.2 Lo que la rompe (a): el cerrojo es de la sesión

`WriteLockName` (`PlayerFile.cs:452-458`) devuelve `"Ors.PlayerFile." + SHA256`
**sin prefijo de espacio de nombres**, así que Windows lo deja en el ámbito de la
sesión; el propio comentario lo admite (`PlayerFile.cs:398-400`: «El cerrojo es de
la sesion de Windows»). Dos sesiones con el mismo perfil —o el mismo perfil
abierto por una sesión de servicio— no comparten el objeto y vuelven al
comportamiento del `C21-B` sin árbitro. No se pudo abrir una segunda sesión en
esta máquina: **queda declarado y no medido**.

### 3.3 Lo que la rompe (b): el cerrojo va por el texto de la ruta, no por el archivo

Dos nombres distintos para el mismo archivo dan dos cerrojos distintos:

`text
[adv3-alias] el mismo archivo por dos nombres de ruta
  A=Ors.PlayerFile.76D52B3E1753890C816A9AFBB92C12C2
  B=Ors.PlayerFile.A2AA3CAC5AC2A2AAA7675E05BC18F352
  mismo_cerrojo=False
`

`Path.GetFullPath` (`PlayerFile.cs:337`) no resuelve junctions ni nombres cortos.
Con un junction, 20 rondas de un guardado por proceso **no mostraron pérdida**
(`ambas_reportan_exito=20/20... exito_sin_artefacto=0/20`), porque las escrituras
no se solaparon: **la falta de árbitro está medida; la pérdida a través del alias
no**. La tasa base del `C21-B` sin árbitro fue 6 de 20, así que la consecuencia es
esperable, no observada.

### 3.4 El proceso que muere con el cerrojo

`AbandonedMutexException` se toma como adquirido (`PlayerFile.cs:418-421`). El
kill real de §7 de `C21-B2` deja el cerrojo tomado y el guardado siguiente de la
misma ruta funciona: no queda cerrojo huérfano. **Sostiene.**

---

## 4 · R4 «no informar éxito cuando falló» — **CAE ante un escritor ajeno**

Dentro de la puerta, la comprobación funciona: las pruebas del `710` muerden y
las 20 rondas de dos instancias no informan éxito sobre un archivo ausente.

La ventana que queda es la que el encargo pedía atacar: **entre la lectura de
vuelta (`EnsureLiveComplete`, `PlayerFile.cs:645-681`, que cierra el handle en
`:757-771`) y la salida de `Write` (`:387-392`)**, con el `Mutex` todavía tomado
pero sin efecto sobre un tercero. Un truncador externo en bucle:

`text
[adv4-ventana] un truncador externo escribe en el vivo mientras la puerta guarda
  intentos=3403 exito=4 fallo=3399 exito_sin_los_bytes=3
  ejemplo: carrera.json:11B:otro
`

**3 de 4 guardados exitosos devolvieron éxito sobre un archivo que ya no tenía
los bytes.** El `Mutex` no alcanza a un proceso que no usa la puerta; cerrar esto
exige que el archivo vivo no pueda ser abierto para escritura por nadie mientras
la puerta lo publica y lo verifica (handle con `FileShare` que niegue escritura
desde antes del reemplazo hasta después de la lectura de vuelta), o aceptar que
la garantía es solo entre instancias del juego. **La decisión no es del revisor.**

---

## 5 · R5 «conservar el último respaldo válido» — **CAE**

La copia sana sobrevive **el primer** guardado en los doce archivos. **No
sobrevive el segundo**, en los doce:

`text
[bak/partida/nave] tras-guardado-1=... bak_es_el_roto=False  copia_sana_en=partida.json.bak
                   tras-guardado-2=.bak:1477B:8c485fd3ccec
                     C4_copia_sana_sostenida=NINGUN ARTEFECTO
[bak/diseno]   C4_copia_sana_sostenida=NINGUN ARTEFECTO
[bak/sistema]  C4_copia_sana_sostenida=NINGUN ARTEFECTO
[bak/teclas]   C4_copia_sana_sostenida=NINGUN ARTEFECTO
[bak/carrera]  C4_copia_sana_sostenida=NINGUN ARTEFECTO
[bak/mejoras]  C4_copia_sana_sostenida=NINGUN ARTEFECTO
[bak/desafios] C4_copia_sana_sostenida=NINGUN ARTEFECTO
[bak/ajustes]  C4_copia_sana_sostenida=NINGUN ARTEFECTO
[bak/piezas]   C4_copia_sana_sostenida=NINGUN ARTEFECTO
[bak/partida/flota]     C4=NINGUN ARTEFECTO
[bak/partida/mundo]     C4=NINGUN ARTEFECTO
[bak/partida/tutoriales] C4=NINGUN ARTEFECTO
`

**12 de 12.** El `.bak` del segundo guardado es un guardado **válido** de esta
compilación (por eso «el último respaldo válido» existe en sentido literal), pero
**la copia que rescató al jugador del incidente ya no está en ningún artefacto**,
que es la definición `C4` de la matriz. La tercera pérdida medida del `C21-B` no
solo sigue en `partida.json`: **se extendió a los doce**. La regla no conserva la
copia sana, conserva «la penúltima escritura».

Agrava lo de §1.3: la única copia apartada (`.danado`) también se sobrescribe.
Para sostener R5 hace falta un artefacto que no rote con cada guardado (por
ejemplo `nombre.json.bak.1` con la copia recuperada, o un `.bak` que no se pise
mientras no haya un guardado posterior **verificado por lectura**).

---

## 6 · R6 «integridad ante interrupciones» — **SOSTIENE en bytes; NO VERIFICABLE en durabilidad del renombre**

### 6.1 Sostiene: el corte no deja medio archivo

Tres kills reales con `Process.Kill` a mitad de una escritura de 128 MiB:

`text
=== kill_700 ms: matado=True exit=-1 live_antes=196B:dfd005b3dd35 live_despues=196B:dfd005b3dd35 intacto=True
  despues=carrera.json.tmp:19845120B:ef2f08242826
  [tras-corte] lectura=fondos=100000   tras-guardar=... tmp_sobrevive=False
=== kill_900 ms:... intacto=True    carrera.json.tmp:30232576B
=== kill_1200 ms:... intacto=True   carrera.json.tmp:42856448B
`

El vivo nunca se trunca, el temporal huérfano no se adopta y el guardado
siguiente lo reusa. `.tmp` parcial preexistente: `lectura=... fromBackup=False`,
`vivo_intacto=True`. **Sostiene.**

### 6.2 No verificable: el `fsync` del directorio no se hace

`WriteThrough` (`PlayerFile.cs:502-516`) fuerza a disco **el archivo temporal**
(`stream.Flush(flushToDisk: true)`), y `EnsureTempComplete` (`:466-477`) verifica
su longitud. **No hay ningún la referencia del directorio**: `File.Replace`
(`PlayerFile.cs:612`) y los `File.Move` de la rama sin reemplazo (`:567`, `:571`)
no abren el directorio ni llaman a `FlushFileBuffers` sobre él. `grep` de
`FlushFileBuffers` en `src/Ors.Core` da **0 coincidencias**.

**Esto es un límite del sistema, no un defecto del arreglo**: no hay costura entre
el retorno de `File.Replace` y el corte de energía, así que la pérdida del
renombre no es observable desde el proceso. Lo que se pierde ante un corte de
energía es, como máximo, **la durabilidad del renombre**: el archivo nuevo puede
no estar o puede estar el anterior, pero nunca medio archivo, porque los datos ya
estaban volcados antes del paso destructivo. No se puede afirmar más que eso sin
instrumentar el sistema de archivos.

### 6.3 Residual de la ventana sin vivo (sin cambios desde el `C21-B`)

En la rama sin reemplazo atómico (solo si `File.Replace` no existe), el vivo
desaparece un instante y la lectura **no** recupera:

`text
[corte/b-ventana-sin-vivo] vivo ausente +.bak valido
  lectura=EXCEPCION FileNotFoundException: "Could not find file '...\partida.json'."
  tras-leer=partida.json.bak:1477B:0116e84bab3e  bak_intacto=True
[corte/c-tmp-completo-sin-vivo] vivo ausente +.tmp completo y valido
  lectura=EXCEPCION FileNotFoundException...
  tras-guardar=partida.json:1477B:8c485fd3ccec  contenidoDelTmpSobrevive=False
`

La regla 5 de `PlayerFile.Read` (`:252-253`) sigue diciendo que la ausencia no es
corrupción. Es la decisión del `626` y el `708` no la tocó; se registra porque es
el estado que deja un corte en esa ventana. En Windows esa rama no corre.

---

## Resumen de veredictos

| requisito | unidad | veredicto | prueba |
| --- | --- | --- | --- |
| 1 · nunca sobrescribir una copia válida | `708` | **cae** | `bak_es_el_roto=True` 5/5 con carrera (`adv1-toctou`); `.danado` sobrescrito (`adv6-danado`) |
| 2 · recuperación en los ocho | `709` | **cae** | 12/12 recuperan (sostiene esa mitad); `.bak` futuro destruido al 2.º guardado; `{}` y `{"Version":1}` devuelven fábrica sin abrir el `.bak`; 3 lectores sin cablear en la escena |
| 3 · escrituras simultáneas | `708` | **sostiene** en el caso del incidente (20/20, 80×512 KiB sin mezcla) · **cae** como invariante (sesión y alias: `mismo_cerrojo=False`) |
| 4 · no informar éxito | `710` | **cae** ante un escritor ajeno | `exito_sin_los_bytes=3` de 4 |
| 5 · conservar el último respaldo válido | `708` | **cae** | `C4=NINGUN ARTEFECTO` 12/12 tras el 2.º guardado |
| 6 · integridad ante interrupciones | `708` | **sostiene** en bytes (3 kills) · **no verificable** en durabilidad del renombre (límite del sistema) |

## Key Learnings

- El `708` defendió el respaldo contra el archivo que **era**, no contra el que
  **es** en el instante del reemplazo: la comprobación y la rotación no comparten
  el mismo objeto abierto, y esa ventana se abre con un escritor ajeno.
- La recuperación del `709` arregló los ocho lectores, pero un validador que
  acepta un documento vacío sigue devolviendo fábrica sin mirar el `.bak`: el
  defecto del `630` era la forma del validador, no la falta de lector.
- Un `.bak` que rota con cada guardado no conserva nada: con un solo respaldo, la
  copia que salvó al jugador dura exactamente un guardado, en los doce archivos.
