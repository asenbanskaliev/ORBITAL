# Pruebas con dientes: bases

Verificación por mutación de las seis pruebas del diseño de bases, las más
nuevas del proyecto y sin auditoría previa. Una prueba **muerde** si falla al
neutralizar la regla que dice verificar; si sigue verde con la regla
desactivada, existe, compila y no mide nada.

## Método

Por cada prueba:

1. Se leyó la prueba y la regla que declara verificar en
   `BaseRules`, `ActivationZones` o `SaveGameService`.
2. Se neutralizó la regla con el cambio mínimo: una condición a `false`, un
   `return` cambiado, una asignación anulada. Sin tocar las aserciones.
3. Se corrió **sólo esa prueba**, con
   `dotnet test --filter "FullyQualifiedName~<Clase>.<Método>"`, una corrida por
   caso. La suite completa no se ejecutó.
4. Se restauró el código y se repitió la misma corrida para confirmar que
   vuelve a verde.
5. Al terminar, `git diff --stat` y `git status --short` no muestran cambios:
   el árbol quedó idéntico al de partida, sin mutaciones.

Las seis pruebas estaban verdes antes de empezar y volvieron a verde después de
cada restauración.

## Resumen

**Seis de seis pruebas muerden.** Ninguna quedó verde con su regla neutralizada.

| # | Prueba | Regla mutada | Mutación aplicada | Corrida | Veredicto |
|---|--------|--------------|-------------------|---------|-----------|
| 1 | `BaseAnchorTests.UnaNaveApoyadaConBaseYMandoSeAncla` | `CanAnchor` exige un módulo de mando unido | `if (false && !vessel.Parts.Any(... PartCategory.Command))` en `src/Ors.Core/Physics/BaseRules.cs:141` | `FALLÓ` (`Assert.False` en línea 169, con la nave sin mando) | **Muerde** |
| 2 | `BaseActionTests.AlAnclar_LaNaveQuedaAncladaYLaZonaOfreceSoltar` | Anclada y sin visitante, la zona del módulo ofrece soltar | El `return` final de `BaseZone` pasó de `(ReleaseName, ReleaseBase)` a `(AnchorName, AnchorBase)` (`src/Ors.Core/Parts/ActivationZone.cs:282`) | `FALLÓ` (`Assert.Equal` de `ActivationAction` en línea 99) | **Muerde** |
| 3 | `BaseSaveTests.UnaNaveAnclada_SeGuardaAncladaYSeCargaAnclada` | `Capture` escribe `IsAnchored` cuando la nave está anclada | `save.Vessel.IsAnchored = null;` en `src/Ors.Core/Persistence/SaveGame.cs:369` | `FALLÓ` (`Assert.Contains("\"IsAnchored\": true")` en línea 81) | **Muerde** |
| 4 | `BaseServeTests.LaNaveVisitanteEnOtroCuerpo_EsRechazada` | `CanServe` rechaza a la visitante de otro cuerpo con su motivo propio | `if (false && !ReferenceEquals(baseSimulator.CurrentBody, clientSimulator.CurrentBody))` en `src/Ors.Core/Physics/BaseRules.cs:242` | `FALLÓ` (`Assert.Equal` del motivo en línea 307: obtuvo `"está a 141.0 m y el máximo es 5 m"`) | **Muerde** |
| 5 | `BaseRepairTests.NoSeReparaUnaPiezaDesprendida` | `Repair` sólo repara piezas `Attached` | En el filtro de piezas dañadas se quitó `part.Attached &&` (`src/Ors.Core/Physics/BaseRules.cs:393`) | `FALLÓ` (`Assert.Equal(0.6, unida.Integrity)` en línea 204: quedó en 0.4) | **Muerde** |
| 6 | `BaseServeTests.LaZonaOfreceReabastecerConBaseAncladaYCercana` | Con base anclada y una visitante en la flota, la zona ofrece reabastecer | La condición de `BaseZone` pasó a `... && false)` en lugar de `ClosestVisitor(baseSimulator, fleet) is not null` (`src/Ors.Core/Parts/ActivationZone.cs:277`) | `FALLÓ` (`Assert.Equal(ActivationAction.RefuelFromBase, zone.Action)` en línea 240) | **Muerde** |

Ninguna prueba necesitó una aserción adicional: todas distinguen la regla
presente de la regla ausente con al menos una aserción exacta.

## Detalle por prueba

### 1. `UnaNaveApoyadaConBaseYMandoSeAncla` — muerde

**Regla declarada.** `BaseRules.CanAnchor` exige un módulo de base unido e
intacto **y** un módulo de mando unido; con el módulo de base solo, el rechazo
es `"la estructura no tiene módulo de mando"`.

**Mutación.** Se anuló la guarda del mando:

`csharp
if (false && !vessel.Parts.Any(part => part.Attached
                              && part.Definition.Category == PartCategory.Command))
`

**Resultado.** `FALLÓ` en la línea 169, en la primera aserción de la prueba:
`Assert.False(BaseRules.CanAnchor(simulator, out string sinMando))` con la nave
que sólo tiene `base_core_2x2`. La prueba recorre además el anclaje, la copia
que conserva la bandera y el suelte; la guarda del mando es la que la prueba
mide primero.

**Restauración.** Verde de nuevo (1 superada).

### 2. `AlAnclar_LaNaveQuedaAncladaYLaZonaOfreceSoltar` — muerde

**Regla declarada.** Después de anclar, la zona del módulo deja de ofrecer
`AnchorBase` y pasa a ofrecer `ReleaseBase` con el nombre `"Soltar base"`.

**Mutación.** El `return` final de `BaseZone` devolvió el estado sin anclar:

`csharp
return new ActivationZone(part, AnchorName, ActivationAction.AnchorBase);
`

**Resultado.** `FALLÓ` en la línea 99: la zona siguió ofreciendo
`ActivationAction.AnchorBase` después del anclaje. Las aserciones previas
(`TryActivate` verdadero, `IsAnchored` verdadero) pasaron, porque el anclaje
ocurrió igual: lo que la mutación rompe es la transición de la zona, que es lo
que la prueba declara medir.

**Restauración.** Verde de nuevo (1 superada).

### 3. `UnaNaveAnclada_SeGuardaAncladaYSeCargaAnclada` — muerde

**Regla declarada.** El anclaje viaja como campo aditivo opcional de la nave:
`Capture` escribe `"IsAnchored": true` sólo si la nave está anclada y `Load` lo
restaura; la versión del formato no cambia.

**Mutación.** En `SaveGameService.Capture`:

`csharp
save.Vessel.IsAnchored = null;
`

**Resultado.** `FALLÓ` en la línea 81: el JSON ya no contiene
`"IsAnchored": true` aunque la nave está anclada. La prueba también cubre la
carga y el caso de la nave suelta que **no** debe escribir el campo, así que la
mutación de escritura la golpea sin necesidad de tocar `Load`.

**Restauración.** Verde de nuevo (1 superada).

### 4. `LaNaveVisitanteEnOtroCuerpo_EsRechazada` — muerde

**Regla declarada.** `CanServe` rechaza a la visitante que está en otro cuerpo
central, con el motivo `"la nave visitante está en otro cuerpo"`, antes de
evaluar apoyo y distancia.

**Mutación.** Se anuló la guarda del cuerpo:

`csharp
if (false && !ReferenceEquals(baseSimulator.CurrentBody, clientSimulator.CurrentBody))
`

**Resultado.** `FALLÓ` en la línea 307: el motivo pasó a ser
`"está a 141.0 m y el máximo es 5 m"`. La prueba mide el texto exacto del
rechazo, no sólo que se rechace, así que distingue "otro mundo" de "lejos".
Ninguna otra aserción de la prueba pasa a verde por accidente: el
reabastecimiento sigue sin mover combustible en los dos motivos.

**Restauración.** Verde de nuevo (1 superada).

### 5. `NoSeReparaUnaPiezaDesprendida` — muerde

**Regla declarada.** `Repair` reparte el presupuesto entre las piezas
`Attached` con integridad menor que 1; una pieza desprendida no se repara.

**Mutación.** Se quitó `part.Attached &&` del filtro de dañadas:

`csharp
damaged = client.Parts.Where(part => part.Integrity < 1.0)...
`

**Resultado.** `FALLÓ` en la línea 204. El presupuesto se gasta primero en la
pieza más dañada, que en la prueba es la desprendida (`probe_core` a 0.2): sube
a 0.4 y la unida (`tank_1x2` a 0.4) queda intacta, cuando la prueba exige 0.6.
La prueba mide el efecto observable (qué pieza cambió), no el filtro.

**Restauración.** Verde de nuevo (1 superada).

### 6. `LaZonaOfreceReabastecerConBaseAncladaYCercana` — muerde

**Regla declarada.** Con la base anclada y una visitante servible en la flota,
la zona del módulo ofrece `RefuelFromBase`; activarla llena el tanque de la
visitante con conservación exacta de combustible y masa, y un segundo toque
devuelve el motivo de la primitiva.

**Mutación.** Se anuló la condición de visitante en `BaseZone`:

`csharp
if (baseSimulator is not null
    && fleet is not null
    && false)
`

**Resultado.** `FALLÓ` en la línea 240: la zona volvió a ofrecer
`ReleaseBase` aunque había una visitante anclada, apoyada y a 3 m. Las
aserciones de conservación de combustible y masa no llegan a ejecutarse, pero la
prueba ya distingue la oferta correcta de la ausente.

**Restauración.** Verde de nuevo (1 superada).

## Límites de esta auditoría

- Se aplicó **una** mutación mínima por prueba, la más cercana a la regla que la
  prueba nombra. No se recorrieron todas las guardas de `BaseRules`: por
  ejemplo la distancia máxima (`MaxServiceDistance`) y el apoyo de la visitante
  los cubren pruebas de este mismo archivo que quedaron fuera del encargo.
- Las pruebas comparten ayudantes (`Served`, `LandedAt`, `FillTank`) que
  construyen el estado con `RestoreState`; si esos ayudantes dejasen de producir
  el estado que dicen (apoyo, distancia), varias pruebas podrían caer a la vez,
  pero este método no lo detecta porque muta la regla, no el ayudante.
- La mutación 4 no convierte el rechazo en un servicio: la separación entre
  Tierra y Luna en el mundo de prueba resultó de 141.0 m, así que el caso cae en
  el motivo de distancia. La prueba sigue midiendo lo que dice (el motivo del
  otro cuerpo), pero el escenario no demuestra que la distancia por sí sola
  bastaría para rechazar a una nave de otro cuerpo.

## Key Learnings

- Las aserciones de **texto exacto** del motivo son las que hacen morder a las
  pruebas de rechazo: `LaNaveVisitanteEnOtroCuerpo_EsRechazada` distingue "otro
  cuerpo" de "fuera de alcance" sólo porque compara la cadena completa, no un
  booleano.
- Una prueba de transición (anclar → la zona cambia de acción) muerde al mutar
  el `return` de la rama final, aunque las aserciones de estado anteriores sigan
  pasando. El valor está en la aserción de la acción ofrecida, no en la del
  resultado del anclaje.
- El campo aditivo opcional `IsAnchored` se audita por los dos lados: el caso
  anclado exige el campo en el JSON y el caso suelto exige su ausencia, así que
  una sola mutación de escritura no puede pasar desapercibida.
- En `Repair`, el orden "de la más dañada a la menos dañada" hace que quitar el
  filtro `Attached` produzca una pieza con la integridad equivocada; una prueba
  que sólo comparara `IntegrityRepaired` total habría seguido verde, porque el
  total no cambia al reparar la pieza equivocada.
- Ninguna de las seis pruebas dependió de la suite completa ni de otra prueba
  para fallar: cada mutación se detectó con `--filter` sobre un solo caso.
