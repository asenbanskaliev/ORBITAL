# Pruebas dientes de C19-C

Unidad `C19-C` («comparar aceleración temporal y subsistemas aplicables»). La
campaña es `tests/Ors.Core.Tests/CampaignC19Tests.cs`, siete `[Fact]`, uno por
regla: escalones de física, escalones de rieles, los dos sentidos del cambio de
modo y los tres subsistemas medibles. La especificación, el oráculo y las
tolerancias están en `analisis/c19/C19-C-RESULTADOS.md`.

La campaña nació verde: mide comportamiento que ya existe y que `C-14` no
cubría. **`src/` no se tocó en ningún momento**: las siete mutaciones se aplican
y se revierten sobre el propio archivo de prueba, igual que en
`PRUEBAS-DIENTES-C19B5.md`. Seis son de oráculo (se cambia la ley que la prueba
escribe) y una de arnés (se cambia el escalón que la prueba recorre).

| # | campaña | archivo | suite | prueba | mutación | rojo observado | restitución | veredicto |
|---|---|---|---|---|---|---|---|---|
| 1 | C19-C | `tests/Ors.Core.Tests/CampaignC19Tests.cs` | CampaignC19Tests | `LosEscalonesDeFisica_AvanzaElMismoTiempoSimuladoYConservanElEstado` | el escalón deja de multiplicar el tiempo: `sim.Advance(period / speed)` → `sim.Advance(period)` | FALLO en `CampaignC19Tests.cs:178`: `escalón 2×: 2193,1016 s reales tienen que sumar 4386,203 s simulados y sumaron 8772,406 s` | el texto vuelve a su original y el filtro de la campaña da `Superado: 7` | muerde |
| 2 | C19-C | `tests/Ors.Core.Tests/CampaignC19Tests.cs` | CampaignC19Tests | `LosEscalonesDeRieles_ReproducenElMismoEstadoDeLaConica` | la ley dobla la fase: `+ meanMotion * (instant - origin.Time)` → `+ meanMotion * (instant - origin.Time) * 2.0` | FALLO en `CampaignC19Tests.cs:306`: `rieles 5E+0× a 1462,068 s: la posición (216417,331, 58953,612) se aparta de la ley (158681,763, -153939,644) en 2,206E+5 m más de la cota 1,73E-2 m (a·dE con a 173000 m, dE 1E-7)` | ídem | muerde |
| 3 | C19-C | `tests/Ors.Core.Tests/CampaignC19Tests.cs` | CampaignC19Tests | `ElPasoDeFisicaARieles_NoSaltaElEstado` | la ley del borde usa la época inicial: `new OrbitalState(timeBefore, positionBefore, velocityBefore)` → `state` | FALLO en `CampaignC19Tests.cs:404`: `salto a rieles: la posición (167491,403, 110346,672) no sigue a la ley desde el estado anterior (167478,607, 110378,2) (diferencia 3,403E+1 m contra 1,73E-2 m): el modo cambió y la nave saltó` | ídem | muerde |
| 4 | C19-C | `tests/Ors.Core.Tests/CampaignC19Tests.cs` | CampaignC19Tests | `ElPasoDeRielesAFisica_ArrancaDesdeElEstadoCongeladoSinSalto` | el paso esperado mide el doble: `velocityBefore * delta` → `velocityBefore * (delta * 2.0)` | FALLO en `CampaignC19Tests.cs:478`: `vuelta a física: la posición (167478,623, 110378,189) no es el paso de Euler desde el estado de rieles (167478,64, 110378,177) (diferencia 2,11E-2 m): el primer paso integrado saltó` | ídem | muerde |
| 5 | C19-C | `tests/Ors.Core.Tests/CampaignC19Tests.cs` | CampaignC19Tests | `ElConsumoDeCombustible_SumaElTiempoSimuladoEnCadaEscalonYNoBajoRieles` | el gasto másico dobla: `hawk.Thrust / hawk.Isp` → `hawk.Thrust / (hawk.Isp / 2.0)` | FALLO en `CampaignC19Tests.cs:531`: `escalón 1×: en 10 s simulados el motor Hawk tiene que gastar 10 t (F/ISP) y gastó 5 t` | ídem | muerde |
| 6 | C19-C | `tests/Ors.Core.Tests/CampaignC19Tests.cs` | CampaignC19Tests | `ElCalorEnElVacio_SeDisipaConElTiempoSimuladoYNoBajoRieles` | la disipación pasa de 1 % a 2 % por segundo: `0.01 * PhysicsStep` → `0.02 * PhysicsStep` | FALLO en `CampaignC19Tests.cs:586`: `escalón 1×: tras 10 s simulados la cápsula tiene que estar en 64,2435 grados y está en 176,2592` | ídem | muerde |
| 7 | C19-C | `tests/Ors.Core.Tests/CampaignC19Tests.cs` | CampaignC19Tests | `LaRampaDelAnillo_SubeConElTiempoSimuladoYNoBajoRieles` | el objetivo del anillo usa el doble de radio: `System.Math.Sqrt(RingGravity / RingRadius)` → `System.Math.Sqrt(RingGravity / (RingRadius * 2.0))` | FALLO en `CampaignC19Tests.cs:643`: `escalón 1×: media rampa es 1 s simulados y tiene que dejar la mitad de 1,5652 rad/s; quedó en 1,1068` | ídem | muerde |

## Qué mide cada una y a qué hueco sirve

- **1** — los cuatro escalones de física suman el mismo tiempo **simulado** y
  dejan el mismo estado. Es la mitad que `C-14` no cubría: `C-14` sólo usa
  `MaxIndex`. Sirve al hueco 1 de la respuesta verificada de la auditoría.
- **2** — los diez escalones de rieles llegan a `T/3` y a `T` con el estado de la
  ley de Kepler y coinciden entre sí. Complementa a **1** por el otro lado de la
  escalera.
- **3** — el salto física→rieles congela la órbita **del estado actual**, no una
  vieja, y no cambia la energía. Hueco 2: continuidad de modo.
- **4** — la vuelta rieles→física arranca sin salto: el primer paso es el de Euler
  semiimplícito desde el estado congelado, al bit. Es la mitad que ninguna prueba
  afirmaba porque `C-14` sólo mira `Mode` y la energía del estado final.
- **5**, **6** y **7** — los tres subsistemas medibles (consumo, calor y
  gravedad artificial) avanzan con el tiempo simulado, igual en los cuatro
  escalones, y se congelan bajo rieles. Hueco 3.

## Recuento

| veredicto | mutaciones | filas |
|---|---:|---:|
| detectadas (al menos un rojo observado) | 7 | 7 |
| supervivientes | 0 | 0 |
| inválidas (no compilan o rompen el arnés) | 0 | 0 |
| **total** | **7** | **7** |

## Lo que esta campaña no puede morder

- **La ruta de física contra la conica, punto a punto.** El error de fase del
  integrador no lo acota la cota de energía de §0.2. Medido: la órbita del borde
  se aparta **34 m** de la inicial tras `T/4` (rojo de la fila 3). Comparar la
  posición de la física con la ley exigiría una tolerancia de fase inventada, así
  que la física se afirma por energía, por el anillo radial `[rp, ra]` y por la
  identidad entre escalones (que sí es exacta: diferencia `0` a `1e-16`).
- **Tripulación, transferencia de recursos, arrastre atmosférico, globos,
  actitud y escombros.** Las razones están en `analisis/c19/C19-C-RESULTADOS.md`
  §5: sin llamador en el paso de vuelo, sin `dt`, o con un modo que no existe
  porque el warp se corta dentro de la atmósfera. Una campaña que no puede fallar
  no prueba nada y no se escribió.

## Hallazgo, no cubierto por `src/` (fuera de la superficie de esta unidad)

Entrar a rieles no corta el acelerador: `Advance` no mira `Throttle` antes de
congelar la órbita (`FlightSimulator.cs:486-514`) y `AdvanceOnRails` no consume
combustible, así que un pedido de empuje bajo rieles no se simula ni se avisa. La
campaña fija el comportamiento actual; si el producto decide cortar el warp al
encender el motor, la mitad de rieles de la fila 5 cambia de lado.

## Evidencia literal

Siete pruebas verdes, con el `.csproj` absoluto:

`text
dotnet test <repo>-worktrees\ors-c19-c\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~CampaignC19Tests"
  Correctas! - Con error:     0, Superado:     7, Omitido:     0, Total:     7, Duración: 4 s - Ors.Core.Tests.dll (net8.0)
`

Suite completa y verificación, con el `.csproj` absoluto y la corrida con id:

`text
dotnet test <repo>-worktrees\ors-c19-c\tests\Ors.Core.Tests\Ors.Core.Tests.csproj
  Correctas! - Con error:     0, Superado:  1227, Omitido:     0, Total:  1227, Duración: 7 s - Ors.Core.Tests.dll (net8.0)

pwsh -NoProfile -File <repo>-worktrees\ors-c19-c\tools\verify.ps1
  [verde] build OK (codigo 0)
  [verde] suite OK (codigo 0)
  [verde] verificacion COMPLETA en verde: build, suite y 28 verificaciones de escena.
  Godot antes: 0
  Godot despues: 0 (a los 60 s; al cerrar quedaban dos procesos del --click-test apagandose)
  id de la corrida: 20261202T055501Z-5e219cd4
`

## Cruce con el índice de mutación

`text
pwsh -NoProfile -File <repo>-worktrees\ors-c19-c\tools\cobertura-mutacion.ps1
  suites con auditoria: 177 / 177
  suites sin auditoria: 0
  pruebas auditadas: 516 de 1227 (42,1 %)
  veredictos (filas): muerde 814 | diente corto 8 | no muerde 24 | sin clasificar 0
  == Huecos abiertos (0)
`

**El «Aviso de formato» no queda vacío y no es de esta unidad.** Informa dos
tablas de índice sin columna de veredicto: `PRUEBAS-DIENTES-BANDA.md:15`
(`suite | prueba | que afirma | lineas`) y `PRUEBAS-DIENTES-LINEAS-HUD.md:14`.
Las dos son de informes anteriores y no se tocaron. La tabla de recuento de este
informe no entra ahí: el script la lista como tabla ignorada, porque declara
columna de veredicto.

No se corrió `cobertura-mutacion.ps1 -Actualizar`: reescribiría
`analisis/AUDITORIAS-POR-MUTACION.md`, que está fuera de la superficie de esta
unidad. Lo aplica el padre en el cierre.
