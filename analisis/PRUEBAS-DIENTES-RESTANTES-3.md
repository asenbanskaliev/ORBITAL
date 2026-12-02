# Pruebas con dientes — las cinco últimas sin auditar

Ítem 202. Segunda tanda en paralelo con la que toma las primeras cinco de la
lista: acá se tomaron las cinco **del final** de «Suites sin auditar, por
riesgo» (`LocalizationTests` y `ActivationZoneTests` en R5,
`ResourceTransferTests`, `ResourceModelTests` y `ParachuteCurveTests` en R4).
Una mutación mínima en `src/Ors.Core/`, `dotnet build` y `--filter` de una sola
prueba. **Muerden 5 de 5.**

Ninguna de las cinco aparece en las tablas de `analisis/PRUEBAS-DIENTES-*.md`
(cinco nombres buscados, cero coincidencias), así que no hubo que pasar a la
siguiente. `ParachuteCurveTests` se cita en
`PROCEDENCIA.md`, pero sin mutación observada.

`text
status: completed
summary: Se auditaron por mutación las cinco suites del final de la lista sin auditar; las cinco muerden y cada rojo cae en la línea de la regla.
files_changed:
  - analisis/PRUEBAS-DIENTES-RESTANTES-3.md: informe de las cinco mutaciones
evidencia:
  - dotnet build Ors.slnx: "0 Errores" en las once corridas (inicial, cinco mutadas, cinco restauradas)
  - SHA-256 agregado de src/**/*.cs (89 archivos): DB39C73AC4BF4AE94383E6152BF275395630690AD95DBF0F31CD24606BAB5EA3, antes y después
  - tests/Ors.Core.Tests/ActivationZoneTests.cs:72: Assert.True(parachute.ParachuteDeployed)
  - tests/Ors.Core.Tests/LocalizationTests.cs:55: Assert.Equal("clave.inexistente", Localization.Get(...))
  - tests/Ors.Core.Tests/ResourceTransferTests.cs:116: Assert.Equal(0.5, result.Moved, 9)
  - tests/Ors.Core.Tests/ResourceModelTests.cs:21: Assert.Equal(1.5, part.Amount(ResourceId.Fuel), 9)
  - tests/Ors.Core.Tests/ParachuteCurveTests.cs:94: Assert.Equal(25.0 / 250.0, ParachuteRules.PartialAreaFraction, 12)
mutation:
  - ActivationZone.cs:460: sin part.ParachuteDeployed = true -> FALLÓ en ActivationZoneTests.cs:72
  - Localization.cs:91: ": key" -> ": string.Empty" -> FALLÓ en LocalizationTests.cs:55
  - Vessel.cs:1195: Min(amount, Min(available, freeSpace)) -> Min(amount, freeSpace) -> FALLÓ en ResourceTransferTests.cs:116
  - PartInstance.cs:83: "set => SetAmount(ResourceId.Fuel, value);" -> "set { }" -> FALLÓ en ResourceModelTests.cs:21
  - ParachuteRules.cs:114: "25.0 / 250.0" -> "24.0 / 250.0" -> FALLÓ en ParachuteCurveTests.cs:94
risks:
  - Vessel.TransferBetweenTanks no tiene llamador en el juego: su propio docstring lo dice en Vessel.cs:1128-1130 y la transferencia del jugador es DockedTransfer
  - ResourceModelTests.cs:18 compara el getter Fuel contra Amount, que es la misma tabla; el diente lo dan las líneas 21 y 24
  - No se corrió la suite completa ni se usó git, por encargo; sin git no hubo `git status` que confirme el árbol
`

## Tabla

| # | suite | prueba | mutación (archivo:línea) | corrida | veredicto |
|---|---|---|---|---|---|
| 1 | `ActivationZoneTests` | `ActivarLaZona_DespliegaElParacaidas` | `src/Ors.Core/Parts/ActivationZone.cs:460`: se eliminó `part.ParachuteDeployed = true;` de `TryDeployParachute` (la zona acepta el toque y no abre nada) | `Assert.True Failure` — `ActivationZoneTests.cs:72` | **muerde** |
| 2 | `LocalizationTests` | `UnaClaveInexistente_DevuelveLaClave` | `src/Ors.Core/Text/Localization.cs:91`: `? value: key` → `? value: string.Empty` (la clave faltante deja de verse como la clave) | `Assert.Equal Failure: Strings differ` — `LocalizationTests.cs:55` | **muerde** |
| 3 | `ResourceTransferTests` | `TransferirMasDeLoQueHay_MueveSoloLoDisponible` | `src/Ors.Core/Parts/Vessel.cs:1195`: `System.Math.Min(amount, System.Math.Min(available, freeSpace))` → `System.Math.Min(amount, freeSpace)` (se pierde el recorte por lo disponible en origen) | `Assert.Equal Failure: Values are not within 9 decimal places` — `ResourceTransferTests.cs:116` | **muerde** |
| 4 | `ResourceModelTests` | `Combustible_YRecurso_CompartenLaMismaCantidad` | `src/Ors.Core/Parts/PartInstance.cs:83`: `set => SetAmount(ResourceId.Fuel, value);` → `set { }` (el setter de `Fuel` deja de escribir la tabla tipada) | `Assert.Equal Failure: Values are not within 9 decimal places` — `ResourceModelTests.cs:21` | **muerde** |
| 5 | `ParachuteCurveTests` | `CurvaDeArrastre_Estado1MediaApertura_Aporta25Sobre250` | `src/Ors.Core/Physics/ParachuteRules.cs:114`: `PartialAreaFraction = 25.0 / 250.0` → `24.0 / 250.0` (la media apertura deja de valer el literal de la referencia) | `Assert.Equal Failure: Values are not within 12 decimal places` — `ParachuteCurveTests.cs:94` | **muerde** |

Salidas literales de las cinco corridas mudadas:

`text
FullyQualifiedName~ActivationZoneTests.ActivarLaZona_DespliegaElParacaidas
  Con error Ors.Core.Tests.ActivationZoneTests.ActivarLaZona_DespliegaElParacaidas [20 ms]
   Assert.True Failure
Expected: True
Actual:   False
     at Ors.Core.Tests.ActivationZoneTests.ActivarLaZona_DespliegaElParacaidas in...ActivationZoneTests.cs:line 72
  Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 20 ms

FullyQualifiedName~LocalizationTests.UnaClaveInexistente_DevuelveLaClave
  Con error Ors.Core.Tests.LocalizationTests.UnaClaveInexistente_DevuelveLaClave [4 ms]
   Assert.Equal Failure: Strings differ
Expected: "clave.inexistente"
Actual:   ""
     at Ors.Core.Tests.LocalizationTests.UnaClaveInexistente_DevuelveLaClave in...LocalizationTests.cs:line 55
  Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 4 ms

FullyQualifiedName~ResourceTransferTests.TransferirMasDeLoQueHay_MueveSoloLoDisponible
  Con error Ors.Core.Tests.ResourceTransferTests.TransferirMasDeLoQueHay_MueveSoloLoDisponible [16 ms]
   Assert.Equal Failure: Values are not within 9 decimal places
Expected: 0,5 (rounded from 0,5)
Actual:   10 (rounded from 10)
     at Ors.Core.Tests.ResourceTransferTests.TransferirMasDeLoQueHay_MueveSoloLoDisponible in...ResourceTransferTests.cs:line 116
  Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 16 ms

FullyQualifiedName~ResourceModelTests.Combustible_YRecurso_CompartenLaMismaCantidad
  Con error Ors.Core.Tests.ResourceModelTests.Combustible_YRecurso_CompartenLaMismaCantidad [7 ms]
   Assert.Equal Failure: Values are not within 9 decimal places
Expected: 1,5 (rounded from 1,5)
Actual:   18 (rounded from 18)
     at Ors.Core.Tests.ResourceModelTests.Combustible_YRecurso_CompartenLaMismaCantidad in...ResourceModelTests.cs:line 21
  Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 7 ms

FullyQualifiedName~ParachuteCurveTests.CurvaDeArrastre_Estado1MediaApertura_Aporta25Sobre250
  Con error Ors.Core.Tests.ParachuteCurveTests.CurvaDeArrastre_Estado1MediaApertura_Aporta25Sobre250 [42 ms]
   Assert.Equal Failure: Values are not within 12 decimal places
Expected: 0,10000000000000001 (rounded from 0,10000000000000001)
Actual:   0,096000000000000002 (rounded from 0,096000000000000002)
     at Ors.Core.Tests.ParachuteCurveTests.CurvaDeArrastre_Estado1MediaApertura_Aporta25Sobre250 in...ParachuteCurveTests.cs:line 94
  Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 42 ms
`

Las cinco suites vuelven a verde con el árbol restaurado. Filtro de la clase
entera en #2, #3 y #4; la prueba sola en #1 y #5; y una última corrida con los
cinco filtros juntos, que es la que cubre las 20 pruebas de las cinco suites:

`text
ActivationZoneTests       => Correctas! - Con error: 0, Superado: 1, Omitido: 0, Total: 1
LocalizationTests         => Correctas! - Con error: 0, Superado: 6, Omitido: 0, Total: 6
ResourceTransferTests     => Correctas! - Con error: 0, Superado: 5, Omitido: 0, Total: 5
ResourceModelTests        => Correctas! - Con error: 0, Superado: 3, Omitido: 0, Total: 3
ParachuteCurveTests       => Correctas! - Con error: 0, Superado: 1, Omitido: 0, Total: 1
las cinco juntas          => Correctas! - Con error: 0, Superado: 20, Omitido: 0, Total: 20, Duración: 75 ms
`

## Las que no muerden

Ninguna. Las cinco fallan en la línea exacta de la regla que declaran verificar,
así que no hay aserción que agregar en esta tanda.

## Integridad del árbol

`text
antes:   files=89 aggregate=DB39C73AC4BF4AE94383E6152BF275395630690AD95DBF0F31CD24606BAB5EA3
despues: files=89 aggregate=DB39C73AC4BF4AE94383E6152BF275395630690AD95DBF0F31CD24606BAB5EA3
`

Mismo comando del informe anterior: ruta relativa + hash por archivo de los `.cs`
de `src/` sin `obj/` ni `bin/`, concatenados en orden y hasheados.

## Límites de esta auditoría

- Una mutación por prueba, la más fina que conserva la forma de la regla; no se
  recorrieron las demás guardas de cada primitiva.
- Como las cinco muerden, no se repitió la corrida con la clase entera para
  descartar que otra prueba atajara la mutación.
- Las pruebas no se tocaron: el encargo pide auditar, no arreglar.

## Key Learnings

- En este extremo de la lista no había huecos: las cinco muerden y ninguna
  necesita una aserción nueva.
- El orden por riesgo no predice el diente: `ActivationZoneTests`, la última del
  índice, mata en la línea que dice que la zona despliega de verdad.
- Comparar una propiedad consigo misma no salva a la prueba ni la hunde:
  `ResourceModelTests.cs:18` compara `Fuel` contra `Amount`, y el rojo llega por
  las líneas 21 y 24.
