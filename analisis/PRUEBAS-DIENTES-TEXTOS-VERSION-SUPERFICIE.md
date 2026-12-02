# Pruebas dientes de los textos, la version y la superficie

Item 465. La tanda de los items 450, 453 y 463 dejo tres suites del nucleo sin
fila de auditoria: `TextosConUnSoloDuenoTests` (3 casos), `SaveVersionTests` (4)
y `GimbalRulesSurfaceTests` (1). Con este informe entran al indice y la cifra de
suites con auditoria pasa de **118 a 121 de 121**. No hizo falta agregar
ninguna asercion: las catorce mutaciones cayeron.

Metodo por fila: (1) una edicion de una o dos lineas en `src/`; (2) `dotnet
build tests/Ors.Core.Tests/Ors.Core.Tests.csproj -t:Rebuild` y `dotnet test
--no-build --filter "FullyQualifiedName~<suite>"` (el `-t:Rebuild` es
obligatorio: `Copy-Item` devuelve la fecha vieja al archivo restaurado y MSBuild
saltea la compilacion); (3) restauracion por copia byte a byte y comparacion de
SHA-256 contra el archivo leido antes de mutar. **14 mutaciones, 14 aplicaciones
y 14 restauraciones con SHA-256 identico.**

## Inventario de ramas

`metodo` es el rango del metodo en el archivo de prueba final; `rama` es el
codigo del nucleo que ese metodo mira.

| grupo | metodo | lineas (archivo:linea) | rama vigilada |
|---|---|---|---|
| TextosConUnSoloDuenoTests | `ElAvisoDeAborto_SaleDeLaTablaEnLosDosIdiomas` | `TextosConUnSoloDuenoTests.cs:36-83` | `AbortRules.cs:283-288` claves de motivo y `:296-297` la lectura de la tabla |
| TextosConUnSoloDuenoTests | `LaFilaDelParacaidas_TieneSuPropiaClaveDeAjuste` | `TextosConUnSoloDuenoTests.cs:93-122` | `Localization.cs:67` y `:381` la clave `settings.parachute` |
| TextosConUnSoloDuenoTests | `LaFranjaDeControles_UsaUnaSolaFamiliaDeClaves` | `TextosConUnSoloDuenoTests.cs:130-157` | `Localization.cs:160` y `:474` la clave `hud.controls.eva` |
| SaveVersionTests | `UnaPartidaV2SinLosBloquesNuevos_AbreConValoresDeFabrica` | `SaveVersionTests.cs:38-77` | `SaveGame.cs:423` la version minima y `:761-763` el mundo de fabrica |
| SaveVersionTests | `UnaPartidaV2ConLosBloquesNuevos_LosConservaAlAbrir` | `SaveVersionTests.cs:80-124` | `SaveGame.cs:775` dificultad del bloque y `:834` tutoriales del bloque |
| SaveVersionTests | `UnaPartidaDeLaVersionNueva_SeAbre` | `SaveVersionTests.cs:127-151` | `SaveGame.cs:883` el tope superior de version |
| SaveVersionTests | `LaPartidaEscritaPorEstaCompilacion_DeclaraLaVersionNuevaYSeRelee` | `SaveVersionTests.cs:154-169` | `SaveGame.cs:577` la version que escribe `Capture` |
| GimbalRulesSurfaceTests | `Motors_NoFormaParteDeLaSuperficiePublica` | `GimbalRulesSurfaceTests.cs:24-34` | `GimbalRules.cs:48` la visibilidad de `Motors` |

## Tabla

`rama` es la rama del nucleo que la prueba mira; `corrida` cita la linea de la
aserción que fallo, con el archivo de prueba final.

| # | suite | prueba | rama | mutación | corrida | rojo observado | veredicto |
|---|---|---|---|---|---|---|---|
| 1 | TextosConUnSoloDuenoTests | `ElAvisoDeAborto_SaleDeLaTablaEnLosDosIdiomas` | `AbortRules.cs:297` la frase sale de la tabla | `:296-297` `Localization.Get(ReasonKey(rejection))` → literal `"La nave no tiene sistema de escape: no se puede abortar."` | FALLO en `TextosConUnSoloDuenoTests.cs:53` | `Assert.Equal Failure: Strings differ` / `Expected: "La nave no responde a los controles: no s"···` / `Actual:   "La nave no tiene sistema de escape: no se"···` / `Con error: 1, Superado: 2` | muerde |
| 2 | TextosConUnSoloDuenoTests | `ElAvisoDeAborto_SaleDeLaTablaEnLosDosIdiomas` | `AbortRules.cs:285` la clave del motivo `EscapeLost` | `:285` `"hud.telemetry.tower.reason.escapeLost"` → `"hud.telemetry.tower.reason.noControl"` | FALLO en `TextosConUnSoloDuenoTests.cs:70` | `Assert.Equal Failure: Strings differ` / `Expected: "El sistema de escape ya no esta unido: el"···` / `Actual:   "La nave no responde a los controles: no s"···` / `Con error: 1, Superado: 2` | muerde |
| 3 | TextosConUnSoloDuenoTests | `ElAvisoDeAborto_SaleDeLaTablaEnLosDosIdiomas` | `Localization.cs:236` el aviso sin acentos | se acentua el texto: `está`, `usó`, `perdió` | FALLO en `TextosConUnSoloDuenoTests.cs:74` | `el aviso sigue con acentos: El sistema de escape ya no está unido: el aborto ya se usó o la torre se perdió.` / `Con error: 1, Superado: 2` | muerde |
| 4 | TextosConUnSoloDuenoTests | `LaFilaDelParacaidas_TieneSuPropiaClaveDeAjuste` | `Localization.cs:67` la clave castellana de la fila | `["settings.parachute"]` → `["settings.parachuteMode"]` | FALLO en `TextosConUnSoloDuenoTests.cs:97` | `la fila del paracaidas necesita una clave de ajuste propia` / `Con error: 1, Superado: 2` | muerde |
| 5 | TextosConUnSoloDuenoTests | `LaFilaDelParacaidas_TieneSuPropiaClaveDeAjuste` | `Localization.cs:381` la clave inglesa es distinta | `["settings.parachute"] = "Parachute difficulty"` → `"Dificultad de paracaidas"` | FALLO en `TextosConUnSoloDuenoTests.cs:107` | `Assert.NotEqual Failure: Strings are equal` / `Expected: Not "Dificultad de paracaidas"` / `Actual:       "Dificultad de paracaidas"` / `Con error: 1, Superado: 2` | muerde |
| 6 | TextosConUnSoloDuenoTests | `LaFranjaDeControles_UsaUnaSolaFamiliaDeClaves` | `Localization.cs:160` la clave castellana de EVA | `["hud.controls.eva"]` → `["hud.controls.evaAction"]` | FALLO en `TextosConUnSoloDuenoTests.cs:134` | `la franja de controles necesita su propia clave de EVA` / `Con error: 1, Superado: 2` | muerde |
| 7 | TextosConUnSoloDuenoTests | `LaFranjaDeControles_UsaUnaSolaFamiliaDeClaves` | `Localization.cs:474` la sigla coincide en los dos idiomas | `["hud.controls.eva"] = "EVA"` → `"EVA suit"` | FALLO en `TextosConUnSoloDuenoTests.cs:146` | `Assert.Equal Failure: Strings differ` / `Expected: "EVA"` / `Actual:   "EVA suit"` / `Con error: 1, Superado: 2` | muerde |
| 8 | SaveVersionTests | `UnaPartidaV2SinLosBloquesNuevos_AbreConValoresDeFabrica` | `SaveGame.cs:423` la version minima aceptada | `FirstSupportedVersion = 1` → `= 3` | FALLO en `SaveVersionTests.cs:58` | `Ors.Core.Persistence.SaveGameException: Version de partida 2 no soportada (se aceptan de 3 a 3).` / `at SaveGameService.Load(...) in SaveGame.cs:line 885` / tambien `:118` / `Con error: 2, Superado: 2` | muerde |
| 9 | SaveVersionTests | `UnaPartidaV2SinLosBloquesNuevos_AbreConValoresDeFabrica` | `SaveGame.cs:761-763` el mundo de fabrica sin bloque | `return WorldSettings.Default` → `new WorldSettings { Difficulty = Ors.Core.Career.Difficulty.Hard }` | FALLO en `SaveVersionTests.cs:64` | `Assert.Equal Failure: Values differ` / `Expected: Normal` / `Actual:   Hard` / `Con error: 1, Superado: 3` | muerde |
| 10 | SaveVersionTests | `UnaPartidaV2ConLosBloquesNuevos_LosConservaAlAbrir` | `SaveGame.cs:775` la dificultad que trae el bloque | `Difficulty = difficulty` → `Ors.Core.Career.Difficulty.Normal` | FALLO en `SaveVersionTests.cs:113` | `Assert.Equal Failure: Values differ` / `Expected: Hard` / `Actual:   Normal` / `Con error: 1, Superado: 3` | muerde |
| 11 | SaveVersionTests | `UnaPartidaV2ConLosBloquesNuevos_LosConservaAlAbrir` | `SaveGame.cs:834` el bucle que relee los tutoriales | `stored?.CompletedTutorials ?? new List<string>` → `new List<string>` | FALLO en `SaveVersionTests.cs:116` | `Assert.True Failure` / `Expected: True` / `Actual:   False` / tambien `:168` / `Con error: 2, Superado: 2` | muerde |
| 12 | SaveVersionTests | `UnaPartidaDeLaVersionNueva_SeAbre` | `SaveGame.cs:883` el tope superior de la version | `save.Version > CurrentVersion` → `>=` | FALLO en `SaveVersionTests.cs:148` | `Ors.Core.Persistence.SaveGameException: Version de partida 3 no soportada (se aceptan de 1 a 3).` / tambien `:165` / `Con error: 2, Superado: 2` | muerde |
| 13 | SaveVersionTests | `LaPartidaEscritaPorEstaCompilacion_DeclaraLaVersionNuevaYSeRelee` | `SaveGame.cs:577` la version que escribe `Capture` | `Version = CurrentVersion` → `Version = 2` | FALLO en `SaveVersionTests.cs:163` | `Assert.Contains Failure: Sub-string not found` / `String:    "{\r\n  "Version": 2,\r\n  "Time": 0,\r\n  "Body"···` / `Not found: ""Version": 3"` / `Con error: 1, Superado: 3` | muerde |
| 14 | GimbalRulesSurfaceTests | `Motors_NoFormaParteDeLaSuperficiePublica` | `GimbalRules.cs:48` la visibilidad de la lista | `private static IReadOnlyList<PartInstance> Motors` → `public static` | FALLO en `GimbalRulesSurfaceTests.cs:32` | `Assert.DoesNotContain Failure: Item found in collection` / `Collection: ["Motors", "Toggle"]` / `Found:      "Motors"` / `Con error: 1, Superado: 0` | muerde |

## Equivalentes por dominio

Ninguna. Las catorce mutaciones pusieron su prueba en rojo, asi que esta tanda no
aporta filas equivalentes ni huecos nuevos. La unica rama que no se puede
mutar desde este frente es la fuente de `game/`, y no es equivalencia: es
superficie de otro frente (ver abajo).

## Lo que estas pruebas no cubren

- **La fuente de la pantalla.** Dos casos leen `game/Scripts/SettingsPanel.cs`
  (`TextosConUnSoloDuenoTests.cs:112-116`) y `game/Scripts/Hud.cs`
  (`:148-151`) para fijar que la clave que pide la escena es la de la tabla.
  `game/` tiene tres unidades escribiendo en esta tanda y la superficie de este
  item no lo incluye: esas cuatro aserciones no se mutaron. El nucleo fija la
  clave (filas 4 a 7); la linea de la escena la fija la guarda, no una mutacion
  observada.
- **La version que consume `game/`.** `SaveGameService.Load` tiene llamadores en
  `game/Scripts/Main.cs` y `game/Scripts/SelfTest.*`; el rango aceptado se muto
  en el nucleo (filas 8 y 12), el manejo del error en la capa de presentacion no.
- **El idioma activo como estado global.** `Localization.SetLanguage` es estado
  estatico; la coleccion serializa las tres pruebas, pero el idioma que deja la
  corrida no se audita.

## Evidencia literal

Linea base antes de tocar nada:

`text
dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj
  Correctas! - Con error:     0, Superado:   966, Omitido:     0, Total:   966, Duracion: 3 s
pwsh tools/cobertura-mutacion.ps1
   suites con auditoria: 118 / 121
   suites sin auditoria: 3
   pruebas auditadas: 335 de 966 (34,7 %)
   filas de hueco: 41  ->  abiertas 0 | cerradas despues 41
`

Cierre, sin mutaciones y tras `-t:Rebuild`:

`text
dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj --no-build
  Correctas! - Con error:     0, Superado:   966, Omitido:     0, Total:   966, Duracion: 3 s
pwsh tools/cobertura-mutacion.ps1
  == Informes leidos: 56
     tablas de auditoria: 60
     suites con auditoria: 121 / 121
     suites sin auditoria: 0
     pruebas auditadas: 343 de 966 (35,5 %)
     veredictos (filas): muerde 494 | diente corto 8 | no muerde 23 | sin clasificar 10
     filas de hueco: 41  ->  abiertas 0 | cerradas despues 41
  == Huecos abiertos (0)
  == Suites sin auditoria (0), orden alfabetico
`

Las diez filas no resueltas que imprime el script (`PRUEBAS-DIENTES-ANILLO.md:44`
y `PRUEBAS-DIENTES-RESTANTES-6.md:53`) y las 36 filas sin prueba concreta vienen
de informes anteriores; ninguna pertenece a este informe.

## `src/` idéntico

`text
src, 102 archivos.cs, SHA-256 agregado antes de la primera mutacion: 7724BA0378C5F2C1E2326D6619247BF82321B0CB8BEAD1C6D547A65FBD1B2D2E
src, 102 archivos.cs, SHA-256 agregado al cerrar:                    7724BA0378C5F2C1E2326D6619247BF82321B0CB8BEAD1C6D547A65FBD1B2D2E
Ors.Core.dll antes de la primera mutacion:                            6C702B0D6A466C4206AAAF71F814BB71194CDD4C4FE37E6886AB8545ED38EAFD
Ors.Core.dll tras -t:Rebuild (y con la suite en 966):                 6C702B0D6A466C4206AAAF71F814BB71194CDD4C4FE37E6886AB8545ED38EAFD
`

El agregado es el SHA-256 de la concatenacion, en orden de ruta, de los SHA-256
en hexadecimal de cada `.cs` de `src/` (sin `bin/` ni `obj/`). Las 14
restauraciones compararon ademas el SHA-256 del archivo restaurado contra el
contenido leido antes de mutar: 14 identicas.

## Key Learnings

- Una prueba que ata la clave y no el literal se audita por los dos lados: la
  fuente de la frase (`AbortRules.cs:297`) y la clave que se elige
  (`:285`). Mutar solo el texto deja pasar el mapeo, y mutar solo el mapeo deja
  pasar la copia.
- La version del formato se audita en tres saltos: el minimo aceptado
  (`SaveGame.cs:423`), el maximo (`:883`) y lo que se escribe (`:577`). Los tres
  son bordes distintos y ninguno cubre a los otros.
- Una mutacion de superficie se prueba con forma, no con texto: volver `Motors`
  a `public` aparece en la reflexion como `Collection: ["Motors", "Toggle"]`, y
  la prueba lo dice sin leer el archivo.
