# 482 — Una fila reservada no crea una repetición ni borra el mapa entero

Estado: **hecho; suite 987/987 y la escena `--mixed-test` en verde.** El padre
aplica los fragmentos de abajo en una sola pasada.

## El defecto

`KeyBindings.Clamped` reparaba la tecla reservada con la de fábrica **antes** de
comprobar repeticiones. Con `{"Transfer":"P","Save":"G"}`, `Save` tomaba `G` y
`Transfer` caía a su fábrica `G`: `used.Add` fallaba y devolvía la tabla entera a
fábrica (hallazgo #2 de `REVISION-479.md`).

## La regla de prioridad

**Gana la tecla de fábrica de la fila reparada; la fila válida desplazada vuelve
a su propia fábrica.** Razón en una línea: la tecla de fábrica es la única tecla
legal que la fila reparada tiene, mientras que la fila válida siempre conserva
una salida en su propia tecla de fábrica.

Con el caso del informe el resultado es `Transfer=G` (su fábrica) y `Save=F5`
(la fábrica de `Save`), sin repetición y sin tocar el resto del archivo. Se
resuelve en cadena hasta que ninguna fila queda fuera, porque la fábrica de una
fila desplazada puede desplazar a otra; la tabla de fábrica es una partición sin
colisiones, así que cada desplazamiento llega a una tecla libre.

## Lo que se conserva

- Una repetición entre **dos filas válidas** sigue devolviendo la tabla entera a
  fábrica (`PERSISTENCIA-434.md:239-240`; prueba
  `UnArchivoConDosAccionesEnLaMismaTecla_VuelveALaFabrica`).
- Una fila desconocida se descarta sola (470;
  `UnArchivoConUnaAccionDesconocida_ConservaLasFilasValidas`).
- Una fila reservada se sigue reparando fila por fila
  (`UnArchivoConUnaTeclaReservada_ConservaLosDemasRemapeos`).

## Rojo, verde y las dos líneas

Rojo con el código anterior (testigo `TimeWarpUp="Z"` que el reinicio entero
convertía en `T`):

`text
[xUnit.net 00:00:00.94]     Ors.Core.Tests.KeyBindingsTests.UnaFilaReservadaYUnaValida_NoDevuelvenLaFabrica [FAIL]
  Assert.Equal Failure: Strings differ
Expected: "Z"
Actual:   "T"
`

Verde y cierre:

`text
dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj: Correctas! - Con error: 0, Superado: 987, Omitido: 0, Total: 987
Godot --headless --path game --quit-after 200000 -- --mixed-test: MIXEDTEST OK (exit=0)
`

## Fragmentos

`text
archivo: PRUEBAS.md
donde: «Total contado con el runner», bloque de código (linea 23)
antes: Total: 986 casos en 122 suites
despues: Total: 987 casos en 122 suites
comando: dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj
`

`text
archivo: PRUEBAS.md
donde: tabla «Cada cifra tiene un solo origen», fila «Casos y suites» (linea 539)
antes: | Casos y suites | 986 casos en 122 suites | `dotnet test --list-tests`, agrupando por la clase del nombre completo (el comando de «Suites existentes»); la tabla se regenera, no se edita a mano |
despues: | Casos y suites | 987 casos en 122 suites | `dotnet test --list-tests`, agrupando por la clase del nombre completo (el comando de «Suites existentes»); la tabla se regenera, no se edita a mano |
comando: dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj
`

`text
archivo: analisis/PERSISTENCIA-434.md
donde: «Riesgos declarados», viñeta de la tecla repetida (lineas 239-240)
antes: - Una tecla repetida en el archivo de teclas devuelve **todo** el mapa a fábrica
  (`KeyBindings.cs:166-188`); declarado, pero pierde el remapeo entero.
despues: - Una tecla repetida entre **dos filas válidas** devuelve **todo** el mapa a fábrica
  (`KeyBindings.Clamped`); declarado, pero pierde el remapeo entero. La tecla de fábrica
  de una fila reservada ya no cuenta como repetición: manda sobre el remapeo de una fila
  válida y esa fila vuelve a su propia fábrica (item 482).
comando: dotnet test --filter "FullyQualifiedName~KeyBindingsTests"
`

## Nota

La prueba del caso exacto lleva dos testigos (`TimeWarpUp="Z"`, `Load="F8"`) porque
las dos filas del informe, solas, dan por valor la misma tabla que la fábrica: solo
un remapeo testigo distingue «se reparó fila por fila» de «se tiró todo». El rojo
del informe (`Assert.Equal "Z" / Actual "T"`) es el que lo mide.
