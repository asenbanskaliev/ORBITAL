# Pruebas dientes de C-13: el test relativo del rechazo

Ítem 682. La tarjeta **C-13** de `analisis/c19/C19-CAMPANAS.md` decía
«bloqueada por decisión». El test **relativo** no depende de ninguna decisión y
no estaba escrito: los tres umbrales de atraque ya tienen motivo
(`PROCEDENCIA.md:133`) y dieciséis `DockingTests` no afirman ninguno de los tres
valores. Esta unidad escribe sólo la parte que `D-13` no bloquea.

## Qué prueba y qué no

`CampaignC13Tests.CadaCondicionDeAtraque_Sola_ProduceRechazoConSuMotivo` hace
fallar **una sola** condición por caso, con las otras dos holgadas, y exige que
`DockingRules.Evaluate` marque exactamente una condición como fallida y que
`DockingRules.CanDock` rechace con el motivo de esa condición. Hay un control
positivo: con las tres holgadas, atraca y el motivo es vacío.

Las sondas son la **mitad y el doble** del número publicado (2 m, 2 m/s, 10°:
1 m y 4 m, 4 m/s, 90°), escritas como literales para que un cambio de constante
confronte la prueba. **No afirma el valor de ningún umbral.**

## Hallazgo: el orden de rechazo no coincide

Si dos condiciones fallan a la vez, la regla y el HUD informan cosas distintas:

- `DockingRules.CanDock` evalúa puertos → velocidad → ángulo → distancia
  (`DockingRules.cs:111-133`).
- `Hud.Marks.DockingLine` evalúa distancia → velocidad → ángulo
  (`Hud.Marks.cs:141-160`).

Por eso el test aísla una sola condición: así el motivo es inequívoco. La
inconsistencia queda registrada, no corregida; cambiarla es otra unidad.

## Tabla de bordes: pendiente de firma de `D-13`

No se escribe, porque congelaría una decisión ajena. El texto exacto que habría
que probar cuando `D-13` se firme:

`text
distancia  1.99 / 2.01 m     contra MaxDistance = 2.0      (DockingRules.cs:49)
v_rel      1.99 / 2.01 m/s   contra MaxRelativeSpeed = 2.0  (DockingRules.cs:52)
ángulo     9.9° / 10.1°      contra MaxAngleError = 10°     (DockingRules.cs:55)
`

El ángulo se monta con `Angle₁ = 0` y `Angle₂ = π + θ`, porque la comparación es
el valor absoluto de la diferencia entre `Angle₁` y `Angle₂ + π`
(`DockingRules.cs:87`). Los seis puntos son los de `C19-CAMPANAS.md:939-943`.

## Mutación

| suite | prueba | mutación | rojo observado | restitución | veredicto |
|---|---|---|---|---|---|
| CampaignC13Tests | CampaignC13Tests.CadaCondicionDeAtraque_Sola_ProduceRechazoConSuMotivo | `MaxDistance = 2.0` → `4.0` en `Physics/DockingRules.cs:49` | FALLO en `CampaignC13Tests.cs:114`: `la sonda de distancia 4 m tendría que exceder el umbral 4 m` / `Con error! - Con error: 1, Superado: 0, Omitido: 0, Total: 1` | archivo restituido a `MaxDistance = 2.0`; SHA-256 idéntico antes y después (`06DEC651…DD659`); test enfocado verde otra vez | muerde |

La mutación sube el umbral hasta la sonda de distancia: la única condición que
debe fallar deja de fallar y el control de la sonda la delata. El archivo de
`src/` se restituyó byte a byte; el SHA-256 coincidió.

## Evidencia literal

`text
dotnet test <repo>-worktrees\ors-c13-test\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~CampaignC13"
  (sin mutación)  Correctas! - Con error: 0, Superado: 1, Omitido: 0, Total: 1
  (mutado)        Con error! - Con error: 1, Superado: 0, Omitido: 0, Total: 1
  (restituido)    Correctas! - Con error: 0, Superado: 1, Omitido: 0, Total: 1
`

## Key Learnings

- El test relativo se puede escribir hoy porque sólo depende de la regla de
  rechazo; el número queda para `D-13`.
- Aislar una condición es lo que vuelve legible el motivo: con dos fallando, el
  orden de `DockingRules` y el de `Hud.Marks` discrepan.
- Escribir las sondas como literales (no leyendo la constante) es lo que hace
  que un cambio de umbral confronte la prueba.
