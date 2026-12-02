# C00A — Dueño de las once filas P1 sin tarea ni bloqueo (ítem 599)

Este informe cierra el motivo 2 de la validación C18 (§4 y hallazgo H3): once
filas P1 del inventario no tenían ni tarea cerrada ni bloqueo escrito. No crea
unidades nuevas: para cada fila lee su riesgo en `analisis/c00a/matriz-riesgos.csv`,
su tarea y dependencias en `analisis/c00a/plan-tareas.json`, y decide si es
**tarea**, **bloqueo** o **decisión del propietario**.

Fecha: 01/12/2026. Árbol: `<repo>-worktrees\ors-cifras-599`.

## Cifras medidas

Cada comando se ejecutó en primer plano, con ruta absoluta al `.csproj` del
worktree.

- `dotnet build Ors.slnx`: `Compilación correcta.` · `1 Advertencia(s)` · `0 Errores`.
- `dotnet test …Ors.Core.Tests.csproj --no-build`:
  `Correctas! - Con error:     0, Superado:  1148, Omitido:     0, Total:  1148, Duración: 2 s - Ors.Core.Tests.dll (net8.0)`
- `dotnet test … --list-tests`: **1148** casos en **149** suites (agrupando por el
  cuarto segmento del nombre completo).
- `pwsh tools/cobertura-mutacion.ps1 -ListaTests …`:
  `suites:  149` · `pruebas (filas de --list-tests): 1148` · `suites con auditoria: 148 / 149` ·
  `suites sin auditoria: 1` (`GravedadDeContactoTests`, 3 casos) ·
  `pruebas auditadas: 449 de 1148 (39,1 %)` ·
  `449 auditadas + 696 en suites auditadas sin auditar + 3 en suites sin auditar = 1148   [OK]`.
- `pwsh tools/verify.ps1 -ListarEscenas`: **28** líneas
  (`--autotest`, `--menu-test`, `--pause-test`, `--burn-test`, `--moon-test`,
  `--node-test`, `--band-test`, `--transfer-test`, `--system-test`, `--design-test`,
  `--abort-test`, `--eva-test`, `--mixed-test`, `--hud-test`, `--revert-test`,
  `--teleport-test`, `--base-test`, `--save-test`, `--fleet-test`, `--mar-test`,
  `--career-test`, `--perf-test`, `--editor-test`, `--click-test`, `--color-test`,
  `--world-test`, `--hub-test`, `--f9-test`).

## Cómo se lee cada decisión

- **tarea**: una unidad de prueba o verificación puede cerrarla; se nombra el ítem
  del plan (`T-Cxx-yy`) que la haría.
- **bloqueo**: depende de otra unidad que todavía no está resuelta; se nombra el
  motivo y quién lo desbloquea.
- **decisión del propietario**: el riesgo exige decidir producto (balance,
  compatibilidad de datos o alcance de la capa), y no se puede escribir la prueba
  sin esa decisión.

## Las once filas

| Riesgo | Qué es | Por qué no tiene tarea | Decisión |
| --- | --- | --- | --- |
| **R06** | `SolarSystemLoader` debe rechazar sin construir un sistema parcial un archivo con versión distinta, cuerpo vacío, código repetido o jerarquía inválida. El hueco es que no hay fuzz de `sistema.json` (truncado, bytes cambiados o tipos incorrectos). | El plan define **T-C15-01** (fuzz, sin dependencias) pero ninguna unidad la ejecutó; `SolarSystemLoaderTests` (27 casos) cubre entradas elegidas a mano, no mutadas. | **tarea — T-C15-01**: corpus de entradas válidas, truncadas, incorrectas y extremas; ninguna produce excepción no controlada ni estado no finito; semilla y corpus registrados. |
| **R09** | El catálogo debe tener 30 piezas con id único y valores que coincidan con la tabla de referencia. El hueco es que no hay guarda automática; la comparación fue manual yba que falle ante cualquier divergencia contra la referencia, pero el catálogo diverge hoy en 12 magnitudes y el informe de divergencias «mide; no corrige». Escribir la guarda exige decidir antes si esas 12 divergencias son defectos a corregir (cambia el balance) o diferencias aceptadas que la prueba debe codificar. | **decisión del propietario**: decidir si el catálogo se alinea con la referencia o si las 12 divergencias se aceptan. Después de esa decisión, **T-C14-07** es la tarea que escribe la guarda. |
| **R10** | `PartStructure` sólo une una pieza a una cara libre y a un vecino de la misma rejilla; la nave es el componente conexo del módulo de mando. El hueco es que no hay generación aleatoria de rejillas ni propiedad sobre el recorte al componente conexo. | **T-C15-02** (fuzz, sin dependencias) está definida pero no ejecutada; `StructureTests` (86 líneas) y `PartIntegrityTests` (191) cubren casos elegidos. | **tarea — T-C15-02**: rejillas aleatorias producen una estructura válida o un rechazo con motivo, y el componente conexo del mando es la nave. |
| **R11** | Una zona sólo ofrece acciones válidas para el estado actual y el rechazo no muta nada. El hueco es que la matriz completa estado × acción no está cubierta; sólo los casos que eligió el autor. | **T-C14-08** (tabla, sin dependencias) está definida pero no ejecutada; las suites `*ZoneTests`/`*ActionTests` cubren ejemplos sueltos. | **tarea — T-C14-08**: tabla completa de estados por acciones ofrecidas, una aserción por celda y el motivo exacto del rechazo. |
| **R17** | En un choque el momento lineal total se conserva y la restitución es una constante declarada. El hueco es que la restitución no se afirma con un valor independiente; la fila del momento tiene diente corto. | **T-C14-13** (propiedad, sin dependencias) está definida pero no ejecutada; `VesselCollisionTests` muerde la conservación del momento pero no fija la restitución. | **tarea — T-C14-13**: momento total conservado y coeficiente de restitución con valor esperado calculado aparte. |
| **R23** | Comprar exige fondos; un premio no positivo ni finito se rechaza sin tocar el estado; el saldo nunca queda negativo. El hueco es que no hay propiedad de conservación de fondos entre premio y gasto. | **T-C14-16** (propiedad, sin dependencias) está definida pero no ejecutada; `CareerEconomyGuardTests` cubre los rechazos, no la conservación. | **tarea — T-C14-16**: `saldo_final = saldo_inicial + premios - gastos` sobre una secuencia aleatoria de compras y premios, y saldo nunca negativo. |
| **R29** | Toda clave usada existe en los dos idiomas; una clave faltante se ve como clave y no como cadena vacía. El hueco es que las claves usadas en `game/` no se cruzan contra la tabla; sólo los autotests de escena (Godot). | **T-C14-18** (estática, sin dependencias) está definida pero no ejecutada; `LocalizationTests` y `TextosConUnSoloDuenoTests` fijan familias nombradas, no todas las claves. | **tarea — T-C14-18**: un lector de `game/Scripts/*.cs` extrae las claves literales y falla si alguna no existe en las dos tablas; se ejecuta en `dotnet test` (el mismo recurso de fuente que usa `GravedadDeContactoTests`). |
| **R34** | El HUD sólo lee del simulador y cada línea cabe en 1280 px; el peor ancho tiene tope explícito. El hueco es que sin Godot no hay medición de ancho; `--hud-test` no entra en `--list-tests`. | **T-C13-07** (revisión) depende de **T-C13-05 (R32)**, que sigue sin decisión: no existe proyecto de pruebas para `Ors.Game`, así que el ancho sólo se mide en la escena. | **bloqueo**: depende de **T-C13-05 / R32** (inventario y decisión de qué parte de `game/` puede moverse a `Ors.Core` con prueba). Lo desbloquea quien resuelva R32. |
| **R35** | La validación de estructura del editor se delega en `PartStructure` y la paleta coincide con `PartCatalog.All`. El hueco es que no hay prueba de núcleo del estado del editor; todo pasa por la escena. | **T-C13-08** (revisión) depende de **T-C13-05 (R32)**, sin decisión; sin proyecto de pruebas de `Ors.Game`, el estado del editor sólo se ejerce con `--editor-test`. | **bloqueo**: mismo motivo que R34 (**T-C13-05 / R32**). Lo desbloquea quien resuelva R32. |
| **R37** | `verify.ps1` devuelve 0 sólo si build, suite y escenas pasan; sin Godot falla y enumera lo que no corrió. El hueco es que no hay prueba del propio verificador; su comportamiento se sostiene por revisión. | **T-C16-04** (ejemplo, sin dependencias) está definida pero no ejecutada; el script no tiene ninguna prueba propia (columna `pruebas_existentes` de `matriz-riesgos.csv`), así que los casos hay que construirlos dentro de la propia tarea. | **tarea — T-C16-04**: casos que demuestran el código de salida (build roto, suite rota, escena con `ERROR:`, escena colgada y Godot ausente), sobre una copia de scratch fuera del árbol. |
| **R44** | A un archivo que le falta un bloque se le aplica el valor de fábrica y nunca impide jugar. El hueco es que no hay tabla de campos obligatorios por archivo y versión; cada prueba cubre el campo que su unidad agregó. | **T-C14-20** (tabla) depende de **T-C13-03 (R20)**, que espera decisión del propietario (opciones A/B, ninguna aplicada): la política de versión por archivo decide qué campos son obligatorios. | **bloqueo**: depende de **T-C13-03 / R20**. Lo desbloquea el propietario al decidir R20; después, **T-C14-20** escribe la tabla y sus pruebas. |

## Fuera de esta tabla

`R16`, `R21` y `R36` no figuran entre las once porque ya tienen una mitad con
tarea declarada y cerrada en el plan (`T-C14-12`, `T-C14-14` y `T-C16-03`); su
mitad abierta se registra en `analisis/C18-VALIDACION.md` §4 y no se reclasifica
aquí. `R20` y `R25`/`R18` ya figuran como decisión del propietario, y `R32` como
bloqueo estructural, en la misma validación.
