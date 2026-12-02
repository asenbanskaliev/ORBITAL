# Índice de auditorías por mutación

Estado de qué pruebas tienen una mutación observada y cuáles no. Reemplaza la
lectura de los informes sueltos: cada fila nombra el archivo que la respalda.

La tabla no es exhaustiva ni pretende serlo: las filas se copian de los informes
cuando se revisan. La revisión a mano dejó afuera las de ESTRUCTURA, MENORES,
MUNDO y TRANSFERENCIA. El bloque de recuento las cuenta igual; copiarlas acá
sigue pendiente.

Fuente del inventario: `dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj
--list-tests`, agrupado por el cuarto segmento del nombre completo
(`Ors.Core.Tests.<suite>.<prueba>`).

Las cifras de este índice no se escriben a mano: las calcula
`tools/cobertura-mutacion.ps1` desde los informes y desde `--list-tests`. El
bloque de recuento es la única fuente del total; si el script y este índice no
coinciden, gana el script.

Vocabulario, el mismo de los informes:

- **muerde**: falla al neutralizar la regla que declara verificar.
- **no muerde**: sigue verde con la regla neutralizada.
- **diente corto**: falla con la mutación directa, pero una mutación fina que
  conserva la forma de la regla la deja pasar.

`—` en la columna de pruebas significa que el informe no nombra una prueba
concreta (banderas de escena, o el caso "no existe").

## Suites del runner

| suite | pruebas auditadas | veredicto | informe (archivo) |
|---|---|---|---|
| `BuoyancyTests` | 1/4 `UnaNaveLigera_FlotaYNoSeHunde` | muerde | `PRUEBAS-DIENTES-AGUA.md` |
| `WaterTests` | 1/9 `EnElMar_UnImpactoQueDestruiriaEnTierraAmeriza` | muerde por el daño por pieza; **diente corto**: no fija el umbral catastrófico | `PRUEBAS-DIENTES-AGUA.md` |
| `WaterTests` | 1/9 `LaSuperficieDelMarTapaElTerreno` | muerde | `PRUEBAS-DIENTES-AGUA.md` |
| `DebrisTests` | 1/7 `MasEscombrosQueElTope_DescartanLosMasViejos` | muerde la condición de descarte; **diente corto**: no fija `MaxDebris` | `PRUEBAS-DIENTES-AGUA.md` |
| `VesselCollisionTests` | 1/6 `DosNavesQueSeCruzan_ConservanElMomentoTotal` | muerde el momento; **diente corto**: no fija la restitución | `PRUEBAS-DIENTES-AGUA.md` |
| `ParachuteTests` | 1/14 `AVelocidadExcesiva_NoDespliega` | muerde que exista el corte; **diente corto**: no fija los 250 m/s | `PRUEBAS-DIENTES-AGUA.md` |
| `PartCatalogDataTests` | 1/9 `ElParacaidas_DespliegaHastaLos250MetrosPorSegundoDeLasFilas487y488` | **diente corto**: comparación contra el literal de la constante | `PRUEBAS-DIENTES-AGUA.md` |
| `BaseAnchorTests` | 1/4 `UnaNaveApoyadaConBaseYMandoSeAncla` | muerde | `PRUEBAS-DIENTES-BASES.md` |
| `BaseActionTests` | 1/4 `AlAnclar_LaNaveQuedaAncladaYLaZonaOfreceSoltar` | muerde | `PRUEBAS-DIENTES-BASES.md` |
| `BaseSaveTests` | 1/4 `UnaNaveAnclada_SeGuardaAncladaYSeCargaAnclada` | muerde | `PRUEBAS-DIENTES-BASES.md` |
| `BaseServeTests` | 1/12 `LaNaveVisitanteEnOtroCuerpo_EsRechazada` | muerde | `PRUEBAS-DIENTES-BASES.md` |
| `BaseServeTests` | 1/12 `LaZonaOfreceReabastecerConBaseAncladaYCercana` | muerde | `PRUEBAS-DIENTES-BASES.md` |
| `BaseRepairTests` | 1/6 `NoSeReparaUnaPiezaDesprendida` | muerde | `PRUEBAS-DIENTES-BASES.md` |
| `CareerTests` | 1/10 `PremioDeMision_EsElPromedioDeLasPiezasQueLaCarreraNoTrae` | muerde | `PRUEBAS-DIENTES-CARRERA.md` |
| `CareerTests` | 1/10 `ComprarConFondos_DescuentaYDesbloquea` | muerde | `PRUEBAS-DIENTES-CARRERA.md` |
| `PrecisionLandingTests` | 1/7 `ConLaMejoraComprada_LaPataSufreMenosDanoEnElMismoEscenario` | muerde | `PRUEBAS-DIENTES-CARRERA.md` |
| `PrecisionLandingTests` | 1/7 `LandingRules_ReconoceSoloLasPatas` | muerde | `PRUEBAS-DIENTES-CARRERA.md` |
| `PrecisionLandingTests` | 1/7 `LandingRules_EscalaSoloLaToleranciaDeLasPatas` | muerde | `PRUEBAS-DIENTES-CARRERA.md` |
| `PrecisionLandingTests` | 1/7 `SinLaMejora_ElMultiplicadorEsNeutro` | **diente corto**: no fija el default de `FlightSimulator.LandingToleranceMultiplier` | `PRUEBAS-DIENTES-CARRERA.md` |
| `PrecisionLandingTests` | 0/7 — | **hueco**: no existe prueba de `CrashSpeed` con el multiplicador | `PRUEBAS-DIENTES-CARRERA.md` |
| `TractionTests` | 1/20 `LaTraccionCreceConLaCarga` | muerde; endurecida el 29/11/2026 | `PRUEBAS-DIENTES-FISICA.md` |
| `TractionTests` | 1/20 `EnUnaPendiente_LaGravedadEmpujaHaciaAbajo` | muerde el paso de física; **diente corto**: no fija `SlopeAtAngle` del terreno | `PRUEBAS-DIENTES-FISICA.md` |
| `TractionTests` | 1/20 `EnUnaPendiente_LaGravedadEmpujaHaciaAbajo` | no muerde la mutación de `TerrainGenerator.SlopeAtAngle` | `PRUEBAS-DIENTES-MATEMATICA.md` |
| `ThermalTests` | 2/28 `EnElVacio_UnaPiezaCalienteSeEnfria`, `EnElVacio_LaPerdidaPorSegundoEsLaDelOriginal` | la primera muerde que el vacío disipe (`CoolInVacuum` devolviendo la temperatura intacta: «paso 0: 900 no bajó de 900»); la segunda fija la cifra de la referencia, 18 °C/s a 800 °C, con la exponencial de 150 s da 5,3155950000000001 | `analisis/cambios/393-umbral-calor.md` |
| `ThermalTests` | 1/28 `Temperatura_CalientaRapidoYEnfriaLento` | muerde | `PRUEBAS-DIENTES-IMPACTO.md` |
| `ThermalTests` | 3/28 `EnElVacio_LaPerdidaAcumuladaSigueLaLeyDelOriginal` | muerde: con la exponencial de 150 s a los 60 s da 603,28804143208356 °C contra los 42,742108578650459 de la ley de la referencia | `analisis/cambios/393-umbral-calor.md` |
| `FairingSplitTests` | 1/5 `AlSepararElCarenado_QuedanEscombros` | muerde | `PRUEBAS-DIENTES-FISICA.md` |
| `CoverageTests` | 1/6 `AlAvanzarDeEtapa_NoSeEnciendeUnMotorTapado` | muerde | `PRUEBAS-DIENTES-FISICA.md` |
| `DockingTests` | 1/16 `AlFusionar_LaTemperaturaEsLaMayor` | muerde la inversión del operador; el `Max` es inobservable por el flujo público | `PRUEBAS-DIENTES-FISICA.md` |
| `DockingTests` | 1/16 `FusionarNaves_SumaLaMasa` | muerde | `PRUEBAS-DIENTES-RESTO.md` |
| `DockingTests` | 1/16 `AlFusionar_LaIntegridadDelInvitadoSobrevive` | muerde; la segunda aserción no mide (la pieza original no la toca la fusión) | `PRUEBAS-DIENTES-RESTO.md` |
| `DockingTests` | 1/16 `AVelocidadAlta_NoSeAcoplan` | muerde | `PRUEBAS-DIENTES-RESTO.md` |
| `PhysicsTests` | 1/18 `NoSeAceleraEnRielesDentroDeLaAtmosfera` | muerde por rebote (techo de 2000 m, no la ley `1/r²`) | `PRUEBAS-DIENTES-FISICA-2.md` |
| `PhysicsTests` | 1/18 `ElCalorSePuedeAjustarSinTocarElModelo` | **no muerde** (compara la densidad contra sí misma) | `PRUEBAS-DIENTES-FISICA-2.md` |
| `PhysicsTests` | 1/18 `Arrastre_CreceConElCuadradoDeLaVelocidad` | muerde | `PRUEBAS-DIENTES-FISICA-2.md` |
| `PhysicsTests` | 1/18 `FuerzaDescentrada_GeneraTorqueConSignoCorrecto` | muerde | `PRUEBAS-DIENTES-FISICA-2.md` |
| `VesselTests` | 1/17 `SinCombustible_LosMotoresNoEmpujan` | muerde | `PRUEBAS-DIENTES-FISICA-2.md` |
| `VesselTests` | 1/17 `ConsumoDeCombustible_BajaLaMasaAlRitmoDelFlujoMasico` | muerde | `PRUEBAS-DIENTES-FISICA-2.md` |
| `VesselTests` | 1/17 `CentroDeMasa_EsElPromedioPonderadoPorMasa` | muerde | `PRUEBAS-DIENTES-FISICA-2.md` |
| `VesselTests` | 1/17 `Inercia_EsPositivaYAumentaConLaDistancia` | **diente corto**: positivo y monótono no fijan el momento propio | `PRUEBAS-DIENTES-FISICA-2.md` |
| `VesselTests` | 1/17 `DeltaV_SigueLaEcuacionDelCohete` | **no muerde**: el oráculo repite `MathUtil.G0` | `PRUEBAS-DIENTES-MATEMATICA.md` |
| `PartIntegrityTests` | 1/7 `DosGolpesSuaves_RompenLoQueUnoFuerte` | muerde | `PRUEBAS-DIENTES-IMPACTO.md` |
| `PartIntegrityTests` | 1/7 `UnGolpeSobreElUmbralCatastrofico_DestruyeLaNaveAunqueElMandoNoToqueElSuelo` | muerde al alza; **diente corto**: ciego a la baja (el umbral se deriva de la constante) | `PRUEBAS-DIENTES-IMPACTO.md` |
| `DebrisTests` | 1/7 `MasEscombrosQueElTope_DescartanLosMasViejos` con `MaxDebris` 32→16 | **no muerde** el valor del tope (el fixture lee la constante) | `PRUEBAS-DIENTES-IMPACTO.md` |
| `MathTests` | 1/15 `NormalizeAngle_QuedaEnRangoMenosPiPi` | muerde | `PRUEBAS-DIENTES-MATEMATICA.md` |
| `MathTests` | 1/15 `Vec2d_MagnitudYNormalizacion_DevuelveVectorUnitario` | muerde | `PRUEBAS-DIENTES-MATEMATICA.md` |
| `WorldTests` | 1/15 `Gravedad_SigueLaLeyDelCuadradoInverso` | muerde | `PRUEBAS-DIENTES-MATEMATICA.md` |
| `OrbitalTests` | 1/14 `OrbitaCircular_TienePeriodoCorrecto` | muerde | `PRUEBAS-DIENTES-MATEMATICA.md` |
| `SaveAllPartsTests` | 1/5 `GuardarCargarYGuardarOtraVez_ProduceLaMismaPartida` | muerde la restauración; **diente corto**: no muerde la escritura (corregido por otra prueba el 29/11/2026) | `PRUEBAS-DIENTES-PERSISTENCIA.md` |
| `FleetSaveTests` | 1/7 `GuardarYCargar_ConservaElCuerpoCentralDeCadaNave` | muerde | `PRUEBAS-DIENTES-PERSISTENCIA.md` |
| `IntegritySaveTests` | 1/3 `UnaPartidaViejaSinIntegridad_SeLeeIntacta` | muerde | `PRUEBAS-DIENTES-PERSISTENCIA.md` |
| `ResourceSaveTests` | 1/4 `GuardarYCargar_ConservaElMapaDeRecursos` | muerde | `PRUEBAS-DIENTES-PERSISTENCIA.md` |
| `BalloonSaveTests` | 1/3 `UnGloboAgotado_SeGuardaAgotadoYNoReviveAlCargar` | muerde | `PRUEBAS-DIENTES-PERSISTENCIA.md` |
| `PartStateSaveTests` | 1/6 `UnaCargaFueraDeRango_SeRecortaAlCargar` | muerde | `PRUEBAS-DIENTES-PERSISTENCIA.md` |
| `BaseSaveTests` | 1/4 `LaFlotaConservaElAnclajeDeCadaNave` | muerde | `PRUEBAS-DIENTES-PERSISTENCIA.md` |
| `BaseSaveTests` | 1/4 `UnaNaveAnclada_ConservaElAnguloAlGuardarYCargar` | muerde | `PRUEBAS-DIENTES-RESTO.md` |
| `ControlSurfaceTests` | 1/9 `SinDensidad_LaAletaNoGeneraPar` | muerde la fórmula; **diente corto**: no muerde el cableado atmósfera→aleta | `PRUEBAS-DIENTES-RESTO.md` |
| `ControlSurfaceTests` | 1/9 `ElParDeAletasPublicado_TieneElSignoDelEje` | muerde el signo; **diente corto**: no fija la magnitud | `PRUEBAS-DIENTES-RESTO.md` |
| `BaseRepairZoneTests` | 1/3 `ConUnClienteDanado_LaZonaOfreceReparar` | muerde | `PRUEBAS-DIENTES-ZONA.md` |
| `BaseRepairZoneTests` | 1/3 `AlRepararPorLaZona_LaIntegridadSubeYLaBaseGastaBateria` | muerde | `PRUEBAS-DIENTES-ZONA.md` |
| `BaseRepairZoneTests` | 1/3 `ConUnClienteSanoYConCombustibleBajo_LaZonaOfreceReabastecer` | muerde | `PRUEBAS-DIENTES-ZONA.md` |
| `FlightTests` | 1/7 `CaidaLibreEnElVacio_AceleraConLaGravedadLocal` | muerde el paso de física; mutación directa, no fija la ley `1/r²` | `PRUEBAS-DIENTES-VUELO.md` |
| `BurnAutopilotTests` | 1/9 `EjecutaLaManiobraYLlegaAlDeltaVPedido` | muerde el corte por delta-v | `PRUEBAS-DIENTES-VUELO.md` |
| `ManoeuvreTests` | 1/12 `QuemaPrograde_SubeElApoapsisYConservaElPeriapsis` | muerde el signo del delta-v del nodo | `PRUEBAS-DIENTES-VUELO.md` |
| `CapturePlannerTests` | 1/9 `ElApuntado_SubeElPeriapsisAlRadioPedido` | muerde el criterio de apuntado | `PRUEBAS-DIENTES-VUELO.md` |
| `TrajectoryPredictorTests` | 1/7 `LosTramos_SonContinuosEnElTiempo` | muerde el instante de fin del tramo | `PRUEBAS-DIENTES-VUELO.md` |
| `DragModelTests` | 2/4 `LaVelocidadTerminalConParacaidas_CoincideConLaIntegrada`, `LaVelocidadDeDescensoConParacaidas_EsLaDelOriginal` | la primera muerde el `v²` de `Compute` por integración; la segunda muerde `ParachuteAreaFactor` (con 12,0 el descenso da 8,5201 m/s contra los 5,6000 de la referencia) | `PRUEBAS-DIENTES-MUNDO-2.md` |
| `TerrainChunkTests` | 1/6 `ElBordeDeDosTramosEsContinuo` | muerde la costura entre tramos contiguos | `PRUEBAS-DIENTES-MUNDO-2.md` |
| `PlanetFeaturesTests` | 1/4 `LosAnillosEstanFueraDelRadioDelPlaneta` | muerde el cuerpo del que sale el radio del anillo | `PRUEBAS-DIENTES-MUNDO-2.md` |
| `DifficultyTests` | 1/4 `Realista_AplicaElIspYLasMasasDelOriginal` | muerde un multiplicador del preset | `PRUEBAS-DIENTES-MUNDO-2.md` |
| `SystemOverrideTests` | 1/4 `EnRealista_LaLunaEscalaSuGravedadPorElFactorPropio` | muerde el override de gravedad de la Luna | `PRUEBAS-DIENTES-MUNDO-2.md` |

### Recuento

<!-- inicio recuento -->
> Generado por `tools/cobertura-mutacion.ps1 -Actualizar`. No editar a mano:
> el script reescribe este bloque desde los informes y desde `--list-tests`.

| métrica | valor |
|---|---|
| suites del runner | 187 |
| pruebas del runner (filas de `--list-tests`) | 1286 |
| informes leídos | 92 |
| suites con al menos una auditoría de mutación | **187** |
| suites sin ninguna auditoría | **0** |
| pruebas con una mutación observada | **557** de 1286 (43,3 %) |
| pruebas que viven en una suite ya auditada pero no fueron auditadas | 729 |
| pruebas en suites sin ninguna auditoría | 0 |

Las tres cifras de pruebas cierran entre sí: 557 auditadas +
729 en suites auditadas sin auditar + 0 en suites sin
auditar = 1286.

De las 557 auditadas, 9 están citadas sólo en prosa, sin fila de tabla:
`DockedTransferTests.SinEspacioEnElDestino_NoSeMueveNada` (PRUEBAS-DIENTES-COMPLETO-3.md).
`GameSettingsTests.LosValoresFueraDeRango_SeRecortan` (PRUEBAS-DIENTES-CALOR-PARACAIDAS.md, PRUEBAS-DIENTES-FINAL.md).
`LocalizationTests.LasClavesDeLosCuatroBloques_ExistenEnLosDosIdiomasYCambian` (PRUEBAS-DIENTES-714.md).
`PartCatalogDataTests.ElParacaidas_DespliegaHastaLos250MetrosPorSegundoDeLasFilas487y488` (PRUEBAS-DIENTES-AGUA.md).
`PlayerFileQuarantineTests.SiElTemporalNoLlegaALaRutaViva_ElArchivoApartadoVuelveASuLugar` (PRUEBAS-DIENTES-RESPALDO.md).
`PlayerFileTests.SinReemplazoAtomico_SiElTemporalNoLlega_ElAnteriorVuelveASuRuta` (PRUEBAS-DIENTES-RESPALDO.md).
`ThermalTests.Calor_UnaPiezaFueraDeTolerancia_InvalidaLaNave` (PRUEBAS-DIENTES-COMPLETO.md, PRUEBAS-DIENTES.md).
`WorldTests.AtmosferaTerrestre_DecaeYSeAnulaEnElBorde` (PRUEBAS-DIENTES-FISICA-2.md, PRUEBAS-DIENTES-MUNDO.md).
`WorldTests.Gravedad_SigueLaLeyDelCuadradoInverso` (PRUEBAS-DIENTES-FISICA-2.md, PRUEBAS-DIENTES-MATEMATICA.md, PRUEBAS-DIENTES-MUNDO.md).

Filas de auditoría: 886 sobre 557 pruebas auditadas. Un mismo
test puede aportar varias filas cuando el informe aplica varias mutaciones.

Auditorías por veredicto, según las palabras de cada fila (`muerde`,
`no muerde`, `diente corto`, `siguió verde`): muerde 854, diente corto 8,
no muerde 24, sin clasificar 0. Las formas que niegan una parte
(`no fija`, `no muerde la mitad`, `sólo detecta`, `sólo al alza`, `sigue verde
al subir`) cuentan como diente corto; la regla y su orden viven en
`Get-VerdictKind`, en `tools/cobertura-mutacion.ps1`.

Informes que aportaron al menos una fila: 78 de 92.
Sin filas de tabla:
`PRUEBAS-DIENTES-716.md`, `PRUEBAS-DIENTES-722.md`, `PRUEBAS-DIENTES-723.md`, `PRUEBAS-DIENTES-727.md`, `PRUEBAS-DIENTES-743.md`, `PRUEBAS-DIENTES-CARRERA-ESCENA.md`, `PRUEBAS-DIENTES-CARRERA.md`, `PRUEBAS-DIENTES-COMPLETO-4.md`, `PRUEBAS-DIENTES-ESCENAS-2.md`, `PRUEBAS-DIENTES-ESCENAS-3.md`, `PRUEBAS-DIENTES-ESCENAS.md`, `PRUEBAS-DIENTES-HUD-2.md`, `PRUEBAS-DIENTES-HUD.md`, `PRUEBAS-DIENTES-TRANSFER.md`.

Tablas de escena leídas y excluidas (banderas de `--headless`, fuera de `--list-tests`):
12 en 12 informes.

Filas que el script no pudo atribuir: 48 (ver la salida del script).

Cifra viva, y la única: suites sin auditoría = 0 de 187.
La calcula y la imprime `pwsh tools/cobertura-mutacion.ps1`, no se copia a mano:
cuenta las suites del runner sin ninguna fila de auditoría en
`analisis/PRUEBAS-DIENTES*.md` (el glob incluye el informe base). La sección del
registro histórico por riesgo que sigue es una foto con fecha; no describe el
estado de hoy y no compite con esta cifra.
<!-- fin recuento -->

### Registro histórico por riesgo (foto del 29/11/2026)

Esta sección es un **registro histórico, no el estado de hoy**. Se llamaba
«Suites sin auditar, por riesgo» y ese nombre envejeció: es la foto del orden de
riesgo que se usó para elegir las tandas de auditoría. Cuando se escribió, 36
suites no tenían ninguna mutación observada. El criterio fue el daño de un falso
verde: primero lo que destruye una partida en vuelo o la pierde al guardar, al
final lo que sólo se ve en pantalla.

La **cifra viva es una sola** y no sale de esta lista: la calcula y la imprime
`pwsh tools/cobertura-mutacion.ps1`, que cuenta las suites del runner sin
ninguna fila de auditoría en `analisis/PRUEBAS-DIENTES*.md` (el glob no lleva
guion antes del asterisco; con guion deja afuera el informe base
`PRUEBAS-DIENTES.md`). El bloque de recuento de arriba publica ese valor en la
fila «suites sin ninguna auditoría»; esta sección no se regenera y no lo repite.
Las 36 suites de la lista ya tienen fila de auditoría: se conserva porque el
orden por riesgo es manual y sirve para decidir qué auditar primero si aparece
una suite nueva.

La pertenencia a esta lista la decidía el script; el orden por riesgo siempre
fue manual. Bajó de 50 a 36 porque catorce suites pasaron a la tabla de arriba
con los informes de ESTRUCTURA (3), MENORES (5), MUNDO (3) y TRANSFERENCIA (3),
que el índice no citaba. Después de la foto, las tandas
`PRUEBAS-DIENTES-RESTANTES-2.md` a `PRUEBAS-DIENTES-RESTANTES-8.md`,
`PRUEBAS-DIENTES-COMPLETO-3.md` y `PRUEBAS-DIENTES-COMPLETO-4.md` la vaciaron.

Los números entre paréntesis son las pruebas del runner de cada suite al
29/11/2026.

**R1 — vuelo, órbita y control (un falso verde pierde la nave):**

1. `AbortTests` (6)
2. `AbortImpulseTests` (4)
3. `SeparationAndRcsTests` (7)
4. `BoosterTests` (6)
5. `CrewControlTests` (4)
6. `CrewEvaTests` (8)
7. `EvaAttitudeTests` (4)
8. `EvaBackpackTests` (4)
9. `ArtificialGravityTests` (4)
10. `GravityRingTests` (5)
11. `AdaptationTests` (4)

**R2 — persistencia, carrera y estado de partida:**

12. `RevertTests` (4)
13. `TeleportTests` (4)
14. `UpgradeTests` (5)
15. `NewPartsCareerTests` (4)

**R3 — estructura, piezas y colisión:**

16. `VesselDesignTests` (13)
17. `PartVariantTests` (4)
18. `FleetCollisionTests` (3)
19. `FleetCompatibilityTests` (1)
20. `BalanceMarginTests` (2)
21. `BasePartTests` (2)

**R4 — mundo, terreno y sistemas:**

22. `TerrainCacheTests` (4)
23. `SolarSystemLoaderTests` (10)
24. `SystemMapFrameTests` (9)
25. `SystemScaleTests` (4)
26. `SystemDataTests` (3)
27. `SphereOfInfluenceTests` (5)
28. `RailsSafetyTests` (3)
29. `RailsWaterTests` (2)
30. `BalloonTests` (4)
31. `BalloonActionTests` (4)
32. `ParachuteCurveTests` (3)
33. `ResourceModelTests` (3)
34. `ResourceTransferTests` (5)

**R5 — presentación, audio y texto:**

35. `LocalizationTests` (6)
36. `ActivationZoneTests` (3)

## Banderas de escena (fuera del runner)

No están en `--list-tests`: se auditan con `--headless --path game`. Se dejan acá
porque el índice tiene que decir qué cobertura de mutación existe y cuál no.

| bandera | líneas o casos auditados | veredicto | informe (archivo) |
|---|---|---|---|
| `--career-test` | pago, guarda de despegue, compra, premio | muerde 2 de 3 casos; **no muerde** el premio fijo ni la guarda `_airborne` sola | `PRUEBAS-DIENTES-CARRERA-ESCENA.md` |
| `--editor-test` | tienda de mejoras y catálogo | muerde por el catálogo, no por la tienda (saldo circular) | `PRUEBAS-DIENTES-CARRERA-ESCENA.md` |
| `--node-test` | nodo prograde | muerde | `PRUEBAS-DIENTES-ESCENAS.md` |
| `--burn-test` | delta-v acumulado | muerde | `PRUEBAS-DIENTES-ESCENAS.md` |
| `--abort-test` | impulso del LES | no muerde; cerrado por el ítem 139 el 29/11/2026 | `PRUEBAS-DIENTES-ESCENAS.md` |
| `--eva-test` | ritmo de consumo y cuerda | no muerde; cerrado por el ítem 140 el 29/11/2026 | `PRUEBAS-DIENTES-ESCENAS.md` |
| `--mixed-test` | apagado del booster sólido | muerde | `PRUEBAS-DIENTES-ESCENAS.md` |
| `--system-test` | encuadre del mapa | muerde; la cota 1b (encuadre por exceso) no muerde | `PRUEBAS-DIENTES-ESCENAS-2.md` |
| `--menu-test` | composición de naves de ejemplo | no muerde; cerrado por el ítem 158 el 29/11/2026 | `PRUEBAS-DIENTES-ESCENAS-2.md` |
| `--design-test` | restauración de piezas | muerde | `PRUEBAS-DIENTES-ESCENAS-2.md` |
| `--editor-test` | descuento de la compra suelta | no muerde; cerrado por el ítem 159 el 29/11/2026 | `PRUEBAS-DIENTES-ESCENAS-2.md` |
| `--perf-test` | digest de pasos | muerde | `PRUEBAS-DIENTES-ESCENAS-2.md` |
| `--mar-test` | orden de dibujo mar/terreno | muerde | `PRUEBAS-DIENTES-ESCENAS-2.md` |
| `--hud-test` | energía, sonda/RCS/anillo, paracaídas, torre, acople | muerden las cinco | `PRUEBAS-DIENTES-HUD.md` |
| `--hud-test` | ancho, aviso de acople, carenado | muerden 2 de 3; **no muerde** el ancho (el tope vive en el autotest) | `PRUEBAS-DIENTES-HUD-2.md` |

## Huecos declarados

Una fila de auditoría cuyo veredicto no es `muerde` puede ser un hueco abierto o
una fila que ya se corrigió después de la mutación. El script las separa en dos
bloques, cada uno con sus marcadores, y no mezcla las dos cosas: mezclarlas hacía
que el índice reclamara trabajo ya hecho.

**Huecos abiertos.** Lo que falta hoy. Una línea por fila, con el archivo y la
línea donde vive y el ítem de `TODO.md` cuando la propia fila lo nombra; el ítem
no se adivina.

**Cerradas después.** Lo que la auditoría declaró flojo y ya no lo está. La
columna `cierre` dice con qué evidencia salió de la lista de abiertos, porque el
veredicto de la izquierda es el registro de la auditoría, no el estado de hoy.

El criterio de cierre es explícito y conservador: ante la duda, la fila sigue
abierta. Una fila se cierra sólo si el informe tiene una sección
`Corrección del <fecha>` que la nombra y no reafirma su veredicto, o si un ítem
`[x]` de `TODO.md` la nombra. Las seis formas concretas que reconoce el script
las imprime `pwsh tools/cobertura-mutacion.ps1` en la sección
`Criterio de cierre posterior`, y viven en `Get-CierreFila` dentro de
`tools/cobertura-mutacion.ps1`.

<!-- inicio huecos abiertos -->
> Generado por `tools/cobertura-mutacion.ps1 -Actualizar`. No editar a mano:
> sale de las filas de `analisis/PRUEBAS-DIENTES*.md` cuyo veredicto no es
> `muerde` y que no tienen cierre posterior. El criterio lo imprime el script.

Ninguna de las 32 filas flojas quedó abierta: todas tienen
corrección posterior o ítem cerrado. Ver el bloque siguiente.
<!-- fin huecos abiertos -->

<!-- inicio huecos cerrados -->
> Generado por `tools/cobertura-mutacion.ps1 -Actualizar`. No editar a mano:
> son las filas flojas que ya no describen el código de hoy. Se cierran por
> una sección `Corrección del <fecha>` del propio informe que nombra la prueba,
> o por un ítem `[x]` de `TODO.md` que la nombra. Ante la duda, la fila sigue
> en el bloque de abiertos.

32 de 32 filas flojas tienen cierre posterior y
salen de la lista de abiertos. La tabla conserva el veredicto original de la fila:
es el registro de la auditoría, no el estado de hoy.

| suite y prueba | veredicto original | informe | cierre |
|---|---|---|---|
| `AbortImpulseTests.ElImpulsoEscalaConLaMasaDeLaCapsula` | **no muerde** (la suite entera también: `Superado: 4`) | `PRUEBAS-DIENTES-RESTANTES.md:46` | ítem 195 nombra AbortImpulseTests.cs y 'impulso' |
| `AbortTests.ElAbortoApagaLosMotoresDeLaEtapa` | **No muerde** | `PRUEBAS-DIENTES.md:34` | corrección del 29/11/2026, línea 219 |
| `ChallengeTests.LosTresDesafiosDelCatalogoTienenPasosAlcanzables` | no muerde | `PRUEBAS-DIENTES-MUNDO.md:27` | ítem 178 nombra la prueba |
| `ControlSurfaceTests.SinDensidad_LaAletaNoGeneraPar` | **No muerde la mitad atmosférica** (ver 4b) | `PRUEBAS-DIENTES-RESTO.md:48` | ítem 88 nombra la prueba |
| `DebrisTests.MasEscombrosQueElTope_DescartanLosMasViejos` | **SIGUIÓ VERDE** | `PRUEBAS-DIENTES-IMPACTO.md:18` | corrección del 29/11/2026, línea 90 |
| `DockingTests.AlFusionar_LaTemperaturaEsLaMayor` | `SIGUIÓ VERDE` | `PRUEBAS-DIENTES-FISICA.md:54` | ítem 86 cita PRUEBAS-DIENTES-FISICA.md:54 |
| `EvaAttitudeTests.ConPropelente_GiraEnElSentidoPedido` | muerde el tope; **diente corto** en el valor | `PRUEBAS-DIENTES-RESTANTES-2.md:20` | ítem 378 nombra la prueba |
| `ParachuteTests.AVelocidadExcesiva_NoDespliega` | **Muerde** contra la existencia del corte; **no fija el valor** | `PRUEBAS-DIENTES-AGUA.md:49` | ítem 378 nombra la prueba |
| `ParachuteTests.AVelocidadExcesiva_NoDespliega` | `SIGUIÓ VERDE` | `PRUEBAS-DIENTES-AGUA.md:66` | ítem 378 nombra la prueba |
| `ParachuteTests.AVelocidadExcesiva_NoDespliega` | `SIGUIÓ VERDE` | `PRUEBAS-DIENTES-AGUA.md:67` | ítem 378 nombra la prueba |
| `PartIntegrityTests.UnGolpeSobreElUmbralCatastrofico_DestruyeLaNaveAunqueElMandoNoToqueElSuelo` | **FALLÓ** (solo al alza; ver 2b) | `PRUEBAS-DIENTES-IMPACTO.md:14` | corrección del 29/11/2026, línea 90 |
| `PartIntegrityTests.UnGolpeSobreElUmbralCatastrofico_DestruyeLaNaveAunqueElMandoNoToqueElSuelo` | **SIGUIÓ VERDE** — el test deriva su umbral de la misma constante | `PRUEBAS-DIENTES-IMPACTO.md:15` | corrección del 29/11/2026, línea 90 |
| `PartLibraryTests.PiezaConValoresInvalidos_SeRechaza` | no muerde | `PRUEBAS-DIENTES-MUNDO.md:26` | ítem 177 nombra la prueba |
| `PersistenceTests.GuardarYCargar_ConservaModoYAceleracion` | **no muerde** | `PRUEBAS-DIENTES-TRANSFERENCIA.md:42` | corrección del 29/11/2026, línea 128 |
| `PhysicsTests.ElCalorSePuedeAjustarSinTocarElModelo` | **No muerde** | `PRUEBAS-DIENTES-FISICA-2.md:36` | ítem 156 nombra la prueba |
| `RcsTranslationTests.ConPropulsores_AceleraEnElEjePedido` | **no muerde** (la suite entera también: `Superado: 4`) | `PRUEBAS-DIENTES-RESTANTES.md:47` | corrección del 29/11/2026, línea 197 |
| `SaveSphereOfInfluenceTests.CargarPartidaConEsferaVieja_SubeAlAncestroQueLaContiene` | **no muerde** (mutación equivalente) | `PRUEBAS-DIENTES-CARGA.md:22` | ítem 696 cita PRUEBAS-DIENTES-CARGA.md:22 |
| `SolarSystemLoaderTests.ElSistemaPorDefecto_SobreviveLaIdaYVuelta` | **no muerde** | `PRUEBAS-DIENTES-RESTANTES-7.md:50` | corrección del 29/11/2026, línea 162 |
| `SolarSystemLoaderTests.ElSistemaPorDefecto_SobreviveLaIdaYVuelta` | **no muerde** | `PRUEBAS-DIENTES-RESTANTES-7.md:51` | corrección del 29/11/2026, línea 162 |
| `SystemMapFrameTests.TodosLosCuerposEntranEnPantalla` | **no muerde** | `PRUEBAS-DIENTES-RESTANTES-8.md:57` | ítem 213 cita PRUEBAS-DIENTES-RESTANTES-8.md y SystemMapFrameTests.cs |
| `TelemetryTests.LasEstadisticas_SalenDeLasMuestras` | no muerde | `PRUEBAS-DIENTES-MUNDO.md:25` | ítem 176 nombra la prueba |
| `ThermalTests.EnElVacio_UnaPiezaCalienteSeEnfria` | `SIGUIÓ VERDE` | `PRUEBAS-DIENTES-FISICA.md:53` | ítem 85 cita PRUEBAS-DIENTES-FISICA.md:53 |
| `TractionTests.EnUnaPendiente_LaGravedadEmpujaHaciaAbajo` | SIGUIÓ VERDE | `PRUEBAS-DIENTES-MATEMATICA.md:24` | ítem 146 nombra TractionTests.cs y 'pendiente' |
| `TractionTests.LaTraccionCreceConLaCarga` | **Muerde** contra el empuje fijo; **no fija la magnitud** de la carga | `PRUEBAS-DIENTES-FISICA.md:37` | ítem 378 nombra la prueba |
| `TractionTests.LaTraccionCreceConLaCarga` | `SIGUIÓ VERDE` | `PRUEBAS-DIENTES-FISICA.md:52` | ítem 378 nombra la prueba |
| `TutorialTests.ElTutorialDeVuelo_NoDaPorAterrizadoSinHaberSubido` | no muerde | `PRUEBAS-DIENTES-MENORES.md:15` | corrección del 29/11/2026, línea 92 |
| `VesselCollisionTests.DosNavesQueSeCruzan_ConservanElMomentoTotal` | **Muerde** contra la conservación del momento; **no fija** la restitución | `PRUEBAS-DIENTES-AGUA.md:48` | ítem 77 nombra VesselCollisionTests.cs y 'momento' |
| `VesselCollisionTests.DosNavesQueSeCruzan_ConservanElMomentoTotal` | `SIGUIÓ VERDE` | `PRUEBAS-DIENTES-AGUA.md:65` | ítem 77 nombra VesselCollisionTests.cs y 'momento' |
| `VesselTests.DeltaV_SigueLaEcuacionDelCohete` | SIGUIÓ VERDE | `PRUEBAS-DIENTES-MATEMATICA.md:21` | ítem 145 cita PRUEBAS-DIENTES-MATEMATICA.md y VesselTests.cs |
| `VesselTests.Inercia_EsPositivaYAumentaConLaDistancia` | **Diente corto** | `PRUEBAS-DIENTES-FISICA-2.md:99` | ítem 378 nombra la prueba |
| `WaterTests.EnElMar_UnImpactoQueDestruiriaEnTierraAmeriza` | **Muerde** por el daño por pieza; **no fija** el umbral catastrófico | `PRUEBAS-DIENTES-AGUA.md:44` | ítem 76 nombra WaterTests.cs y 'impacto' |
| `WaterTests.EnElMar_UnImpactoQueDestruiriaEnTierraAmeriza` | `SIGUIÓ VERDE` | `PRUEBAS-DIENTES-AGUA.md:64` | ítem 76 nombra WaterTests.cs y 'impacto' |
<!-- fin huecos cerrados -->

### Notas que no salen de los informes

Esto se mantiene a mano porque no hay fila de auditoría que lo diga.

- **Ítems asignados a mano.** 73 `BaseRepairZoneTests` (selección de visitante);
  76 `WaterTests.EnElMar_UnImpactoQueDestruiriaEnTierraAmeriza`; 77
  `VesselCollisionTests.DosNavesQueSeCruzan_ConservanElMomentoTotal`; 78
  `ParachuteTests.AVelocidadExcesiva_NoDespliega`; 85
  `ThermalTests.EnElVacio_UnaPiezaCalienteSeEnfria`; 88 y 89 `ControlSurfaceTests`;
  114 `PrecisionLandingTests.SinLaMejora_ElMultiplicadorEsNeutro`; 115
  `PrecisionLandingTests` (caso de `CrashSpeed` con el multiplicador); 145
  `VesselTests.DeltaV_SigueLaEcuacionDelCohete`; 146
  `TractionTests.EnUnaPendiente_LaGravedadEmpujaHaciaAbajo`; 156
  `PhysicsTests.ElCalorSePuedeAjustarSinTocarElModelo`; 157
  `VesselTests.Inercia_EsPositivaYAumentaConLaDistancia`; 160 `DebrisTests`; 161
  `PartIntegrityTests`. Los quince figuran marcados `[x]` en `TODO.md` al
  29/11/2026, y por eso esas filas aparecen en «Cerradas después»: el script las
  reconoce por el nombre del archivo de la suite o por la cita del informe.
- **Mutante equivalente.** `DockingTests.AlFusionar_LaTemperaturaEsLaMayor`: el
  `Max` no es observable porque el destino siempre nace en cero. El ítem 86 lo
  demostró citando esa misma fila (`PRUEBAS-DIENTES-FISICA.md:54`), así que hoy
  figura en «Cerradas después». Sigue siendo un límite del flujo público, no un
  hueco que se cierre con una aserción.
- **Fronteras declaradas.** Dos filas de «Cerradas después» no salen de una
  aserción nueva: la regla quedó fijada de otra forma o el mutante no existe.
  `TutorialTests.ElTutorialDeVuelo_NoDaPorAterrizadoSinHaberSubido`
  (`PRUEBAS-DIENTES-MENORES.md:15`) auditó un guardián que ya no está en el
  código, y el orden que hoy cumple la regla se refuerza dos veces: cada guarda
  sola deja la prueba en verde y sólo las dos quitadas la ponen en rojo (medido
  el 29/11/2026, ver «Corrección del 29/11/2026» del informe). No hay mutante de
  un solo punto que esa prueba pueda distinguir. La otra frontera es
  `DockingTests.AlFusionar_LaTemperaturaEsLaMayor`, arriba.
- **Cerrados después de la auditoría.** `SaveAllPartsTests.GuardarCargarYGuardarOtraVez_ProduceLaMismaPartida`
  quedó cubierta desde el 29/11/2026 por `LaPartidaGuardada_GuardaElEstadoQueTieneElMundo`.
  Las tres de `BaseRepairZoneTests` no cubrían la selección de visitante del ítem
  73; desde el 29/11/2026 la cubren
  `BaseServeTests.ConLaVisitanteFueraDeAlcance_LaZonaVuelveAOfrecerSoltar` y
  `BaseServeTests.ConLaVisitanteEnOtroCuerpo_LaZonaVuelveAOfrecerSoltar`.
- **Banderas de escena**, fuera de `--list-tests` y por eso fuera del recuento:
  `--hud-test` ancho no muerde (el tope vive en el autotest); `--career-test`
  premio no muerde y la guarda `_airborne` no muerde sola, porque la tapa
  `!_wasLanded`; `--system-test` cota 1b no muerde (sólo hay cotas superiores de
  encuadre). `--abort-test`, `--eva-test`, `--menu-test` y el descuento de la
  compra suelta del `--editor-test` se cerraron con los ítems 139, 140, 158 y 159.

## Discrepancias y límites del índice

- **Las suites sin auditar son 17 de 146**: las diez de propiedades de C14
  (`PropertyAeroTests`, `PropertyAtmosphereTests`, `PropertyCoRotationTests`,
  `PropertyGravityTests`, `PropertyInertiaTests`, `PropertyIntegratorTests`,
  `PropertyLimitsTests`, `PropertyOrbitTests`, `PropertyThermalTests`,
  `PropertyTransferTests`) y las siete de fuzzing de C15 (`FuzzCareerTests`,
  `FuzzChallengeProgressTests`, `FuzzGameSettingsTests`, `FuzzKeyBindingsTests`,
  `FuzzPartLibraryTests`, `FuzzSaveGameTests`, `FuzzVesselDesignTests`). Lo mide
  `pwsh tools/cobertura-mutacion.ps1`, que las imprime numeradas en la sección
  `Suites sin auditoria` y publica el total en el bloque de recuento
  (`suites sin ninguna auditoría: 17`); los nombres quedan escritos acá, fuera de
  los marcadores para que `-Actualizar` no los borre. Es un hueco abierto de
  cobertura, distinto de las filas flojas, que hoy están todas cerradas: lo
  audita el ítem 587 (C16). `SandboxTests` ya salió de esta lista.
- El ítem 163 dice «nueve informes»; hay **22**. Esta revisión agregó
  `PRUEBAS-DIENTES-ESCENAS-3.md`, `PRUEBAS-DIENTES-MENORES.md` y
  `PRUEBAS-DIENTES-MUNDO.md`, que no aparecían en ninguna línea, y ahora el
  índice nombra los 22. Quedan sin fila en la tabla de arriba
  `PRUEBAS-DIENTES-ESTRUCTURA.md` y `PRUEBAS-DIENTES-TRANSFERENCIA.md`: sus
  suites las cuenta el script, pero sus filas siguen pendientes de copiar.
- `PRUEBAS-DIENTES-FISICA-2.md` declara «17 pruebas en `PhysicsTests` y 16 en
  `VesselTests`»; `--list-tests` da **18 y 17**. Los conteos del informe están
  uno atrás.
- La auditoría de `PartCatalogDataTests` no es un barrido de la suite: es la
  mutación `MaxDeploySpeed` 250→251 que el informe de AGUA cita como el único
  guardián del número, y por eso vive en prosa y no en una fila de tabla. El
  script la cuenta igual y la marca como «citada sólo en prosa».
- Dos pruebas aparecen en dos informes con veredicto distinto
  (`TractionTests.EnUnaPendiente_…` y `DebrisTests.MasEscombrosQueElTope_…`);
  se conservan las filas de cada informe porque cada uno aplicó otra mutación: la
  directa y la fina no dicen lo mismo. `DebrisTests` suma tres filas: las dos de
  IMPACTO (una muerde y una no) y la de AGUA, que muerde.

## Key Learnings

- Las cifras de cobertura no se escriben a mano: las imprime
  `pwsh tools/cobertura-mutacion.ps1` y las publica el bloque de recuento de
  arriba. Las que estaban copiadas acá (88 pruebas de 639 y 36 suites sin
  auditar) son la misma foto que la lista de riesgo, no el estado de hoy: el mapa
  importa más que el total, y el total se lee del script.
- Los dos huecos con ítem de la tanda anterior (`MaxDebris`, ítem 160, y
  `CatastrophicImpactFactor`, ítem 161) cerraron el 29/11/2026 y hoy figuran en
  «Cerradas después». Con el ítem 233 también `[x]`, las filas flojas tienen
  cierre posterior: `pwsh tools/cobertura-mutacion.ps1` da `abiertas 0 |
  cerradas despues 32`, así que el bloque de huecos abiertos queda vacío. Eran 41
  hasta el ítem 676: nueve de esas filas venían de las tablas de índice de
  `PRUEBAS-DIENTES-BANDA.md` y `PRUEBAS-DIENTES-LINEAS-HUD.md`, que no declaran
  veredicto, y dejaron de contarse al nombrar la suite en su cabecera. El
  pendiente de cobertura ya no es una fila floja: son las 17 suites sin auditar
  (las diez `Property*` de C14 y las siete `Fuzz*` de C15), y las audita el ítem
  587 (C16).
- El riesgo no está repartido: en la foto del 29/11/2026 quedaban 11 suites de
  vuelo y 4 de persistencia sin una sola mutación. Ese orden sigue siendo el
  criterio para una suite nueva; el estado de hoy lo da el script.
