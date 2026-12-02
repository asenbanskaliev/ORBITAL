# Fragmentos del item 536 - sandbox de vuelo

La unidad subio la version del formato de partida de 4 a 5 y agrego 14 casos al nucleo (13 de `SandboxTests` y uno de `LocalizationTests`). Los documentos invalidados son las cifras de `PRUEBAS.md` y las dos filas de banderas cuyas secciones crecieron; no se edito ningun documento.

`text
archivo: PRUEBAS.md
donde: recuento de casos, arriba de la tabla de suites
antes: Total: 1049 casos en 126 suites
despues: Total: 1063 casos en 127 suites
comando: dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj --list-tests; las suites son el mismo listado agrupado por la clase del nombre completo

archivo: PRUEBAS.md
donde: fila «Casos y suites» de la tabla de cierre
antes: | Casos y suites | 1049 casos en 126 suites | `dotnet test --list-tests`, agrupando por la clase del nombre completo (el comando de «Suites existentes»); la tabla se regenera, no se edita a mano |
despues: | Casos y suites | 1063 casos en 127 suites | `dotnet test --list-tests`, agrupando por la clase del nombre completo (el comando de «Suites existentes»); la tabla se regenera, no se edita a mano |
comando: dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj --list-tests

archivo: PRUEBAS.md
donde: fila de `--save-test` en la tabla de banderas
antes: | `--save-test` | `SAVETEST 1 vigente cuerpo/posicion_error/dentro/ok`, `SAVETEST 2 roto archivo_fuera/cargado_de/cargado_a/dentro/posicion_error/velocidad_error/ok`, `SAVETEST 3 vuelo guardado/archivo/fuera/combustible_gastado/alejado/etapa/cargado/combustible_error/posicion_error/tiempo_error/etapa_cargada/piezas_pegadas/borrado/aviso_carga/ok`, `SAVETEST 4 tabla otra_tecla/sin_partida/aviso/ok`, `SAVETEST 5 danado/naves/aviso/sin_naves/aviso/escena_intacta/ok`, `SAVETEST 6 tutorial nuevo/guardado/releido/sin_bloque/ok`, y el cierre `SAVETEST OK`/`SAVETEST FALLIDO` |
despues: | `--save-test` | `SAVETEST 1 vigente cuerpo/posicion_error/dentro/ok`, `SAVETEST 2 roto archivo_fuera/cargado_de/cargado_a/dentro/posicion_error/velocidad_error/ok`, `SAVETEST 3 vuelo guardado/archivo/fuera/combustible_gastado/alejado/etapa/cargado/combustible_error/posicion_error/tiempo_error/etapa_cargada/piezas_pegadas/borrado/aviso_carga/ok`, `SAVETEST 4 tabla otra_tecla/sin_partida/aviso/ok`, `SAVETEST 5 danado/naves/aviso/sin_naves/aviso/escena_intacta/ok`, `SAVETEST 6 tutorial nuevo/guardado/releido/sin_bloque/ok`, `SAVETEST 9 sandbox guardado/cargado/otras_apagadas/v4/piezas/borrado/ok`, y el cierre `SAVETEST OK`/`SAVETEST FALLIDO` |
comando: Godot --headless --path game -- --save-test

archivo: PRUEBAS.md
donde: fila de `--fleet-test` en la tabla de banderas (hoy linea 343)
estado: consumido; el `antes:` ya no existe en el documento y el `despues:` ya esta aplicado. La fila viva trae `5b`, `5c`, `5d`, `5e piloto`, `5f sandbox` y `5g plan`
nota: la escena imprime `FLEETTEST 5f sandbox dos_naves/tras_relevo/nave_nueva/ok` (`SelfTest.Fleet.cs:656`). El `5e` que proponia este fragmento pertenece al piloto del 539
`

La bandera `--pause-test` no tiene fila en `PRUEBAS.md`, asi que su seccion nueva (`PAUSATEST 8 sandbox...`) no invalida ninguna linea del documento.
