# 562 — el impacto se mide contra la superficie

Fragmentos para el cierre. No se editó ningún documento: el padre los aplica en
una sola pasada.

La unidad agregó `tests/Ors.Core.Tests/RelativeImpactTests.cs` con 5 casos, así
que el runner pasa de **1065 a 1070** casos y de **127 a 128** suites. Ojo: los
documentos decían **1063**, dos casos menos que los 1065 que ya corrían antes de
esta unidad; la diferencia que este fragmento no puede repartir en filas
ajenas es previa y hay que regenerar la tabla entera, no ajustar la cifra.

`text
archivo: PRUEBAS.md
donde: bloque "Total contado con el runner el 1/12/2026" (línea 23)
antes: Total: 1063 casos en 127 suites
despues: Total: 1070 casos en 128 suites
comando: dotnet test --list-tests | Select-String '^\s{4}Ors\.Core\.Tests\.'
estado: consumido (ítem 571, 1/12/2026); aplicado en `PRUEBAS.md:23` con la cifra final de la tanda, `Total: 1078 casos en 129 suites` (la del 568, que reemplaza a la de este fragmento)
`

`text
archivo: PRUEBAS.md
donde: párrafo siguiente al bloque anterior (línea 29)
antes: la suma de la tabla se regenera con el comando de abajo y el runner informa 1063. La
despues: la suma de la tabla se regenera con el comando de abajo y el runner informa 1070. La
comando: dotnet test --list-tests
estado: consumido (ítem 571, 1/12/2026); aplicado en `PRUEBAS.md:29` con `informa 1078` (cifra final de la tanda)
`

`text
archivo: PRUEBAS.md
donde: párrafo de la tabla de suites (línea 76)
antes: comando) y la columna `Casos` de la tabla se regenera para cerrar en 1063 (el
despues: comando) y la columna `Casos` de la tabla se regenera para cerrar en 1070 (el
comando: dotnet test --list-tests
estado: consumido (ítem 571, 1/12/2026); aplicado en `PRUEBAS.md:76` con `cerrar en 1078` (cifra final de la tanda)
`

`text
archivo: PRUEBAS.md
donde: tabla "Suites existentes", entre `ImpactStepTests` (línea 139) y `ResourceModelTests`
antes: falta la fila
despues: | `RelativeImpactTests` | 5 | Impacto relativo a la superficie: un descenso de 3 m/s sobre la Tierra aterriza entero y el daño por pieza se mide en el mismo marco, un descenso de 40 m/s sigue destruyendo, el amerizaje suave conserva la masa, un cuerpo sin rotación mide la velocidad del cuerpo rígido y la Luna conserva su número (su suelo se mueve centímetros por segundo). |
comando: dotnet test --list-tests --filter "FullyQualifiedName~RelativeImpactTests"
estado: consumido (ítem 571, 1/12/2026); la fila quedó en `PRUEBAS.md:169`, entre `RcsTranslationTests` y `ResourceModelTests`; la tabla cerró en 129 filas y 1078 casos, sin necesidad de regenerarla entera porque las dos filas que faltaban eran las de esta unidad y la del 568
`

`text
archivo: PRUEBAS.md
donde: tabla "Fuentes de verdad" (línea 591), fila "Casos y suites"
antes: | Casos y suites | 1063 casos en 127 suites |
despues: | Casos y suites | 1070 casos en 128 suites |
comando: dotnet test --list-tests
estado: consumido (ítem 571, 1/12/2026); aplicado en `PRUEBAS.md:599` con `1078 casos en 129 suites` (cifra final de la tanda)
`

`text
archivo: README.md
donde: sección "Qué está verificado y qué no" (línea 115)
antes: **Con prueba ejecutable** (`dotnet test`, 1063 casos -`dotnet test --list-tests`
despues: **Con prueba ejecutable** (`dotnet test`, 1070 casos -`dotnet test --list-tests`
comando: dotnet test --list-tests
estado: consumido (ítem 571, 1/12/2026); aplicado en `README.md:115` con `1078 casos` (cifra final de la tanda)
`

`text
archivo: ESTADO.md
donde: tabla "Cifras al día" (líneas 37-39)
antes: | Casos de prueba | 1063 | `dotnet test --list-tests` |
       | Suites | 127 | ídem, agrupando por el cuarto segmento del nombre completo |
       | Suite en verde | 1063/1063, 0 omitidas | `dotnet test` |
despues: | Casos de prueba | 1070 | `dotnet test --list-tests` |
         | Suites | 128 | ídem, agrupando por el cuarto segmento del nombre completo |
         | Suite en verde | 1070/1070, 0 omitidas | `dotnet test` |
comando: dotnet test
estado: consumido (ítem 571, 1/12/2026); aplicado en `ESTADO.md:37-39` con 1078 casos, 129 suites y 1078/1078 (cifra final de la tanda)
`

`text
archivo: ESTADO.md
donde: bloque "inicio cifras de auditoria" (líneas 81-87)
antes: **387 de 1063 pruebas** (36,4 %) tienen un mutante que las pone en rojo.
despues: pendiente de regenerar con tools/cobertura-mutacion.ps1: el total pasa a 1070 y
         las 5 pruebas de RelativeImpactTests no están en el índice de mutantes. Esta unidad
         observó dos mutantes sobre ellas (umbral inercial y daño inercial por pieza), pero
         el índice y el recuento no se regeneran acá.
comando: pwsh -File tools/cobertura-mutacion.ps1
estado: consumido (ítem 571, 1/12/2026); el bloque `ESTADO.md:81-90` se regeneró con el script: `387 de 1078 (35,9 %)`, 127 de 129 suites y las dos suites sin auditar nombradas
`

`text
archivo: PRUEBAS.md
donde: comando de regeneración de la tabla (línea 56)
antes: "Total: $($t.Count) casos en $((($t | ForEach-Object { ($_.Line.Trim -split '\.')[3] }) | Sort-Object -Unique).Count) suites"
despues: sin cambios: el comando reproduce 1078 casos en 129 suites. La tabla necesita
         regenerarse entera porque dos casos anteriores a esta unidad no tienen fila.
estado: consumido (ítem 571, 1/12/2026); el comando de `PRUEBAS.md:56` quedó intacto y hoy reproduce 1078 casos en 129 suites; la tabla se cerró fila por fila (129 filas, suma 1078)
`

## Cambios en game/ (aprobados por el padre como opción A)

La regla nueva mide el choque contra la superficie, así que una nave colocada
sobre un cuerpo que gira **tiene que llevar la velocidad del suelo**. El modelo
nunca se la daba: el aire se la daba durante un descenso largo, y por eso el
barco de la ventana llegaba con `horizontal 46`. Medido antes de los parches:
`CAREERTEST llegada suave desde=3 tope=5,00 impacto=45,89 aterrizo=False
paso=False cierra=False` y `MIXEDTEST nave=Mixta... apoyada=False`.

Primero se midió que sembrar sólo las colocaciones no alcanzaba:
`MIXEDTEST 12b lanzar apoyada=True modo=Destroyed...` con un diagnóstico
temporal que dio `impacto=45,99 causa=Impact`. El motivo: apoyada, la nave se
expresa relativa al suelo (el aterrizaje deja la velocidad en cero), así que al
despegar volvía a quedar quieta en el marco del cuerpo. De ahí la línea del
núcleo en `Launch`.

Aplicado, cinco colocaciones y una conversión:

- `src/Ors.Core/Physics/FlightSimulator.cs` `Launch`: `_rigidBody.Velocity +=
  CoRotationVelocityAt(_rigidBody.Position);`. Es lo que cierra el ciclo
  despegar → volver a tocar; sin ella el primer salto moría a 46 m/s.
- `game/Scripts/Main.cs:771` `SpawnState`: el estado inicial sale con la
  velocidad de la superficie (el juego no arrancaba en la Tierra).
- `game/Scripts/SelfTest.Flight.cs`: la nave apoyada del mix (`RunMixedTest`),
  la del nodo sin motor/transferencia desde el suelo (`groundSim`) y la de la
  tecla Enter (`launchKeySim`), las tres con `GroundVelocity`.
- `game/Scripts/SelfTest.World.cs`: `LandAndAdvance` (las dos llegadas del
  regreso) y la nave de rodadura del perfil (`rollingSim`), con la misma
  velocidad. Sin la segunda, el digest del perfil daba `pasos=3200/5200
  rodadura_pasos=0/2000 rueda=False` y `digest=fuera esperado=1713c240
  obtenido=b23d837e`; con ella vuelve a `5200/5200` y `digest=1713c240`.

`GroundVelocity` es un helper de 10 líneas en `SelfTest.Flight.cs` (misma clase
parcial que las otras escenas): repite la cuenta que ya hace `Main.WindAt`
—privado de otra clase— porque el núcleo no expone la co-rotación.

### Efecto de balance medido: el margen del desafío de 10 km

Con el despegue llevando los 46 m/s del suelo, la pila mínima sube más: el
apogeo pasa de 19 449 a 21 174 m y el margen vigilado de 9 449 a 11 174 m
(`BalanceMarginTests`). Se volvió a medir `PerdidaDelCosteo` (5 551 → 3 826 m,
medida 3 825,7 m) y **la banda de ±150 m no se tocó**.

Estado (ítem 571, 1/12/2026): la fila `BalanceMarginTests` de `PRUEBAS.md:87` quedó con
`11 174 m ± 150 m`, el apogeo de `19 449` a `21 174 m` y la pérdida del costeo de
`5 551` a `3 826 m`, leídos de `tests/Ors.Core.Tests/BalanceMarginTests.cs:53-126`.
