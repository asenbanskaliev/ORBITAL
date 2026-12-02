# C19-B4 — Resultados de las tres campañas de la cuarta tanda

**Estado: ejecutado.** Se escribieron las tres campañas, se corrieron y las tres
dan verde. No se tocó `src/`, `game/`, `tools/`, `TODO.md`, `analisis/pre19/` ni
ninguna prueba existente; tampoco `C19CatalogoCongelado.cs` (estas tres campañas
no usan el catálogo). Superficie escrita: `tests/Ors.Core.Tests/` (tres archivos)
y `analisis/c19/` (este archivo y la corrección de la tarjeta C-15).

Corrida de cierre: **`20261201T225503Z-ab2c4cb4`**, árbol
`<repo>-worktrees\ors-c19-b4`. `Get-Process Godot*` en **0** antes de la
primera corrida y en **0** después de la última.

---

## 0. Las tres campañas

| campaña | riesgo | tarjeta de `C19-CAMPANAS.md` | archivo | oráculo (la ley o el literal) | tolerancia | veredicto |
| --- | --- | --- | --- | --- | --- | --- |
| **C-15** | R01 | C-15 · Identidad trigonométrica y reducción de ángulo hasta `1e9` rad | `CampaignC15Tests.cs` | rango documentado `(-π, π]` y `[0, 2π)`; `System.Math.Sin`/`Cos` del ángulo **original** | `0` exacto en rangos; `4e-15` en `sin²+cos²`; `1e-7` en seno y coseno | **verde** |
| **C-17** | R22 | C-17 · La foto de reversión, byte a byte | `CampaignC17Tests.cs` | el texto de la foto tomado **antes** de `BeginFlight`, `ToJson(Capture(sim))` | `0` exacto (igualdad de cadenas) | **verde** |
| **C-18** | R42 | C-18 · Los veinte valores por defecto de `ToDefinition` | `CampaignC18Tests.cs` | `new PartDefinition { Id = "p", DisplayName = "p" }`, y la igualdad de `record` sobre los 22 campos | `0` exacto (literales, sin aritmética que difiera) | **verde** |

Cada una es **una clase y un `[Fact]`**, como pide `C19-CAMPANAS.md:168-172`, y
el nombre de la clase sigue la convención `CampaignCnn` = tarjeta. El encabezado
de cada archivo declara su riesgo.

---

## 1. C-15: la tarjeta estaba vencida en un borde (ítem 656)

La tarjeta publicaba el rango `PositiveAngle(x) ∈ [0, Tau]` con
`PositiveAngle(-1e-16) = Tau`, copiando el comportamiento anterior al ítem 656.
El 656 cambió `MathUtil.PositiveAngle` para cerrar el borde superior: hoy hace
`wrapped >= Tau ? 0.0: wrapped` y **nunca devuelve `Tau`**.

**Medición sobre el binario de este árbol** (`Ors.Core.dll` compilado de
`ors-c19-b4`, llamando los métodos reales por reflexión):

`text
Tau = 6,283185307179586
PositiveAngle(-1e-20)   = 0
PositiveAngle(-1e-16)   = 0
PositiveAngle(-4.4e-16) = 0
PositiveAngle(-4.44e-16)= 0
PositiveAngle(-4.5e-16) = 6,283185307178586   ( < Tau )
registro de 1032 muestras: min = -0,0; max = 6,283185307178586; max < Tau = True
`

El rango real es `[0, Tau)` —el mismo `[0, 2π)` que el comentario
`MathUtil.cs:44` promete— y la campaña fija ese valor. La corrección quedó
también en la tarjeta (`C19-CAMPANAS.md`, § C-15, «Qué mide» y «Tolerancia
derivada»).

**Lo que midió la campaña** (verde, 1032 muestras):

| afirmación | tolerancia | peor valor medido | margen |
| --- | --- | --- | --- |
| 1. `NormalizeAngle ∈ (-π, π]` y `PositiveAngle ∈ [0, Tau)` | 0 exacto | 0 violaciones en 1032 valores | — |
| 2. `sin²(r) + cos²(r) = 1` | `4e-15` | `2,2204e-16` | 18,0× |
| 3. `\|sin(r) − sin(x)\|`, `\|cos(r) − cos(x)\|` | `1e-7` | `3,2662e-8` (sen, `x = 1e9`), `3,8382e-8` (cos, peor del dominio) | 2,60× |
| 4. `AngleDifference` antisimétrica | 0 exacto | 0 violaciones en 1 064 978 pares; 46 pares omitidos por el corte `a − b ≡ ±π (mod Tau)` | — |

La cota de la afirmación 3 (`3,90e-8 = k·2(2π − Tau)` con `k = 159 154 943`) se
cumple: el peor medido `3,8382e-8` queda por debajo. No se puede dejar aquí un
orden de margen de §0.4 porque el error es de modelo (`Tau ≠ 2π`) y crece con
`|x|`; el discriminador es enorme (un `Tau` de `6,28` acumula `5,07e5` rad). La
definición exacta del corte de la afirmación 4 es `a − b ≡ ±π (mod Tau)`, no
sólo `a − b = ±π`: `NormalizeAngle(3π) = NormalizeAngle(-3π) = π`, y el plegado
devuelve `+π` en los dos sentidos.

---

## 2. C-17: la foto es idéntica byte a byte y se puede reusar

Fixture: `TestVessels.TwoStage` a `R + 1 000 000` sobre la Tierra, enriquecido
antes de la foto con 5 s de empuje a tope, `RestoreState(…, 0,375, Physics, 2)` y
una pieza con `Temperature = 250,0` e `Integrity = 0,6`.

La campaña afirma las tres cosas de la tarjeta sobre un texto de **123 líneas**:

1. `ToJson(Capture(restaurado))` **idéntico** al texto de la foto.
2. Tras volar el restaurado, la segunda reversión da otra vez el **mismo texto**.
3. `CanRevertToLaunch` sigue en `true` después de la primera y de la segunda.

Cero exacto es alcanzable por la razón de la tarjeta: `SaveGame.Options` es fijo
y no ignora campos, `Capture` no lee ningún reloj, `System.Text.Json` escribe
cada `double` con la representación más corta que lo recupera, y el orden de las
propiedades es el de declaración. Un rojo sería pérdida de datos o diferencia de
formato, no una tolerancia corta.

---

## 3. C-18: los veinte `??` replican los defaults del tipo

Tres grupos, oráculo `new PartDefinition { Id = "p", DisplayName = "p" }`:

1. **Pieza mínima** `{ "Version": 1, "Parts": [ { "Id": "p" } ] }`: la igualdad
   de `record` cubre los 22 campos de una vez y pasa.
2. **Veinte archivos**, uno por campo de la tabla, con ese campo ausente y el
   resto en un valor distinto del de fábrica. Para que la fila no sea vacua, la
   campaña exige antes que cada valor de prueba **difiera** del default del tipo;
   así una copia leída de la fuente equivocada se delata (la igualdad de
   `record` del resto de los campos falla y el rojo nombra el campo). Los casos
   que la validación de la puerta obliga: `Thrust` e `Isp` van juntos y, con `Isp`
   ausente, `Thrust` queda en `0`; con `BurnSeconds` ausente, `SolidFuel` queda en
   `false`.
3. **`FromLibrary(PartCatalog.Default)` + `FromFile`**: cada pieza del catálogo
   vuelve idéntica (record) al original, campo por campo.

---

## 4. Cierre

`text
dotnet test …\Ors.Core.Tests.csproj --filter "FullyQualifiedName~CampaignC15|FullyQualifiedName~CampaignC17|FullyQualifiedName~CampaignC18"
  Correctas! - Con error: 0, Superado: 3, Omitido: 0, Total: 3, Duración: 124 ms

dotnet test …\Ors.Core.Tests.csproj  (suite completa; base 1205)
  Correctas! - Con error: 0, Superado: 1208, Omitido: 0, Total: 1208, Duración: 5 s

pwsh -NoProfile -File tools/verify.ps1  (id 20261201T225503Z-ab2c4cb4)
  [verde] verificacion COMPLETA en verde: build, suite y 28 verificaciones de escena.
  Godot antes: 0   Godot después: 0
`

La suite pasa de **1205** a **1208**: tres `[Fact]`, uno por campaña.

---

## 5. Riesgos que esta tanda deja anotados

1. **La tarjeta C-15 queda corregida en el borde** (`[0, Tau)`, no `[0, Tau]`),
   con sus valores medidos. Si el ítem 656 se revierte, la campaña cae.
2. **C-15 mide el error de modelo con `1e-7`, que son 2,60× del peor medido**, no
   los dos órdenes de §0.4. Es inevitable: el error crece con `|x|` y no es de
   redondeo. Está declarado en el encabezado y en la tarjeta.
3. **C-17 depende de que el mapa de recursos se recorra por
   `Enum.GetValues<ResourceId>` en la captura** y de que el lector conserve el
   orden de inserción; con un solo recurso (`Fuel`) esto no se ejerce. Si se
   agrega un segundo recurso, la identidad byte a byte se revisa.
4. **Las mutaciones de la auditoría son del lado de la prueba** (oráculo o
   fixture), no de `src/`, porque esta unidad tiene prohibido modificar `src/`.
   Prueban que las comparaciones están vivas; no sustituyen a una mutación del
   código de producción. Ver `analisis/PRUEBAS-DIENTES-C19B4.md`.
