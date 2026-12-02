# C19-CAMPANAS — Las diecinueve campañas como especificación ejecutable (ítems 636, 647 y 715)

**Estado: `C19-R2` y `C19-R3` auditaron las primeras 18 campañas: 18 archivos y
22 hechos. La unidad `C19-C` incorporó y midió después la campaña diecinueve, C-19.** El
636 y el 647 no ejecutaron `dotnet test`, no compilaron y no abrieron ninguna
escena: en su momento este documento **no aceptaba nada** por sí solo y sólo
convertía las catorce campañas de `analisis/pre19/PRE19-F.md` §4 —más las cuatro
(C-15 a C-18) del 647— en una especificación ejecutable. El 715 agrega la
diecinueve, **C-19**, que no sale de la matriz sino de una tarea. Hoy el árbol tiene
**19 archivos** `tests/Ors.Core.Tests/CampaignC*.cs` y **29 `[Fact]`** (C-02 tiene
dos, C-16 cuatro y C-19 siete). La unidad `C19-C` midió C-19 y registró 29 `[Fact]`
en las 19 campañas (`C19-C-RESULTADOS.md:206`, `:224`). La cifra viva de la suite
completa es **1286 casos en 187 suites** (`analisis/cambios/728-fps-instrumento.md:12`).
§1.0 tabula archivo y estado por tarjeta; §1.0-1 declara **qué tipo de
diente** tiene cada campaña, porque el índice de mutación cuenta igual el rojo de
producción y el del oráculo. Cada afirmación lleva su `archivo:línea` y no su
commit (`git` queda fuera de la superficie de esta unidad).

Superficie escrita: este archivo, `analisis/c19/C19-B1B-NUMERACION.md` y
`tests/Ors.Core.Tests/CampaignC02Tests.cs` (ítem 666). La corrección del ítem 690
reconcilió §1.0 y §4 con el árbol y **sólo editó este archivo**: no se tocó
`analisis/pre19/`, `src/`, `game/`, `tools/`, `tests/`, `TODO.md` ni otro informe.
El ítem 715, que agregó la tarjeta y la fila de `C-19`, también editó **sólo este
archivo**: no tocó `tests/`, `src/`, `game/`, `tools/`, `TODO.md` ni
`analisis/PRUEBAS-DIENTES-C19C.md`.

Revalidación obligatoria cuando `PRE19-R` apruebe: las citas de línea, las
tolerancias derivadas en §0 y las tablas de §3 se recalculan contra el árbol
aprobado. Los disparadores están en §6.

---

## 0. Derivaciones compartidas

Las catorce campañas del 636 no necesitan catorce criterios: cuatro derivaciones
cubren todas. Van primero para que cada campaña sólo tenga que decir cuál usa y con
qué números. Las cuatro del 647 agregan dos clases que no estaban: **0 exacto** con
una razón por la que el cero es alcanzable (C-17 y C-18, que comparan textos o
literales y no hacen aritmética) y una **cota de error de modelo** que crece con la
magnitud medida (C-15, donde `Tau ≠ 2π` domina sobre el redondeo). Las dos están
derivadas en su tarjeta; no se agregan filas a §0.3 para no cambiarle el sentido a
la escalera del 636.

### 0.1 Unidades y parámetro gravitacional

Longitud m, masa t, empuje tf, ISP s, tiempo s (`AGENTS.md:67-70`). `G0 = 9.8`
(`Numerics/MathUtil.cs:13`). El parámetro gravitacional **no** es el SI real: el
cuerpo lo deriva de su gravedad de superficie,

`text
mu = g_superficie · R²          (CelestialBody.cs:90)
`

así que `mu` de la Tierra es 9.8 · 314 970² = **9.722198e11 m³/s²** y no
3.986e14. Toda campaña que hable de `mu` lo escribe con esta definición y con los
literales del catálogo (`DefaultSolarSystem.cs:164-359`), nunca leyendo
`CelestialBody.Mass`.

La fuerza se convierte con el mismo `G0`: `fuerza = empuje_tf · 9.8`
(`Vessel.cs:751`) y la aceleración es `fuerza / masa_t` (`RigidBody2D.cs:93`), de
modo que **1 tf sobre 1 t da 9.8 m/s²**.

### 0.2 Cota de energía del integrador (la usan C-01, C-02, C-14 y C-19)

`RigidBody2D.Step` actualiza primero la velocidad con la gravedad de la posición
vieja y después la posición con la velocidad nueva (`RigidBody2D.cs:94-95`): es
Euler semiimplícito. La derivación completa, con su cuenta, está en
`tests/Ors.Core.Tests/FlightPropertyTests.cs:128-165`; se resume porque de acá
salen tres tolerancias:

1. el término O(dt) del cambio de energía se cancela (la gravedad es central), así
   que el error por paso empieza en O(dt²) y vale
   `dE_paso = dt²·mu/(2r⁵)·|v²r² − mu·r − 3(r·v)²|`;
2. en una elipse `v²r² = mu·r·(2 − r/a)` y `|r·v| ≤ r·v`, de modo que el corchete
   se acota por `4·v²r² + mu·r = mu·r·(9 − 4·r/a)`; con `r/a ≥ 1 − e`, para
   **e ≤ 0.9** el camino grueso da `(5 + 4e)·mu·r ≤ 8.6·mu·r` y el máximo **exacto**
   del corchete sobre `ν` es `2.865·mu·r` (en `ν = 135.7°`), de donde
   `dE_paso ≤ 1.43·dt²·mu²/r⁴`;
3. sumando `T/dt` pasos con el mismo signo (el caso más desfavorable):

`text
|dE| ≤ 5 · T · dt · mu² / rp⁴        rp = radio mínimo del dominio medido
`

El 5 no es un gusto: deja **3.5×** sobre la cuenta de (2) (`5/1.43`). La fórmula
ya está usada con estos mismos literales en
`FlightPropertyTests.cs:123-125`, y el valor medido allí (1.72e-2 J/kg contra una
cota de 2.43) muestra que la cota es pesimista por dos órdenes: **es una cota, no
una predicción**. Un rojo por debajo de ella no se declara: se investiga.

Números de referencia con `T = 10 s`, `dt = 0.05 s`:

| cuerpo | mu (m³/s²) | rp (m) | rp⁴ (m⁴) | cota (J/kg) | \|eps\| con e = 0.9 | cota relativa |
| --- | --- | --- | --- | --- | --- | --- |
| Luna | 1.06248e10 | 103 800 | 1.16083e20 | 2.431 | 5 118 | 4.7e-4 |
| Tierra | 9.72220e11 | 377 964 | 2.04082e22 | 115.8 | 1.2861e5 | 9.0e-4 |
| Sol | 2.99419e17 | 4.17780e7 | 3.04624e30 | 7.357e4 | 3.5834e8 | 2.1e-4 |

### 0.3 Escalera de tolerancias por clase de medición

| clase | lo que la limita | tolerancia | de dónde sale |
| --- | --- | --- | --- |
| álgebra pura sobre literales (C-03, C-04, C-10, C-11, C-12) | redondeo: `u = 1.1e-16` por operación, más la cancelación propia de la fórmula | 1e-12 (1e-14 en C-12) | §0.4 |
| propagación analítica contrastada contra un literal (C-14 en rieles) | redondeo de senos, cosenos y una raíz | 1e-12 relativa | `PropertyOrbitTests.cs:89-100` (peor medido 2.3e-14) |
| residuo angular del solver (C-05) | redondeo amplificado por `1/e` y por `\|M\|` | 1e-11 rad | `PropertyOrbitTests.cs:60-87` (cota 2.3e-12) |
| integración con paso fijo (C-01, C-02, C-06, C-14 y C-19 en física) | error O(dt²) por paso acumulado | §0.2 | `FlightPropertyTests.cs:128-165` |
| borde de una rama condicional (C-09, C-13) | el corte es exacto por construcción | 0 exacto, o ±1 % de margen | `PropertyAtmosphereTests.cs:65-75`, `PropertyLimitsTests.cs:12-44` |

Los bordes **exactos** sólo se usan donde el corte es una comparación, no un
cálculo: `DensityAtHeight` devuelve `0` en `h = H` porque resta la misma
exponencial consigo misma (`CelestialBody.cs:73-74`), y ahí `Assert.Equal(0.0, …)`
es correcto. Donde el borde pasa por una multiplicación (C-13) se usa ±1 %.

### 0.4 Cómo se deriva una tolerancia de álgebra

Regla, aplicada igual en las cinco campañas de la primera fila de §0.3:

`text
tol = (número de operaciones de redondeo) · u · (factor de cancelación) · margen
`

- `u = 1.1e-16` (media unidad en el último lugar, redondeo al par).
- El factor de cancelación es la relación entre el mayor término intermedio y el
  resultado. En la vis-viva es `1/(1−e)`: con `e = 0.37`, el mayor del catálogo
  (`Near_Earth_Asteroid`, `DefaultSolarSystem.cs:241-243`), vale 1.59.
- El margen se elige para que la tolerancia quede **entre 1 y 3 órdenes por
  encima** de la cota: menos de uno es un test intermitente, más de tres deja de
  morder.

Ejemplo resuelto (C-03): ~20 operaciones, cancelación 1.59 → cota 3.5e-15; la
tolerancia de 1e-12 deja 285× de margen y sigue estando diez órdenes por debajo de
la diferencia que produce un error de fórmula (un exponente cambiado en el período
da ≥ 5 %).

### 0.4-1 El caso que la fórmula de arriba no cubre: una **diferencia**

Cuando lo medido es la diferencia de dos magnitudes del mismo orden —una pérdida de
velocidad, un desplazamiento entre dos marcos, una desviación entre dos posiciones—
el error no lo fija el número de operaciones sino el **piso de cancelación**, y una
tolerancia relativa al resultado puede quedar por debajo de él aunque la cuenta de
§0.4 «cierre»:

`text
piso absoluto     = u · |término mayor|
piso relativo     = u · |término mayor| / |resultado|
`

Con `|resultado|` tres o más órdenes menor que `|término mayor|`, el piso relativo
sube a `1e-7…1e-5` y una tolerancia de `1e-12` es inalcanzable: el primer intento de
la tanda C19-B1 la midió como rojo con el código correcto (C-09, control positivo:
`2,05e-7` calculado, `1,758e-7` medido, tolerancia publicada `1e-12`). El barrido de
las **18 tarjetas** que hace el ítem 666 deja **una sola** con ese defecto:

| tarjeta | lo que compara | piso | tolerancia | veredicto |
| --- | --- | --- | --- | --- |
| **C-09** | pérdida `v_y(antes) − v_y(después)`, módulo `≈ 1050 m/s` | `2,05e-7` rel. | `1e-12` | **defecto**: corregida a `1e-5` (49× sobre el piso) |
| C-06 | desviación `r_N − r(T)` de dos posiciones de ~173 285 m | `3,8e-11 m` = `5,4e-11` rel. a `0,71 m` | `1e-9` | ya derivaba el piso: 18,6× |
| C-16 | salida del marco: `P_abs` de `1e10 m` contra `p_rel` de `3,6e8 m` | `9e-15` rel. (cota conservadora) | `1e-12` | ya derivaba el piso: 110× |

Las otras quince comparan valores absolutos (vis-viva, `h`, período, energía,
inercia, densidad, temperatura) y la fórmula de §0.4 las cubre. **Regla para el
próximo:** si el valor esperado es una resta de dos magnitudes que no se cancelan
por construcción, la tolerancia se deriva del piso de cancelación y no del número de
operaciones; y el mensaje del rojo tiene que publicar los dos términos, para que se
vea si el rojo es de la ley o de la resta.

### 0.5 Reglas de dominio (obligatorias: sin ellas la campaña no corre)

Tres guardas salen de la geometría del catálogo, no del gusto:

1. **Piso del dominio.** El radio de periapsis mínimo de cada cuerpo es

   `text
   rp_min = max(1.2·R, R + 1.05·H_atm, R + 1.05·max(20, 0.006·R))
   `

   El segundo término evita medir arrastre donde la prueba cree que no hay aire;
   el tercero, el terreno, que vale `max(20, 0.006·R)` (`SolarSystem.cs:187`). En
   la Tierra manda `1.2·R`; en Titán manda la atmósfera (1.2·R = 154 440 m queda
   **dentro** de los 40 000 m de aire sobre 128 700 m); en un cuerpo de 100 m de
   radio manda el piso de 20 m de terreno.

2. **Techo del dominio por esfera de influencia.** `Seal` calcula
   `SOI = a·(m/M)^0.4·multiplicador` (`SolarSystem.cs:111-116`,
   `KeplerSolver.cs:58-59`). Para no cambiar de cuerpo a mitad de la medición se
   exige `apoapsis ≤ 0.9·SOI`, o sea

   `text
   e_max = (K − 1)/(K + 1)     con K = 0.9 · SOI / rp_min
   `

   **Este es el hallazgo que cambia C-01**: sólo 12 de los 39 cuerpos que orbitan
   admiten `e = 0.9` con `rp = rp_min`. La tabla completa está en §3.1.

3. **Costo.** Una campaña no puede costar más de ~2 s de CPU. El costo es
   `T/dt` pasos; el medido para 4000 pasos con nave completa es 26.7 ms
   (`FlightPropertyTests.cs:167`), o sea **6.7 µs por paso**. Un paso suelto de
   `RigidBody2D.Step` cuesta ~50 ns. Cuando la cota de §0.2 no se alcanza con
   `dt = 0.05`, se baja `dt` sobre `RigidBody2D.Step` (§3.2) en vez de aceptar una
   tolerancia inútil.

---

## 1. Las campañas

El 636 especificó las **catorce** de `PRE19-F.md` §4. El ítem 647 agrega **cuatro**
—C-15 a C-18— que no salen de ese inventario sino de las siete filas de la matriz que
la tabla de §4 había dejado sin campaña; la decisión de cada una está en §4 y el
detalle de por qué no estaban en las catorce, en §3.5. El ítem 715 agrega **una**,
**C-19**, que no sale de un riesgo de la matriz —no tiene fila— sino de la tarea
`C19-C`: es **campaña de tarea, sin riesgo de matriz**, igual que C-01, C-10, C-11 y
C-14. Total: **19**.

Cada campaña es **una clase y, salvo las excepciones declaradas abajo, un
`[Fact]`**, en `tests/Ors.Core.Tests/CampaignCnnTests.cs`, con el nombre
`CampaignCnnTests`. Un `[Fact]` por clase hace que el filtro imprima siempre un
total de 1 y que un rojo identifique la campaña sin ambigüedad. El mensaje del
`Assert` lleva siempre muestra, cuerpo y valor medido contra la cota. **Tres
excepciones, declaradas:** C-02 tiene dos `[Fact]`, C-16 cuatro y C-19 siete (abajo),
y la clase de C-08a se llama `CampaignC08aTests`, fuera de la convención
`CampaignCnnTests`, porque la tarjeta se partió en C-08a/C-08b (§3.3). El árbol
tiene **29 `[Fact]`** repartidos en **19 archivos**.

El comando es siempre el mismo, con el `.csproj` **absoluto**
(`CONTRATO-HANDOFF.md:111-116`; una ruta relativa compila otra copia):

`powershell
dotnet test <repo>-worktrees\ors-c19-campanas\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~CampaignCnn"
`

y lo que debe imprimir, en la última línea, es la de `PRE19-R.md:309-313`
(localización en español del runner):

`text
Correctas! - Con error:     0, Superado:     1, Omitido:     0, Total:     1, Duración:...
`

Los comandos concretos se listan en §1.15 para no repetir el prefijo diecinueve
veces. Un `Total` distinto de 1 —2 en C-02, 4 en C-16 y 7 en C-19— significa que el
filtro tocó otra clase.

**Tres clases tienen más de un `[Fact]`, por la misma razón:** con un solo caso, el
rojo de una mitad absorbe el de la otra.

- **C-02**: la mitad ajustada y la mitad a paso real miden con pasos distintos y un
  rojo tiene que decir cuál de las dos falló.
- **C-16**: la salida y la entrada del cruce de esfera son dos defectos distintos, y
  el de la salida, que corría primero, absorbía el de la entrada
  (`CampaignC16Tests.cs:21-23`); cada mitad monta su propio fixture
  (`C19-R2` §2, C-16). El 689 sumó dos casos más, uno por cada observable de
  producción (`CampaignC16Tests.cs:113`, `:154`), así que la clase tiene cuatro.
- **C-19**: mide **siete reglas** independientes —los dos lados de la escalera, los
  dos sentidos del cambio de modo y los tres subsistemas—, y con un solo caso el
  rojo del escalón de física absorbería el de rieles y el de consumo
  (`CampaignC19Tests.cs:141`, `:236`, `:354`, `:429`, `:499`, `:554`, `:610`).

Fuera de esas tres, un `[Fact]` por clase sigue siendo la regla, y el filtro de la
clase imprime `Total: 2` en C-02, `Total: 4` en C-16 y `Total: 7` en C-19. Con el
filtro de campaña el total es **29**.

---

### 1.0 Equivalencia entre tarjeta, riesgo y archivo de prueba

Los archivos `CampaignCnnTests.cs` se numeran por **tarjeta**, no por riesgo. La
tanda C19-B1 los numeró por riesgo y eso cruzó la lectura: `CampaignC05Tests`
parecía la tarjeta C-05 (Kepler) y medía el borde de la atmósfera (C-09). El
ítem 666 renombró los cuatro archivos y esta tabla es la equivalencia que evita
la próxima confusión: una fila por tarjeta, con su riesgo de
`pre19-matriz.csv` y el archivo que la implementa.

| tarjeta | riesgo | archivo de prueba | estado |
| --- | --- | --- | --- |
| C-01 · Energía específica en vuelo libre | sin fila en la matriz | `CampaignC01Tests.cs` | **escrita** |
| C-02 · Período medido contra `T = 2π√(a³/mu)` | **R13** | `CampaignC02Tests.cs` | **escrita** (dos `[Fact]`) |
| C-03 · Cónica de los 39 cuerpos por vis-viva | **R04** | `CampaignC03Tests.cs` | **escrita** |
| C-04 · Momento angular específico en rieles | **R03** | `CampaignC04Tests.cs` | **escrita** |
| C-05 · Residuo de Kepler en las 12 excéntricas | **R02** | `CampaignC05Tests.cs` | **escrita** |
| C-06 · Caída con aceleración constante | **R12** | `CampaignC06Tests.cs` | **escrita** |
| C-07 · Escala del empuje y consumo `empuje / ISP` | **R08** | `CampaignC07Tests.cs` | **escrita** |
| C-08a · Calor: el valor del equilibrio | **R15** | `CampaignC08aTests.cs` | **escrita** (clase `CampaignC08aTests`) |
| C-08b · Calor: la trayectoria | R15 + D-03/D-04 | — | sin escribir: bloqueada por decisión D-6 |
| C-09 · Atmósfera en el borde del arrastre | **R05** (y R14, control positivo) | `CampaignC09Tests.cs` | **escrita** |
| C-10 · Anillos de gravedad | sin fila en la matriz | `CampaignC10Tests.cs` | **escrita** |
| C-11 · Trasvase inter-nave | sin fila en la matriz | `CampaignC11Tests.cs` | **escrita** |
| C-12 · Inercia: las dos copias | **R07** (y R41) | `CampaignC12Tests.cs` | **escrita** |
| C-13 · Acoplamiento como tabla de bordes | N-06 | `CampaignC13Tests.cs` + `DockingThresholdCalibrationTests.cs` | **escrita como test relativo**, y los tres umbrales **calibrados** por D-13 (`DockingThresholdCalibrationTests.cs`) |
| C-14 · Rieles y física desde el mismo estado | sin fila en la matriz | `CampaignC14Tests.cs` | **escrita** |
| C-15 · Identidad trigonométrica hasta `1e9` rad | **R01** | `CampaignC15Tests.cs` | **escrita** |
| C-16 · Cruce de esfera de influencia a warp máximo | **R16** | `CampaignC16Tests.cs` | **escrita** (cuatro `[Fact]`: salida, entrada y un caso por observable del ítem 689) |
| C-17 · La foto de reversión, byte a byte | **R22** | `CampaignC17Tests.cs` | **escrita** |
| C-18 · Los veinte valores por defecto de `ToDefinition` | **R42** | `CampaignC18Tests.cs` | **escrita** |
| C-19 · Aceleración temporal por escalón, continuidad de modo y subsistemas | **sin fila en la matriz**: campaña de tarea (`C19-C`, ítem 715) | `CampaignC19Tests.cs` | **escrita** (siete `[Fact]`) |

La columna `estado` se verificó contra el árbol el 02/12/2026 con
`Get-ChildItem tests\Ors.Core.Tests\CampaignC*.cs`: **19 archivos**, de
`CampaignC01Tests.cs` a `CampaignC19Tests.cs`, y **29 `[Fact]`** de atributo
(`Select-String -Path tests\Ors.Core.Tests\CampaignC*.cs -Pattern '^\s*\[Fact\]\s*$'`;
la búsqueda sin ancla da 32 porque cuenta tres menciones dentro de comentarios de
`CampaignC16Tests.cs:21`, `:73` y `:90`). Las diecinueve escritas cubren
**R01, R02, R03, R04, R05, R07, R08, R12, R13, R14, R15 (sólo el
equilibrio), R16, R22, R41 y R42**; R14 entra por el control positivo de C-09.
**C-19 no cubre ningún riesgo**: `pre19-matriz.csv` no tiene fila para la tarea
`C19-C` —sus filas de C19 son riesgos, de `R01` a `N-07`—, así que es campaña de
tarea, sin riesgo de matriz, como C-01, C-10, C-11 y C-14. Las
tres filas de §4 sin campaña —R17, R18 y R25— siguen abiertas por decisión, no por
falta de archivo. **C-08b es la única tarjeta sin escribir**, y lo está por D-6, no
por olvido; un `CampaignCnnTests.cs` que exista y no esté en esta tabla es un error
de numeración, no una campaña nueva.

---

### 1.0-1 Qué tipo de diente tiene cada campaña

Un `[Fact]` puede ponerse rojo por tres razones distintas, y el índice de mutación
las cuenta a las tres como `muerde`. La distinción es la de `C19-R2` §1: **diente de
producción** (una mutación en `src/` pone la prueba en rojo), **diente de oráculo**
(el valor esperado de la prueba estaba mal —cambiado dentro del archivo de test— y
la aserción lo detecta) y **diente de arnés** (lo que se rompe es una tolerancia o
un estado del propio fixture; `prueba` en la columna de `C19-R2`). La columna `fila`
es la fila del índice de mutación que el script resuelve hoy para esa campaña, con
las abreviaturas de `C19-R2`: `C19B1…C19B5` = `PRUEBAS-DIENTES-C19B1…C19B5.md`,
`C13` = `PRUEBAS-DIENTES-C13.md`, `C16` = `PRUEBAS-DIENTES-C16.md`,
`C19C` = `PRUEBAS-DIENTES-C19C.md`.

| # | campaña | archivo | fila | diente |
| --- | --- | --- | --- | --- |
| 1 | C-01 | `CampaignC01Tests.cs` | `C19B5:14` | oráculo |
| 2 | C-02 | `CampaignC02Tests.cs` | `C19B1:37` | oráculo |
| 3 | C-03 | `CampaignC03Tests.cs` | `C19B1:35` | oráculo |
| 4 | C-04 | `CampaignC04Tests.cs` | `C19B1:34` | oráculo |
| 5 | C-05 | `CampaignC05Tests.cs` | `C19B1:33` | oráculo |
| 6 | C-06 | `CampaignC06Tests.cs` | `C19B2:52` | producción |
| 7 | C-07 | `CampaignC07Tests.cs` | `C19B2:53-54` | producción |
| 8 | C-08a | `CampaignC08aTests.cs` | `C19B5:16` | oráculo |
| 9 | C-09 | `CampaignC09Tests.cs` | `C19B1:36` | oráculo |
| 10 | C-10 | `CampaignC10Tests.cs` | `C19B3:84-85` | producción |
| 11 | C-11 | `CampaignC11Tests.cs` | `C19B3:86-87` | producción |
| 12 | C-12 | `CampaignC12Tests.cs` | `C19B3:88-89` | producción |
| 13 | C-13 | `CampaignC13Tests.cs` | `C13:52` | producción |
| 14 | C-14 | `CampaignC14Tests.cs` | `C19B5:15` | oráculo |
| 15 | C-15 | `CampaignC15Tests.cs` | `C19B4:8` | arnés |
| 16 | C-16 | `CampaignC16Tests.cs` | `C16:348` (salida) + `C19B5:17` (entrada) | producción en la salida y en la entrada |
| 17 | C-17 | `CampaignC17Tests.cs` | `C19B4:9` | producción |
| 18 | C-18 | `CampaignC18Tests.cs` | `C19B4:10` | arnés |
| 19 | C-19 | `CampaignC19Tests.cs` | `C19C:17-23` (siete filas) | oráculo en seis filas (`2` a `7`) y arnés en la `1` |

**Conteo contra el árbol: 8 campañas con diente de producción** —C-06,
C-07, C-10, C-11, C-12, C-13, C-16 y C-17— **y 11 con sólo diente de oráculo
o de arnés**: nueve de oráculo (C-01, C-02, C-03, C-04, C-05, C-08a, C-09, C-14 y
C-19) y dos de arnés (C-15 y C-18). C-19 mezcla las dos clases: seis de sus siete
mutaciones cambian la ley que la prueba escribe y la séptima cambia lo que la prueba
mide —`sim.Advance(period / speed)` → `sim.Advance(period)`—, y **ninguna toca
`src/`** (`PRUEBAS-DIENTES-C19C.md:10-13`: «`src/` no se tocó en ningún momento»).
C-17 pasó a producción con el ítem 692
(`PRUEBAS-DIENTES-C19B4.md:9`) y la entrada de C-16 con el 685
(`PRUEBAS-DIENTES-C16.md:399-402`), que le dio su propia aserción fallando.

**Qué significa, sin adornos.** Una campaña con diente de oráculo demuestra que su
aserción está viva, no que el código de producción sea el que la hace pasar: el rojo
se produjo cambiando el valor esperado dentro de la prueba y `src/` no se tocó. En
C-16 las dos mitades tienen diente de producción: las filas 32 y 34 de
`PRUEBAS-DIENTES-C16.md` la hacen caer mutando `FlightSimulator.cs:1375` y `:1483`
(ítem 685). Un diente de arnés dice todavía menos: lo que se rompió fue la
tolerancia o el montaje, no una ley del producto.

**El índice no distingue las dos cosas.** El cruce de mutación cierra en `176/176`
suites, `sin auditoria: 0`, `Huecos abiertos (0)` y `801` filas en `muerde`, pero ese
`801` mezcla el rojo de producción con el de oráculo (`C19-R2` §7). Verde en la
puerta mide cobertura, no trazabilidad.

**Los veredictos de esta tabla no son de este documento.** Están transcritos de
`C19-R2` §1 y §2, salvo la clasificación de C-16 y C-17, que se corrigió contra el
árbol (`C19-R3` §3); ni el ítem 690 ni esta corrección re-auditaron una campaña ni
cambiaron un solo veredicto de muerde.

---

### C-01 · Energía específica en vuelo libre, catálogo completo

**Qué mide.** Que en caída libre sin fuerzas no gravitatorias la energía
específica del cuerpo rígido se conserva dentro de la cota de §0.2, en los 40
cuerpos del sistema.

**Sobre qué fixture.** `DefaultSolarSystem.Create` sin preset: escala 1.0, así
que las longitudes son los literales del catálogo (`DefaultSolarSystem.cs:50`,
`:128`). Nave `TestVessels.SingleStage` (`TestVessels.cs:59-67`), mando en cero.
Los 9 cuerpos con aire (Sol, Tierra, Venus, Marte, Júpiter, Saturno, Urano,
Neptuno, Titán) entran igual, pero el dominio arranca por encima de su atmósfera
(§0.5-1), donde la densidad es cero. Ningún cuerpo se excluye: lo que se acota es
`e`, con la tabla de §3.1.

**Oráculo independiente.** La fórmula de la energía, en la prueba:

`text
eps = v²/2 − mu/r        con mu = g·R² de los literales del catálogo
`

No se llama a `OrbitalState.SpecificEnergy` (`ConicOrbit.cs:32-33`) ni se lee
`CelestialBody.Mass`: se escribe la fórmula con `g` y `R` del catálogo, igual que
hace `FlightPropertyTests.cs:191-193` con la Luna.

**Tolerancia derivada.** `5 · T · dt · mu² / rp⁴` con `T = 10 s` (200 pasos de
`dt = 0.05`, igual que `FlightPropertyTests.cs:63-100`), evaluada **por cuerpo**
con su `rp_min` y su `mu`. Números en §0.2. No se usa una tolerancia relativa
única: la cota absoluta varía 300× entre la Luna y el Sol y una relativa escondería
que el Sol admite un error de 7.4e4 J/kg.

Guarda de la campaña: se exige `|eps| ≥ 20 · cota` por muestra, para que la
propiedad no sea vacua. La relación real va de **1.0e2** en el Asteroide cercano
(`mu = 340`, `rp_min = 121 m`) a **4.7e3** en el Sol, o sea que la guarda se cumple
con un factor 5 en el peor cuerpo. Si un cambio de catálogo la rompe, el mensaje lo
dice en vez de dejar pasar una aserción sin contenido.

**Qué debe imprimir.** `Total: 1`, `Con error: 0`. En rojo, el mensaje nombra
cuerpo, muestra, `e`, `rp` y el error contra la cota.

**Decisión del propietario.** No.

---

### C-02 · Período medido contra `T = 2π√(a³/mu)`

**Qué mide.** Dos cosas: que el período de una órbita **integrada** coincide con
la tercera ley de Kepler dentro de lo que el paso permite, y que el paso que elige
el tope del simulador no lo arruina. Es **R13**: la fila de la matriz manda
**mutar `MaxPhysicsStep`** (`pre19-matriz.csv:14`), y el único camino que lee ese
tope es `AdvancePhysics` (`FlightSimulator.cs:82`, `:533`).

**Sobre qué fixture.** Tres cuerpos centrales con los literales del catálogo y su
`rp_min` de §0.5-1: Luna (`DefaultSolarSystem.cs:237`, `g = 1,42`, `R = 86 500`,
`rp_min = 103 800`), Marte (`:179`, `g = 3,61`, `R = 169 500`, `rp_min = 203 400`)
y Tierra (`:164`, `g = 9,8`, `R = 314 970`, `rp_min = 377 964`). En los tres manda
el término `1,2·R`. Por cuerpo, tres excentricidades `e ∈ {0,1; 0,2; 0,4}`: nueve
muestras en la mitad ajustada. La `e = 0` queda fuera: el detector del paso por el
periapsis es el signo de `r·v`, y en una circular `r·v ≡ 0` y el signo lo decide el
redondeo. El estado sale de `OrbitalPropertyTests.FromElements`
(`OrbitalPropertyTests.cs:223-249`) con semilla literal `20261201`, que es la
cónica de libro escrita en la suite y no pasa por `KeplerSolver`.

**Por qué no el catálogo entero.** La regla `k` tiene piso 1, así que en los
cuerpos anchos el costo no es el que esta tarjeta publicaba: `k = 1` deja
`dt = 0,05` y la medición cuesta `T/dt` pasos, o sea **2,4e10** en Neptuno
(`T = 1,22e9 s`) y **1,5e8** en la Tierra alrededor del Sol. La guarda `k ≤ 40` no
acota eso, porque el costo lo fija `T` y no `k`. La campaña se queda con tres
cuerpos donde la cuenta es explícita; en un cuerpo ancho la cota a `dt = 0,05` ya es
diminuta (`4e-6` en la Tierra alrededor del Sol y `2,4e-8` en Neptuno) y la medición
no agrega nada.
**Oráculo independiente.**

`text
T = 2π · sqrt(a³/mu)     con a = rp_min/(1 − e) y mu = g·R² del catálogo
`

Se mide el tiempo entre dos pasos consecutivos por el periapsis. El paso por el
periapsis se detecta por el cambio de signo de `r·v` de negativo a positivo y se
interpola linealmente en el tiempo entre las dos muestras que lo encierran.

**Tolerancia derivada.** Dos términos y el segundo es despreciable; `δ` designa la
cota relativa completa de este bloque:

`text
ΔT/T ≤ (3/2)·|dE|/|eps|  +  dt/T
`

- El primer término sale de `a = −mu/(2·eps)` y `T ∝ a^{3/2}`: `dT/T = (3/2)·da/a
  = (3/2)·deps/|eps|`. Con `|dE|` de §0.2 sobre **un período**:

  `text
  ΔT/T = (3/2) · 20π · dt · sqrt(mu) / (rp^{3/2} · (1−e)^{5/2})
  `

  (la cuenta intermedia: `5·T·dt·mu²/rp⁴ · 2a/mu` con `T = 2π·a^{3/2}/sqrt(mu)`).
- El segundo es la resolución de la interpolación del cruce: medio paso sobre un
  período, `dt/T`.

Con `dt = 0.05` y `rp = rp_min`, esa cota vale **5.2 %** en la Luna con `e = 0.4`
y entre 2 % y 23.4 % en el resto del catálogo: es demasiado ancha para distinguir un
período mal calculado por un 3 %. De ahí la regla: **la prueba elige su propio
`dt`** sobre `RigidBody2D.Step` (gravedad calculada en la prueba, como en
`PropertyIntegratorTests.cs:22-24`),

`text
k = ceil( 1.5·δ(0.05) / 0.005 ) = ceil(300·δ(0.05))        dt_medido = 0.05 / k
`

que baja la cota a **0.5 %** con 1,5× de margen, porque los dos términos de `δ` son
proporcionales a `dt` y `δ(0.05/k) = δ(0.05)/k` es exacto.

**Lo que la campaña afirma, con las nueve muestras medidas.**

| cuerpo | `e` | `δ(0,05)` | `k` | `dt` (s) | cota `δ/k` | error medido |
| --- | --- | --- | --- | --- | --- | --- |
| Luna | 0,1 | 1,892 % | 6 | 8,333e-3 | 0,315 % | +2,214e-6 |
| Luna | 0,2 | 2,539 % | 8 | 6,250e-3 | 0,317 % | −1,150e-6 |
| Luna | 0,4 | 5,210 % | 16 | 3,125e-3 | 0,326 % | −3,248e-7 |
| Marte | 0,1 | 2,155 % | 7 | 7,143e-3 | 0,308 % | −2,286e-6 |
| Marte | 0,2 | 2,892 % | 9 | 5,556e-3 | 0,321 % | +9,641e-7 |
| Marte | 0,4 | 5,934 % | 18 | 2,778e-3 | 0,330 % | +1,295e-6 |
| Tierra | 0,1 | 2,605 % | 8 | 6,250e-3 | 0,326 % | −3,533e-6 |
| Tierra | 0,2 | 3,496 % | 11 | 4,545e-3 | 0,318 % | −9,584e-7 |
| Tierra | 0,4 | 7,172 % | 22 | 2,273e-3 | 0,326 % | −3,471e-6 |

1. **La regla cumple su objetivo:** `δ(dt) ≤ 0,5 %` en las nueve.
2. **El integrador cumple la cota con margen medido:** el peor error es
   `3,53e-6` (Tierra, `e = 0,1`), **320×** por debajo de su cota derivada. La cota
   de §0.2 es un techo pesimista —lo dice §7— y por eso la mitad ajustada compara
   contra **`1e-5`** (2,8× sobre lo medido) y no contra el 0,5 %: con el 0,5 % la
   prueba no podría fallar por nada que el integrador haga.
3. **El diente:** quitar la regla (`k = 1`, `dt = 0,05`) multiplica el error por
   `k` y saca **seis de las nueve** muestras de `1e-5`; la peor es la Tierra con
   `e = 0,4`, `−7,634e-5`, 7,6× por encima. El error es lineal en el paso, que es
   lo que la derivación de arriba predice.

**La segunda mitad, la que cubre R13.** El paso no lo elige la prueba: se pide un
tramo de **20 pasos documentados (1 s)** —veinte veces el tope— y
`AdvancePhysics` lo parte en subpasos de `min(tramo, MaxPhysicsStep)`. Por eso el
tope decide, y al ser 1 s múltiplo exacto de 0,05 s no queda un resto de paso
distinto. Luna y Marte con `e = 0,4`, cota **`3e-4`**:

| cuerpo | error medido con el tope en 0,05 s | error con el tope en 0,5 s (mutación) |
| --- | --- | --- |
| Luna (`e = 0,4`) | −7,997e-5 (3,8× de margen) | **−7,986e-4** (2,7× por encima de la cota) |
| Marte (`e = 0,4`) | −3,531e-6 (85× de margen) | −3,5e-5 (no muerde: no hace falta) |

La cota de la tarjeta publicaba 5,2 % y 5,9 % para esta mitad, que era el techo
derivado; el error real es 650× menor y con esa cota la mutación del tope no se
vería. Por eso la mitad compara contra el error medido con margen (3,8×) y no
contra el techo.

**Qué debe imprimir.** `Total: 2`, `Con error: 0` (los dos `[Fact]` de la clase).
En rojo: cuál de las dos mitades, cuerpo, `rp`, `e`, `k`, `dt` o tramo, período
medido, analítico y la cota aplicada.

**Comando.**

`powershell
dotnet test <repo>-worktrees\ors-c19-numeracion\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~CampaignC02"
`

**Costo medido.** 6,4e6 pasos de `RigidBody2D.Step` en la mitad ajustada y 1,8e5
pasos de simulador en la mitad a paso real: la clase tarda **2 s** (medido, con
`Duración: 2 s` del runner).

**Decisión del propietario.** No.

---

### C-03 · Cónica de los 39 cuerpos por vis-viva

**Qué mide.** Que la `Orbit` de cada cuerpo del sistema satisface la vis-viva y la
tercera ley con los elementos que el catálogo declara, en todo instante.

**Sobre qué fixture.** Los 40 cuerpos: el Sol (`DefaultSolarSystem.cs:149-161`) más
los 39 de `AddPlanet` (`:164-359`). Cada `Orbit` se construye con
`ConicOrbit.FromElements` y el `mu` del padre (`:443-450`), así que la campaña
contrasta la construcción contra la ley, no contra sí misma.

La prueba lleva la **tabla congelada** de `(código, a, e)` de los 39 cuerpos con su
`archivo:línea`; es el patrón «comparación contra tabla» y es deliberado: si el
catálogo cambia, la campaña se revisa a mano en vez de adaptarse sola.

**Oráculo independiente.** Tres identidades de libro, evaluadas en la prueba con
`r` y `v` que devuelve `StateAt(t)` (`ConicOrbit.cs:262`):

`text
vis-viva:   v² = mu·(2/r − 1/a)
periapsis:  r(ν = 0) = a·(1 − e)
período:    T = 2π·sqrt(a³/mu)
`

`mu = g_padre·R_padre²` con los literales del padre. En `t = 0` y en cuatro
instantes más dentro de un período, para los cuerpos cerrados (todos: `e ≤ 0.37`).

Los 27 cuerpos con `e = 0` exacto se contrastan además con la invariante circular:
`r = a` y `|v| = sqrt(mu/a)` constantes, con la misma tolerancia.

**Tolerancia derivada.** 1e-12 relativa, derivada en §0.4: ~20 operaciones con
factor de cancelación `1/(1−e) ≤ 1.59` → cota 3.5e-15, margen 285×. Se contrasta
contra el peor error relativo medido en C-04 (2.3e-14 con la misma clase de
cuenta), que confirma que la cota no está subestimada.

**Qué debe imprimir.** `Total: 1`, `Con error: 0`. En rojo: código del cuerpo,
identidad que falló (`vis-viva`, `peri`, `T`), instante y residual.

**Decisión del propietario.** No.

---

### C-04 · Momento angular específico en rieles, catálogo completo

**Qué mide.** Que `h = r × v` se conserva a lo largo de la propagación analítica
de los 39 cuerpos, y que su valor coincide con `sqrt(mu·p)`.

**Sobre qué fixture.** La misma tabla de §C-03. `p = a·(1 − e²)` con los literales.
Instantes: `t = k·T/8`, `k = 1..8`, y además un barrido fuera del período para las
tres órbitas con `e > 0.2` (Mercurio 0.20, Plutón 0.24, Asteroide cercano 0.37)
para que el solver recorra la rama de excentricidad alta
(`KeplerSolver.cs:126-129`).

**Oráculo independiente.**

`text
h_esperado = sqrt(mu · p) = sqrt(mu · a · (1 − e²))
h_medido   = r × v          con r, v de StateAt(t)
`

Ninguno de los dos lados lee `SemiLatusRectum` del objeto.

**Tolerancia derivada.** 1e-12 relativa. Dos productos, una suma y una raíz: 6
redondeos → 6.6e-16, margen 1500×. Es la misma tolerancia y la misma justificación
de `PropertyOrbitTests.cs:89-100`, ampliada del dominio sintético de la Tierra al
catálogo.

**Qué debe imprimir.** `Total: 1`, `Con error: 0`; en rojo, cuerpo, instante,
`h` medido, `h` esperado y residual relativo.

**Decisión del propietario.** No.

---

### C-05 · Residuo de Kepler en las 12 órbitas excéntricas del catálogo

**Qué mide.** Que el estado propagado satisface `M = E − e·sin E` (elíptica) con
`M` avanzando a `n = sqrt(mu/a³)` por segundo, en las órbitas del catálogo con
`e > 0`.

**Sobre qué fixture.** Los 12 cuerpos con `e > 0`: Mercurio 0.20, Marte 0.10,
Saturno 0.05, Urano 0.04, Plutón 0.24, Ceres 0.07, Luna 0.055, Asteroide cercano
0.37, Tebe 0.01, Jápeto 0.02, Nix 0.002, Hidra 0.005 (`DefaultSolarSystem.cs:176`,
`:180`, `:202`, `:211`, `:229`, `:233`, `:238`, `:242`, `:272`, `:303`, `:354`,
`:358`). Los 27 con `e = 0` **quedan fuera**: la deducción divide por `e` y no
tiene sentido ahí; su invariante es la de §C-03.

**Oráculo independiente.** El mismo de `PropertyOrbitTests.cs:274-300`, que no lee
nada del propagador: `cos E = (1 − r/a)/e`, `sin E = (r·v)/(e·sqrt(mu·a))`,
`M = E − e·sin E`, y `M` debe valer `n·(t − t₀)` con `n` calculado en la prueba.

**Tolerancia derivada.** 1e-11 rad, con la cuenta del propio documento
(`PropertyOrbitTests.cs:60-87`) recalculada para el catálogo:

1. redondeo del estado dividido por `e`: con `e = 0.002` (Nix, el mínimo del
   catálogo) la amplificación es 500 → 2.2e-16 · 500 = **1.1e-13**;
2. término de la anomalía media: `|M| ≤ 2π` en un período → 1.4e-15;
3. suma ≈ 1.2e-13; la tolerancia de 1e-11 deja **83×** de margen y sigue 4 órdenes
   por debajo de `KeplerSolver.Tolerance = 1e-7` (`KeplerSolver.cs:12`), que es la
   sensibilidad que se quiere vigilar.

**Qué debe imprimir.** `Total: 1`, `Con error: 0`; en rojo, cuerpo, instante,
`e`, `M` medido, `M` esperado, `n` y residual.

**Decisión del propietario.** No.

---

### C-06 · Caída con aceleración constante contra la solución exacta

**Qué mide.** El orden del integrador **acumulado**, no en un paso: con
aceleración constante, tras `N` pasos de `dt`, el estado debe coincidir con la
solución discreta cerrada de Euler semiimplícito, y su desviación de la solución
continua debe valer exactamente `½·a·T·dt`.

**Sobre qué fixture.** `RigidBody2D.Step` directo, con la gravedad calculada en la
prueba, como ya hace `PropertyIntegratorTests.cs:22-24`. `a = 1.42 m/s²` (la
gravedad de la Luna en el catálogo, `DefaultSolarSystem.cs:237`) como aceleración
**constante** declarada, `dt = 0.05`, `N = 400` (20 s), `r₀ = 173 000 m` sobre el
centro lunar (dos radios, fuera del terreno) y `v₀ = 0` radial.

`1,62` es `1,42 · 1,141`, la Luna de dificultad Realista (`DifficultyPreset.cs:201`),
y coincide con la gravedad del SI; el catálogo es la fuente.

**Oráculo independiente.** Dos formas cerradas, ninguna del código:

`text
discreta (semiimplícita):  r_N = r₀ + v₀·T + a·dt²·N(N+1)/2 = r₀ + v₀·T + ½a(T² + T·dt)
continua (libro):          r(t) = r₀ + v₀·t + ½a·t²
desviación esperada:       r_N − r(T) = +½·a·T·dt
`

La desviación del **explícito** es `−½·a·T·dt`: la misma magnitud con el signo
cambiado. Con `a = 1.42`, `T = 20`, `dt = 0.05` vale **0.71 m**.

**Tolerancia derivada.**

- Contra la forma discreta: 1e-12 relativa a `|r₀| + |v₀|T + ½aT²`, la misma
  derivación de `PropertyIntegratorTests.cs:78-90` (tres términos, cada uno con un
  producto → ~1e-16 relativo; margen 4 órdenes).
- Contra la desviación esperada: 1e-9 relativa a `½aTdt = 0.71 m`, o sea 7.1e-10 m.
  Esa desviación se obtiene restando dos números de ~173 285 m, así que su propio
  ruido de redondeo es `2·|r|·u = 3.8e-11 m`: la tolerancia deja 18,6× sobre el piso
  y el discriminador (invertir el orden) produce 1.42 m de diferencia, **2e9 veces**
  la tolerancia.

**Qué debe imprimir.** `Total: 1`, `Con error: 0`; en rojo, `N`, posición discreta
medida, esperada y desviación con su signo.

**Decisión del propietario.** No. El orden está declarado en el código
(`RigidBody2D.cs:6-11`) y coincide con el de la referencia; no hay nada que decidir,
sólo que vigilar.

---

### C-07 · Escala del empuje y consumo `empuje / ISP`

**Qué mide.** Dos cosas que el oráculo de Δv **no** distingue (R08):

1. la conversión tf → m/s²: `a = empuje·G0/masa`;
2. el gasto másico `empuje/ISP`, medido por el **tiempo hasta agotar el
   combustible**, que es independiente de Δv.

**Sobre qué fixture.** `TestVessels.SingleStage`: Hawk 120 tf / 240 s
(`PartCatalog.cs:197-206`), tanque 2×4 con 2.0 t secas y 18.0 t de combustible
(`:131-138`), cápsula 4.0 t (`:66-75`). Masa cargada **27.5 t**, seca 9.5 t
(`TestVessels.cs:56-58`).

**Oráculo independiente.**

`text
a₀ = 120 · 9.8 / 27.5 = 42.7636 m/s²
ṁ  = 120 / 240 = 0.5 t/s            (de T = ṁ·ISP·g0, ver abajo)
t_agotamiento = 18.0 / 0.5 = 36.0 s
Δv = 240 · 9.8 · ln(27.5/9.5) = 2500.0 m/s
`

El gasto no se copia de `MaxMassFlow` (`PartDefinition.cs:166`): se **deriva** de
la ecuación del cohete `T = ṁ·ISP·g0` con `T = empuje·g0`, de donde `ṁ = empuje/ISP`
en t/s. Que el número coincida con el del código es el resultado que la campaña
verifica (D-11: hoy es correcto por cancelación dimensional, no por construcción).

La aceleración se mide con `Sandbox.NoGravity = true` (`SandboxOptions`), en un
estado suborbital —`v₀ = 0` a dos radios, sin cónica (`ConicOrbit.cs:143-147`), así
que `InOrbit` es falso (`FlightSimulator.cs:371-384`) y el corte de
`FlightSimulator.cs:414-417` anula la gravedad del paso—. El tiempo de agotamiento
se mide leyendo `simulator.Time` en el primer paso en que `Vessel.ActiveThrust`
pasa a cero.

**Tolerancia derivada.**

- `a₀` y `ṁ`: 1e-12 relativa (una división y una multiplicación sobre literales).
- `t_agotamiento`: **± un paso**, `dt = 0.05 s` sobre 36 s = 1.4e-3 relativo. No es
  una tolerancia relativa elegida: el simulador sólo puede detectar el fin del
  combustible en el paso en que ocurre, así que un paso es el piso físico de esa
  medición. El diente: llevar `MaxMassFlow` de 0.5 a 0.55 mueve el agotamiento de
  36.0 a 32.7 s, o sea 66 pasos, 66 veces el piso.
- `Δv` contra la **suma discreta exacta** `Σ F·dt/mᵢ` con `mᵢ = m₀ − i·ṁ·dt`:
  1e-12 relativa. Esta mitad fija el orden (el empuje se aplica con la masa
  anterior, `FlightSimulator.cs:774-780`).
- `Δv` contra Tsiolkovsky: **2.5e-3 relativa**, derivada del error de la regla del
  rectángulo izquierdo sobre `∫dt/m`:

  `text
  |Δ_discreto − Δ_continuo| ≤ (T·dt/2)·F·ṁ/m_min²  =  (36·0.05/2)·1176·0.5/9.5² = 5.86 m/s
  `

  sobre 2500 m/s = **2.3e-3**; la tolerancia de 2.5e-3 deja 8 % de margen. Una
  tolerancia de 1e-9 contra Tsiolkovsky sería falsa: el esquema no puede darla.

**Qué debe imprimir.** `Total: 1`, `Con error: 0`; en rojo, cuál de las cuatro
magnitudes falló, con el valor medido y el esperado.

**Decisión del propietario.** No. Las unidades están congeladas en `AGENTS.md:67-70`
y `G0` en `MathUtil.cs:13`.

---

### C-08 · Calor: el valor del equilibrio, no sólo la pendiente

**Qué mide.** Que `ThermalModel.Equilibrium` devuelve el número de la ley y no
sólo su forma: hoy sólo se miden pendientes (`PropertyThermalTests.cs:37-75`) y una
mutación de `HeatingScale` de 1.47 a 1.5 las deja intactas (PRE19-F §2.2-4).

**Sobre qué fixture.** Tierra, altura **20 000 m** (`DefaultSolarSystem.cs:166`:
H = 30 000, ρ₀ = 0.005, la curva 10), o sea posición de radio `R + 20 000` —la altura
del modelo es `|r| − Radius`, ver §7—, descenso radial a **600 m/s** (componente
vertical negativa, sin bonus de ascenso).

**Oráculo independiente.** La fórmula de las filas 7 a 9, escrita en la prueba con
sus literales y evaluada en forma cerrada:

`text
ρ(20 000) = (e^{−10·20/30} − e^{−10})·0.005 = 6.1362e-6
T_cruda   = 600^1.85 · ρ^{1/2.2} / 1.47                 = 400.98
T         = T_cruda + (−500)·(0.2 + 0)                   = 300.98
techo     = (600 − 250)·6 = 2100                          no ata
suavizado: 300.98 < 2000                                  no ata
`

Esperado: **300.98 °C**. Los exponentes 1.85 / 2.2 y el divisor 1.47 son los tres
literales del código (`ThermalModel.cs:40`, `:46`, `:52`) y su alineación con el
original está declarada en. **No se
citan
declara vencidas —publican 3.0 / 3.0 / 20 000 y un `+500`— y N-01 mantiene abierta
su corrección. La prueba congela los tres literales como tabla; si alguien los
cambia, el rojo es el que avisa de que la alineación se rompió.

Segunda muestra con el techo atando, para que la rama no quede sin cubrir:
Tierra, h = 0, v = 300 → cruda 2342, techo 300 → esperado **300.00**.

**Tolerancia derivada.** 1e-12 relativa. Cuenta: siete operaciones con `pow`
(≤ 2 u cada una), más la resta del término constante, que cancela
`400.98/300.98 = 1.33` → cota ≈ 1.5e-15; margen 660×.

**Lo que queda bloqueado.** La **trayectoria** de temperatura
(`ThermalModel.Approach`, `:389-419`) mezcla la absorción de la fila 11 con la
exponencial de 30 s que la referencia no tiene (D-03) y con el descuento de ascenso
de 2.5 que ninguna fila declara (D-04). Su valor no es comparable hasta que el
propietario decida. De ahí la partición que usa el resto del documento: **C-08a**
es el equilibrio de esta tarjeta —ejecutable hoy— y **C-08b** es la trayectoria
—bloqueada—. Ver §2 y §3.3.

**Qué debe imprimir.** `Total: 1`, `Con error: 0`; en rojo, altura, velocidad,
temperatura medida, esperada y qué rama ató.

**Decisión del propietario.** **Sí, para la mitad de trayectoria** (D-03 y D-04).
La mitad del equilibrio no depende de ninguna decisión.

---

### C-09 · Atmósfera en el borde del arrastre

**Qué mide.** Que en `h = H` no hay aire y por lo tanto no hay fuerza, y que al
acercarse al borde por debajo la fuerza tiende a cero con la ley de densidad. Hoy
el borde se mide sólo sobre la densidad (`PropertyAtmosphereTests.cs:65-75`): falta
el arrastre **en** el borde (R05).

**Sobre qué fixture.** Tierra: H = 30 000 m, ρ₀ = 0.005, la curva 10
(`DefaultSolarSystem.cs:166`). Nave con área frontal, masa y velocidad conocidas:
`tank_1x2` sola (1×2 → `FrontalArea` = 0.5·1 = 0.5 m² con flujo sobre +Y,
`Vessel.cs:336`, `:362-363`; masa 0.5 t secas + 4.5 t = **5.0 t**,
`PartCatalog.cs:120-128`), en vuelo a **1000 m/s relativos al aire sobre el eje +Y
del tanque** —la co-rotación del aire a `r = R + H` más 1000 m/s—, que es la
velocidad con la que la pérdida del control positivo deja 57× de margen.

**Oráculo independiente.**

`text
ρ(H) = (e^{−10} − e^{−10})·0.005 = 0   exacto en coma flotante
F(h) = 1.5 · A · v² · ρ(h)             DragModel.cs:33,:92
`

Tres afirmaciones:

1. `DensityAtHeight(30 000) == 0.0` exacto, y `DragModel.Compute(v, 0, A)` devuelve
   `DragResult.None` (fuerza nula y `DynamicPressure` nula).
2. En vuelo, con la nave a exactamente `h = H` —posición
   `Vec2d.FromAngle(δ, R + H)`, porque la altura del modelo es
   `|r| − Radius` y no la que da el terreno (`FlightSimulator.cs:335`)—, un paso de
   `dt` deja la velocidad en `v + g·dt` dentro de 1e-12 relativo —la identidad del
   integrador, `PropertyIntegratorTests.cs:90`—: ninguna componente de arrastre.
3. Control positivo: a `h = H − 1 m` la misma nave **pierde** velocidad, y la
   pérdida coincide con `1.5·A·v²·ρ(H−1)·dt/m` dentro de **1e-5 relativo**
   (derivado abajo: la pérdida es una diferencia de dos velocidades de módulo
   ≈ 1050 m/s, no un valor que se lea en una escala).

**Tolerancia derivada.**

- Los bordes exactos: `Assert.Equal(0.0, …)`, porque la resta es de la misma
  exponencial consigo misma (`CelestialBody.cs:73-74`): el resultado es `+0.0`
  bit a bit.
- La densidad del control positivo: **1e-12 relativa**, porque es la fórmula
  evaluada dos veces (una exponencial contra otra), no una diferencia de dos
  magnitudes parecidas.
- La pérdida de velocidad del control positivo: **1e-5 relativa**, y el término
  que la fija es el **piso de cancelación**, no el redondeo de una operación. La
  pérdida es `v_y(antes) − v_y(después)` con las dos componentes en
  `≈ 1050 m/s` —la co-rotación del aire a `r = R + H` (50,2 m/s) más los 1000 m/s
  del fixture, sobre el eje +Y—, así que su piso es

  `text
  u · |v|            = 1,1e-16 · 1050 = 1,2e-13 m/s
  pérdida esperada   = 1,5·0,5·1000²·7,5679e-11·0,05/5 = 5,676e-7 m/s
  piso relativo      = 1,2e-13 / 5,676e-7 = 2,05e-7
  `

  El error medido es **1,758e-7** y la tolerancia de `1e-5` deja **49×** sobre el
  piso calculado y **57×** sobre el medido. Una tolerancia de `1e-12` relativa a
  esa diferencia está **cinco órdenes por debajo de su propio ruido**: no se puede
  cumplir ni con el código correcto, y el primer intento de la tanda C19-B1 la
  midió como rojo a `1e-9` (ver `C19-B1-RESULTADOS.md` §2.1).
- La continuidad hacia el borde no necesita tolerancia propia: con `δ = 1 m`,
  `ρ = 7,5679e-11` y `v = 100 m/s`, la fuerza vale **5,7e-7 N**, y el control
  positivo a 20 000 m da 0,046 N: cinco órdenes de separación. La cota del término
  de arrastre es la fórmula misma evaluada en la prueba, no un número elegido.
- **El diente no se pierde con `1e-5`:** si el borde dejara pasar el término
  constante de la densidad, `ρ(H − 1)` sería `e^{−10·9999/10000}·0,005` en vez de
  `(e^{−10·9999/10000} − e^{−10})·0,005`, o sea **3000× mayor**; la desviación
  relativa de la pérdida sería `≈3000`, **8,5 órdenes** por encima de la tolerancia
  de `1e-5`.

**Qué debe imprimir.** `Total: 1`, `Con error: 0`; en rojo, `h`, `ρ`, fuerza medida
y esperada.

**Decisión del propietario.** No.

---

### C-10 · Anillos de gravedad: `omega²·d = g·d/r`

**Qué mide.** Que el giro del anillo produce exactamente la gravedad pedida en el
piso y un perfil lineal con el radio, y que la rampa de 2 s llega al objetivo.

**Sobre qué fixture.** `gravity_ring_4x2` (4×2, `PartCatalog.cs:336-347`), radio
interior `r = Width/2 = 2 m` (`ActivationZone.cs:170-175`). Objetivo `g = 9.8`
(`ActivationZone.cs:124`). Nave `TestVessels.SingleStage` con la pieza agregada
y batería (`battery_1x1`, `PartCatalog.cs:592-604`).

**Oráculo independiente.** La ley que el jugador observa, sin pasar por
`sqrt(g/r)`:

`text
a(d) = g · d / r        para 0 < d ≤ r        a(r) = g, a(r/2) = g/2, a(0) = 0, a(>r) = 0
`

Se mide `ArtificialGravity.AccelerationAt(ArtificialGravity.AngularVelocity(sim),
centro, punto, r)` en `d = r`, `d = r/2`, `d = 0` y `d = 1.01·r`.

Con `g = 9.8` y `r = 2`: esperado `a(2) = 9.8`, `a(1) = 4.9`, `a(0) = 0` exacto,
`a(>2) = 0` exacto.

Rampa: tras `Toggle` y 2.0 s de `Advance` en pasos de 0.05, `AngularVelocity` debe
valer `sqrt(9.8/2) = 2.21359 rad/s`; a 1.0 s debe valer la mitad (rampa lineal,
`ArtificialGravity.cs:44`, `:170-181`).

**Tolerancia derivada.**

- `a(d)`: 1e-12 relativa. La cuenta es una raíz y dos productos (≤ 6 u = 6.6e-16);
  margen 1500×. Un `omega = g/r` en vez de `sqrt(g/r)` da `a(r) = 4.9` en vez de
  9.8: **un factor 2**, 12 órdenes por encima de la tolerancia.
- Borde `d = 0` y `d > r`: exacto (`Assert.Equal(0.0, …)`), porque son cortes, no
  cálculos (`ArtificialGravity.cs:113-117`).
- Rampa: 1e-12 relativa (40 sumas de `dt`; `40·1.1e-16 = 4.4e-15`).

**Qué debe imprimir.** `Total: 1`, `Con error: 0`; en rojo, `d`, `omega`,
aceleración medida y esperada.

**Decisión del propietario.** No. El objetivo 9.8 es una constante interna; la
prueba pasa su propio `g`, así que no depende de ella.

---

### C-11 · Trasvase inter-nave `DockedTransfer.Move`

**Qué mide.** La primitiva que la matriz R07 cita para reabastecer desde una base
(`DockedTransfer.cs:77-139`), que hoy no tiene ninguna propiedad: la existente
ejercita `Vessel.TransferBetweenTanks` (PRE19-F §2.2-3).

**Sobre qué fixture.** Dos naves: base con `tank_2x4` lleno (18.0 t de capacidad,
`PartCatalog.cs:131-138`) y `docking_port_1x1` (`:648-659`); visitante con un
`tank_1x2` vacío (4.5 t, `:120-128`) y su puerto.

**Oráculo independiente.**

`text
movido = min(pedido, disponible_en_origen, hueco_en_destino)      DockedTransfer.cs:112-117
m_final = m_inicial ± movido                                       conservación
`

Cuatro afirmaciones con los números del fixture:

1. `Move(base, visitante, Fuel, 20)` mueve **4.5 t** (el hueco del destino, que es
   el mínimo de `min(20, 18, 4.5)`); quedan 13.5 / 4.5.
2. El combustible total de las dos naves no cambia: `18.0` antes y después
   (1e-12 relativo).
3. La suma de masas no cambia: `Σ m` idéntica antes y después (1e-12 relativo).
4. Rechazo sin mutación: `Move(base, visitante, Fuel, 0)` y `Move(base, visitante,
   Fuel, 99)` con el destino lleno devuelven `0` y dejan **campo por campo** las dos
   naves como estaban (foto de masas, centro de masa, inercia y cantidades).

Y una afirmación de selección, que la conservación sola no distingue: con dos
tanques en el destino, el código elige el de **menor `GridY` con hueco**
(`DockedTransfer.cs:106-110`); se monta el de menor `GridY` con 1 t de hueco y el
siguiente con 4.5 t, y se exige `movido == 1.0`.

**Tolerancia derivada.** 1e-12 relativa. Una resta y una suma sobre magnitudes de
orden 10 t; el error es cero en la práctica (los valores son los mismos doubles),
y 1e-12 es la resenada de `PropertyTransferTests.cs:79-84` para la misma magnitud.

**Qué debe imprimir.** `Total: 1`, `Con error: 0`; en rojo, cuál de las cinco
afirmaciones falló con los valores antes y después.

**Decisión del propietario.** No.

---

### C-12 · Inercia: las dos copias, contra la tabla del catálogo

**Qué mide.** Que las dos implementaciones del momento de inercia de una placa
—`Vessel.RecalculateMassProperties` (`Vessel.cs:612-615`) y
`FlightSimulator.PartInertia` (`FlightSimulator.cs:1236-1249`)— dan el mismo
número, y que ese número es el de la tabla. Es R07 (P0) y R41.

**Sobre qué fixture.** Nave `engine_hawk` (2×2, 3.5 t) + `tank_2x4` (2×4, 2.0 t
secas + 18.0 t lleno) + `decoupler_2x1` (2×1, 0.4 t) + `probe_core` (1×1, 3.0 t),
con `SeparateStage`. La etapa descartada se convierte en escombros
(`FlightSimulator.cs:1589-1606`) y cada escombro expone su `Part` y su `Body`
(`Debris.cs:20-24`). El separador pertenece a la etapa de abajo, porque
`RecalculateStages` lo agrega y **después** cierra la etapa (`Vessel.cs:645-655`):
los escombros esperados son `engine_hawk`, `tank_2x4` y `decoupler_2x1`, y el
`probe_core` queda en la nave. La prueba afirma ese conjunto de `Id` como parte de
la regla; si el reparto de etapas cambia, el rojo lo dice.

**Oráculo independiente.** La tabla congelada, con `I = m·(w² + h²)/12` y el piso
de 1e-6:

| pieza | w×h | masa (t) | I esperada (t·m²) |
| --- | --- | --- | --- |
| `engine_hawk` | 2×2 | 3.5 | 2.33333 |
| `tank_2x4` lleno | 2×4 | 20.0 | 33.33333 |
| `decoupler_2x1` | 2×1 | 0.4 | 0.16667 |
| `probe_core` | 1×1 | 3.0 | 0.50000 |

Tres lados: tabla ↔ una nave de una sola pieza (`vessel.Inertia`, con el centro de
masa en la pieza, así que el término de ejes paralelos es cero) ↔ el escombro
(`sim.Debris[i].Body.Inertia`).

**Tolerancia derivada.** **1e-14** relativa, no 1e-15. Cuenta: la expresión
`m·(w² + h²)/12` tiene cinco redondeos (`w²`, `h²`, la suma, `·m`, `/12`) y cada
copia puede redondear distinto, así que la diferencia admisible es
`2 · 5 · 1.1e-16 = 1.1e-15`; 1e-15 **no deja margen** y sería un test de una sola
ulpa. 1e-14 deja 9× y sigue estando trece órdenes por debajo de la diferencia que
produce una constante cambiada (12 → 10 da 20 %). En la práctica, con las dos
expresiones escritas igual, la diferencia esperada es **0**.

**Qué debe imprimir.** `Total: 1`, `Con error: 0`; en rojo, pieza, `w`, `h`, masa,
inercia por cada ruta y por la tabla.

**Decisión del propietario.** No. El piso de 1e-6 es una elección de
representación declarada (`Vessel.cs:618-625`), no una magnitud física.

---

### C-13 · Acoplamiento como tabla de bordes

**Qué mide.** Los tres umbrales de `DockingRules` con el valor justo por debajo y
por encima, y que el motivo del rechazo sea el que corresponde al umbral que falló.

**Sobre qué fixture.** Dos naves de una sola pieza `docking_port_1x1` (1×1, 0.2 t,
`PartCatalog.cs:648-659`), cada una con su `RigidBody2D` construido con
`LocalCenterOfMass = vessel.CenterOfMass`, que es lo que hace el propio simulador
(`FlightSimulator.cs:140-146`). Con una sola pieza el puerto queda **exactamente en
la posición del cuerpo** (`DockingRules.cs:151`), así que la distancia entre puertos
es la distancia entre cuerpos y el ángulo no la contamina. Sin esa asignación el
centro de masa queda en el origen local y el puerto se desplaza con la rotación: es
el error que hay que no cometer al montar el fixture.

`text
distancia 1.99 / 2.01 m     contra MaxDistance = 2.0      (DockingRules.cs:49)
v_rel     1.99 / 2.01 m/s   contra MaxRelativeSpeed = 2.0  (:52)
ángulo    9.9° / 10.1°      contra MaxAngleError = 10°     (:55)
`

El ángulo se monta con `Angle₁ = 0` y `Angle₂ = π + θ`, porque la comparación es
`|angle₁ − (angle₂ + π)|` (`:87`).

**Oráculo independiente.** Los tres literales de la especificación, **no** los de
la clase: la prueba escribe `2.0 m`, `2.0 m/s` y `10°` y los compara con
`DockingRules.CanDock` en los seis puntos. El margen de ±1 % en los valores de
prueba (1.99/2.01, 9.9/10.1) es el de `PropertyLimitsTests.cs:57-60`: separa el
borde lo suficiente para que el redondeo decimal no decida el resultado.

**Tolerancia derivada.** No hay tolerancia numérica que derivar en la comparación:
el corte es `<=` y los valores de prueba están al 0.5 % del umbral, que es 4.5e13
veces el `u` de los doubles implicados. Lo que sí se deriva es el margen: ±1 %
(0.5 % en cada lado) es el mínimo que sobrevive a la aritmética de `Vec2d` (una
resta y una raíz sobre valores ~2 m dan error ≤ 1e-16 m) y el máximo que no deja
el borde sin probar en los dos sentidos.

**Lo que está bloqueado.** Los tres números **tienen fila de calibración con
motivo** —2 m, 2 m/s y 10°, justificados con el choque entre naves y con «dos
celdas adyacentes con margen» (`PROCEDENCIA.md:133`)— y **divergencia declarada**; lo que falta es **la prueba que las afirme**. La
campaña, escrita así, congela un contrato de producto. Ver §2 y §3.4.

**Qué debe imprimir.** `Total: 1`, `Con error: 0`; en rojo, cuál de los seis puntos
dio el resultado contrario y el motivo devuelto.

**Decisión del propietario.** **Sí.** Es la clase N-06: hace falta fila de
especificación o contrato de producto declarado.

**Calibración `D-13` (02/12/2026).** El propietario ordenó calibrar los tres
umbrales con pruebas independientes antes de la tabla de bordes. La medición está
en `tests/Ors.Core.Tests/DockingThresholdCalibrationTests.cs` (una prueba por
umbral) y se detalla en `analisis/PRUEBAS-DIENTES-D13.md`. Los tres valores
publicados caen dentro de la banda que permite un oráculo que no es el umbral:

| umbral | oráculo | banda | publicado | veredicto |
| --- | --- | --- | --- | --- |
| distancia | rejilla de 1 m y contacto entre cajas (`VesselCollision.cs:130-146`) | 1,0 a 2,0 m | 2,0 m | calibrado, en el techo exacto |
| velocidad relativa | un paso de `MaxPhysicsStep` con el motor más débil sobre la nave más liviana, y la tolerancia de impacto más frágil | 1,729412 a 2,5 m/s | 2,0 m/s | calibrado |
| ángulo | `asin(semiancho / distancia máxima)` = `asin(0,5/2,0)` | 0,358099° a 14,477512° | 10,0° | calibrado |

La tabla de seis puntos de esta tarjeta sigue pendiente como tarjeta: las pruebas
de calibración usan esos mismos puntos (`1,99`/`2,01` m, `1,99`/`2,01` m/s,
`9,9`/`10,1`°) como control de comportamiento, no como tabla de bordes
publicada.

---

### C-14 · Rieles y física desde el mismo estado

**Qué mide.** Que la energía que conserva la propagación analítica y la que
conserva el integrador, partiendo del mismo estado y a igual `T`, coinciden con el
mismo número externo, cada una dentro de su propia cota.

**Sobre qué fixture.** Estado de `OrbitalPropertyTests.FromElements` alrededor de
la Luna, `rp = 1.2·R = 103 800 m`, `e = 0.4` (`a = 173 000 m`, `T = 4386.2 s`).
Dos simuladores gemelos con el mismo estado inicial.

**Oráculo independiente.** La energía de los **elementos**, que no depende de
ningún estado:

`text
eps_elementos = −mu / (2a)  =  −1.06248e10 / 346 000  =  −30 707.5 J/kg
`

- Ruta de física: `AdvancePhysics(T)` en tramos de 0.5 s (así el tope de paso
  decide el dt real, `FlightSimulator.cs:533`). Cota: §0.2 con `T = 4386 s`,
  `dt = 0.05`, `rp = 103 800` → `5·4386·0.05·0.9724 = 1 066 J/kg` (3.5 % de
  `|eps|`).
- Ruta de rieles: `Warp.SetIndex(Warp.MaxIndex)` —13, que con `MaxPhysicsIndex = 3`
  da `SpeedAt(13) = RailsSpeed(10) = 5·100³ = 5e6` (`TimeWarpController.cs:101-110`,
  `:138-146`)— y `Advance(T/5e6)`. El estado debe ser `Mode == FlightMode.OnRails`
  con `RailsOrbit != null` y `Time == T` exacto. Cota: **1e-12 relativa** (álgebra
  de senos y cosenos, §0.3), o sea 3.07e-8 J/kg.

El par de cotas es lo que hace fuerte la campaña: la física sólo puede sostener
3.5 %, los rieles 1e-12. Si los rieles cayeran a física, la energía seguiría
siendo plausible y la que lo delata es `Mode`.

Segunda mitad, la que distingue "rieles" de "física lenta": pedir **10 períodos**
en rieles y verificar que se llega con una sola llamada a `Advance` y no con las
877 240 iteraciones que costaría integrarlos (`10·T/dt` a `dt = 0.05`); el tiempo
simulado debe ser exactamente `10·T` y la energía debe seguir en 1e-12.

**Tolerancia derivada.** Las dos de arriba, cada una con su origen; no hay una
tercera. El contraste entre ellas (14 órdenes) es la evidencia de que la ruta de
rieles no está integrando.

**Qué debe imprimir.** `Total: 1`, `Con error: 0`; en rojo, ruta (`física` o
`rieles`), `T`, energía medida, la de los elementos y la cota aplicada.

**Decisión del propietario.** No.

---

### C-15 · Identidad trigonométrica y reducción de ángulo hasta `1e9` rad

**Qué mide.** Cuatro afirmaciones sobre la normalización angular, que es la que
fija la orientación de la nave y el rumbo del HUD:

1. `NormalizeAngle(x) ∈ (−π, π]` exacto, y `PositiveAngle(x) ∈ [0, Tau)` —rango
   superior **abierto**—. El ítem 656 cerró el borde que esta tarjeta publicaba
   abierto: hoy `MathUtil.PositiveAngle` hace `wrapped >= Tau ? 0.0: wrapped`, así
   que **nunca devuelve `Tau`**; un negativo menor que media ulpa de `Tau` vuelve a
   `0`. Medido el 01/12/2026 sobre `ors-c19-b4`: `PositiveAngle(-1e-20) =
   PositiveAngle(-1e-16) = PositiveAngle(-4.4e-16) = 0`, y el primer negativo que
   sobrevive a la suma devuelve `Tau − 2 ulp` (`6.283185307178586 < Tau`).
2. `sin²(r) + cos²(r) = 1` con `r` el valor devuelto.
3. `|sin(r) − sin(x)| ≤ 1e-7` y `|cos(r) − cos(x)| ≤ 1e-7`: el valor reducido es el
   mismo ángulo, no uno que se le parezca.
4. `AngleDifference(a, b) = −AngleDifference(b, a)` exacto, salvo en el corte
   `a − b = ±π`.

Es R01 (`pre19-matriz.csv:2`).

**Sobre qué fixture.** No hay cuerpo ni nave: la campaña es sobre `MathUtil`
(`Numerics/MathUtil.cs:24-55`). Muestra declarada:

- los bordes `0`, `±π`, `±Tau`, `±Tau/2` y `±(π − 1 ulp)`, más `-1e-20`, `-1e-16` y
  `-4.4e-16`, que son los que fuerzan el `+ Tau` de `PositiveAngle` a redondear al
  propio `Tau`;
- las nueve magnitudes `±10^k`, `k = −12…−4`, y `±1e9` exactos;
- 1 000 valores de `x_{n+1} = (1664525·x_n + 1013904223) mod 2^32`,
  `x_0 = 0x0C190015`, llevados a `[−1e9, 1e9]`. La semilla es fija, así que la
  muestra es la misma en cada corrida y en cada máquina.

**Oráculo independiente.** `System.Math.Sin` y `System.Math.Cos` del ángulo
**original**: la reducción de argumento de la biblioteca de C es independiente de
`angle %= Tau` y no pasa por `MathUtil`. Para las afirmaciones 1 y 4 el oráculo son
los dos literales del rango y la definición misma (`MathUtil.cs:26`, `:47-48`,
`:55`), no el resultado del código.

**Tolerancia derivada.**

- Afirmación 1: **0 exacto**, con el borde de `PositiveAngle` ya cerrado por el ítem
  656. El comentario del código promete `[0, 2π)` (`MathUtil.cs:44`) y hoy lo
  cumple: `PositiveAngle(-1e-16)` devuelve `0`, no `Tau` (ver la corrección en
  «Qué mide», arriba). La campaña exige `[0, Tau)` estricto, que es el valor real;
  `MathTests` prueba el borde simétrico (`PositiveAngle(Tau) = 0`,
  `MathTests.cs:71`) y no este.
- Afirmación 2: **4e-15**. Cuenta: `sin` y `cos` aportan un ulp cada una (2.2e-16);
  cada cuadrado arrastra ese ulp más su propio redondeo (3.3e-16 cada uno) y la
  suma uno más (1.1e-16) → 7.7e-16. 4e-15 deja 5.2×. Con 1e-16 sería un test de una
  sola ulpa.
- Afirmación 3: **1e-7**. El error no es de redondeo, es de modelo: `Tau` es
  `2·Math.PI` (`MathUtil.cs:8`) y ese `double` difiere del `2π` exacto en
  `2δ = 2.4493e-16`. La reducción `x % Tau` es exacta, así que el error del ángulo
  es el de haber restado `Tau` donde había que restar `2π`:

  `text
  |Δθ| ≤ k · 2.4493e-16        k = floor(|x|/Tau) ≤ 159 154 943 en |x| = 1e9
       = 3.90e-8 rad
  `

  y `sin` es 1-Lipschitz, de modo que el error del seno no supera `3.90e-8` más un
  ulp. `1e-7` deja 2.6×. **Acá no se puede dejar un orden de margen como pide
  §0.4**: el error crece con `|x|` y no es de redondeo, así que cualquier tolerancia
  mantiene la misma relación con la cota. Se compensa con el discriminador, que es
  enorme: un `Tau` de `6.28` en vez de `6.28318…` acumula `k·3.185e-3 = 5.07e5` rad
  y devuelve un seno sin relación con la referencia, siete órdenes por encima.
  Evaluada con los mismos `double`, la cuenta da 3.266e-8 en `x = 1e9`: por debajo
  de la cota.
- Afirmación 4: **0 exacto**. `to − from` y `from − to` son negaciones exactas
  (IEEE), `x % Tau` es impar y el plegado de `:32-39` conserva la imparidad. La
  excepción está declarada, no tolerada: `NormalizeAngle(−π) = π` (`:36-39`)
  devuelve `+π`, así que la muestra excluye `a − b = ±π` y el mensaje lo dice.

**Qué debe imprimir.** `Total: 1`, `Con error: 0`. En rojo: `x`, el valor devuelto,
el del oráculo, la cota aplicada y cuál de las cuatro afirmaciones falló.

**Decisión del propietario.** No. El rango está declarado en el propio código
(`MathUtil.cs:23`, `:44`) y no hay decisión de producto en juego: la prueba fija lo
que el código ya promete.

---

### C-16 · Cruce de esfera de influencia a warp máximo

**Qué mide.** Que un salto en rieles a la velocidad máxima no saltee el cruce de
una esfera de influencia, en las dos direcciones:

- **Salida.** La nave sale de la esfera de un hijo: el cuerpo central cambia y el
  estado absoluto —posición y velocidad en el marco del padre— no salta.
- **Entrada.** La nave atraviesa la esfera de un hijo y termina fuera: el salto no
  puede terminar sin que el cuerpo central haya cambiado.

Es R16 (`pre19-matriz.csv:17`).

**Por qué las catorce no lo cubren.** `RailsSafetyTests` mide los cortes de
atmósfera, terreno y radio de timewarp en rieles (`RailsSafetyTests.cs:36-195`) y
`SphereOfInfluenceTests` mide el cruce **en física**, paso a paso
(`SphereOfInfluenceTests.cs:58-64`, `:108-113`). Hasta el ítem 663 el código consultaba
la esfera una sola vez, en el extremo del salto (`FlightSimulator.cs:1437`), y la
rejilla de 64 muestras que busca cortes no la miraba (`:1310-1334`; `IsBlockedAt`
probaba superficie, atmósfera y radio de timewarp). Un salto de warp máximo avanza
`5e6` segundos simulados por segundo real (`TimeWarpController.cs:89-96`, `:101-110`,
`:138-146`), así que entra y sale de la esfera de cualquier luna dentro de un solo
salto. **Corregido en el ítem 663:** la esfera es el cuarto corte de la rejilla
(`FlightSimulator.cs:1375`) y el corte cambia el cuerpo central en el acto (`:1483`).

**Sobre qué fixture.** Sistema de tres cuerpos armado con el mismo constructor que
usa la suite (`SolarSystem.Add` + `Seal`, el patrón de `RailsSafetyTests.cs:161-163`),
con los números elegidos para que el cruce quepa en un salto:

| cuerpo | R (m) | g (m/s²) | mu = g·R² (m³/s²) | padre | a (m) | SOI (m) |
| --- | --- | --- | --- | --- | --- | --- |
| Estrella | 1e7 | 100 | 1e16 | — | — | ∞ (raíz) |
| Planeta | 1e6 | 10 | 1e13 | Estrella | 1e10 | 6.30957e8 |
| Luna | 1e5 | 5 | 5e10 | Planeta | 2e8 | 2.40225e7 |

`SOI = a·(m/M)^0.4·multiplicador` (`SolarSystem.cs:111-116`,
`KeplerSolver.cs:58-59`): la Luna da `2e8·(5e-3)^0.4 = 2.40225e7` y el planeta
`1e10·(1e-3)^0.4 = 6.3096e8`. Nave `TestVessels.SingleStage`, mando en cero. La
Luna tarda `5.62e6 s` en dar una vuelta y se desplaza a `223.6 m/s`: en los
`12 500 s` del salto se corre `2.80e6 m`, el 11,6 % de su esfera, y eso entra en
la cuenta de abajo.

**Corrección del ítem 663.** Esta fila publicaba `mu = 5e11` y `SOI = 6.03410e7`.
Con los literales de entrada de la misma fila —`R = 1e5 m`, `g = 5 m/s²`— la
fórmula del propio código da `mu = g·R² = 5·(1e5)² = 5e10` y
`SOI = 2e8·(5e10/1e13)^0.4 = 2.40225e7 m`; los números viejos correspondían a
`g = 50 m/s²`. La campaña conserva los literales de entrada y deriva el oráculo:
la forma de la cuerda, `t_entrada` y la cota de rejilla no cambian.

**Oráculo independiente.** Dos, y ninguno lee el resultado del simulador:

`text
cuerda     = 2·sqrt(SOI² − b²)                  b = parámetro de impacto
t_entrada  = (x₀·cos α − sqrt(SOI² − b²)) / v   con sin α = b/x₀
P_abs      = cuerpo.SolarSystemPosition(t) + p_rel
V_abs      = cuerpo.SolarSystemVelocity(t) + v_rel
`

La geometría es de recta porque la deflexión de la cónica vale
`mu/(v²·b) = 1e13/(3e4²·1.38e7) = 8.1e-4` rad, o sea menos de 2 s sobre los
`1 825.9 s` del cruce. Los números de la mitad de entrada: `x₀ = 1.5·SOI =
3.60337e7 m`, `b = 0.5·SOI = 1.20112e7 m`, `v = 30 000 m/s` → `sin α = 1/3`,
`t_entrada = 439.0 s`, `t_salida = 1 825.9 s`, `cuerda = 4.16083e7 m`. El valor
de `b` del denominador de la deflexión es el parámetro de impacto contra el
**Planeta**, `1.38e7 m`, no contra la Luna.

**Tolerancia derivada.**

- **Salida: continuidad del estado absoluto, 1e-12 relativa.** La resta de marcos es
  álgebra de tres términos; con `|P_abs| ≈ 1e10 m` el redondeo de cada suma es
  `u·|P| = 1.1e-6 m` y sobre `|p_rel| ≈ 2.4e8 m` eso es `4.6e-15`; 1e-12 deja 217×. La
  velocidad tiene magnitudes de `1e3 m/s` y la misma cuenta da `1.7e-16`.
- **Entrada: el salto no se saltea.** La afirmación fuerte es booleana:
  `SphereOfInfluenceChanged` tiene que ser `true` y `CurrentBody` tiene que ser la
  Luna. La secuencia vuelve a fijar `Warp.SetIndex(MaxIndex)` antes de cada llamada y
  corta cuando el cuerpo cambia; el tope de 100 llamadas existe para que un rojo no
  cuelgue la suite, no como margen de búsqueda: un cruce detectado en el salto que lo
  contiene termina en la primera. Si además se exige el instante, la cota es **un paso
  de rejilla**: `Δ = simulado/64 = 12 500/64 = 195.3 s`
  (`FlightSimulator.cs:1317-1318`), que es la resolución con la que el corte puede
  ver un borde antes de bisectar. El error del oráculo dentro de esa cota es `≤ 2 s`
  por la deflexión y `≤ 54 s` por el desplazamiento de la Luna.
- **Sin corte por otra cosa.** El salto de la mitad de entrada recorre `3.75e8 m`
  y termina a `1.42e8 m` del planeta, con la recta pasando a `1.38e7 m` del centro:
  fuera del terreno (`R = 1e6`), del radio de timewarp (`R + 25 000`,
  `CelestialBody.cs:183-192`) y de una atmósfera que el fixture no declara, y dentro
  de la esfera del planeta (`6.31e8`). La campaña afirma esas tres cosas **antes** de
  medir, para que un fixture mal montado no se lea como un cruce. La dirección del
  salto es `-X` justamente para que termine cerca del planeta: en `+X` el extremo
  queda a `5.41e8 m` del centro, al borde de su esfera.

**Qué debe imprimir.** `Total: 4`, `Con error: 0`; en rojo, la mitad (`salida` o
`entrada`), el cuerpo esperado, el observado, el instante del cambio y la cota.

**Decisión del propietario.** No. La regla estaba declarada en el código
(`FlightSimulator.cs:1457-1463`) y el salto no la cumplía. Medido en el ítem 663: la
mitad de salida dio verde y la de entrada **rojo** —el salto pasaba de `Planeta` a
`Estrella` sin pasar por la Luna—, y el defecto se reparó en la misma unidad: la
esfera es el cuarto corte de la rejilla (`FlightSimulator.cs:1375`) y el corte cambia
el cuerpo central en el acto (`:1483`). Las dos mitades dan verde y el defecto queda
como regresión. El rojo de antes, el verde de después y la mutación están en
`C16-HALLAZGO.md`.

---

### C-17 · La foto de reversión, byte a byte

**Qué mide.** Que revertir al lanzamiento devuelve exactamente el vuelo que se
fotografió, y que la foto sobrevive a la reversión:

1. `ToJson(Capture(restaurado))` es **idéntico** al texto de la foto.
2. La foto se puede volver a usar: tras volar de nuevo, la segunda reversión da otra
   vez el mismo texto.
3. `CanRevertToLaunch` sigue siendo `true` después de revertir.

Es R22 (`pre19-matriz.csv:23`).

**Por qué las catorce no lo cubren.** `RevertTests` compara el tiempo a 6 decimales,
la posición a 3 y el combustible a 6 (`RevertTests.cs:129-132`), y no revierte dos
veces. `SaveAllPartsTests.GuardarCargarYGuardarOtraVez_ProduceLaMismaPartida`
compara campo por campo sobre el objeto ya deserializado (`:217-225`): dos textos
distintos que deserializan igual pasan esa prueba y fallan esta.

**Sobre qué fixture.** `TestVessels.TwoStage` a `R + 1 000 000` sobre la Tierra,
como `RevertTests.InFlight` (`:24-34`), con el estado enriquecido antes de la foto:

- 5 s de empuje a tope —`SetEngines(true)` y `Throttle = 1.0`, como
  `RevertTests.cs:111-121`— para que el combustible quede a medias y las etapas
  repartidas;
- `RestoreState(t, p, v, 0.375, FlightMode.Physics, 2)` (`FlightSimulator.cs:1565-1583`)
  para fijar un ángulo y un índice de warp distintos de cero;
- una pieza con `Temperature` e `Integrity` distintas del valor de fábrica.

**Oráculo independiente.** El texto de la foto, tomado **antes** de `BeginFlight`:
`string foto = ToJson(Capture(sim))`. Es una copia del estado que no comparte memoria
con el simulador, así que comparar contra ella no es comparar el simulador consigo
mismo.

**Tolerancia derivada.** **0 exacto**, y se argumenta por qué es alcanzable:

- `Options` es fijo y no ignora campos (`SaveGame.cs:519-523`), y `Capture` no
  escribe ningún reloj: versión, tiempo, cuerpo, posición, velocidad, ángulo, modo,
  warp, mundo, nave, tripulación, anillo y tutoriales (`:666-735`).
- `System.Text.Json` escribe cada `double` con la representación más corta que lo
  recupera, así que `Parse(Format(d))` devuelve `d` bit a bit y el texto de un mismo
  valor es siempre el mismo.
- El orden de las propiedades es el de declaración, y el mapa de recursos se arma
  recorriendo `Enum.GetValues<ResourceId>` (`:551`), no el diccionario leído.
- La igualdad es de cadenas, no de números: no hay cota de redondeo que dar. Un rojo
  es pérdida de datos o una diferencia de formato, no una tolerancia corta.

**Qué debe imprimir.** `Total: 1`, `Con error: 0`; en rojo, cuál de las tres
afirmaciones falló y la primera línea que difiere, con su número.

**Decisión del propietario.** No. La foto es un detalle de implementación
(`RevertStack.cs:49`, `:76`) y la prueba no fija su formato: fija que el formato sea
idempotente.

---

### C-18 · Los veinte valores por defecto de `ToDefinition`

**Qué mide.** Que la copia de valores por defecto que `PartLibraryFile.ToDefinition`
mantiene (`Parts/PartLibraryFile.cs:341-367`) coincide campo por campo con los de
`PartDefinition` (`:45-139`), y que un archivo que omite un campo recibe el valor de
fábrica del tipo. Hoy son **veinte** `??` más el `DisplayName` vacío; la fila R42
dice diecinueve y cita `:305-331`, que es la ubicación anterior en el mismo archivo.

Es R42 (`pre19-matriz.csv:43`).

**Por qué las catorce no lo cubren.**
`PartLibraryTests.IdaYVuelta_ConservaTodosLosCampos` escribe **todos** los campos
antes de releerlos (`:13-70`) y `CatalogoPorDefecto_SobreviveLaIdaYVuelta` hace lo
mismo con el catálogo (`:72-94`): `ToFile` escribe los 22 campos siempre
(`PartLibraryFile.cs:315-339`), así que ningún `??` de `ToDefinition` se ejercita.
Un default que se separe del de `PartDefinition` no lo ve ninguna prueba.

**Sobre qué fixture.** Tres grupos de archivos de texto y el catálogo:

1. la pieza mínima, `{ "Version": 1, "Parts": [ { "Id": "p" } ] }`;
2. veinte archivos iguales al anterior con **un** campo ausente y el resto en un
   valor distinto del de fábrica (uno por fila de la tabla). El juego de valores no
   nulos respeta la validación de `:177`: un `Thrust` sin `Isp` se rechaza, así que
   `Thrust` e `Isp` van juntos y, cuando el ausente es `Isp`, `Thrust` queda en `0`;
3. `PartLibraryLoader.FromLibrary(PartCatalog.Default)`.

**Oráculo independiente.** `new PartDefinition { Id = "p", DisplayName = "p" }`: los
valores por defecto del propio tipo, que es el otro dueño del número. La igualdad de
`record` cubre los 22 campos de una vez (`PartDefinition.cs:32`) y la tabla congelada
de abajo permite que el rojo nombre el campo.

| campo | `PartDefinition` | `ToDefinition` | valor |
| --- | --- | --- | --- |
| `Category` | `:45` | `:347` | `Structural` |
| `Width` | `:48` | `:348` | `1.0` |
| `Height` | `:51` | `:349` | `1.0` |
| `DryMass` | `:54` | `:350` | `0` |
| `FuelCapacity` | `:63-67` | `:351` | `0` |
| `Thrust` | `:80` | `:352` | `0` |
| `Isp` | `:83` | `:353` | `0` |
| `HasGimbal` | `:106` | `:354` | `false` |
| `GimbalRange` | `:109` | `:355` | `4.0·π/180.0` |
| `HeatTolerance` | `:112` | `:356` | `400.0` |
| `IsDecoupler` | `:115` | `:357` | `false` |
| `SeparationImpulse` | `:118` | `:358` | `2.0` |
| `CrashTolerance` | `:121` | `:359` | `12.0` |
| `PowerStorage` | `:124` | `:360` | `0` |
| `PowerGeneration` | `:130` | `:361` | `0` |
| `PowerConsumption` | `:133` | `:362` | `0` |
| `CrewCapacity` | `:136` | `:363` | `0` |
| `ParachuteArea` | `:139` | `:364` | `0` |
| `SolidFuel` | `:93` | `:365` | `false` |
| `BurnSeconds` | `:103` | `:366` | `0` |

**Tolerancia derivada.** **0 exacto**. Cuenta: ninguna de las dos copias hace
aritmética, salvo `GimbalRange = 4.0·π/180.0`, que es la misma expresión con los
mismos tres operandos `double` en los dos archivos, así que redondea igual bit a bit;
el resto son literales. No hay cota de redondeo que dar porque no hay redondeo que
pueda diferir; el contraste es que un solo literal cambiado en un solo lado rompe la
igualdad del `record`.

**Qué debe imprimir.** `Total: 1`, `Con error: 0`; en rojo, la fila de la tabla cuyo
valor no coincide, con los dos números.

**Decisión del propietario.** No. Que haya un solo dueño del default sería un
refactor; la campaña sólo mide que hoy los dos dueños digan lo mismo.

---

### C-19 · Aceleración temporal por escalón, continuidad de modo y subsistemas

**Campaña de tarea, sin riesgo de matriz.** `pre19-matriz.csv` no tiene fila para la
tarea `C19-C` —sus filas de C19 son riesgos, de `R01` a `N-07`—, así que esta
tarjeta **no cubre ningún riesgo** y no aparece en §4. Se numera por el ítem que la
pidió, igual que el 668 hizo con C-10 y C-11.

**Qué mide.** Las tres mitades que `C-14` deja abiertas, con siete reglas y un
`[Fact]` por regla:

1. **Los cuatro escalones de física** (1×, 2×, 3×, 5×) suman **el mismo tiempo
   simulado** —un período— y dejan **el mismo estado**; ese estado respeta la
   energía de los elementos con la cota de §0.2 y el anillo radial `[rp, ra]` que
   esa energía define. Es la mitad que `C-14` no cubre: `C-14` sólo usa
   `MaxIndex`. Cierra con la identidad entre escalones, que es lo que de verdad
   mide «comparar aceleración temporal»: el subpaso se corta por tiempo simulado
   (`FlightSimulator.cs:530-534`), así que a igual `t` el estado no puede depender
   de la velocidad pedida.
2. **Los diez escalones de rieles** (5× … 5 000 000×) llegan a `T/3` y a `T` con el
   estado de la ley de Kepler escrita en la prueba, y coinciden entre sí. `T/3` es
   fase no trivial; `T` es el cierre del período.
3. **Física→rieles**: tras `T/4` de física, el primer salto de rieles (5×, `2e-6` s
   reales = `1e-5` s simulados) cae en la cónica **del estado del borde**, no en
   una vieja, y la energía no cambia.
4. **Rieles→física**: tras `T/4` de rieles a warp máximo, el primer paso de física
   es exactamente el de Euler semiimplícito desde el estado congelado:
   `v' = v + g·dt`, `p' = p + v·dt + g·dt²`.
5. **Combustible**: los cuatro escalones gastan `F/ISP·t` —`120/240 = 0,5 t/s`,
   10 s → **5 t**— y bajo rieles no gastan nada.
6. **Calor en el vacío**: los cuatro escalones cumplen
   `T' = T − (10 + 0,01·T)·dt` compuesta paso a paso —300 °C durante 10 s →
   **176,2592 °C**— y bajo rieles no cambian.
7. **Rampa del anillo**: los cuatro escalones dejan media rampa en la mitad del
   objetivo —`√(9,8/2)/2 = 1,106797 rad/s` a 1 s— y bajo rieles el anillo no gira.

**Sobre qué fixture.** `DefaultSolarSystem.Create` y la Luna
(`DefaultSolarSystem.cs:237`: `R = 86 500`, `g = 1,42`, sin atmósfera). Estado de
`OrbitalPropertyTests.FromElements(mu, rp = 1,2·R = 103 800 m, e = 0,4,
Random(0x0C190001))` (`CampaignC19Tests.cs:669-670`): la misma cónica que `C-14`
con **otra semilla**, así que `a = 173 000 m`, `mu = 1,42·86 500² = 1,06248e10` y
`T = 4386,203 s`. Nave `TestVessels.SingleStage`, mando en cero, salvo las dos
reglas que necesitan otra cosa: el consumo pone `Throttle = 1.0` y el anillo agrega
`battery_1x1` y `gravity_ring_4x2` (`PartCatalog.cs:592-604`, `:336-347`).

Dos guardas sostienen el fixture y son parte de la regla:

- `AfirmarFixture` (`CampaignC19Tests.cs:687-697`) contrasta `Radius`,
  `SurfaceGravity`, la ausencia de atmósfera y `mu` contra `CelestialBody.Mass` a
  1e-15: si el catálogo cambia, el rojo dice «fixture» y no «física».
- `AfirmarEscalera` (`:705-726`) contrasta los **catorce** escalones con los
  literales del árbol —`MaxPhysicsIndex = 3`, `MaxIndex = 13`, física `1, 2, 3, 5`,
  rieles `5, 25, 100, …, 5e6`— para que «todas las velocidades» no mida otro
  conjunto (`TimeWarpController.cs:16`, `:98-110`).

**Oráculo independiente.** La ley con sus constantes, escrita en la prueba
(`CampaignC19Tests.cs:734-800`, `:803-804`); no se llama a `ConicOrbit.StateAt`,
`KeplerSolver`, `ArtificialGravity.SpinRate`, `ThermalModel.CoolInVacuum` ni a
`Vessel.MassFlow`:

`text
a   = 1 / (2/r − v²/mu)                       vis-viva despejada
e⃗   = ((v² − mu/r)·r⃗ − (r⃗·v⃗)·v⃗) / mu          vector excentricidad (la ley, no el código)
Q̂   = P̂ girado +90° con signo(h)              eje transversal en el sentido del giro
E0  = 2·atan2(√(1−e)·sin(ν0/2), √(1+e)·cos(ν0/2))
M   = (E0 − e·sin E0) + n·(t − t0),  n = √(mu/a³)   ecuación de Kepler, Newton en la prueba
r   = a·(1 − e·cos E),   v⃗ = √(mu·a)/r·(−sinE·P̂ + √(1−e²)·cosE·Q̂)
eps = v²/2 − mu/r                             energía (cota de §0.2 para el integrador)
omega(t) = omega_objetivo·t/2 s               rampa (SpinUpSeconds = 2, ArtificialGravity.cs:44)
T(t+dt)  = T − (10 + 0,01·T)·dt               disipación 10 + 1 % por segundo (ThermalModel.cs:445-446)
mdot     = F/ISP                              120 tf / 240 s = 0,5 t/s (PartCatalog.cs:202-203)
`

**Tolerancia derivada.** Seis clases de cota para los siete casos, cada una con su
cuenta:

- **Energía en física: `5·T·dt·mu²/rp⁴` = 1066,3 J/kg** (§0.2 con `T = 4386,203`,
  `dt = 0,05`, `rp = 103 800`), o sea **3,47 %** de `|eps| = 30707,5 J/kg`. Es la
  misma cota de C-01, C-02 y C-14. El anillo radial se ensancha con esa misma
  holgura —`[rp·(1−0,0347), ra·(1+0,0347)]`— porque `eps = −mu/2a`: con
  `|Δeps| ≤ B` resulta `a' = a·(1 ± δ)` y toda la órbita cae dentro.
- **Tiempo en física: 1e-9 relativo.** `N = T/dt = 87 724` sumas con
  `u = 1,1e-16` dan `N·u·T = 4,23e-8 s`, o sea **9,65e-12** relativo; 1e-9 deja
  100×.
- **Estado entre escalones: 1e-12 relativo.** La secuencia de pasos es la misma
  salvo el último resto, que difiere en ≤ 1 ulpa de `period/speed·speed`. Medido:
  la diferencia de posición y de velocidad es **0** exacto entre los cuatro
  escalones, y con la tolerancia bajada a `1e-16` la prueba sigue verde.
- **Rieles contra la ley: `a·dE` = 173 000·1e-7 = 1,73e-2 m** de posición y
  `√(mu·a)/rp·dE = 4,2873e7/103 800·1e-7 = 4,13e-5 m/s` de velocidad, con
  `dE ≤ KeplerSolver.Tolerance = 1e-7` (`KeplerSolver.cs:12`). Medido a `T/3`:
  1,188e-9 m de posición, 1,5e7× de margen. **El informe de la unidad publica
  `1,3e-6 m/s` para la cota de velocidad** (`C19-C-RESULTADOS.md:101`); la cuenta
  de su propia fórmula da 4,13e-5, y ésa es la que aplica el código
  (`CampaignC19Tests.cs:277`, `:402`). Se publica la que el árbol ejecuta.
- **Rieles→física: 1e-9 m y 1e-12 m/s**, contra los pisos de redondeo
  `u·|p| = 1,1e-16·2,4e5 = 2,6e-11 m` (38×) y
  `u·|v| ≤ 1,1e-16·3,8e2 = 4,2e-14 m/s` (24×): el primer paso integrado tiene que
  ser el mismo `double`, no uno parecido.
- **Subsistemas: 1e-9 relativo.** Entre 200 y 20 000 operaciones de redondeo sobre
  magnitudes de `1e1` a `1e2`; el valor esperado se **compone** paso a paso, no se
  lee de la clase que se mide.

No hay tolerancia de posición contra la cónica para la **ruta de física**, y es
deliberado: el error de fase del integrador no lo acota §0.2. Medido: la órbita del
borde (`T/4`) se aparta **34 m** de la inicial —rojo de la fila 3 de
`PRUEBAS-DIENTES-C19C.md`—, o sea una deriva que una cota de energía no contiene;
una tolerancia de posición ahí sería inventada. Lo que sí es exacto para el
integrador es la energía, el anillo radial y la identidad entre escalones.

**Qué debe imprimir.** `Total: 7`, `Con error: 0`. En rojo: cuál de las siete
reglas, el escalón, el tiempo simulado pedido y el alcanzado, y el valor medido
contra la cota; los tres subsistemas publican el valor esperado y el medido.

**Comando.**

`powershell
dotnet test <repo>-worktrees\ors-c19-c\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~CampaignC19Tests"
`

**Costo medido.** `Duración: 4 s` en el runner (`C19-C-RESULTADOS.md:199`); la
mayor parte son los `T/dt = 87 724` pasos de la regla 1, repetidos en los cuatro
escalones.

**Hallazgo declarado, fuera de `src/`.** Entrar a rieles **no corta el
acelerador**: `Advance` no mira `Throttle` antes de congelar la órbita
(`FlightSimulator.cs:486-514`) y `AdvanceOnRails` no consume combustible
(`:1441-1519`), así que un pedido de empuje bajo rieles no se simula ni se avisa.
La regla 5 fija el comportamiento actual; si el producto decide cortar el warp al
encender el motor, la mitad de rieles cambia de lado.

**Decisión del propietario.** No. El orden del integrador está declarado
(`RigidBody2D.cs:93-95`), las operaciones de los subsistemas son las del código y
las tolerancias salen de §0.2 y de `KeplerSolver.Tolerance`: no hay ninguna
decisión de producto en juego.

---

### 1.15 Los diecinueve comandos

`powershell
dotnet test <repo>-worktrees\ors-c19-campanas\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~CampaignC01"
dotnet test <repo>-worktrees\ors-c19-campanas\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~CampaignC02"
dotnet test <repo>-worktrees\ors-c19-campanas\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~CampaignC03"
dotnet test <repo>-worktrees\ors-c19-campanas\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~CampaignC04"
dotnet test <repo>-worktrees\ors-c19-campanas\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~CampaignC05"
dotnet test <repo>-worktrees\ors-c19-campanas\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~CampaignC06"
dotnet test <repo>-worktrees\ors-c19-campanas\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~CampaignC07"
dotnet test <repo>-worktrees\ors-c19-campanas\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~CampaignC08"
dotnet test <repo>-worktrees\ors-c19-campanas\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~CampaignC09"
dotnet test <repo>-worktrees\ors-c19-campanas\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~CampaignC10"
dotnet test <repo>-worktrees\ors-c19-campanas\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~CampaignC11"
dotnet test <repo>-worktrees\ors-c19-campanas\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~CampaignC12"
dotnet test <repo>-worktrees\ors-c19-campanas\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~CampaignC13"
dotnet test <repo>-worktrees\ors-c19-campanas\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~CampaignC14"
dotnet test <repo>-worktrees\ors-c19-campanas\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~CampaignC15"
dotnet test <repo>-worktrees\ors-c19-campanas\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~CampaignC16"
dotnet test <repo>-worktrees\ors-c19-campanas\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~CampaignC17"
dotnet test <repo>-worktrees\ors-c19-campanas\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~CampaignC18"
dotnet test <repo>-worktrees\ors-c19-c\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~CampaignC19Tests"
`

Los catorce primeros son los del 636, los cuatro siguientes los del 647 (C-15 a
C-18) y el último el del 715 (C-19), que no sale de la matriz. El nombre de la
clase sigue la serie (`CampaignC15Tests`, …) y el `.csproj` va con ruta absoluta por
la razón de `CONTRATO-HANDOFF.md:111-116`; la ruta de la unidad se reemplaza cuando
se ejecute.

Cada uno debe imprimir `Con error: 0, Superado: 1, Omitido: 0, Total: 1`; las
excepciones son C-02 (`Total: 2`), C-16 (`Total: 4`) y C-19 (`Total: 7`). La
filtración por nombre de clase es necesaria: `FullyQualifiedName~C01` sin prefijo
también atraparía `CampaignC012`, que no existe hoy pero sería un filtro frágil.

---

## 2. Campañas que dependen de una decisión del propietario

| campaña | decisión | qué se congela si se aprueba | qué pasa si no |
| --- | --- | --- | --- |
| **C-08 (trayectoria)** | D-03: la exponencial de enfriamiento de 30 s que la referencia no tiene (`ThermalModel.cs:116`, `:422-424`); D-04: el descuento de ascenso de 2.5 (`:333-336`) | la ley completa de `Approach`, con esos dos términos, como contrato de ORS | sólo se puede medir la **forma** (lo que ya hace `PropertyThermalTests`): no hay valor que comparar |
| **C-13** | los tres umbrales de atraque —`MaxDistance`, `MaxRelativeSpeed`, `MaxAngleError` (`DockingRules.cs:49-55`)— tienen fila de calibración con motivo (`PROCEDENCIA.md:133`) y divergencia declarada; **D-13 los calibró el 02/12/2026** (`DockingThresholdCalibrationTests.cs`) | 2 m / 2 m/s / 10° como contrato de producto, con la banda medida de cada uno | la calibración ya no depende de una firma; lo que falta es la tabla de bordes publicada de la tarjeta |

Las otras doce **no dependen de ninguna decisión**. En particular:

- C-05 y C-03 dependen del **catálogo** (a, e, g, R), que es dato de la referencia
  la referencia, no una decisión (PRE19-J: el catálogo coincide 12/12, R09 cerrada por
  medición).
- C-07 depende de las unidades, congeladas en `AGENTS.md:67-70`.
- C-06 depende del orden del integrador, declarado en el código y en la referencia.
- C-12 depende del piso 1e-6, que es representación, no física.
- C-10 pasa su propio `g` a `Toggle`, así que no depende de
  `ActivationZone.GravityRingGravity = 9.8` (`ActivationZone.cs:124`).

Las cuatro del 647 tampoco dependen de ninguna decisión: C-15 fija el rango que el
código ya declara, C-16 la regla de cruce que el código ya tiene (aunque hoy no la
cumpla del todo), y C-17 y C-18 identidades de texto y de literales. C-19 tampoco:
sus cotas salen de §0.2, de `KeplerSolver.Tolerance` y del piso de redondeo, y el
orden del integrador que congela está declarado en el código. Las tres filas
que **sí** dependen de una decisión —R17 por D-09, R18 y R25 por D-4— no tienen
campaña y están en §4 con su motivo; se numerarían el día que la decisión exista,
porque sin ella el valor esperado de la prueba es la decisión misma.

---

## 3. Campañas que no se pueden automatizar como están escritas

Tres, y las tres tienen salida. Ninguna se descarta.

### 3.1 C-01: «los 40 cuerpos y `e` hasta 0.9» no existe

La esfera de influencia de las lunas es demasiado chica. Con `rp = rp_min` y
`e = 0.9`, el apoapsis valdría `19·rp`, y `0.9·SOI` no lo alcanza en 27 de los 39
cuerpos.

Tabla derivada con `e_max = (K−1)/(K+1)`, `K = 0.9·SOI/rp_min` (§0.5-2), con la
relación `SOI/R` de cada cuerpo:

| `e_max` | cuerpos | lectura |
| --- | --- | --- |
| **0.900** (admiten el dominio completo) | Sol (raíz, SOI infinita), Tierra 378.6·R, Venus 212.6·R, Mercurio 91.7·R, Marte 437.8·R, Júpiter 1058.8·R, Saturno 1430.9·R, Urano 4192.7·R, Neptuno 7292.9·R, Plutón 2766.8·R, Ceres 170.9·R, Luna 28.7·R, Asteroide cercano 122.8·R | 12 de los 39 que orbitan |
| 0.899 | Titán 27.6·R (lo limita la **atmósfera**, no la SOI), Jápeto 25.2·R | al borde |
| 0.845 … 0.763 | Calisto, Tritón, Hidra, Titania, Oberón, Caronte | lunas medianas |
| 0.752 … 0.611 | Ganímedes, Deimos, Rea, Europa, Ío, Nix, Ariel, Umbriel, Tetis, Dione, Pan, Tebe | lunas chicas |
| 0.573 … 0.399 | Miranda, Náyade, Encelado, Proteo, Puck, Fobos, Mimas | las más apretadas |

**Salida (la que se especifica en §C-01):** el dominio se declara **por cuerpo**
con su `e_max`, y la campaña publica la tabla. La propiedad sigue siendo la misma y
sigue midiendo lo mismo; lo que se pierde es la uniformidad, y se gana que la
campaña sea ejecutable. Se exige además que la tabla de `e_max` se afirme como
número (no se calcule con `SOI` del objeto) para que un cambio de multiplicador de
SOI no pase inadvertido.

Hallazgo lateral que la tabla deja a la vista: **Mimas tiene `SOI = 3.11·R`**, o
sea que su esfera de influencia mide tres veces su radio. Cualquier órbita estable
alrededor de Mimas vive en una corona de menos de dos radios de espesor. No es un
defecto de esta campaña, pero conviene que C19 lo registre: es la explicación de por
qué el dominio de las lunas se queda corto en `e`.

### 3.2 C-02: el período no se puede certificar a `dt = 0.05`

La cota de §0.2 sobre un período completo da 5.2 % en la Luna con `e = 0.4` y entre
2 % y 23.4 % en el resto. Un test con esa tolerancia no distingue un período mal
calculado por un 3 %, que es justamente lo que un error de exponente produce.

**Salida (la de §C-02):** la campaña baja `dt` sobre `RigidBody2D.Step`, que es la
interfaz pública del integrador y la que ya usan las pruebas de orden
(`PropertyIntegratorTests.cs:22-24`), hasta que la cota derivada baja a 0.5 %. No
es una medición manual ni una tabla: es la misma ley, medida con el paso que la ley
necesita. Queda una segunda mitad a paso real (Luna y Marte, cota de **`3e-4`** y no
de 5.2 %: el techo derivado es 650× mayor que el error medido y con él la mutación no
se vería) para probar que el paso **de fábrica** no arruina el período y para cubrir
la mutación de `MaxPhysicsStep` (R13). El barrido completo del catálogo no es
ejecutable: `k` tiene piso 1 y el costo es `T/0.05` —2,4e10 pasos en Neptuno—, así
que la campaña mide tres cuerpos y lo declara en su tarjeta.

Alternativa que se **descarta** y por qué: medir el período en rieles daría 1e-12,
pero no mide el integrador —mide la cónica, que ya cubren C-03, C-04 y C-05—. Sería
una campaña que da verde siempre.

### 3.3 C-08: la mitad de trayectoria no tiene oráculo

No se puede automatizar **como equivalencia** hasta que se decida D-03: la
exponencial de 30 s es una elección propia que la referencia no tiene
(`ThermalModel.cs:28-31`), así que comparar la curva de temperatura contra el
original mide la decisión, no la fidelidad.

**Salida:** la campaña se parte. C-08a (equilibrio) es la que se especifica y no
necesita decisión. C-08b (trayectoria) se escribe **contra el modelo declarado de
ORS** una vez que la decisión exista: sería una prueba de regresión con oráculo
algebraico, no de equivalencia. Decirlo así es lo honesto: una prueba de regresión
no puede presentarse como evidencia de fidelidad.

### 3.4 C-13: los tres umbrales son un contrato, no un dato

Ver §2. La salida interina fue el test relativo (mitad y doble del umbral), que sí
se puede escribir sin decisión y que muerde ante un cambio de constante; lo que no
puede afirmar es el valor. **`D-13` cerró esa parte el 02/12/2026**: los tres
umbrales tienen ahora su banda medida en
`tests/Ors.Core.Tests/DockingThresholdCalibrationTests.cs` (detalle en
`analisis/PRUEBAS-DIENTES-D13.md`) y los tres publicados caen dentro. La tarjeta
sigue teniendo pendiente su tabla de bordes publicada.

### 3.5 Lo que quedaba fuera de las catorce, y qué cubre el 647

El 636 dejó siete filas de C19 sin campaña. El 647 las resolvió una por una; la
decisión con su evidencia está en §4 y acá queda el motivo, para que no se lea como
cobertura total:

- **R16** (cruce de esfera de influencia a warp máximo) **no estaba** en las catorce:
  `RailsSafetyTests` cubre atmósfera, terreno y altura, y `SphereOfInfluenceTests`
  cruza la esfera **en física**, paso a paso. Es campaña propia y es **C-16**, con el
  patrón de C-14 (estado antes y después del cruce, cuerpo central esperado).
- **R17** (restitución `e = 0`) sigue sin campaña: el oráculo existe y muerde
  (`PropertyCollisionTests.cs:64-118`), pero el valor esperado no se apoya en ninguna
  fila de especificación (D-09). No se puede escribir sin decisión, y escribir otra
  prueba del mismo literal no agrega nada. Va por `T-N07`/`N-06`.
- **R18** (EVA con `NoGravity`) y **R25** (EVA combinado con `NoGravity`) son **una
  sola decisión**, D-4: la rodadura ya tiene su mitad decidida y documentada en el
  código (`FlightSimulator.cs:432-436`) y el único punto que esquiva el lector es
  `EvaRules.cs:483`. El valor esperado de la prueba **es** la decisión, así que
  tampoco se numera.
- **R22** (round-trip de la foto de reversión) **sí es medible**: la identidad byte a
  byte no necesita ninguna fórmula y el ciclo de la fila es C19
  (`pre19-matriz.csv:23`), no C21 como decía esta sección. Es **C-17**. Lo que
  justificaba la frase anterior es que no es de fórmula; lo que la invalidaba es que
  `RevertTests` y `SaveAllPartsTests` ya miden casi todo menos la identidad.
- **R01** (identidad trigonométrica sobre un dominio amplio y `1e9` rad) **es
  medible**: es **C-15**. `MathTests` sólo prueba cuatro literales pequeños
  (`MathTests.cs:57-65`).
- **R42** (los campos replicados en `ToDefinition`) **es medible**: es **C-18**. La
  ida y vuelta de `PartLibraryTests` escribe todos los campos y nunca ejercita los
  valores por defecto.
- **N-07** (`GravityAtRadius` sin la guarda de `1e-12`) sigue fuera: no lo cubre C-03,
  porque C-03 lee la órbita y no esa consulta, y va por `T-N08`.
- **D-06** (silueta del arrastre) sigue fuera y no se puede convertir en prueba: no
  hay polígonos por pieza. Lo máximo alcanzable es la tabla de coeficientes por forma
  que anticipa

---

## 4. Tabla de cobertura: riesgo del `pre19-matriz.csv` → campaña

Sólo las filas del ciclo C19 y las transversales que nombran una campaña. Las
filas cuya columna `ciclo` dice C20, C21, C22, C23 o C24 (R19, R20, R21, R24,
R27-R40, R43, R44, N-02…N-05, N-08…N-12) pertenecen a otro ciclo y **no** son
campañas C-01…C-18: R21, por ejemplo, va por T-C14-14 en C21-B
(`pre19-matriz.csv:22`).

| riesgo | P | campaña | qué agrega la campaña | estado resultante si da verde |
| --- | --- | --- | --- | --- |
| R01 | P2 | **C-15** | la identidad trigonométrica y la reducción de ángulo hasta `1e9` rad, que `MathTests` no toca | cerrado |
| R02 | P1 | **C-05** | el residuo de Kepler deja el dominio sintético y va a las 12 órbitas excéntricas del catálogo | cerrado para el catálogo |
| R03 | P1 | **C-04** | `h = sqrt(mu·p)` en los 39 cuerpos, no sólo en la Tierra sintética | cerrado |
| R04 | P1 | **C-03** | vis-viva y tercera ley sobre la `Orbit` de cada cuerpo | cerrado |
| R05 | P1 | **C-09** | el arrastre **en** el borde, no sólo la densidad | cerrado |
| R07 | **P0** | **C-12** | las dos copias de inercia contra la tabla, por tres rutas | cerrado |
| R08 | P1 | **C-07** | escala del empuje y **tiempo de agotamiento**, que es lo que el oráculo de Δv no distingue | cerrado |
| R12 | P0 | **C-06** | el orden acumulado, con la desviación `½aTdt` y su signo como discriminador | cerrado |
| R13 | P0 | **C-02** (mitad a paso real) | el período medido con el `dt` que el tope elija | cerrado: `CampaignC02Tests.cs` mide la mitad a paso real; la mutación del tope se aplicó **en el driver de la prueba**, no en `FlightSimulator.cs:82`, así que la sensibilidad al tope de fábrica está argumentada, no medida contra `src/`, y el diente observado es del oráculo (§1.0-1, `C19-R2` §2, C-02) |
| R14 | P1 | **C-09** (control positivo) | el borde suma al `F(2v)/F(v) = 4` que ya existe | ya cubierto; C-09 lo amplía |
| R15 | P1 | **C-08a** | el valor del equilibrio (`T = v^1.85·ρ^{1/2.2}/1.47 − 100`, luego techo y suavizado), no la pendiente; oráculo algebraico y `1e-12` relativa (§3.3) | **cerrado el equilibrio**: `CampaignC08aTests.cs` existe, mide el valor (300,98 y 300,00 °C) y da verde (`C19-R2` §2, C-08a «SOSTIENE»); el equilibrio no usa `CoolingTau` (`ThermalModel.cs:313-368`), así que nunca dependió de D-6; la trayectoria (`C-08b`) sigue por D-03/D-6 |
| R16 | P1 | **C-16** | el cruce de esfera de influencia a warp máximo, en las dos direcciones, con el salto que hoy puede saltearlo | cerrado: las dos mitades dan verde y el defecto del ítem 663 quedó como regresión; el **diente de producción de la entrada** está medido desde el ítem 685 (§1.0-1, `PRUEBAS-DIENTES-C16.md:399-402`) |
| R17 | P1 | **ninguna: decisión D-09** | nada: el oráculo existe (`PropertyCollisionTests.cs:64-118`) y lo que falta es la fila que fija `e = 0` | sigue abierto hasta `T-N07` |
| R18 | P2 | **ninguna: decisión D-4** | nada: el único bypass es `EvaRules.cs:483` y la rodadura ya está decidida en `FlightSimulator.cs:432-436` | sigue abierto hasta D-4 |
| R22 | P2 | **C-17** | la identidad byte a byte de la foto de reversión y su supervivencia a una segunda reversión | cerrado |
| R25 | P1 | **ninguna: misma decisión D-4** | nada: es la prueba que combina EVA y `NoGravity`, y su valor esperado **es** la decisión | sigue abierto hasta D-4 |
| R41 | P2 | **C-12** | la misma deuda que R07, cerrada por el mismo test | cerrado |
| R42 | P2 | **C-18** | los veinte valores por defecto replicados en `ToDefinition`, que la ida y vuelta no ejercita | cerrado |
| N-01 | — | **C-08** (roza) | C-08 **no cita**n
| N-06 | — | **C-08b** y **C-13** | identifica las tres filas faltantes: descuento 2.5, restitución, contacto sin rebote | §2 |
| N-07 | — | **ninguna** | — | sigue abierto |

**Nota de la divergencia de orden (item 688).** `DockingRules.Evaluate` evalúa puertos, velocidad, ángulo y distancia; el HUD muestra distancia primero y lo documenta como decisión deliberada (`game/Scripts/Hud.Marks.cs:127-132`: es lo que el jugador corrige primero al aproximarse) y **no recalcula nada**, porque usa la misma medición. Dos órdenes, dos propósitos: **la regla decide, la pantalla guía**. Por eso `C-13` aísla una sola condición por caso.

**Nota de la corrección (ítems 680 y 684).** `PRE19-I.md` (fila `R15`, hoy en `:1023`) y `pre19-matriz.csv:16` **ya no** declaran el *valor* de R15 bloqueado: el 684 corrigió los tres documentos y dejó escrito que lo bloqueado es la trayectoria. La lectura anterior era previa a la partición C-08a/C-08b. `ThermalModel.Equilibrium` (`ThermalModel.cs:313-368`) no usa `CoolingTau`, que sólo entra en `Approach` (`ThermalModel.cs:422`), y la tarjeta lo dice en `:707-708`; lo que D-6 bloquea es la trayectoria (C-08b). El 674 ya pedía retirar esa lectura (§10.7, `C19-R.md:643-647`).

Cobertura: **15 filas cerradas o ampliadas** (R01, R02, R03, R04, R05, R07, R08,
R12, R13, R14, R15, R16, R22, R41, R42) de las 21 filas de C19 en la matriz —las
otras tres que ya estaban cerradas (R09 por medición, R11 y R23 por los ítems
604-605) no necesitan campaña—. Las **3 que quedan** (R17, R18, R25) no están sin
campaña por olvido: las tres dependen de una decisión del propietario y lo dicen en
la última columna. Ninguna fila de C19 quedó **sin caso**: de las siete que el 636
dejó abiertas, cuatro son campaña nueva (C-15, C-16, C-17, C-18) y tres son decisión.

**C-19 no aparece en esta tabla y no es un olvido.** Esta tabla mapea **riesgo →
campaña**, y `pre19-matriz.csv` no tiene fila para la tarea `C19-C`: sus filas de
C19 son riesgos (`R01` a `N-07`), no tareas. C-19 es, entonces, **campaña de tarea,
sin riesgo de matriz**, como C-01, C-10, C-11 y C-14; su tarjeta está en §1 y su
fila, en §1.0. Lo que mide —los catorce escalones, la continuidad de modo y tres
subsistemas— cierra huecos que la auditoría dejó abiertos dentro de R13, R15 y R16,
sin agregar fila propia.

**Escritas hoy: diecinueve, 29 `[Fact]`** —de C-01 a C-19, que es lo que tabula
§1.0—. La cobertura de esta tabla es la de hoy, con una sola tarjeta sin archivo:
C-08b, bloqueada por D-6.

El inventario pasa así de catorce a **diecinueve campañas** (C-01…C-19). De ellas
una está bloqueada por decisión (C-08b, por D-6) y otra —C-13— está **escrita como
test relativo**: la tabla de bordes de seis puntos depende de D-13 y no se ejecutó;
una más —la mitad de entrada de C-16— ya corre y da verde, y su diente de
producción está medido desde el ítem 685 (§1.0-1). Ninguna de las tres cosas es
una campaña sin escribir.

---

## 5. Qué sobrevive y qué no de la propuesta original

Resumen de los cambios respecto de `PRE19-F.md` §4, todos por derivación y no por
gusto:

| campaña | PRE19-F §4 | esta especificación | por qué |
| --- | --- | --- | --- |
| C-01 | «los 40 cuerpos y `e` hasta 0.9» | 40 cuerpos, `e` hasta `e_max(cuerpo)`: 0.9 en 12, 0.399–0.899 en el resto | la SOI no llega (§3.1) |
| C-02 | «`ΔT/T ≤ (3/2)·cota/|eps|`» | igual, más el término `dt/T`, más `dt` elegido según `k` y una mitad a paso real | a `dt = 0.05` la cota vale 5.2 % y no distingue nada (§3.2) |
| C-03 | 1e-12 | 1e-12, con la cuenta de §0.4 (285× de margen) | igual |
| C-04 | 1e-12 | 1e-12 | igual |
| C-05 | 1e-11, «elíptica e hiperbólica del catálogo» | 1e-11, sólo las 12 elípticas con `e > 0` | el catálogo no tiene hiperbólicas y `e = 0` divide por cero |
| C-06 | «`½·|a|·T·dt`» | igual, más la forma **discreta cerrada** como segunda afirmación | la desviación sola no distingue una recta de una parábola |
| C-07 | «`a = F/m`: 225 tf sobre 10 t → 220.5» | Hawk 120 tf sobre 27.5 t → 42.7636, más `ṁ` y `t_agotamiento` | 225 tf no existe en el catálogo; el ejemplo era de unidades |
| C-08 | «`T = v^1.85·ρ^{1/2.2}/1.47 − 100`, luego techo y suavizado» | igual, con el fixture numérico (300.98 °C) y partida en 08a/08b | la trayectoria no tiene oráculo sin D-03 |
| C-09 | «`ρ(h)` cerrada y `F` nula en `h = H`» | igual, más el control positivo a `H − 1 m` | sin control positivo la afirmación es vacua |
| C-10 | «`ω = sqrt(g/r)` y `a(d) = ω²d`» | `a(d) = g·d/r`, que no pasa por `ω` | `ω²d` con `ω` del código es copia; `g·d/r` es la ley |
| C-11 | «`m₁ + m₂` constante y `min(...)`» | igual, más la regla de selección de tanque | la conservación sola no ve un trasvase desde el tanque equivocado |
| C-12 | 1e-15 | **1e-14** | 1e-15 no deja margen sobre 1.1e-15 (§C-12) |
| C-13 | «1 % de margen» | igual, más la exigencia de los seis puntos y el motivo; **el test relativo más la calibración de D-13** (`DockingThresholdCalibrationTests.cs`) | el margen solo no dice qué umbral falló |
| C-14 | «la cota de C-01» | C-01 para física, **1e-12** para rieles, y 10 períodos como discriminador | las dos rutas tienen cotas de 14 órdenes de diferencia |

---

## 6. Qué invalida este documento

Se revalida entero, no por partes, cuando ocurra cualquiera de estas cosas:

1. **`PRE19-R` aprueba** la puerta: se recalculan §0.2, §0.5-2 y la tabla de §3.1
   contra el árbol aprobado. Las citas de línea de este documento son de hoy y el
   árbol ya cambió una vez en medio de un inventario (`PRE19-R.md:30-33`).
2. Cambia cualquier literal del catálogo (`DefaultSolarSystem.cs:149-359`): mueve
   `SOI`, `e_max`, `mu` y las tablas congeladas de C-03, C-04, C-05 y C-12.
3. Cambia `TerrainGenerator` o `SolarSystem.cs:187`: mueve `rp_min` y con él los
   dominios de C-01, C-02 y C-14.
4. Cambia `ThermalModel` en las filas 7-9 o en la exponencial de 30 s: mueve C-08a
   o desbloquea C-08b.
5. Se decide D-03, D-04 o los umbrales de atraque: cierra §2 y habilita C-08b y
   C-13.
6. Cambia `MaxPhysicsStep`, `KeplerSolver.Tolerance`, `ParabolaBand` o el orden de
   `RigidBody2D.Step`: mueven todas las tolerancias de la fila 4 de §0.3. En
   particular **C-02 mide sobre `MaxPhysicsStep`**: si el tope deja de ser 0,05 s,
   sus dos mitades se recalculan (la ajustada, porque `dt = 0,05/k` es literal; la
   real, porque la cota `3e-4` está medida con el tope en 0,05 s).
7. Se corrige: **ninguna de las catorce
   usa sus cifras** como fuente de tolerancia (C-08 se apoya en `ThermalModel` y en, pero si la corrección cambia una fila 7-9 el oráculo
   de C-08 tiene que recalcularse.
8. Se decide D-04 o D-09 (`T-N07`): habilita la prueba de R17/R18/R25 y las numera.
9. `FindBlockingTime` o `IsBlockedAt` empiezan a muestrear la esfera de influencia
   (`FlightSimulator.cs:1310-1364`): la mitad de entrada de C-16 deja de ser un
   hallazgo y pasa a ser una regresión; sus cotas (`195.3 s` de rejilla) siguen
   valiendo, pero el "hoy no se cumple" de la tarjeta deja de ser cierto.
10. `SaveGameService.Capture` gana un campo con reloj, o cambia `Options`
    (`SaveGame.cs:519-523`): invalida C-17 entero, porque la identidad byte a byte
    deja de ser alcanzable.
11. Cambia cualquier valor por defecto de `PartDefinition` (`:45-139`) o de
    `ToDefinition` (`PartLibraryFile.cs:341-367`): mueve C-18 y su tabla congelada.
12. Cambia `MathUtil.NormalizeAngle`, `PositiveAngle`, `AngleDifference` o `Tau`
    (`MathUtil.cs:8`, `:24-55`): mueve C-15 y, con `Tau`, la cota `3.90e-8`.
13. Cambia la escalera de `TimeWarpController` (`TimeWarpController.cs:16`,
    `:98-110`), el corte del subpaso por tiempo simulado
    (`FlightSimulator.cs:530-534`), `ThermalModel.CoolInVacuum`
    (`ThermalModel.cs:445-456`), `ArtificialGravity.SpinUpSeconds`
    (`ArtificialGravity.cs:44`) o los literales de `engine_hawk`
    (`PartCatalog.cs:197-206`): mueven C-19. En particular, si `Advance` empieza a
    mirar `Throttle` antes de congelar la órbita, la mitad de rieles de su regla 5
    cambia de lado.

---

## 7. Riesgos de este documento

- **La preparación no ejecutó nada; las dieciocho campañas sí, y `C19-R2` las
  auditó.** Las cifras que el 636 citó de otras pruebas (2,3e-14, 1,72e-2, 8,4e-13)
  son derivaciones sobre literales, no mediciones de este documento. Lo medido son
  los 22 `[Fact]` de las 18 campañas: `1220` casos, `176/176` suites con auditoría y
  `22` de campaña, el 02/12/2026 (`C19-R3` §1). Cada tarjeta escrita publica el
  error **medido** del runner con el comando que lo produjo. La unidad `C19-C` sumó
  la diecinueve: hoy son **29 `[Fact]`** en **19 archivos**, la suite da **1227**
  casos y la auditoría **177/177** (`C19-C-RESULTADOS.md:206`, `:224`).
- **C-19 no tiene diente de producción.** Sus siete mutaciones se aplicaron y se
  revirtieron sobre el propio archivo de prueba
  (`PRUEBAS-DIENTES-C19C.md:10-13`: «`src/` no se tocó en ningún momento»), así que
  demuestra que sus siete aserciones están vivas, no que el código de producción sea
  el que las hace pasar. Es la misma deuda que §1.0-1 documenta para el resto: el
  índice cuenta igual el rojo de oráculo y el de producción.
- **La cota de velocidad de C-19 está publicada distinta en su informe de origen.**
  `C19-C-RESULTADOS.md:101` dice `1,3e-6 m/s`; la cuenta de su propia fórmula
  —`√(mu·a)/rp·dE` = `4,2873e7/103 800 · 1e-7`— da **4,13e-5 m/s**, que es la que
  aplica el código (`CampaignC19Tests.cs:277`, `:402`). La tarjeta publica la que el
  árbol ejecuta; el informe de la unidad es de otra superficie y no se editó.
- **La tabla congelada de C-03/C-04/C-05 es una copia del catálogo.** Es
  deliberada (una campaña de conformidad tiene que fallar cuando el dato cambia),
  pero significa que un cambio de catálogo produce 39 rojos, no uno.
- **C-02 ya se midió y su costo quedó fuera de lo que esta tarjeta decía.** La regla
  `k` tiene piso 1, así que el costo de un cuerpo ancho es `T/0.05`: 2,4e10 pasos en
  Neptuno y 1,5e8 en la Tierra alrededor del Sol. El barrido del catálogo completo
  que publicaba la tarjeta no era ejecutable; la campaña mide tres cuerpos (Luna,
  Marte y Tierra) y lo declara. La clase tarda 2 s medidos.
- **C-02 usa una tolerancia menor que su cota derivada** en las dos mitades: `1e-5`
  contra una cota de `3,2e-3` (320×) y `3e-4` contra `5,2 %` (170×). El motivo está
  escrito en la tarjeta —la cota de §0.2 es un techo pesimista y con ella la prueba
  no podría fallar— y el precio es que el margen sobre lo medido baja a 2,8× en la
  mitad ajustada. Es determinista (semilla y orden literales), pero un cambio de
  runtime que mueva el último dígito no tiene colchón: si aparece un rojo ahí, se
  mira el error medido antes de tocar la cota.
- **La cota de §0.2 es pesimista por dos órdenes** (1.72e-2 medido contra 2.43 de
  cota). Una campaña que dé rojo por debajo de ella indicaría un error real de
  medición, no de física, y no está previsto qué hacer en ese caso: se investiga.
- **`e_max` de Titán (0.899) queda al borde de 0.9.** Está calculado con
  `1.05·H_atm`; si la guarda de atmósfera cambia de margen, Titán sale o entra del
  dominio de C-01 sin que nadie lo note más que por el conteo de muestras.
- **La altura del modelo es `|r| − Radius`, no la del terreno**
  (`FlightSimulator.cs:335`). Un fixture que se monte con
  `SurfaceRadiusAt(...) + h` mide una densidad distinta de la que cree: en la Tierra
  el relieve llega a 1890 m, y medir a 20 000 m sobre el terreno son 21 890 m sobre
  el nivel del mar. Con `H = 30000` y `c = 10` (`DefaultSolarSystem.cs:166`) y el
  término constante de la fórmula (`CelestialBody.cs:73-74`),
  `ρ(21890)/ρ(20000) = 3.162e-6/6.136e-6 = 0.515`, o sea **1.94×** y no 2.6×. C-08
  y C-09 se montan con `R + h` por eso, y está escrito en cada tarjeta para que no
  se "corrija" después.
- **La mitad de entrada de C-16 nació rojo y hoy da verde con el defecto reparado.**
  La lectura vieja del árbol decía que la esfera se consultaba una sola vez, en el
  extremo del salto (`FlightSimulator.cs:1437`), y que la rejilla de cortes no la
  miraba (`:1310-1364`). El ítem 663 la agregó como cuarto corte (`:1375`) y el
  cambio de cuerpo en el acto (`:1483`); las dos mitades dan verde y el defecto quedó
  como regresión (`C16-HALLAZGO.md`, `C19-R2` §3). El **diente de producción** de
  esa entrada está medido desde el ítem 685: las filas 32 y 34 de
  `PRUEBAS-DIENTES-C16.md` la hacen caer con las dos mutaciones de `src/`.
- **C-17 depende de dos detalles no medidos en este árbol**: que el mapa de recursos
  se recorra por `Enum.GetValues<ResourceId>` en la captura (`SaveGame.cs:551`) y
  que el lector conserve el orden de inserción. Si el primero cambia, la identidad
  byte a byte puede fallar sin que haya pérdida de datos, y la campaña tendría que
  comparar campo por campo en vez de texto.
- **El fixture de C-16 es sintético, no el catálogo.** Sus `SOI` (`6.30957e8` y
  `2.40225e7`) salen de la fórmula de `Seal`; si esa fórmula o el multiplicador
  cambian, los números congelados de la tarjeta se mueven aunque el riesgo no.
- **La tolerancia de C-15 (1e-7) no cumple el margen de 1 a 3 órdenes de §0.4.** El
  error dominante es de modelo (`Tau ≠ 2π`) y crece con `|x|`, así que la relación
  margen/cota es la misma para cualquier tolerancia. Queda declarado en la tarjeta
  en vez de disimulado con un número más ancho que volvería la prueba sorda.

## Key Learnings

- La fórmula de la tolerancia no es la misma para las campañas: el álgebra pura se
  certifica a 1e-12 relativo y el integrador sólo a 2e-4…1e-2 según el cuerpo, y
  confundirlas produce tests que dan verde siempre o rojo siempre.
- Dos campañas no eran ejecutables como estaban escritas: C-01 por la esfera de
  influencia (27 de 39 cuerpos no admiten `e = 0.9`) y C-02 porque a `dt = 0.05` el
  período no se puede certificar mejor que el 3 %.
- El oráculo fuerte de C-06 es la solución **discreta** cerrada de Euler
  semiimplícito (`+½aTdt`), no la continua: la continua no distingue el orden y la
  discreta lo distingue por el signo.
- De las siete filas que el 636 dejó sin campaña, cuatro se podían medir sin decidir
  nada (R01, R16, R22, R42) y tres no (R17, R18, R25). El criterio no es «¿es una
  fórmula?» sino «¿el valor esperado se apoya en algo que no sea el propio código?»:
  R22 no tiene ninguna ley física y aun así es medible (identidad byte a byte), y R16
  sí tiene una (la geometría del cruce, calculada fuera del simulador) y también.
