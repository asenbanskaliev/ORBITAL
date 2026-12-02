# Dientes de `CatalogoAlVueloTests`

Ítem 266. Es la última suite del runner sin ninguna mutación observada: cuatro
pruebas. Una mutación mínima por regla, en `src/Ors.Core/`, compilada y corrida
con `--filter` sobre una sola prueba cada vez. **Muerden las cuatro.** Ninguna
prueba fue modificada: no hizo falta una aserción nueva.

Ninguna corrida ejecutó la suite completa: sólo `dotnet build` sobre
`tests/Ors.Core.Tests/Ors.Core.Tests.csproj` y el `--filter` indicado. El
`--list-tests` final sigue dando **678** pruebas.

## Tabla

| # | suite | prueba | mutación (archivo:línea) | corrida | veredicto |
|---|---|---|---|---|---|
| 1 | `CatalogoAlVueloTests` | `ElEmpujeDelCatalogo_EsLaFuerzaQueAplicaElPasoDeVuelo` | `Parts/PartInstance.cs:165` `Definition.Thrust` → `120.0` en `EffectiveThrust` | FALLÓ en `CatalogoAlVueloTests.cs:88`: `Expected: 400` / `Actual: 120` | muerde |
| 2 | `CatalogoAlVueloTests` | `ElIspDelCatalogo_FijaElConsumoPorSegundoDelVuelo` | `Parts/Vessel.cs:212` `Sum(p => p.Definition.MaxMassFlow)` → `Sum(p => 0.5)` | FALLÓ en `CatalogoAlVueloTests.cs:116`: `Expected: 0,057692308` / `Actual: 0,5` | muerde |
| 3 | `CatalogoAlVueloTests` | `LaMasaSecaDelCatalogo_EntraEnLaMasaTotalYEnElCentroDeMasa` | `Parts/Vessel.cs:76` `Sum(p => p.Definition.DryMass)` → `9.5` fijo | FALLÓ en `CatalogoAlVueloTests.cs:148`: `Expected: 0,7` / `Actual: 9,5` | muerde |
| 3b | `CatalogoAlVueloTests` | `LaMasaSecaDelCatalogo_EntraEnLaMasaTotalYEnElCentroDeMasa` | `Parts/Vessel.cs:486` `weighted += part.LocalCenter * m` → `* 1.0` (centro sin ponderar) | FALLÓ en `CatalogoAlVueloTests.cs:141`: `Expected: 4,054545455` / `Actual: 0,436363636` | muerde |
| 4 | `CatalogoAlVueloTests` | `LaCapacidadDelTanqueDelCatalogo_EsElTechoDeLaTransferenciaAcoplada` | `Physics/DockedTransfer.cs:114` `destination.Definition.ResourceCapacity(resource)` → `4.5` fijo en el hueco | FALLÓ en `CatalogoAlVueloTests.cs:202`: `la nave de destino no tiene espacio para ese recurso` | muerde |

La fila 3b es la otra mitad de la regla 3: la 3 mata la masa seca y la 3b el
centro de masa. Las dos aserciones —masa y centro— son observables por separado.

## Pruebas que no muerden

Ninguna. No se agregó ninguna aserción a `CatalogoAlVueloTests.cs`.

El diente corto que esta unidad declaró (el oráculo dividía por `MathUtil.G0`, la
misma constante que el paso multiplica) **se corrigió en el ítem 270**: el oráculo
usa la masa cargada y el `9,8` como literales (`CatalogoAlVueloTests.cs:92-96`).
Medido después del arreglo: con `Numerics/MathUtil.cs:13` `G0 = 9.8` → `9.81` la
prueba **falla** (`Expected: 120` / `Actual: 120,12244898`, línea 95).

Ninguna fila de la tabla queda como límite: las cinco mutaciones observadas ponen
la suite en rojo.

## Evidencia

El filtro de cada corrida fue `--filter "FullyQualifiedName~CatalogoAlVueloTests.<prueba>"`,
abreviado abajo como `…~`.

`text
línea base, antes de mutar:
dotnet test … --filter "FullyQualifiedName~CatalogoAlVueloTests"
  Correctas! - Con error:     0, Superado:     4, Omitido:     0, Total:     4, Duración: 108 ms

# 1  PartInstance.cs:165  Definition.Thrust → 120.0
  Con error Ors.Core.Tests.CatalogoAlVueloTests.ElEmpujeDelCatalogo_EsLaFuerzaQueAplicaElPasoDeVuelo [28 ms]
  Mensaje de error:
   Assert.Equal Failure: Values are not within 9 decimal places
Expected: 400 (rounded from 400)
Actual:   120 (rounded from 119,99999999999999)
  Seguimiento de la pila:
     at Ors.Core.Tests.CatalogoAlVueloTests.ElEmpujeDelCatalogo_EsLaFuerzaQueAplicaElPasoDeVuelo in …\CatalogoAlVueloTests.cs:line 88
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1

# 2  Vessel.cs:212  MaxMassFlow → 0.5
  Con error Ors.Core.Tests.CatalogoAlVueloTests.ElIspDelCatalogo_FijaElConsumoPorSegundoDelVuelo [28 ms]
  Mensaje de error:
   Assert.Equal Failure: Values are not within 9 decimal places
Expected: 0,057692307999999998 (rounded from 0,057692307692307696)
Actual:   0,5 (rounded from 0,49999999999997158)
  Seguimiento de la pila:
     at Ors.Core.Tests.CatalogoAlVueloTests.ElIspDelCatalogo_FijaElConsumoPorSegundoDelVuelo in …\CatalogoAlVueloTests.cs:line 116
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1

# 3  Vessel.cs:76  DryMass → 9.5 fijo
  Con error Ors.Core.Tests.CatalogoAlVueloTests.LaMasaSecaDelCatalogo_EntraEnLaMasaTotalYEnElCentroDeMasa [12 ms]
  Mensaje de error:
   Assert.Equal Failure: Values are not within 9 decimal places
Expected: 0,69999999999999996 (rounded from 0,69999999999999996)
Actual:   9,5 (rounded from 9,5)
  Seguimiento de la pila:
     at Ors.Core.Tests.CatalogoAlVueloTests.LaMasaSecaDelCatalogo_EntraEnLaMasaTotalYEnElCentroDeMasa in …\CatalogoAlVueloTests.cs:line 148
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1

# 3b Vessel.cs:486  weighted += LocalCenter * m → * 1.0
  Con error Ors.Core.Tests.CatalogoAlVueloTests.LaMasaSecaDelCatalogo_EntraEnLaMasaTotalYEnElCentroDeMasa [9 ms]
  Mensaje de error:
   Assert.Equal Failure: Values are not within 9 decimal places
Expected: 4,0545454550000004 (rounded from 4,0545454545454547)
Actual:   0,436363636 (rounded from 0,43636363636363634)
  Seguimiento de la pila:
     at Ors.Core.Tests.CatalogoAlVueloTests.LaMasaSecaDelCatalogo_EntraEnLaMasaTotalYEnElCentroDeMasa in …\CatalogoAlVueloTests.cs:line 141
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1

# 4  DockedTransfer.cs:114  hueco del destino → 4.5 fijo
  Con error Ors.Core.Tests.CatalogoAlVueloTests.LaCapacidadDelTanqueDelCatalogo_EsElTechoDeLaTransferenciaAcoplada [14 ms]
  Mensaje de error:
   la nave de destino no tiene espacio para ese recurso
  Seguimiento de la pila:
     at Ors.Core.Tests.CatalogoAlVueloTests.LaCapacidadDelTanqueDelCatalogo_EsElTechoDeLaTransferenciaAcoplada in …\CatalogoAlVueloTests.cs:line 202
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1

# diente corto declarado de la prueba 1: MathUtil.cs:13  G0 = 9.8 → 9.81
  Correctas! - Con error:     0, Superado:     1, Omitido:     0, Total:     1, Duración: 34 ms

# todas restauradas y recompiladas
dotnet test … --filter "FullyQualifiedName~CatalogoAlVueloTests"
  Correctas! - Con error:     0, Superado:     4, Omitido:     0, Total:     4, Duración: 31 ms
dotnet test … --list-tests  -> 678 pruebas
`

## `src/` idéntico

`text
src, 90 archivos fuente, SHA-256 agregado antes:   F54285DDAE4F5DC0BA56B03AF2E44A0F8A9203B0DADDE97A36EB899C10319F80
src, 90 archivos fuente, SHA-256 agregado después: F54285DDAE4F5DC0BA56B03AF2E44A0F8A9203B0DADDE97A36EB899C10319F80
`

El `dotnet build` dejó tres `.cs` generados bajo `src/Ors.Core/obj/Debug/net8.0`
(`AssemblyAttributes`, `AssemblyInfo`, `GlobalUsings`); son salida de
compilación, no fuente, y quedan fuera del agregado. El agregado es
SHA-256 de la lista ordenada de `ruta + hash` de los 90 `.cs` fuente.

## Key Learnings

- La suite no tenía ninguna mutación pero estaba bien armada: cada prueba usa dos
  piezas con valores distintos del catálogo, así que ninguna constante única
  satisface las dos, y las cuatro muerden con una mutación de un solo punto.
- El hueco del índice era de registro, no de dientes: cerrarlo no costó una línea
  de prueba.
- El único punto flojo es el oráculo de la prueba 1, que divide por `G0` la misma
  constante que el paso multiplica: un cambio de `G0` no se ve. Es un límite de
  la unidad, no de la regla.
