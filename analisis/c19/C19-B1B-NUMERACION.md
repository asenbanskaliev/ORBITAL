# C19-B1B — Numeración por tarjeta, tolerancia de C-09 y la campaña de R13 (ítem 666)

**Estado: ejecutado.** Tres defectos de la primera tanda, cerrados en una unidad
porque tocan los mismos archivos: (a) la numeración cruzada de las pruebas, (b) la
tolerancia inalcanzable de la tarjeta C-09 y (c) R13 sin campaña. Se eligió como
convención la del documento —los archivos siguen la **tarjeta**, no el riesgo— y se
renombraron los cuatro archivos de `CampaignC*Tests.cs`; la equivalencia quedó
escrita en `C19-CAMPANAS.md` §1.0 para que el próximo no se cruce. La tarjeta C-09
pasó de `1e-12` a `1e-5` **con el piso de cancelación derivado al lado**, y el
barrido de las 18 tarjetas no encontró ninguna otra con ese defecto. R13 **sí es
medible**: es la tarjeta C-02, su archivo es `CampaignC02Tests.cs` (dos `[Fact]`) y
se escribió completa, con la mutación del tope observada. No se tocó `src/`, `game/`,
`tools/`, `TODO.md`, `analisis/pre19/`, `C19CatalogoCongelado.cs` ni ningún otro
informe; de las pruebas existentes sólo cambiaron el nombre del archivo, el de la
clase y el encabezado que declaraba la numeración vieja: **ninguna aserción**.

Superficie escrita: `tests/Ors.Core.Tests/CampaignC02Tests.cs` (nuevo),
`tests/Ors.Core.Tests/CampaignC03Tests.cs`, `CampaignC04Tests.cs`,
`CampaignC05Tests.cs` y `CampaignC09Tests.cs` (renombrados), `analisis/c19/C19-CAMPANAS.md`
y este archivo.

---

## 1. La numeración cruzada

### 1.1 Lo medido: cuatro archivos, cuatro tarjetas, cuatro riesgos

| archivo (antes) | contenido que mide | tarjeta del documento | riesgo |
| --- | --- | --- | --- |
| `CampaignC02Tests.cs` | residuo de Kepler `M = E − e·sin E` | **C-05** | **R02** |
| `CampaignC03Tests.cs` | momento angular `h = sqrt(mu·p)` | **C-04** | **R03** |
| `CampaignC04Tests.cs` | vis-viva, periapsis y tercera ley | **C-03** | **R04** |
| `CampaignC05Tests.cs` | arrastre en el borde de la atmósfera | **C-09** | **R05** |

El cruce estaba declarado en `C19-B1-RESULTADOS.md:38-49`: numeraba por riesgo y el
documento numera por tarjeta. `CampaignC05Tests` parecía la campaña de Kepler y medía
el borde de la atmósfera.

### 1.2 Lo elegido: la numeración del documento

`CampaignCnnTests.cs` = tarjeta `C-nn`. Los cuatro renombres:

| antes | después | clase |
| --- | --- | --- |
| `CampaignC02Tests.cs` | `CampaignC05Tests.cs` | `CampaignC05Tests` |
| `CampaignC03Tests.cs` | `CampaignC04Tests.cs` | `CampaignC04Tests` |
| `CampaignC04Tests.cs` | `CampaignC03Tests.cs` | `CampaignC03Tests` |
| `CampaignC05Tests.cs` | `CampaignC09Tests.cs` | `CampaignC09Tests` |

El nombre de la clase acompaña el del archivo porque el filtro de §1.15 es
`FullyQualifiedName~CampaignCnn`. El encabezado de cada archivo decía «la tanda
C19-B1 la numera por riesgo y C19-R tiene que leerla por Rnn»; ahora dice cuál es su
tarjeta y remite a la tabla de equivalencias. **Las aserciones no se tocaron.**

### 1.3 Las pruebas siguen corriendo

`text
dotnet test <repo>-worktrees\ors-c19-numeracion\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~CampaignC03"
  Correctas! - Con error:     0, Superado:     1, Omitido:     0, Total:     1, Duración: 342 ms - Ors.Core.Tests.dll (net8.0)
dotnet test <repo>-worktrees\ors-c19-numeracion\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~CampaignC04"
  Correctas! - Con error:     0, Superado:     1, Omitido:     0, Total:     1, Duración: 29 ms - Ors.Core.Tests.dll (net8.0)
dotnet test <repo>-worktrees\ors-c19-numeracion\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~CampaignC05"
  Correctas! - Con error:     0, Superado:     1, Omitido:     0, Total:     1, Duración: 41 ms - Ors.Core.Tests.dll (net8.0)
dotnet test <repo>-worktrees\ors-c19-numeracion\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~CampaignC09"
  Correctas! - Con error:     0, Superado:     1, Omitido:     0, Total:     1, Duración: 68 ms - Ors.Core.Tests.dll (net8.0)
`

`C19CatalogoCongelado.cs` no se tocó y las tres campañas que lo comparten
(C-03, C-04, C-05) siguen verdes: el renombre no lo rompió.

---

## 2. La tolerancia inalcanzable de C-09

### 2.1 La corrección

La tarjeta publicaba `1e-12` relativo para la pérdida del control positivo y la
campaña usaba `1e-5`. Ahora la tarjeta dice `1e-5` en los dos lugares y lleva la
derivación al lado:

`text
u · |v|          = 1,1e-16 · 1050 = 1,2e-13 m/s        (la pérdida es una diferencia
pérdida esperada = 1,5·0,5·1000²·7,5679e-11·0,05/5     de dos velocidades de módulo
                 = 5,676e-7 m/s                         ≈ 1050 m/s, no un valor leído)
piso relativo    = 1,2e-13 / 5,676e-7 = 2,05e-7
error medido     = 1,758e-7      →  1e-5 deja 49× sobre el piso y 57× sobre el medido
1e-12             →  cinco órdenes por debajo del piso: inalcanzable con el código correcto
`

El diente no se pierde: si el borde dejara pasar el término constante de la densidad,
`ρ(H − 1)` sería `3000×` mayor, la desviación relativa de la pérdida sería `≈3000` y
quedaría **8,5 órdenes** por encima de la tolerancia de `1e-5`. La corrección quedó en
la tarjeta C-09 (`C19-CAMPANAS.md`, «Tolerancia derivada») y la regla general en
§0.4-1.

### 2.2 El barrido de las 18 tarjetas

Se buscó **toda** tolerancia relativa aplicada a una diferencia de velocidades o de
posiciones. Resultado:

| tarjeta | lo que compara | piso de cancelación | tolerancia publicada | veredicto |
| --- | --- | --- | --- | --- |
| **C-09** | pérdida `v_y(antes) − v_y(después)`, módulo `≈ 1050 m/s` | `2,05e-7` rel. | `1e-12` | **defecto: corregida a `1e-5`** |
| C-06 | desviación `r_N − r(T)` de dos posiciones de ~173 285 m | `3,8e-11 m` = `5,4e-11` rel. a `0,71 m` | `1e-9` | ya lo derivaba: 18,6× |
| C-16 | salida de marco: `P_abs` de `1e10 m` contra `p_rel` de `3,6e8 m` | `9e-15` rel. (cota conservadora) | `1e-12` | ya lo derivaba: 110× |

Las otras quince comparan valores absolutos (vis-viva, `h`, período, energía, inercia,
densidad, temperatura): la escalera de §0.4 las cubre y ninguna publica una
tolerancia por debajo de su piso. **La lista completa es esa: una sola tarjeta con el
defecto, y es la que el ítem nombra.**

---

## 3. R13: sí necesita campaña, y es C-02

### 3.1 La decisión

`pre19-matriz.csv:14` define R13 como «mutación de `MaxPhysicsStep`». La regla
`k = ceil(300·δ)` vive en la tarjeta **C-02** porque el período hay que medirlo
**sobre el integrador**, y el único camino que lee el tope es `AdvancePhysics`
(`FlightSimulator.cs:82`, `:533`); en rieles (`ConicOrbit.StateAt`) no hay `dt` que
elegir. La campaña no sólo es medible: es la única forma de cubrir la fila. Se
escribió completa en `CampaignC02Tests.cs` (dos `[Fact]`) y **no** se creó un
`CampaignC19Tests.cs`: la convención nueva es por tarjeta y C-19 no existe en el
inventario de 18.

### 3.2 Qué se escribió

- **Fixture**: Luna, Marte y Tierra con `g`, `R` y `rp_min` congelados
  (`103 800`, `203 400`, `377 964` m), `e ∈ {0,1; 0,2; 0,4}`, estado de
  `OrbitalPropertyTests.FromElements` con semilla literal `20261201`. `e = 0` fuera:
  en una circular `r·v ≡ 0` y el detector del periapsis lo dispara el redondeo.
- **Oráculo**: `T = 2π·sqrt(a³/mu)` con `a = rp_min/(1−e)` y `mu = g·R²`; el período
  medido es el tiempo entre dos pasos por el periapsis (cambio de signo de `r·v`,
  interpolado).
- **Tolerancia derivada**: `δ(dt) = 30π·dt·√mu/(rp^{3/2}(1−e)^{5/2}) + dt/T`, con la
  regla `k` y las nueve muestras medidas en la tarjeta. La mitad ajustada afirma
  `1e-5` (peor medido `3,53e-6`, 2,8×) y la mitad a paso real `3e-4` (medidos
  `−7,997e-5` en la Luna y `−3,531e-6` en Marte).
- **Comando**: `--filter "FullyQualifiedName~CampaignC02"` → `Total: 2`.
- **Costo medido**: 6,4e6 pasos de `RigidBody2D.Step` y 1,8e5 de simulador; la clase
  tarda `Duración: 2 s`.

### 3.3 La mutación, observada

`text
regla k desactivada (dt = 0,05) — seis de nueve muestras fuera de 1e-5:
  Moon (DefaultSolarSystem.cs:237) e=0,1: período medido 2,387578332285E+003 s … (1,330E-005 relativo, tolerancia 1,0E-005, cota derivada 1,892E-002) con k=1, dt=5,000E-002 s
  Mars (DefaultSolarSystem.cs:179) e=0,1: período medido 2,096101363311E+003 s … (-1,599E-005 relativo, tolerancia 1,0E-005, cota derivada 2,155E-002) con k=1, dt=5,000E-002 s
  Mars (DefaultSolarSystem.cs:179) e=0,4: período medido 3,850935525913E+003 s … (2,334E-005 relativo, tolerancia 1,0E-005, cota derivada 5,934E-002) con k=1, dt=5,000E-002 s
  Earth (DefaultSolarSystem.cs:164) e=0,1: período medido 1,734192331004E+003 s … (-2,825E-005 relativo, tolerancia 1,0E-005, cota derivada 2,605E-002) con k=1, dt=5,000E-002 s
  Earth (DefaultSolarSystem.cs:164) e=0,2: período medido 2,069349028299E+003 s … (-1,052E-005 relativo, tolerancia 1,0E-005, cota derivada 3,496E-002) con k=1, dt=5,000E-002 s
  Earth (DefaultSolarSystem.cs:164) e=0,4: período medido 3,185761517669E+003 s … (-7,634E-005 relativo, tolerancia 1,0E-005, cota derivada 7,172E-002) con k=1, dt=5,000E-002 s

tope de 0,05 s → 0,5 s (la mutación que pide la fila R13), aplicada en el driver de la prueba:
  Moon (DefaultSolarSystem.cs:237) e=0,4: período medido 4,382700452159E+003 s contra T=2π·sqrt(a³/mu)=4,386203159509E+003 s (-7,986E-004 relativo, tolerancia 3,0E-004) con el tope en 0,05 s, tramo 1 s, rp=1,038000E+005 m, a=1,730000E+005 m y mu=1,062480E+010 m³/s²
`

La segunda mutación se aplicó **en la prueba**, no en `src/`: el driver reemplaza
`AdvancePhysics(tramo)` por `RigidBody2D.Step(0,5, cuerpo.GravityAt(...))`, que es la
misma cuenta que haría el simulador con el tope en 0,5 s (comprobado: con el mismo
estado, `Step` con la gravedad de la prueba y con `cuerpo.GravityAt` dan el mismo
error al último dígito). El árbol quedó sin esa línea, verificado con la corrida de
cierre.

### 3.4 Lo que la tarjeta publicaba y no era cierto

El barrido del catálogo completo con la regla `k` **no es ejecutable**: `k` tiene piso
1, así que el costo es `T/0,05` —2,4e10 pasos en Neptuno, 1,5e8 en la Tierra
alrededor del Sol—, y la guarda `k ≤ 40` no lo acota porque el costo lo fija `T` y no
`k`. La tarjeta lo decía con «1,40e6 pasos ≈ 0,07 s» para la Luna, que es cierto para
la Luna y falso para los planetas. La tarjeta quedó corregida: tres cuerpos, y el
motivo escrito.

---

## 4. Cierre

`text
dotnet test <repo>-worktrees\ors-c19-numeracion\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~CampaignC02"
  Correctas! - Con error:     0, Superado:     2, Omitido:     0, Total:     2, Duración: 2 s - Ors.Core.Tests.dll (net8.0)

dotnet test <repo>-worktrees\ors-c19-numeracion\tests\Ors.Core.Tests\Ors.Core.Tests.csproj      (suite completa, última corrida)
  Correctas! - Con error:     0, Superado:  1199, Omitido:     0, Total:  1199, Duración: 4 s - Ors.Core.Tests.dll (net8.0)

dotnet test … --list-tests
  pruebas: 1199
  suites: 163
  CampaignC02Tests  CampaignC03Tests  CampaignC04Tests  CampaignC05Tests  CampaignC09Tests

pwsh -NoProfile -File tools/verify.ps1     (corrida 1, 20261201T224128Z-98a63230)
  Correctas! - Con error:     0, Superado:  1199, Omitido:     0, Total:  1199, Duración: 5 s - Ors.Core.Tests.dll (net8.0)
  [perfil] 1 corrida(s) con el presupuesto fuera de rango.
  [verde] verificacion COMPLETA en verde: build, suite y 27 verificaciones de escena.

pwsh -NoProfile -File tools/verify.ps1     (corrida final, 20261201T224629Z-98a63230, sha 98a6323)
  Correctas! - Con error:     0, Superado:  1199, Omitido:     0, Total:  1199, Duración: 5 s - Ors.Core.Tests.dll (net8.0)
  cuenta_escenas: OK: 28
  readme: 28 verificaciones de escena, coincide con las escenas
  [verde] verificacion COMPLETA en verde: build, suite y 28 verificaciones de escena.
`

La suite pasa de **1197** a **1199** pruebas: dos `[Fact]` nuevos, los de C-02. Todas
las corridas de `verify.ps1` dieron verde; la diferencia entre `27` y `28`
verificaciones de escena es la de `--perf-test`, que en la primera salió `PERFIL`
(presupuesto fuera de rango, que el propio script declara que **no** cuenta como
fallo) y en las siguientes `OK`. `Get-Process Godot*` estaba en **0** antes de la
primera corrida y en **0** después de la última.

---

## 5. Riesgos

1. **`C19CatalogoCongelado.cs` quedó con el comentario de la numeración vieja.** Su
   encabezado dice «las campañas C19-B1 (C-02, C-03 y C-04 de la tanda, riesgos R02,
   R03 y R04)» (`C19CatalogoCongelado.cs:26-28`). Hoy C-02 es otra tarjeta y C-05
   entró en el reparto. **No se tocó porque el ítem lo prohíbe**; el comentario es
   prosa, no cambia ninguna prueba, y el que lo corrija tiene que decir C-03, C-04,
   C-05 y C-02.
2. **La fila de mutación de la suite nueva no está en su tabla.** Va abajo, lista
   para pegar, en `analisis/PRUEBAS-DIENTES-<informe>.md`, que está **fuera de la
   superficie** de esta unidad. El recuento de `analisis/AUDITORIAS-POR-MUTACION.md`
   ya estaba vencido antes de esta unidad (declara 158 suites y 1193 pruebas; el
   árbol tenía 162 y 1197 con C19-B1) y ahora corresponde 163 y 1199.
3. **La mitad ajustada de C-02 tiene 2,8× de margen**, menos de un orden, porque la
   cota derivada de §0.2 es 320× pesimista y con ella la prueba no mordería. Es
   determinista (semilla y orden literales) y está declarado en la tarjeta; el
   disparador de §6-6 dice que si el tope deja de ser 0,05 s se recalculan las dos
   mitades.
4. **`C19-B1-RESULTADOS.md` no se editó** (es otro informe): su §1 y su §5.1 siguen
   describiendo la numeración por riesgo y la tarjeta C-09 con `1e-12`. Este archivo
   es el que manda desde hoy; la tabla de equivalencias quedó en `C19-CAMPANAS.md`
   §1.0.
5. **Dejé un respaldo fuera del árbol**: `%TEMP%\CampaignC02Tests.bak`, usado para
   restaurar la prueba entre mutaciones. **No se borró** (no ejecuto borrados); el
   padre lo puede eliminar. No hay ninguna ruta de caché ni de scratch dentro del
   worktree.
6. **`verify.ps1` escribe su registro en el árbol**: `analisis/ejecuciones/` ganó
   `20261201T224128Z-98a63230`, `20261201T224218Z-98a63230`,
   `20261201T224509Z-98a63230` y `20261201T224629Z-98a63230` (cuatro corridas: la
   última es la de cierre). Es su salida normal —el informe de C19-B1 cita una
   carpeta igual— y no hay ninguna ruta de caché propia dentro del worktree. No hay
   `git` en la superficie de esta unidad, así que no se pudo correr `git status`
   para confirmarlo con el índice.

### Fila de mutación para la tabla de auditorías

`text
| `CampaignC02Tests` | 1/2 `Periodo_ConElPasoQueEligeLaReglaK_CoincideConLaTerceraLey` | muerde: con la regla neutralizada (`k = 1`, `dt = 0,05`) seis de las nueve muestras salen de `1e-5`, la peor `-7,634E-005` (Tierra, `e = 0,4`) | `analisis/c19/C19-B1B-NUMERACION.md` |
| `CampaignC02Tests` | 1/2 `Periodo_ConElPasoQueEligeElTope_CoincideConLaTerceraLey` | muerde: con el paso en 0,5 s la Luna da `-7,986E-004` contra una cota de `3,0E-004`; con el tope de fábrica da `-7,997E-005` | `analisis/c19/C19-B1B-NUMERACION.md` |
`

---

## Key Learnings

- La numeración de una campaña tiene que ser la de la **tarjeta**, no la del riesgo:
  el documento es el que nombra, y dos convenciones en el mismo paquete se cruzan en
  cuatro archivos a la vez aunque cada uno sea correcto por dentro.
- Una tolerancia relativa a una **diferencia** no se deriva con el número de
  operaciones sino con `u · |término mayor| / |resultado|`. Es el único defecto de
  tolerancia que apareció en 18 tarjetas, y su síntoma es un rojo con el código
  correcto (C-09: piso `2,05e-7`, tolerancia publicada `1e-12`).
- La cota de §0.2 es un techo 300× pesimista para el período, así que una campaña
  que compare contra ella no puede fallar; lo que la vuelve útil es comparar contra
  lo medido con un factor declarado (2,8×) y probar el diente con la mutación que la
  fila del riesgo nombra.
