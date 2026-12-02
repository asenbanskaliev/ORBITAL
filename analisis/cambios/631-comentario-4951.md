# Ítem 631 — el comentario de las 25 piezas no iniciales

`CareerTests.cs:214` describía el precio de las 25 piezas no iniciales con 4888.
Hoy son **4951**, la misma cifra que ya dice `CareerRules.MissionReward`
(`src/Ors.Core/Career/CareerRules.cs:183-192`, ítem 627). El comentario quedó
corregido; **ninguna aserción cambió** (`:205`, `:238-241` siguen en 198, 3222,
2900, 4922 y 25).

## Medición (01/12/2026, árbol `ors-cobertura-test`)

Script publicado en `analisis/COBERTURA-PIEZAS.md` §«El catálogo completo cuesta
25 aterrizajes», corrido en la raíz del worktree:

`text
sueltas=3222 mejoras=2900 total=6122 premio=198 aterrizajes=25
`

El script no imprime la suma suelta de las 25 no iniciales, así que se midió
aparte con las mismas tablas (`PartCatalog`, `UpgradeTree`, `StarterParts`) y el
mismo precio (`base de categoría + 10 × masa seca`):

`text
piezas_total=30 iniciales=5 noIniciales=25 gated=9
noInicialesPrecioSuelto=4951 gatedPrecioSuelto=1729
reemplazo_optimista=ceil((4951 - 1200) / 198) = 19
`

También coincide con el control del ítem 627 (`analisis/cambios/627-premio-comentario.md:44`).

## Barrido de los comentarios de `CareerTests.cs`

Se revisaron los seis comentarios de la prueba que citan cifras de catálogo,
premio o aterrizajes:

| Línea | Cifra | Estado |
| --- | --- | --- |
| `:76` | base de motor 400 + 10 × 3,5 t = 435 | correcta (`Assert` en `:78`) |
| `:189-190` | premio 198 (196 antes del ítem 398) | correcta (`Assert` en `:205`) |
| `:210` | premio 198 tras el ítem 398 | correcta |
| `:214` | 25 no iniciales «(4888)» | **vencida → 4951** |
| `:215-216` | 16 sueltas 3222 + 6 mejoras 2900 = 6122 | correcta (`Asserts` en `:238-239`) |
| `:217` | 1200 iniciales dejan 4922 | correcta (`Assert` en `:240`) |

Un solo comentario estaba vencido. Los otros cinco coinciden con sus `Assert`.

## Cifras 4888 que quedaron sin tocar, y por qué

- `TODO.md:758` — es el texto del propio ítem 631. Fuera de la superficie de
  esta unidad; lo cierra el padre.
- `analisis/PRUEBAS-DIENTES-CARRERA.md:35` y `:254` — son salidas literales de
  las mutaciones C09/C07 corridas sobre un árbol anterior (premio 196, suite
  746). `Expected: 196 / Actual: 4888` es lo que el arnés observó entonces:
  reescribirlo falsificaría el registro. No se tocó.
