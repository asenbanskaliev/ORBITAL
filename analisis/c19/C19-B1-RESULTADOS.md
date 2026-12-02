# C19-B1 — Resultados de las cuatro campañas de la primera tanda

**Estado: ejecutado.** Se escribieron las cuatro campañas, se corrieron y las
cuatro dan verde. No se tocó `src/`, `game/`, `tools/`, `TODO.md`,
`analisis/pre19/` ni ninguna prueba existente. Superficie escrita:
`tests/Ors.Core.Tests/` (cinco archivos, cuatro campañas y la tabla congelada) y
este archivo.

Corrida de cierre: **`20261201T222131Z-08a5611a`**
(`analisis/ejecuciones/20261201T222131Z-08a5611a`, `sha 08a5611a`, árbol
`<repo>-worktrees\ors-c19-b1`).

---

## 0. Las cuatro campañas

| campaña de la tanda | riesgo | tarjeta de `C19-CAMPANAS.md` | archivo | oráculo (la ley con sus constantes) | tolerancia | veredicto |
| --- | --- | --- | --- | --- | --- | --- |
| **C-03** | R03 | C-04 · Momento angular específico en rieles | `CampaignC03Tests.cs` | `h = sqrt(mu · a · (1 − e²))` contra `r × v` de `StateAt(t)` | 1e-12 relativa | **verde** |
| **C-04** | R04 | C-03 · Cónica de los 39 cuerpos por vis-viva | `CampaignC04Tests.cs` | `v² = mu(2/r − 1/a)`, `r(ν=0) = a(1−e)`, `T = 2π√(a³/mu)` | 1e-12 relativa | **verde** |
| **C-05** | R05 | C-09 · Atmósfera en el borde del arrastre | `CampaignC05Tests.cs` | `rho(H) = 0`, `F = 1,5·A·v²·rho` con la densidad de la exponencial | 0 exacto en el borde; 1e-5 relativa en el control a `H − 1 m` | **verde** |
| **C-02** | R02 | C-05 · Residuo de Kepler en las 12 órbitas excéntricas | `CampaignC02Tests.cs` | `cos E = (1 − r/a)/e`, `sin E = (r·v)/(e√(mu·a))`, `M = E − e·sin E` contra `M = n·t` | 1e-11 rad | **verde** |

Las cuatro usan la tabla congelada del catálogo en
`tests/Ors.Core.Tests/C19CatalogoCongelado.cs` (39 filas con su
`DefaultSolarSystem.cs:línea`, más `g` y `R` de los ocho padres). La tabla vive
en un solo archivo porque las tres campañas la comparten: dos copias podían
separarse en silencio sin que ninguna prueba lo dijera.

Casos medidos por campaña: **336** instantes en C-03 (39 × 8 más 8 extra en las
tres órbitas con `e ≥ 0,2`), **195** instantes en C-04 más 39 periapsis, 39
períodos y 135 comprobaciones de la invariante circular, **96** instantes en C-02
(12 × 8) y **3** afirmaciones en C-05 (borde exacto, paso libre de arrastre y
control positivo a `H − 1 m`).

---

## 1. La numeración de la tanda no coincide con la del documento

El encargo numera las campañas **por riesgo** (`C-03` → R03, `C-04` → R04,
`C-05` → R05, `C-02` → R02) y `C19-CAMPANAS.md` las numera **por tarjeta**, donde
R03 es C-04, R04 es C-03, R05 es C-09 y R02 es C-05. Los archivos y las clases
siguen la numeración del encargo; el contenido es el de la tarjeta que el
documento asigna a ese riesgo, y el encabezado de cada archivo lo declara.

**Consecuencia para C19-R: leer estas campañas por riesgo, no por número.** Sin
esa nota, `CampaignC05Tests` parece la campaña de Kepler (que en el documento es
C-05) y mide el borde de la atmósfera.

---

## 2. Hallazgos

### 2.1 La tolerancia de 1e-12 relativa del control positivo de C-09 no es alcanzable

La tarjeta pide que la pérdida de velocidad a `H − 1 m` coincida con
`1,5·A·v²·rho·dt/m` dentro de `1e-12` relativo. Esa pérdida es una **diferencia
de dos velocidades de módulo ≈ 1050 m/s**, y su propio piso de redondeo es
`u · 1050 = 1,2e-13 m/s` contra una pérdida de `5,676e-7 m/s`, o sea
`2,05e-7` relativo. El valor medido es **`1,758e-7` relativo**: cinco órdenes por
encima de la tolerancia publicada. No es un defecto de producción: es la
representación de la resta.

La campaña usa **`1e-5`**, derivada por el método de §0.4 del propio documento
(número de redondeos × `u` × factor de cancelación × margen), y deja **57×** sobre
el error medido. El diente no se pierde: si el borde dejara pasar el término
`e^{−c}` de la densidad, la pérdida sería `3000×` mayor.

Literal de la sonda (tolerancia bajada a `1e-9` para medir el error real):

`text
pérdida medida 5,675938155036420E-007 m/s contra 1,5·A·v²·rho·dt/m = 5,675937157288156E-007 m/s
(1,758E-007 relativo, tolerancia 1,0E-009) con A=0,5 m², v=1000 m/s, rho=7,567916209717541E-011 kg/m³, m=5 t y dt=0,05 s
`

### 2.2 La regla `k` no aplica al residuo de Kepler

El encargo la menciona en la fila de C-02: `delta = 30π·dt·√mu/(rp^{3/2}(1−e)^{5/2})`
y `k = ceil(300·delta)`. Esa regla es de la tarjeta «C-02 · Período medido contra
`T = 2π√(a³/mu)`» (riesgo **R13**): elige el paso de integración para que la
energía acumulada no arruine el período **medido sobre el integrador**. El
residuo de Kepler se mide sobre la propagación analítica (`StateAt`), que no tiene
`dt`: no hay paso que elegir. La campaña mide el residuo y no aplica la regla; el
período contra la tercera ley sobre el integrador (R13) queda fuera de esta tanda.

### 2.3 Nada más. Las cuatro campañas dan verde

No apareció ningún defecto de C19: ni en la construcción de las 39 órbitas, ni en
el propagador, ni en el corte del arrastre. Los cuatro oráculos se pudieron
escribir con la ley y los literales del catálogo, sin pasar por el código que se
prueba (ninguno lee `SemiLatusRectum`, `Period`, `Mass`, `CoRotation` ni
`DragModel` para producir el valor esperado; C-05 sí usa `DragModel.Compute` como
sujeto de la afirmación «devuelve `None` con densidad nula», que es el corte y no
el valor).

---

## 3. Margen medido y diente de cada cota

Se bajó cada tolerancia hasta el punto de ruptura, se anotó el error medido y se
restauró el valor de la campaña. La sonda es la de §0.4 del documento: si el error
real está tres órdenes por debajo, la cota no muerde.

| campaña | tolerancia de la campaña | sonda | resultado de la sonda | margen real |
| --- | --- | --- | --- | --- |
| C-03 | 1e-12 | 1e-15 | verde | el error medido es ≤ 1e-15: más de 3 órdenes de margen |
| C-04 | 1e-12 | 1e-15 | verde | el error medido es ≤ 1e-15: más de 3 órdenes de margen |
| C-02 | 1e-11 | 1e-14 | rojo | peor residuo medido `1,599E-014` rad (Mercurio, instante 1/8): 630× de margen |
| C-05 | 1e-5 | 1e-9 | rojo | error medido `1,758E-007` relativo: 57× de margen |

Literal del rojo de la sonda de C-02:

`text
residuo de Kepler -1,599E-014 rad (tolerancia 1,0E-014) en Mercury (DefaultSolarSystem.cs:175) instante 1/8
t=2,235748E+005 s a=2,895000E+009 m e=0,2 mu=2,994192E+017 m³/s²: M medido=7,853981634E-001
M esperado=n·t=7,853981634E-001 n=3,512909584E-006 rad/s r=2,557183450E+009 m
`

**Mutación del oráculo** (para probar que la comparación está viva; se restauró
antes de cerrar, `src/` nunca se tocó):

| campaña | mutación aplicada al oráculo | rojo observado |
| --- | --- | --- |
| C-03 | `p = a(1−e)` en vez de `a(1−e²)` | `h medido=2,884693823606438E+013 contra sqrt(mu p)=2,633353131141792E+013 (9,545E-002 relativo …) en Mercury … instante 1/8` |
| C-04 | vis-viva sin el término `1/a` (fórmula circular) | `vis-viva: v²=1,551394827891191E+008 contra mu(2/r − 1/a)=1,292829023242660E+008 (2,000E-001 relativo …) en Mercury … instante 0` |
| C-02 | `M = E` (se omite `− e·sin E`) | `residuo de Kepler 1,624E-001 rad (tolerancia 1,0E-011) en Mercury … instante 1/8` |
| C-05 | constante de arrastre 1,5 → 0,75 | `Con error: 1 … CampaignC05Tests.Arrastre_EnElBordeDeLaAtmosfera_EsNuloYVuelveAlMetroDeAntes` |

---

## 4. Cierre

`text
dotnet build tests/Ors.Core.Tests/Ors.Core.Tests.csproj  ->  Compilación correcta.  0 Errores
dotnet test  … --filter "FullyQualifiedName~CampaignC02"  ->  Correctas! - Con error: 0, Superado: 1, Omitido: 0, Total: 1
dotnet test  … --filter "FullyQualifiedName~CampaignC03"  ->  Correctas! - Con error: 0, Superado: 1, Omitido: 0, Total: 1
dotnet test  … --filter "FullyQualifiedName~CampaignC04"  ->  Correctas! - Con error: 0, Superado: 1, Omitido: 0, Total: 1
dotnet test  … --filter "FullyQualifiedName~CampaignC05"  ->  Correctas! - Con error: 0, Superado: 1, Omitido: 0, Total: 1
dotnet test  … (suite completa)  ->  Correctas! - Con error: 0, Superado: 1197, Omitido: 0, Total: 1197, Duración: 3 s
pwsh -NoProfile -File tools/verify.ps1  ->  [verde] verificacion COMPLETA en verde: build, suite y 28 verificaciones de escena.
`

La suite pasa de **1193** a **1197** pruebas: cuatro `[Fact]`, uno por campaña.
`Get-Process Godot*` estaba en **0** antes de la primera corrida y en **0** después
de la última.

---

## 5. Pendientes que esta tanda deja anotados

1. **C19-R tiene que renumerar o leer por riesgo.** Ver §1.
2. **La tarjeta C-09 (R05) publica una tolerancia imposible** en su control
   positivo. Ver §2.1. La campaña usa la derivada y la razón queda escrita en su
   comentario.
3. **R13 (período contra la tercera ley sobre el integrador, con la regla `k`) no
   está cubierto por esta tanda.** Ver §2.2.
