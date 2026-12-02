# C19-GRAVEDAD-LUNA — El `1,62` de la tarjeta C-06 (ítem 653)

Valor vivo, origen del `1,62` y veredicto. No se ejecutó `dotnet test` ni Godot y
no se compiló: la evidencia son los literales del árbol y la aritmética sobre
ellos. Superficie escrita: este archivo y, ya autorizado, `C19-CAMPANAS.md`
(§5 aplicado el 01/12/2026).

**Veredicto en una línea.** `C-06` debe usar **`a = 1,42 m/s²`**. El `1,62` no
viene del catálogo: es `1,42 · 1,141 = 1,62022`, el valor que la Luna tiene en
**Realista** por el override de dificultad, y coincide con la gravedad lunar del
SI. La campaña cita `DefaultSolarSystem.cs:237` como fuente, y esa línea declara
`1.42`; además el resto del documento ya usa la Luna de `1,42`.

---

## 1. El valor vivo

`text
src/Ors.Core/World/DefaultSolarSystem.cs:237
    AddPlanet(system, "Moon", "Luna", 86_500.0, 1.42,
`

`AddPlanet(..., double radius, double gravity,...)` —parámetros en
`DefaultSolarSystem.cs:405-406`—; el `1.42` es la gravedad de superficie del
cuerpo, de la que `CelestialBody.cs:90` deriva
`Mass = surfaceGravity · radius · radius`. No hay una segunda definición:

- `grep` de `1.42` en todos los `.cs`: `DefaultSolarSystem.cs:237` y tres usos en
  `tests/` que lo replican (`FlightPropertyTests.cs:106`,
  `PropertyIntegratorTests.cs:76`, `OrbitalTests.cs:193`). `Ganymede` usa `1.428`
  (`:263`), que es otro cuerpo.
- `grep` de `1.62` en todos los `.cs`: ninguna coincidencia en `src/` ni en
  `game/`. La única del árbol es un cuerpo de prueba deliberadamente distinto de
  `g0` (`GravedadDeContactoTests.cs:96`).
- El catálogo es transcripción de la referencia:
  `Moon | Moon.txt | 86500.0 | 1.42`, y `PROCEDENCIA.md:160` declara que los 40
  cuerpos con radio y gravedad salen de ese la referencia.

## 2. De dónde salió el `1,62`

No es un error de transcripción del `1.42`: es **el producto con el override de
Realista**, que el árbol ya registra dos veces y con tres decimales.

`text
src/Ors.Core/Career/DifficultyPreset.cs:201
    ["Moon"] = new(1.0, 1.0, 1.141),
1.42 · 1.141 = 1.62022
`

-
  `1.0 / 1.0 / 1.141`, dato de la referencia.
- `docs/MANUAL.md:642` — «En Realista la Luna declara además gravedad ×1,141».
- `analisis/PRUEBAS-DIENTES-MUNDO-2.md:66` — al mutar ese override el árbol
  imprime `Se esperaba 1,62022 y se obtuvo 1,42`: prueba de que **las dos cifras
  coexisten** en el juego, `1,62022` en Realista y `1,42` en Normal.

El `1.62022` redondeado a dos decimales es `1,62`, que es además la gravedad
lunar del SI. La coincidencia hace que el error sea invisible: quien leyera «la
gravedad de la Luna ≈ 1,62» —del modo Realista o del dato físico— y lo escribiera
en una campaña que cita la línea del preset Normal, no ve nada raro. No hay
ningún documento del árbol que declare `1,62` como gravedad lunar de Normal: la
única mención es la propia tarjeta.

## 3. Veredicto: `1,42`

1. **La cita manda.** La tarjeta afirma «la gravedad de la Luna,
   `DefaultSolarSystem.cs:237`». Con `1.62` la cita es falsa; con `1.42` es
   literalmente cierta. Una tarjeta no puede citar una línea para un número que
   esa línea no contiene.
2. **El catálogo es la fuente de verdad del simulador.** `mu` no es el del SI:
   se deriva de la gravedad de superficie (`CelestialBody.cs:90`), y el propio
   documento lo fija como regla (`C19-CAMPANAS.md:29-39`, §0.1). Una campaña que
   midiera con otro `g` estaría contrastando el integrador con un mundo que el
   juego no tiene.
3. **El documento ya usa `1,42` para la Luna.** `C19-CAMPANAS.md:75` publica
   `mu = 1.06248e10`, que es `1.42 · 86 500²` (`FlightPropertyTests.cs:155-156`),
   y las pruebas que la tarjeta toma como modelo derivan `MoonMu` de `1,42`
   (`FlightPropertyTests.cs:106`, `PropertyIntegratorTests.cs:76`). Con `1.62` el
   mismo documento llevaría dos lunas distintas.
4. **El fixture ya toma el radio del catálogo.** `r₀ = 173 000 m` es exactamente
   `2 · 86 500` (`C19-CAMPANAS.md:407`). Si el radio es el de la línea 237, la
   gravedad de la misma línea es la coherente; mezclar el `R` del catálogo con un
   `g` de otro modo es lo que hace que un error de montaje se lea como un rojo de
   física.

Lo que **no** cambia el veredicto: la propiedad que C-06 mide —el orden del
integrador— es independiente del valor de `a`; cualquier constante sirve
matemáticamente. Pero entonces la constante no debe pretender ser la del
catálogo. Si alguna vez se quisiera el `1,62` físico a propósito, habría que
**borrar la cita** a `DefaultSolarSystem.cs:237` y decir que es la gravedad lunar
del SI, no la del juego.

## 4. La cuenta nueva de C-06 con `a = 1,42`

Fixture: `a = 1.42`, `dt = 0.05`, `N = 400`, `T = 20 s`, `r₀ = 173 000 m`,
`v₀ = 0`.

`text
discreta (semiimplícita): r_N = r₀ + ½a(T² + T·dt) = 173 000 + 0.71 · 401
                                = 173 000 + 284.71 = 173 284.71 m
continua (libro):         r(T) = r₀ + ½aT²          = 173 000 + 0.71 · 400
                                = 173 000 + 284.00 = 173 284.00 m
desviación esperada:      r_N − r(T) = +½·a·T·dt = 0.5 · 1.42 · 20 · 0.05
                                     = +0.71 m

explícito:                r_N = r₀ + ½a(T² − T·dt) = 173 283.29 m  →  −0.71 m
discriminador (invertir el orden):  |0.71 − (−0.71)| = a·T·dt = 1.42 m
`

Tolerancias y márgenes, recalculados:

`text
piso de redondeo:  2 · |r| · u = 2 · 173 284.71 · 1.1e-16 = 3.81e-11 m  (3.8e-11, igual que hoy)
tolerancia:        1e-9 · 0.71 m = 7.1e-10 m
margen sobre el piso: 7.1e-10 / 3.81e-11 = 18.6×   (hoy la tarjeta escribe 21×)
discriminador / tolerancia: 1.42 / 7.1e-10 = 2.0e9×  (el «2e9» de la tarjeta sigue valiendo)
`

La forma discreta no cambia; sólo cambian los tres números derivados de `a`:
`0.81 → 0.71 m`, `8.1e-10 → 7.1e-10 m`, `21× → 18,6×`, `1.62 → 1.42 m`. El
`3.8e-11 m` del piso y el `2e9` del cociente quedan igual.

## 5. Texto aplicado en `C19-CAMPANAS.md`

**Aplicado** el 01/12/2026 con autorización del padre. Las líneas vivas no se
habían movido: los cinco reemplazos cayeron donde este informe los dejó. Además se
agregó la razón en el sitio del error, en `:410-411`.

`text
L405-407 (final; el "antes" ocupaba 405-406)
antes:  `a = 1.62 m/s²` (la gravedad de la Luna, `DefaultSolarSystem.cs:237`) como aceleración **constante**
ahora:  `a = 1.42 m/s²` (la gravedad de la Luna en el catálogo, `DefaultSolarSystem.cs:237`) como aceleración **constante**

L410-411 (nuevo)
`1,62` es `1,42 · 1,141`, la Luna de dificultad Realista (`DifficultyPreset.cs:201`),
y coincide con la gravedad del SI; el catálogo es la fuente.

L422 (final)
antes:  Con `a = 1.62`, `T = 20`, `dt = 0.05` vale **0.81 m**.
ahora:  Con `a = 1.42`, `T = 20`, `dt = 0.05` vale **0.71 m**.

L429 (final)
antes:  - Contra la desviación esperada: 1e-9 relativa a `½aTdt = 0.81 m`, o sea 8.1e-10 m.
ahora:  - Contra la desviación esperada: 1e-9 relativa a `½aTdt = 0.71 m`, o sea 7.1e-10 m.

L430-431 (final; el "antes" ocupaba 427-428)
antes:  Esa desviación se obtiene restando dos números de ~173 324 m... deja 21× sobre el piso
ahora:  Esa desviación se obtiene restando dos números de ~173 285 m... deja 18,6× sobre el piso

L432 (final)
antes:  y el discriminador (invertir el orden) produce 1.62 m de diferencia, **2e9 veces**
ahora:  y el discriminador (invertir el orden) produce 1.42 m de diferencia, **2e9 veces**
`

La tolerancia `1e-9`, el fixture (`r₀ = 173 000 m`, `N = 400`, `dt = 0.05`) y las
fórmulas del oráculo no se tocaron. No había otras menciones de `1,62`/`1.62` como
gravedad lunar en el documento: el `grep` de `1[.,]62` posterior deja sólo la línea
de la razón (`:410`), que es la que debe quedar.

Estructura verificada después de los cambios: catorce cabeceras `### C-01`…`### C-14`
y dieciocho filas `| R## ` en la tabla de §4 (`:986-1003`, `R01`…`R42` con huecos,
sin duplicados). **No son dieciocho campañas**: el documento tiene catorce desde su
primera línea, y el encargo hablaba de dieciocho filas de riesgo; las dos cifras son
correctas cada una en su tabla.

## Evidencia literal

`text
src/Ors.Core/World/DefaultSolarSystem.cs:237
    AddPlanet(system, "Moon", "Luna", 86_500.0, 1.42,
src/Ors.Core/Career/DifficultyPreset.cs:201
    ["Moon"] = new(1.0, 1.0, 1.141),
src/Ors.Core/World/CelestialBody.cs:90
    Mass = surfaceGravity * radius * radius;
tests/Ors.Core.Tests/FlightPropertyTests.cs:106
    private const double MoonMu = 1.42 * MoonRadius * MoonRadius;
tests/Ors.Core.Tests/PropertyIntegratorTests.cs:76
    private const double MoonMu = 1.42 * MoonRadius * MoonRadius;
    | Moon | `Moon.txt` | 86500.0 | 1.42 | no declarado | no |
    - `gravityDifficultyScale`: Luna `1.0 / 1.0 / 1.141`; el resto de los que la
analisis/PROCEDENCIA.md:160
    | Sistema solar | 40 cuerpos con radio y gravedad,...
docs/MANUAL.md:642
    Luna declara además gravedad ×1,141. La gravedad de superficie se conserva en
analisis/PRUEBAS-DIENTES-MUNDO-2.md:66
       Se esperaba 1,62022 y se obtuvo 1,42 (tolerancia relativa 1E-09).
tests/Ors.Core.Tests/GravedadDeContactoTests.cs:96
    CelestialBody body = system.Add("Suelo", 100_000.0, 1.62);
analisis/c19/C19-CAMPANAS.md:75
    | Luna | 1.06248e10 | 103 800 | 1.16083e20 | 2.431 | 5 118 | 4.7e-4 |
analisis/c19/C19-CAMPANAS.md:405-406 /:419 /:426 /:429
    (las cinco líneas del §5 de este informe)
`

## Riesgos

- La tolerancia `1e-9` relativa a `½aTdt` deja `18,6×` sobre el piso de redondeo
  en vez de `21×`. Sigue por encima de una orden y el discriminador sigue en
  `2,0e9×`; no hay razón para mover `1e-9`. Pero el margen es menor y conviene
  saberlo: `C19-CAMPANAS.md:427-428`.
- `C-06` no se ejecutó: la cuenta del §4 es aritmética sobre los literales, no una
  corrida. Que la prueba dé verde depende de que el fixture no meta otra fuente de
  error, que este informe no vio.
- El origen `1,62 = 1,42 · 1,141` es la explicación más sostenida por el árbol
  (dos documentos y una salida de test), pero es **inferencia**: ningún registro
  dice quién escribió el `1,62` ni cuándo. La coincidencia con el valor del SI
  impide distinguir «copió el modo Realista» de «copió la constante física»; en
  los dos casos la conclusión operativa es la misma.

## Key Learnings

- El `1,62` de `C-06` no es una errata del `1.42`: es `1,42 · 1,141 = 1,62022`, la
  Luna de **Realista** (`DifficultyPreset.cs:201`,
  y la propia salida de `PRUEBAS-DIENTES-MUNDO-2.md:66`). Redondeado da `1,62`, que
  es también la gravedad lunar del SI, y por eso nadie lo vio.
- Cuando una tarjeta cita `archivo:línea` para un número, la cita es verificable y
  manda: `DefaultSolarSystem.cs:237` declara `1.42`, y el documento ya usaba
  `mu = 1.42·R²` en §0.2 y en las pruebas modelo. El valor correcto era el que el
  documento ya tenía en otra página.
- Con `a = 1,42` la desviación de C-06 es `0,71 m` y el discriminador `1,42 m`; el
  piso de redondeo (`3.8e-11 m`) y el cociente (`2e9`) no se mueven. Sólo cambian
  `0,81 → 0,71`, `8.1e-10 → 7.1e-10` y `21× → 18,6×`.
