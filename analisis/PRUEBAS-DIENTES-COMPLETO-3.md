# Dientes de cinco pruebas de guardas (novena tanda)

> **Recuperado el 29/11/2026.** El agente informó el trabajo, pero su archivo no
> existía en el worktree al mergear: la rama no tenía commits y el informe no estaba
> en disco. Esta versión se reconstruyó **desde su informe**, que traía las cinco
> mutaciones, las líneas de rojo, la candidata descartada y el hash de `src/`. Los
> números son los que él observó; no se volvieron a correr.

Método: mutación mínima en `src/Ors.Core/`, `dotnet build`, `--filter` a una sola
prueba, observar el rojo con su línea, restaurar, recompilar y confirmar verde.

## Muerden 5 de 5

| # | prueba | mutación (archivo:línea) | corrida |
|---|---|---|---|
| 1 | `CrewControlTests.SinControl_ElMotorNoEmpuja` | `Vessel.cs:559` `if (!HasControl)` → `if (false)` | FALLÓ en `CrewControlTests.cs:80` (Expected (0,0), Actual (0, 42,764)) |
| 2 | `FuelFeedTests.SinCombustibleAlcanzableElMotorSeApaga` | `Vessel.cs:1085` `if (consumed < required - 1e-12)` → `if (false)` | FALLÓ en `FuelFeedTests.cs:120` (`Assert.False`, Actual True) |
| 3 | `ArtificialGravityTests.SinEnergia_NoSePuedeGirar` | `ArtificialGravity.cs:137` `if (!(sim.Vessel.PowerStored > 0.0))` → `if (false)` | FALLÓ en `ArtificialGravityTests.cs:126` |
| 4 | `PartIntegrityTests.ElSobrecalentamiento_SigueSoltandoLaCola` | `Vessel.cs:1253` `PartStructure.ConnectedTo(attached, command)` → todas las unidas | FALLÓ en `PartIntegrityTests.cs:162` (Expected [2,1], Actual [2]) |
| 5 | `DockingTests.AlFusionar_LaBateriaSeSumaConTope` | `VesselMerge.cs:109` `Clamp(source.Power, 0.0, cap)` → `cap` | FALLÓ en `DockingTests.cs:235` (Expected 120, Actual 180) |

Sonda fina sobre la 5: `→ source.Power` **siguió verde**: el tope es **inobservable**
con la carga del invitado dentro de rango, igual que `MaxDebris` y
`CatastrophicImpactFactor`. La aserción que faltaría: un invitado con carga por
encima de la capacidad del anfitrión.

## Descartada: no muerde

`DockedTransferTests.SinEspacioEnElDestino_NoSeMueveNada` sigue verde con
`DockedTransfer.cs:117` y con `:118` mutados, porque **la guarda está escrita tres
veces** (`:108`, `:112`, `:120`) y cada copia tapa a las otras. Es el mismo defecto
que tenía el RCS con la guarda de energía: una mutación de un solo punto no puede
matarla.

## Límites de esta tanda

- La fila 4 mata la primera aserción; `Assert.Equal(2, vessel.BurnedOffCount)` no
  llegó a evaluarse.
- Las mutaciones `if (false)` introducen `CS0162` en la compilación mutada; la base
  compila con cero avisos.
- No se corrió la suite completa.

## Key Learnings

- Las guardas reales muerden en el **primer punto de decisión**, no en la aserción
  cómoda: con `CanSpin` neutralizado, la rampa de `ArtificialGravity` sigue quieta
  (el cobro da `paid = 0`) y la prueba sólo muere en el booleano.
- `DockedTransfer` implementa la misma regla **tres veces** y cada copia cubre la
  mutación de las otras: una prueba de un solo punto no puede matarla, y esa
  redundancia da **seguridad de más**.
