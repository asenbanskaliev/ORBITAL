# C19-C — Aceleración temporal por escalón, continuidad de modo y subsistemas

**Estado:** las tres mitades que la auditoría dejó abiertas quedan medidas.
Campaña nueva: `tests/Ors.Core.Tests/CampaignC19Tests.cs` (7 `[Fact]`). Índice de
mutación de la unidad: `analisis/PRUEBAS-DIENTES-C19C.md` (7 filas, 7 `muerde`).

**Sobre el nombre del archivo.** `C19-CAMPANAS.md` no tiene tarjeta para `C19-C`
—sus 18 tarjetas son las de los riesgos `Rxx` del `pre19-matriz.csv`— y su §1.0
avisa que un `CampaignCnnTests.cs` que exista y no esté en la tabla «es un error
de numeración, no una campaña nueva» (`C19-CAMPANAS.md:280-288`). Se usó
`CampaignC19Tests.cs` porque es el nombre que nombra el encargo, y **queda
pendiente agregar la fila 19 a esa tabla**: este documento y el archivo existen y
la tabla no los lista. No se editó `C19-CAMPANAS.md` (otra unidad puede tenerlo).

---

## 1. Qué cubre `C-14`, con sus aserciones literales

`CampaignC14Tests.RielesYFisica_DesdeElMismoEstado_DanLaEnergiaDeLosElementos`
(`CampaignC14Tests.cs:87-185`) mide, desde **el mismo estado inicial**:

`text:102-106  OrbitalPropertyTests.FromElements(mu, rp = 1,2·R, e = 0,4, Random(Seed))   // Luna, a = 173 000 m, T = 4386,203 s:108-118  physics.AdvancePhysics(0,5 s) en tramos hasta T:120      Assert.Same(moon, physics.CurrentBody);:121      Assert.Equal(FlightMode.Physics, physics.Mode);:127-131  Assert.True(|physicsEnergy − expected| <= 5·T·dt·mu²/rp⁴)                 // 1066 J/kg, 3,5 %:136-139  rails.Warp.SetIndex(rails.Warp.MaxIndex);  Assert.Equal(13, MaxIndex);  Assert.Equal(5e6, Speed);:141      rails.Advance(period / rails.Warp.Speed);:143-144  Assert.Equal(FlightMode.OnRails, rails.Mode);  Assert.NotNull(rails.RailsOrbit);:145-147  Assert.True(Relativo(rails.Time, period) <= 1e-12);:152-156  Assert.True(|railsEnergy − expected| <= 1e-12·|expected|);                 // 3,07e-8 J/kg:161-169  manyPeriods.Advance(10·period / 5e6);  Mode == OnRails;  Time == 10·T a 1e-12:173-176  Assert.True(|longEnergy − expected| <= railsBound);:181-184  Assert.True(physicsBound > 1e9 · railsBound);:193-200  fixture: Radius = 86 500, SurfaceGravity = 1,42, sin atmósfera, Relativo(mu, Mass) <= 1e-15
`

Cubre, entonces: **un** tiempo simulado (un período), **un** escalón de rieles
(el máximo) y **el invariante de energía** en las dos rutas, más diez períodos en
una llamada. No cubre: los otros trece escalones, el paso de un modo al otro, ni
ningún subsistema.

---

## 2. Qué agrega esta campaña

`CampaignC19Tests` recorre los **catorce** escalones que declara
`TimeWarpController` y los tres subsistemas medibles. Un `[Fact]` por regla:

1. **`LosEscalonesDeFisica_AvanzaElMismoTiempoSimuladoYConservanElEstado`** —
   los cuatro escalones de física (1×, 2×, 3×, 5×) suman **el mismo tiempo
   simulado** (un período) y dejan **el mismo estado**; ese estado respeta la
   energía de los elementos (§0.2) y el anillo radial `[rp, ra]` que esa energía
   define. Guarda: `AfirmarEscalera` contrasta los catorce escalones con los
   literales del árbol, para que «todas las velocidades» no mida otro conjunto.
2. **`LosEscalonesDeRieles_ReproducenElMismoEstadoDeLaConica`** — los diez
   escalones de rieles (5× … 5 000 000×) llegan a `T/3` y a `T` con el estado de
   la ley de Kepler escrita en la prueba, y coinciden entre sí. `T/3` es fase no
   trivial; `T` es el cierre del período.
3. **`ElPasoDeFisicaARieles_NoSaltaElEstado`** — tras `T/4` de física, el primer
   salto de rieles (5×, 1e-5 s simulados) cae en la conica **del estado del
   borde**, no en una vieja, y la energía no cambia.
4. **`ElPasoDeRielesAFisica_ArrancaDesdeElEstadoCongeladoSinSalto`** — tras `T/4`
   de rieles a warp máximo, el primer paso de física es exactamente el de Euler
   semiimplícito desde el estado congelado: `v' = v + g·dt`,
   `p' = p + v·dt + g·dt²`.
5. **`ElConsumoDeCombustible_SumaElTiempoSimuladoEnCadaEscalonYNoBajoRieles`**.
6. **`ElCalorEnElVacio_SeDisipaConElTiempoSimuladoYNoBajoRieles`**.
7. **`LaRampaDelAnillo_SubeConElTiempoSimuladoYNoBajoRieles`**.

---

## 3. Oráculo y tolerancias, cada una con su origen

Oraculo independiente (ley con sus constantes, escrita en la prueba; no se llama
a `ConicOrbit.StateAt`, `KeplerSolver`, `ArtificialGravity.SpinRate`,
`ThermalModel.CoolInVacuum` ni `Vessel.MassFlow`):

`text
a   = 1 / (2/r − v²/mu)                 vis-viva despejada
e⃗   = ((v² − mu/r)·r⃗ − (r⃗·v⃗)·v⃗) / mu   vector excentricidad (ley, no código)
Q̂   = ẑ × P̂ · signo(h)                  eje transversal en el sentido del giro
E0  = 2·atan2(√(1−e)·sin(ν0/2), √(1+e)·cos(ν0/2))
M   = (E0 − e·sinE0) + n·(t − t0),  n = √(mu/a³)      ecuación de Kepler, Newton en la prueba
r   = a·(1 − e·cosE),   v⃗ = √(mu·a)/r·(−sinE·P̂ + √(1−e²)·cosE·Q̂)
eps = v²/2 − mu/r
omega(t) = omega_objetivo·t/2 s          rampa del anillo (SpinUpSeconds = 2, ArtificialGravity.cs:44)
T(t+dt)  = T − (10 + 0,01·T)·dt          disipación (10 + 1 % por segundo, ThermalModel.cs:445-446,:454-456)
mdot     = F/ISP                         120 tf / 240 s = 0,5 t/s (PartCatalog.cs:202-203)
`

| tolerancia | valor | de dónde sale |
| --- | --- | --- |
| energía en física | `5·T·dt·mu²/rp⁴` = 1066 J/kg | `C19-CAMPANAS.md` §0.2 (ya usada por C-01, C-02 y C-14) |
| anillo radial en física | `[rp, ra]` ensanchado por `δ = cota/\|eps\|` = 3,47 % | `eps = −mu/2a`: con `\|Δeps\| ≤ B`, `a' = a(1 ± δ)` y toda la órbita cae en `[a'(1−e), a'(1+e)]` |
| tiempo en física | 1e-9 relativo | redondeo de la suma: `N·u·T` con `N = T/dt = 87 724`, `u = 1,1e-16` → 4,2e-8 s = 9,7e-12 relativo; 1e-9 deja 100× |
| estado entre escalones | 1e-12 relativo | misma secuencia de pasos salvo el último resto, que difiere en ≤ 1 ulpa de `T/speed·speed` |
| tiempo y energía en rieles | 1e-12 relativo | `C19-CAMPANAS.md` §0.3, fila «propagación analítica» |
| posición contra la ley en rieles | `a·dE` = 173 000·1e-7 = 1,73e-2 m | `KeplerSolver.Tolerance = 1e-7` (`KeplerSolver.cs:12`), el paso de Newton que el solver acepta |
| velocidad contra la ley en rieles | `√(mu·a)/rp·dE` = 1,3e-6 m/s | `dv/dE = √(mu·a)/r ≤ √(mu·a)/rp` |
| paso de rieles→física | 1e-9 m y 1e-12 m/s | `u·\|p\| = 2,6e-11 m` y `u·\|v\| = 1,5e-13 m/s` (38× y 6× de margen) |
| subsistemas | 1e-9 relativo | entre 200 y 20 000 operaciones de redondeo sobre magnitudes de 1e1 a 1e2 |

**Por qué la ruta de física no se compara punto a punto contra la conica.** El
error de fase del integrador no lo acota §0.2: una desviación relativa de energía
`δ` mueve el período en `1,5·δ` y la posición tras una vuelta en `≈ 2π·1,5·δ`
radianes. Medido: la órbita del borde (`T/4`) se aparta **34 m** de la inicial
(rojo de la mutación 3), o sea un `δ` de fase del orden de `1e-4` que la cota de
energía no contiene. Una tolerancia de posición contra la conica para la física
sería, entonces, inventada. Lo que sí es exacto para el integrador es la energía,
el anillo radial y **la identidad entre escalones**, porque el subpaso se corta
por tiempo simulado (`FlightSimulator.cs:530-534`).

---

## 4. Márgenes medidos (no son las tolerancias: son lo que se observó)

- **Oraculo contra el fixture**, en `t = 0`: `2,885e-16` relativo (una ulpa).
  La guarda de 1e-12 deja 3 500×.
- **Los cuatro escalones de física**: la diferencia de posición y de velocidad es
  **0 exacto**. Con la tolerancia bajada a `1e-16` la prueba sigue verde, así que
  el estado a igual tiempo simulado es bit a bit el mismo.
- **Energía en física**: con la cota de §0.2 bajada a `1/500 000` (2,1e-3 J/kg)
  la prueba sigue verde; el apartamiento medido es menor que **2,1e-3 J/kg**
  (7e-8 relativo), cinco órdenes por debajo de la cota publicada.
- **Rieles contra la ley** a `T/3`: **1,188e-9 m** de posición (cota 1,73e-2 m)
  y del orden de 1e-9 m/s de velocidad (cota 1,3e-6 m/s).
- **Salto física→rieles** a 1e-5 s simulados: el estado cae en la ley del estado
  del borde; la posición del borde dista **34 m** de la que daría la órbita
  inicial, que es lo que el diente de la mutación 3 explota.

---

## 5. Subsistemas: cuáles dependen del tiempo, cuáles se miden y cuáles no

Dependen del paso, y sólo dentro de `StepOnce` (física):
`_vessel.ApplyThrust`/`ConsumeFuel` (`FlightSimulator.cs:617`, `:779`),
`UpdatePower` (`:618`), `ArtificialGravity.Advance` (`:623`),
`ApplyReactionControl`/`ApplyReactionTranslation` (`:625`, `:640`),
`ApplyHeating` (`:708`), `CoolInVacuum` (`:721`), `BalloonRules.Consume` (`:745`)
e `IntegrateDebris` (`:554`). En `AdvanceOnRails` (`:1441-1519`) no se llama a
ninguno: se congelan la órbita y el tiempo.

**Medidos acá (los tres primeros de los cinco que pide el encargo: consumo,
calor, gravedad artificial):**

- **Combustible** — `mdot = F/ISP`, invariante entre los cuatro escalones.
- **Calor en el vacío** — la recta `10 + 1 %` compuesta paso a paso, invariante
  entre escalones.
- **Rampa del anillo** — `omega(t) = omega_objetivo·t/SpinUpSeconds`, invariante
  entre escalones.

**No medidos, con la razón:**

- **Tripulación y EVA** — `EvaRules.Advance` no tiene llamador en
  `FlightSimulator`: el núcleo no la avanza bajo warp. Medirla mediría la
  ausencia de la llamada, no una ley.
- **Transferencia de recursos** — no es un subsistema dependiente del tiempo: es
  una operación de cantidad, sin `dt` (`Vessel.Transfer`, `DockedTransfer`). No
  hay tasa que comparar entre escalones; ya la cubre `C-11` en un solo acto.
- **Arrastre, calentamiento atmosférico y globos** — necesitan densidad > 0, y
  dentro de la atmósfera `Advance` vuelve a física y a tiempo real
  (`FlightSimulator.cs:465-471`): no hay modo que comparar. Lo atmosférico está
  en `C-08a` y `C-09`, en física.
- **Actitud (RCS, aletas, par de la pieza de mando)** — bajo rieles el par se
  anula a propósito (`:1453`) y en física el RCS además gasta batería; medirlo
  mezcla dos subsistemas y duplica `C-12`. Lo que se puede afirmar sin ambigüedad
  es la invariancia del estado lineal, que es la que se mide.
- **Escombros** — en rieles quedan congelados por diseño (`:1443-1447`). Medirlo
  exige un fixture de separación de etapas; no se hizo acá y queda declarado.

**Hallazgo de la campaña (no se toca `src/`).** Entrar a rieles **no corta el
acelerador**: `Advance` no mira `Throttle` antes de congelar la órbita
(`FlightSimulator.cs:486-514`) y `AdvanceOnRails` no consume combustible, así que
un pedido de empuje bajo rieles no se simula ni se avisa. La campaña fija el
comportamiento actual (`ElConsumoDeCombustible_..., mitad de rieles); si el
producto decide cortar el warp al encender el motor, esa aserción cambia de lado.
Es un hueco de producto, no de la campaña: queda anotado en `risks` del informe.

---

## 6. Trazas

`TAREAS.json:212` pide «trazas de subsistemas». Esta unidad no emite un archivo
de traza: un test no puede escribir en el árbol (el contrato lo prohíbe) y los
valores medidos son deterministas y quedan publicados en el rojo de cada fila de
`PRUEBAS-DIENTES-C19C.md`. Si el padre quiere la traza en disco, el camino es
`dotnet test... --logger trx` fuera del worktree, no un test que escriba.

---

## 7. Evidencia literal

Las siete pruebas, con el `.csproj` absoluto:

`text
dotnet test <repo>-worktrees\ors-c19-c\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~CampaignC19Tests"
  Correctas! - Con error:     0, Superado:     7, Omitido:     0, Total:     7, Duración: 4 s - Ors.Core.Tests.dll (net8.0)
`

Suite completa (1220 de base + 7):

`text
dotnet test <repo>-worktrees\ors-c19-c\tests\Ors.Core.Tests\Ors.Core.Tests.csproj
  Correctas! - Con error:     0, Superado:  1227, Omitido:     0, Total:  1227, Duración: 7 s - Ors.Core.Tests.dll (net8.0)
`

Verificación completa, con `Get-Process Godot*` en 0 antes y después:

`text
pwsh -NoProfile -File <repo>-worktrees\ors-c19-c\tools\verify.ps1
  [verde] build OK (codigo 0)
  [verde] suite OK (codigo 0)
  [verde] verificacion COMPLETA en verde: build, suite y 28 verificaciones de escena.
  Godot antes: 0
  Godot despues: 0 (a los 60 s; al cerrar quedaban dos procesos del --click-test apagandose)
  id de la corrida: 20261202T055501Z-5e219cd4   (analisis/ejecuciones/20261202T055501Z-5e219cd4)
`

Índice de mutación (`pwsh -NoProfile -File tools/cobertura-mutacion.ps1`):

`text
suites con auditoria: 177 / 177
suites sin auditoria: 0
pruebas auditadas: 516 de 1227 (42,1 %)
veredictos (filas): muerde 814 | diente corto 8 | no muerde 24 | sin clasificar 0
== Huecos abiertos (0)
`

El «Aviso de formato» **no** queda vacío, y no es de esta unidad: informa dos
tablas de índice sin columna de veredicto, `PRUEBAS-DIENTES-BANDA.md:15` y
`PRUEBAS-DIENTES-LINEAS-HUD.md:14`. Las tablas de este informe son la de
auditoría (con columna `veredicto`) y la de recuento (`veredicto | mutaciones |
filas`, que el script lista como tabla ignorada, no como índice).
