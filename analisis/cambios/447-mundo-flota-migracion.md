# 447 — una flota ya escrita recupera su mundo al leerla

`FleetSaveService.FromJson` migra al sobre el bloque `World` que las flotas
anteriores al 439 guardaban por nave; la primera nave que lo tiene lo aporta y
las copias por nave se anulan en memoria. El archivo en disco no cambia hasta el
guardado siguiente. `FleetSaveTests` pasa de 9 a 11 casos.

> Orden: este fragmento reemplaza la fila de `FleetSaveTests` que propuso
> `439-mundo-flota.md` (esa deja 9 casos; acá quedan 11). Aplicar sólo ésta.
>
> La cifra del runner hoy es 919 antes de esta unidad y 921 después; los
> documentos dicen 916 porque tres casos de otras unidades no trajeron
> fragmento. Las líneas de abajo usan la cifra vigente del runner.

`text
archivo: PRUEBAS.md
donde: bloque "Total contado con el runner", línea del total
antes: Total: 916 casos en 114 suites
despues: Total: 921 casos en 114 suites
comando: dotnet test
`

`text
archivo: PRUEBAS.md
donde: tabla "Suites existentes", fila de `FleetSaveTests`
antes: | `FleetSaveTests` | 7 | Guardado de la flota: ida y vuelta de una y de dos naves con tiempo, posición, masa, cuerpo central y combustible, el archivo viejo se lee y los errores dan mensaje claro. |
despues: | `FleetSaveTests` | 11 | Guardado de la flota: ida y vuelta de una y de dos naves con tiempo, posición, masa, cuerpo central y combustible, el mundo viaja en el sobre y se relee, una flota vieja con el mundo por nave lo recupera al leerla y el sobre reescrito lo lleva en la raíz, una flota sin mundo en ninguna parte abre con el de fábrica, con bloque en la raíz y copias por nave manda la raíz, el archivo viejo de una nave se lee y los errores dan mensaje claro. |
comando: dotnet test --list-tests
`

`text
archivo: PRUEBAS.md
donde: tabla "Fuentes de verdad", fila "Casos y suites"
antes: | Casos y suites | 916 casos en 114 suites |
despues: | Casos y suites | 921 casos en 114 suites |
comando: dotnet test --list-tests
`

`text
archivo: README.md
donde: sección "Qué está verificado y qué no", línea de los casos
antes: **Con prueba ejecutable** (`dotnet test`, 916 casos
despues: **Con prueba ejecutable** (`dotnet test`, 921 casos
comando: dotnet test
`

`text
archivo: ESTADO.md
donde: tabla "Cifras al día", filas "Casos de prueba" y "Suite en verde"
antes: | Casos de prueba | 916 | `dotnet test --list-tests` |
despues: | Casos de prueba | 921 | `dotnet test --list-tests` |
comando: dotnet test --list-tests
`

`text
archivo: ESTADO.md
donde: tabla "Cifras al día", fila "Suite en verde"
antes: | Suite en verde | 916/916, 0 omitidas | `dotnet test` |
despues: | Suite en verde | 921/921, 0 omitidas | `dotnet test` |
comando: dotnet test
`

Pendiente de decisión del padre: el reparto de cobertura por mutación de
`ESTADO.md:81-85` («306 de 916») y la prosa de `ESTADO.md:110` no se tocan acá
porque dependen de correr `tools/cobertura-mutacion.ps1`, que esta unidad no
ejecutó.
