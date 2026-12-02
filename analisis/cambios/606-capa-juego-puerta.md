# 606 — la capa de juego entra en `dotnet test` y la puerta distingue sus rojos

Unidad P1-c (item 606). Dos mitades: **R29 / T-C14-18** cruza las claves de
`game/` contra las dos tablas dentro de `dotnet test`, y **R37 / T-C16-04** hace
que `tools/verify.ps1` devuelva numeros distintos cuando falla la escena y cuando
falla el arnes.

## Lo que cambio

- `tests/Ors.Core.Tests/ClavesUsadasEnElJuegoTests.cs` (nuevo, 2 casos): lee
  `game/Scripts/*.cs` como texto, extrae los 324 literales con forma de clave,
  aparta los 12 nombres de archivo de datos (`.json`) y exige que los 312
  restantes existan en las dos tablas y no se muestren como la clave cruda.
  Ademas exige que `AbortRules.ReasonKey` tenga clave para los cuatro motivos y
  que `game/` no vuelva a armar el prefijo `hud.telemetry.tower.reason.`.
- `tools/verify.ps1`: tres codigos de salida (0 verde, 1 fallo del codigo, 2
  fallo del arnes), un solo lugar que decide el numero
  (`Get-CodigoDeSalida`), un solo lugar que arma las palabras
  (`Get-PalabrasDelVeredicto`), un timeout de escena que se cuenta como fallo del
  arnes, la comprobacion de `game/.godot/mono/temp/bin/Debug/Ors.Game.dll` antes
  de lanzar la primera escena y el modo `-AutopruebaCodigos`, que fuerza los seis
  casos sin compilar, sin correr la suite y sin abrir Godot.

## Fragmentos para la pasada del padre

`text
archivo: PRUEBAS.md
donde: linea 23, bloque de la corrida del 1/12/2026
antes: Total: 1152 casos en 149 suites
despues: Total: 1154 casos en 150 suites
comando: $t = dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj --list-tests 2>&1; $f = @($t | Where-Object { "$_" -match '^\s+Ors\.Core\.Tests\.' }); "Total: $($f.Count) casos en $((($f | ForEach-Object { ("$_".Trim -split '\.')[3] }) | Sort-Object -Unique).Count) suites"
`

`text
archivo: PRUEBAS.md
donde: linea 30, linea final de esa misma corrida
antes: Correctas! - Con error: 0, Superado: 1152, Omitido: 0, Total: 1152
despues: Correctas! - Con error: 0, Superado: 1154, Omitido: 0, Total: 1154
comando: dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj
`

`text
archivo: PRUEBAS.md
donde: linea 34, la frase que hoy dice que `1152/1152` es literalmente cierto
antes: `1152/1152` es hoy literalmente cierto
despues: `1154/1154` es hoy literalmente cierto
comando: dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj
`

`text
archivo: PRUEBAS.md
donde: linea 41, el parrafo que regenera la suma de la tabla
antes: la suma de la tabla se regenera con el comando de abajo y el runner informa 1152.
despues: la suma de la tabla se regenera con el comando de abajo y el runner informa 1154.
comando: dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj
`

`text
archivo: PRUEBAS.md
donde: tabla de «Suites existentes», fila nueva al final de la tabla
antes: falta la fila
despues: | `ClavesUsadasEnElJuegoTests` | 2 | Las claves literales de `game/Scripts/*.cs` existen en las dos tablas y se traducen en los dos idiomas, con los nombres de archivo `.json` apartados por su extension y no por una lista escrita a mano; y los cuatro motivos de `AbortRules.ReasonKey` tienen clave, con el prefijo del motivo sin un segundo duenio en `game/`. |
comando: dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj --list-tests
`

`text
archivo: PRUEBAS.md
donde: lineas 88-89, la frase que cierra la regeneracion de la columna `Casos`
antes: comando) y la columna `Casos` de la tabla se regenera para cerrar en 1152 (el
despues: comando) y la columna `Casos` de la tabla se regenera para cerrar en 1154 (el
comando: dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj --list-tests
`

`text
archivo: PRUEBAS.md
donde: despues del parrafo de las lineas 382-391 (el que cuenta las 28 escenas), antes de «Los valores numericos no estan verificados»
antes: falta el parrafo
despues: `pwsh tools/verify.ps1` devuelve tres codigos y los dice con palabras distintas: **0** verde, **1** fallo del codigo (build, suite, una escena que falla por si misma o un cruce de documentos) y **2** fallo del arnes (una escena cortada por el tope de tiempo, Godot ausente o una ruta indicada que no existe, y el ensamblado `game/.godot/mono/temp/bin/Debug/Ors.Game.dll` que falta). Sin ese archivo Godot no instancia la escena y el proceso queda vivo hasta que lo mata el tope, asi que el cuelgue se informaba como si la escena hubiera fallado. Cuando hay un fallo del codigo y ademas el arnes no pudo correr algo, manda el 1 y el aviso dice las dos cosas. La distincion tiene su prueba en el propio verificador: `pwsh tools/verify.ps1 -AutopruebaCodigos` fuerza los seis casos -verde, escena caida, escena con `ERROR:` y codigo 0, timeout, Godot ausente y ensamblado ausente- y comprueba el numero y las palabras de cada uno sin compilar, sin correr la suite y sin abrir Godot.
comando: pwsh tools/verify.ps1 -AutopruebaCodigos
`

`text
archivo: README.md
donde: lineas 115-117, el parrafo de «Que esta verificado y que no»
antes: **Con prueba ejecutable** (`dotnet test`, 1152 casos —`dotnet test --list-tests`
       los enumera— y autotests de escena; de esos 1152, 0 estan en `Skip`, asi que la
       corrida cierra en 1152 superadas.
despues: **Con prueba ejecutable** (`dotnet test`, 1154 casos —`dotnet test --list-tests`
       los enumera— y autotests de escena; de esos 1154, 0 estan en `Skip`, asi que la
       corrida cierra en 1154 superadas.
comando: dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj --list-tests
`

## Por que la guarda mira el texto y no la pantalla

`Ors.Core.Tests` no compila `game/` (`Ors.Core.Tests.csproj` no lo referencia), y
una clave inventada se ve igual en pantalla: `Localization.Get` devuelve la clave
y el jugador lee `hud.controls.algo`. La unica forma de cruzarla en `dotnet test`
es el mismo recurso que ya usan `GravedadDeContactoTests` y
`TextosConUnSoloDuenoTests`: leer `game/Scripts/*.cs` como texto.

Lo que NO se afirma, y queda dicho: la escena sigue siendo la unica que mide el
ancho de los textos, el orden de los controles y lo que el jugador ve. Esta
guarda cubre la existencia y la traduccion de las claves, no el dibujo.
