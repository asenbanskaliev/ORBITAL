# 512 — un solo criterio para lo que sube la version

## Que cambio

`DesignPart.CustomColor` (`VesselDesign.cs:20-23`) declaraba "No sube la version
del formato" mientras `Isp`/`DryMass` la subian, sin una regla comun escrita. El
criterio unico queda escrito ahi y `Isp` lo cita: un campo nuevo sube el numero
cuando un lector de una version anterior **acepta** el archivo y al volver a
guardar **lo reescribe sin el**, de modo que el dato se pierde sin aviso. Un
campo que ya viajaba en la version mas vieja del rango no sube nada.

Decision sobre el color, con las lineas:

- Plano: **no deberia haber subido la version**, y no la sube. El color esta en
  el plano desde su version 1, que es la mas vieja que
  `VesselDesignStore.FirstSupportedVersion` acepta (`VesselDesignStore.cs:37`),
  asi que el lector v1 ya lo lee y lo vuelve a escribir
  (`LecturaDelPlanoV1`/`DesignPartV1.CustomColor`,
  `VersionDatosPorPiezaTests.cs:334`). No hay lector en el rango que lo
  descarte: no hay perdida que medir y el numero no se mueve.
- Partida: el color **entro con la version 3**, cuando ese archivo ya tenia
  lector, y por eso ahi no queda exento (`SaveGame.cs:85-86`).

`SaveVersionTests.UnaPartidaDeLaVersionNueva_SeAbre` armaba una `v3` en la
prueba de la version viva; ahora interpola `SaveGameService.CurrentVersion` y el
comentario dice por que un literal mide la version de la que se escribio la
prueba. Ningun numero de version cambio: no hay perdida medida.

## Fragmentos

`text
archivo: PRUEBAS.md
donde: linea del total, en la seccion "Como ejecutar"
antes: Total: 986 casos en 122 suites
despues: el total de la tanda + 1 caso; esta unidad mide "Superado: 1027" en la suite del nucleo. El conteo de suites no cambia: el caso nuevo entra en VersionDatosPorPiezaTests
comando: dotnet test
`

`text
archivo: PRUEBAS.md
donde: tabla "Suites existentes", fila de VersionDatosPorPiezaTests (la agrega el 508)
antes: 7 casos
despues: 8 casos, con UnPlanoConColorPropio_AlPasarPorElLectorDeLaVersion1_ConservaElColor
comando: dotnet test --list-tests
`
