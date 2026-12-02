# Dientes de cinco pruebas de carrera y persistencia (décima tanda)

> **Recuperado el 29/11/2026.** El agente terminó el trabajo y lo informó, pero su
> archivo no llegó a entrar en el commit: se agregó con un `pathspec` que no existía
> y el worktree se borró con el informe todavía sin versionar. Esta versión se
> reconstruyó **desde el informe del agente**, que traía las cinco mutaciones, sus
> líneas de rojo y el hash de `src/`. Los números son los que él observó; no se
> volvieron a correr.

Método: mutación mínima en `src/Ors.Core/`, `dotnet build`, `--filter` a una sola
prueba, observar el rojo con su línea, restaurar, recompilar y confirmar verde.

## Muerden 5 de 5

| # | prueba | mutación (archivo:línea) | corrida |
|---|---|---|---|
| 1 | `CareerTests` — carga de una carrera guardada | `CareerState.cs:118` `Funds = stored.Funds` → `= 0` | FALLÓ en `CareerTests.cs:232` (Expected 1615, Actual 0) |
| 2 | `PersistenceTests` — etapa activa | `SaveGame.cs:530` `RestoreActiveStage(save.Vessel.ActiveStageIndex)` → `(0)` | FALLÓ en `PersistenceTests.cs:100` (Expected 1, Actual 0) |
| 3 | `PersistenceTests` — ángulo | `SaveGame.cs:547` `save.Angle` → `0.0` | FALLÓ en `PersistenceTests.cs:148` (el ángulo cargado 0 no coincide con 0,375) |
| 4 | `CareerTests` — compra repetida | `CareerRules.cs:148-151`, guard «ya está desbloqueada» eliminado | FALLÓ en `CareerTests.cs:141` (Expected False, Actual True) |
| 5 | `CareerTests` — saldo insuficiente | `CareerState.cs:172` `amount < 0 \|\| Funds < amount` → `amount < 0` | FALLÓ en `CareerTests.cs:44` (Expected False, Actual True) |

Cierre tras restaurar: `Correctas! - Con error: 0, Superado: 5, Omitido: 0, Total: 5`.
`src/` con hash agregado idéntico antes y después (89 archivos fuente, sin `obj/`
ni `bin/`).

## Límites de esta tanda

- Las cinco mutaciones son del lado de **lectura o regla**: no se comprobó si un
  defecto de `Capture`/`ToJson` se cancela consigo mismo en estas pruebas.
- No se corrió la suite completa; la verificación es la de cada filtro.

## Key Learnings

- La persistencia de carrera tenía el mismo hueco que la de vuelo: **una sola
  mutación de carga la tumba por fondos**. El saldo es lo que fija el número, no
  la lista de desbloqueos.
- Quitar el guard de idempotencia mata la prueba por la **rama positiva**
  (`Success` verdadero), no por el texto del rechazo: el `Assert.False` sostiene la
  regla y los `Assert.Contains` sólo la describen.
- Incluir `obj/`/`bin/` en un hash agregado de `src/` convierte «idéntico» en una
  mentira: basta una compilación para que el conteo salte de 89 a 92 archivos.
