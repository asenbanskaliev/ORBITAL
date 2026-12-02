# 502 — los datos por pieza suben la versión del formato

## Problema

El 494 agregó `PartSave.Isp` y `PartSave.DryMass` (`SaveGame.cs:157`, `:165`) y
`DesignPart.Isp` y `DesignPart.DryMass` (`VesselDesign.cs:41`, `:49`) sin subir
ninguna de las dos versiones: `SaveGameService.CurrentVersion` seguía en 3 y
`VesselDesignStore.CurrentVersion` en 1. Eso contradice la regla que el propio
archivo declara (`SaveGame.cs:445-448`): la compatibilidad es asimétrica y «la
versión existe para negarse, no para adivinar». Una compilación anterior acepta
el archivo por el rango de versiones, entrega las piezas con las cifras del
catálogo y al volver a guardar reescribe sin los dos campos: la nave Realista
vuelve a Normal, que es exactamente la pérdida que el 494 corrigió.

## Rojo medido

Seis casos nuevos en `tests/Ors.Core.Tests/VersionDatosPorPiezaTests.cs`,
corridos contra el código sin subir las versiones:

`text
dotnet test --filter "FullyQualifiedName~VersionDatosPorPiezaTests"
`

`text
Con error Ors.Core.Tests.VersionDatosPorPiezaTests.LaPartidaEscritaPorEstaCompilacion_ElLectorDeLaVersion3LaRechaza [< 1 ms]
  Mensaje de error:
   Assert.Throws Failure: No exception was thrown
Expected: typeof(Ors.Core.Persistence.SaveGameException)

Con error Ors.Core.Tests.VersionDatosPorPiezaTests.ElPlanoEscritoPorEstaCompilacion_ElLectorDeLaVersion1LoRechaza [2 ms]
  Mensaje de error:
   Assert.Throws Failure: No exception was thrown
Expected: typeof(Ors.Core.Persistence.DesignException)

Con error Ors.Core.Tests.VersionDatosPorPiezaTests.EstaCompilacion_DeclaraLaVersionNuevaEnLaPartidaYEnElPlano [1 ms]
  Mensaje de error:
   Assert.Contains Failure: Sub-string not found
String:    "{\r\n  "Version": 3,\r\n  "Time": 0,\r\n  "Body"···"
Not found: ""Version": 4""

Con error! - Con error:     3, Superado:     3, Omitido:     0, Total:     6, Duración: 151 ms
`

Los otros tres casos pasan en los dos estados porque describen el mecanismo y la
compatibilidad, no la corrección: un archivo v3 con cifras por pieza que pasa por
el lector de la versión 3 pierde `Isp` y `DryMass` al reguardarse; un plano v1
con cifras propias pierde las suyas; y una partida v3 legítima sigue abriendo.

Los dos lectores anteriores están modelados en la prueba
(`LecturaDeLaVersion3`, `LecturaDelPlanoV1`: mismo esquema fuertemente tipado sin
los dos campos, mismo rango, mismos mensajes). No se ejecutaron dos
compilaciones: se ejecuta la propiedad que las separa, que es el número que viaja
en el archivo.

## Decisión: suben las dos versiones

`text
src/Ors.Core/Persistence/SaveGame.cs:456      public const int CurrentVersion = 4;
src/Ors.Core/Persistence/VesselDesignStore.cs:31  public const int CurrentVersion = 2;
`

La del plano además deja de validar por igualdad, porque con igualdad subir el
número habría dejado ilegible todo plano en disco:

`text
src/Ors.Core/Persistence/VesselDesignStore.cs:90
        if (design.Version < FirstSupportedVersion || design.Version > CurrentVersion)
`

## Rango y compatibilidad hacia atrás

El piso **no** sube: la partida sigue aceptando de 1 a 4 y el plano de 1 a 2.

`text
src/Ors.Core/Persistence/SaveGame.cs:462   public const int FirstSupportedVersion = 1;
src/Ors.Core/Persistence/SaveGame.cs:929   if (save.Version < FirstSupportedVersion || save.Version > CurrentVersion)
`

Razón: el daño lo hace el techo, no el piso. Una v1, una v2 y una v3 son
legítimas y ninguna pierde nada al abrirse —lo que no traen no lo tenían, y la v3
abre con las cifras del catálogo, que es lo que registró—, mientras que una v4 no
pierde nada al ser rechazada por la compilación anterior, que es el único lector
que la borraría. Subir el piso a 3 costaría partidas en disco sin cerrar ninguna
pérdida.

## Pruebas

Seis casos nuevos; la suite del núcleo pasa de 1008 a 1014.

`text
Correctas! - Con error:     0, Superado:  1014, Omitido:     0, Total:  1014, Duración: 1 s - Ors.Core.Tests.dll (net8.0)
`

## Fragmentos de documentación

Los totales vigentes se midieron al cerrar esta unidad: `dotnet test` informa
1014 y `dotnet test --list-tests` agrupado por clase da 1014 casos en 124
suites. Reemplazan los 1002/123 del fragmento del 494 y cualquier valor
intermedio.

`text
archivo: PRUEBAS.md
donde: línea del total, en la sección "Cómo ejecutar"
antes: Total: 986 casos en 122 suites
despues: Total: 1014 casos en 124 suites
comando: dotnet test --list-tests
`

`text
archivo: PRUEBAS.md
donde: tabla "Fuentes de verdad", fila "Casos y suites"
antes: | Casos y suites | 986 casos en 122 suites |
despues: | Casos y suites | 1014 casos en 124 suites |
comando: dotnet test --list-tests
`

`text
archivo: PRUEBAS.md
donde: tabla "Suites existentes", en orden alfabético entre `UpgradeTests` y `VesselCollisionTests`
antes: falta la fila
despues: | `VersionDatosPorPiezaTests` | 6 | Versión del formato de los datos por pieza: un archivo v3 con ISP y masa seca por pieza pierde los dos campos si lo relee y lo reguarda la compilación de la versión 3, un plano v1 con cifras propias pierde las suyas, la partida y el plano escritos por esta compilación declaran la 4 y la 2 y el lector anterior los rechaza, y una partida v3 sin cifras propias sigue abriendo con las del catálogo. |
comando: dotnet test --list-tests
`

`text
archivo: ESTADO.md
donde: tabla "Cifras al día", fila "Casos de prueba"
antes: | Casos de prueba | 986 | `dotnet test --list-tests` |
despues: | Casos de prueba | 1014 | `dotnet test --list-tests` |
comando: dotnet test --list-tests
`

`text
archivo: ESTADO.md
donde: tabla "Cifras al día", fila "Suites"
antes: | Suites | 122 | ídem, agrupando por el cuarto segmento del nombre completo |
despues: | Suites | 124 | ídem, agrupando por el cuarto segmento del nombre completo |
comando: dotnet test --list-tests
`

`text
archivo: ESTADO.md
donde: tabla "Cifras al día", fila "Suite en verde"
antes: | Suite en verde | 986/986, 0 omitidas | `dotnet test` |
despues: | Suite en verde | 1014/1014, 0 omitidas | `dotnet test` |
comando: dotnet test
`

`text
archivo: README.md
donde: sección "Qué está verificado y qué no", línea de los casos
antes: **Con prueba ejecutable** (`dotnet test`, 986 casos
despues: **Con prueba ejecutable** (`dotnet test`, 1014 casos
comando: dotnet test --list-tests
`

`ESTADO.md:81`, `:84` y `:109` también citan 986, pero son la cobertura por
mutación y una frase de prosa: no se midieron en esta unidad y no se tocan acá.

## La escena `--fleet-test` no puede quedar verde sin un cambio en `game/`

`game/Scripts/SelfTest.Fleet.cs:450` busca el literal `"Version": 3` para subir la
versión de una nave y ejercitar el rechazo. Con el escritor en 4 el reemplazo no
encuentra nada, el archivo queda válido y el caso pasa sin ejercitar el rechazo:

`text
FLEETTEST 5c arranque archivo=Easy/135791 flota=Easy/135791 sobre=Hard/4242 version_futura=Hard/4242 rechazo=False individual=Hard/4242 nueva=Normal/0 archivo_borrado=True ok=False
FLEETTEST FALLIDO
`

`game/` no es superficie de esta unidad (hay dos unidades trabajando ahí), así que
el arreglo queda como fragmento de una línea:

`text
archivo: game/Scripts/SelfTest.Fleet.cs
donde: línea 450, el reemplazo que sube la versión de las naves
antes: System.IO.File.ReadAllText(currentFleetPath).Replace("\"Version\": 3", "\"Version\": 9"));
despues: System.IO.File.ReadAllText(currentFleetPath).Replace($"\"Version\": {SaveGameService.CurrentVersion}", "\"Version\": 9"));
comando: --fleet-test
`

Con la constante en lugar del literal, el caso vuelve a ejercitar el rechazo
aunque la versión suba otra vez.
