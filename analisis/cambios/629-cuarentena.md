# 629 · cuarentena del archivo danado

La recuperación del 626 entrega el respaldo pero deja el archivo roto en la ruta
viva, y el guardado siguiente lo empuja al respaldo: la única copia sana
desaparece en el mismo movimiento. Esta unidad cierra ese hueco en la puerta
(`PlayerFile`), sin tocar `game/`.

## La regla

1. Una lectura que solo pudo entregar el respaldo deja marcada esa ruta: el
   archivo vivo no validó.
2. El guardado siguiente de esa ruta aparta el archivo vivo como
   `nombre.json.danado` antes de escribir, y el respaldo sano no se toca.
3. El archivo apartado no se borra nunca: se renombra. Si el temporal no llega a
   su lugar, el dañado vuelve a la ruta viva y sale la excepción.
4. La marca es de la ruta y del guardado: se consume con el guardado que la usa,
   un archivo que no se recuperó guarda como siempre (un solo `.bak`, ningún
   `.danado`) y recuperar una partida no cambia cómo se guarda `carrera.json`.
5. Una lectura posterior que acepte el mismo texto no la desarma: el mismo
   archivo puede pasar el validador de los tutoriales y no el del vuelo, y
   desarmarla con esa lectura dejaría el respaldo sano a un guardado de
   distancia.
6. La marca no vive en el disco ni necesita sobrevivir al proceso: si el jugador
   cierra entre recuperar y guardar, el archivo vivo sigue roto y la lectura
   siguiente vuelve a recuperar y a marcar la ruta.

Por qué no se aparta al leer: el arranque lee `partida.json` tres veces
(`Main.cs:229` mundo, `Main.cs:232` tutoriales, `Main.cs:241` naves) y también lo
hacen `SelfTest.Save.cs:420-423` y `SelfTest.Screens.cs:1600-1602`. Mover el
archivo vivo en la primera lectura dejaría la ruta vacía para las otras dos.

## Fragmentos de documentación

### 1. `PRUEBAS.md` — cifras de la suite

`text
archivo: PRUEBAS.md
donde: bloque de la corrida (líneas 23, 30, 34, 41, 88, 629, 691, 692)
antes: 1182 casos en 156 suites / Superado: 1182, Omitido: 0, Total: 1182 / 1182/1182 / informa 1182 / cerrar en 1182
despues: 1187 casos en 157 suites / Superado: 1187, Omitido: 0, Total: 1187 / 1187/1187 / informa 1187 / cerrar en 1187
comando: dotnet test <repo>-worktrees\ors-cuarentena\tests\Ors.Core.Tests\Ors.Core.Tests.csproj
`

### 2. `PRUEBAS.md` — fila de la suite nueva

`text
archivo: PRUEBAS.md
donde: tabla de suites, después de la fila de `PlayerFileBackupTests`
antes: (falta la fila)
despues:
| `PlayerFileQuarantineTests` | 5 | Cuarentena del archivo dañado (ítem 629): tras recuperar del respaldo y guardar, la copia sana sigue siendo el `.bak` y el archivo roto se conserva apartado byte a byte como `partida.json.danado`; un guardado normal deja un solo respaldo y ningún archivo apartado, el guardado siguiente a la cuarentena vuelve a rotar el respaldo, recuperar una partida no aparta el guardado de `carrera.json` y una lectura posterior que acepte el mismo texto no desarma la cuarentena. |
`

### 3. `PRUEBAS.md` — fila de `PlayerFileBackupTests` (626, todavía sin aplicar)

El fragmento del 626 dice: «el archivo que falla queda byte a byte en su sitio».
Sigue siendo cierto al leer, pero el guardado siguiente ya lo aparta; la fila
tiene que decir quién hace cada cosa.

`text
archivo: PRUEBAS.md
donde: tabla de suites, fila de `PlayerFileBackupTests`
antes:... el archivo que falla queda byte a byte en su sitio, un respaldo con versión no soportada...
despues:... el archivo que falla queda byte a byte en su sitio hasta el guardado siguiente, que lo aparta como `.danado` (ítem 629), un respaldo con versión no soportada...
`

### 4. `PRUEBAS.md` — fila de `--save-test`

No cambia el nombre de sus líneas: `SAVETEST 10c` sigue imprimiendo
`respaldo individual/flota/borrado/aviso/ok` porque la escena rompe el archivo,
recupera y no guarda, así que el `.danado` todavía no existe y el archivo roto
sigue en su sitio. Sí cambia el literal de `aviso=`, que ahora nombra el archivo
apartado: `el archivo danado se aparta como partida.json.danado al guardar.`

## Lo que queda fuera de este ítem

1. **La escena no ejercita la cuarentena.** `SelfTest.Save` 10c recupera y no
   guarda; el `.danado` solo aparece en el primer guardado posterior. Una escena
   que recupere, guarde y compruebe los tres archivos es de la unidad que cablea
   el aviso en `game/`.
2. **`sistema.json`** sigue sin recuperación (igual que en el 626).
3. **El respaldo es de una sola generación** (`PRE19-P.md` §2.3): la cuarentena
   impide perderlo en el guardado siguiente a la recuperación, no lo convierte
   en histórico.
