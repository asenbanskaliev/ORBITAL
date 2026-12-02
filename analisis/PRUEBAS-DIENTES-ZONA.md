# Pruebas con dientes: zona de reparación

Verificación por mutación de las tres pruebas de la zona de reparación
(`BaseRepairZoneTests`), las últimas del diseño de bases que quedaban sin
auditar. Una prueba **muerde** si falla al neutralizar la regla que dice
verificar; si sigue verde con la regla desactivada, existe, compila y no mide
nada.

El encargo agrega una pregunta aparte: si estas pruebas cubren el cambio del
ítem 73 (`TODO.md`), según el cual la zona ahora exige que la visitante esté en
condiciones. La respuesta corta es **no**, y la sección «Cobertura del ítem 73»
muestra la mutación que lo demuestra.

## Método

Por cada prueba:

1. Se leyó la prueba y la regla que declara verificar en `BaseRules`
   (`HasDamagedParts`, `Repair`) y en `ActivationZones` (`BaseZone`,
   `ClosestVisitor`, `TryActivate`).
2. Se neutralizó la regla con el cambio mínimo: un `return` cambiado, una rama
   forzada, una perilla en cero, un cobro anulado. Sin tocar las aserciones.
3. Se corrió **sólo esa prueba**, con
   `dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj --filter "FullyQualifiedName~<Método>"`,
   una corrida por mutación. La suite completa no se ejecutó.
4. Se restauró el código y se repitió la misma corrida para confirmar que
   vuelve a verde.
5. Al terminar, `git status --short` y `git diff --stat` no muestran cambios: el
   árbol quedó idéntico al de partida, sin mutaciones ni sondas.

Las tres pruebas estaban verdes antes de empezar y volvieron a verde después de
cada restauración.

## Resumen

**Tres de tres pruebas muerden.** Ninguna quedó verde con su regla neutralizada.
Pero **ninguna de las tres cubre el cambio del ítem 73**: con la preferencia por
la visitante servible anulada, las tres siguen verdes.

| # | Prueba | Regla mutada | Mutación aplicada | Corrida | Veredicto |
|---|--------|--------------|-------------------|---------|-----------|
| 1 | `ConUnClienteDanado_LaZonaOfreceReparar` | `HasDamagedParts` elige la rama de reparación de `BaseZone` | `return false;` en `HasDamagedParts` (`src/Ors.Core/Physics/BaseRules.cs:206`) | `FALLÓ` (`Assert.Equal` en línea 152: esperado `RepairFromBase`, obtuvo `RefuelFromBase`) | **Muerde** |
| 2 | `ConUnClienteDanado_LaZonaOfreceReparar` | La rama inversa: cliente sano, la misma zona ofrece reabastecer | `return true;` en `HasDamagedParts` (`BaseRules.cs:206`) | `FALLÓ` (`Assert.Equal` en línea 158: esperado `RefuelFromBase`, obtuvo `RepairFromBase`) | **Muerde** (la prueba pinnea las dos ramas) |
| 3 | `AlRepararPorLaZona_LaIntegridadSubeYLaBaseGastaBateria` | `Repair` devuelve integridad | `RepairIntegrityPerSecond = 0.0` (`BaseRules.cs:337`) | `FALLÓ` (`Assert.True(TryActivate)` en línea 180: el toque no repara nada) | **Muerde** |
| 4 | `AlRepararPorLaZona_LaIntegridadSubeYLaBaseGastaBateria` | La base paga la reparación con batería | `powerSpent = 0.0` en lugar de `DrainPower(...)` (`BaseRules.cs:435`) | `FALLÓ` (`Assert.Equal(118.0, PowerStored)` en línea 189: obtuvo 120) | **Muerde** |
| 5 | `AlRepararPorLaZona_LaIntegridadSubeYLaBaseGastaBateria` | El rechazo por batería agotada conserva su texto | `if (false && !(baseVessel.PowerStored > 0))` (`BaseRules.cs:423`) | `FALLÓ` (`Assert.Equal("la base no tiene energía", …)` en línea 201: obtuvo `""`) | **Muerde** |
| 6 | `ConUnClienteSanoYConCombustibleBajo_LaZonaOfreceReabastecer` | `HasDamagedParts` elige la rama de reabastecimiento con el cliente sano | `return true;` en `HasDamagedParts` (`BaseRules.cs:206`) | `FALLÓ` (`Assert.Equal` en línea 223: esperado `RefuelFromBase`, obtuvo `RepairFromBase`) | **Muerde** |
| 7 | `ConUnClienteSanoYConCombustibleBajo_LaZonaOfreceReabastecer` | El reabastecimiento mueve combustible de verdad | `BaseRules.Refuel(baseSimulator, client, 0.0)` (`src/Ors.Core/Parts/ActivationZone.cs:615`) | `FALLÓ` (`Assert.True(TryActivate)` en línea 226: motivo `"la cantidad tiene que ser positiva"`) | **Muerde** |
| 8 | Las tres | Preferencia por la visitante **servible** al elegir cliente (ítem 73) | Se quitó `&& BaseRules.CanServe(baseSimulator, candidate, out _)` (`ActivationZone.cs:710`) | Las tres `SIGUIERON VERDE` | **No cubre el ítem 73** |

Ninguna de las tres pruebas necesitó una aserción adicional para morder su
propia regla: todas distinguen la regla presente de la regla ausente con al
menos una aserción exacta. La carencia está en la cobertura del ítem 73, no en
la fuerza de las aserciones existentes.

## Detalle por prueba

### 1. `ConUnClienteDanado_LaZonaOfreceReparar` — muerde

**Regla declarada.** Con una visitante que tiene una pieza unida dañada, la zona
del módulo de base ofrece `RepairFromBase` con el nombre `"Reparar desde base"`;
con la misma visitante sana, la misma zona ofrece `RefuelFromBase`. La decisión
es una sola línea de `BaseZone`:

`csharp
return BaseRules.HasDamagedParts(client.Vessel)
    ? new ActivationZone(part, RepairName, ActivationAction.RepairFromBase): new ActivationZone(part, RefuelName, ActivationAction.RefuelFromBase);
`

**Mutación A.** `HasDamagedParts` devolvió siempre `false`:

`csharp
return false; // en BaseRules.cs:206
`

**Resultado A.** `FALLÓ` en la línea 152: la zona ofreció `RefuelFromBase` con
la pieza a 0.4 de integridad. La prueba nombra la reparación y la primera
aserción la distingue de su vecina, no sólo de un valor por defecto.

**Mutación B.** Se invirtió la mutación: `HasDamagedParts` devolvió siempre
`true`.

**Resultado B.** `FALLÓ` en la línea 158: la segunda mitad de la prueba exige
`RefuelFromBase` con la integridad restaurada a 1.0 y obtuvo `RepairFromBase`.
La prueba cubre **las dos ramas** de la convivencia reparar/reabastecer en un
solo método; no hace falta una prueba aparte para la rama sana.

**Restauración.** Verde de nuevo (1 superada) las dos veces.

### 2. `AlRepararPorLaZona_LaIntegridadSubeYLaBaseGastaBateria` — muerde

**Regla declarada.** Un toque sobre la zona de reparación equivale a 10 s de
servicio: la integridad sube 0.2 (de 0.4 a 0.6), la base paga 2 unidades de
batería (de 120 a 118), el anclaje y el modo de la visitante no cambian, y con
la batería agotada el toque no repara nada y devuelve el motivo de
`BaseRules.Repair`.

**Mutación A (la reparación en cero).** Se puso la perilla en cero:

`csharp
public const double RepairIntegrityPerSecond = 0.0; // en BaseRules.cs:337
`

**Resultado A.** `FALLÓ` en la línea 180, en `Assert.True(TryActivate(...))`, con
el motivo vacío. `TryRepairFromBase` devuelve
`result.IntegrityRepaired > 0.0`, así que una reparación nula convierte el toque
en un fracaso silencioso: la prueba lo detecta por el éxito del toque antes de
llegar a los números.

**Mutación B (la base no cobra).** Se dejó la reparación intacta y se anuló el
cobro:

`csharp
double powerSpent = 0.0; // en lugar de DrainPower(toRepair * RepairPowerPerIntegrity)
`

**Resultado B.** `FALLÓ` en la línea 189: la integridad subió a 0.6 pero la
batería quedó en 120 cuando la prueba exige 118. La mitad «gasta batería» del
nombre está pinneada por su propia aserción, no de rebote.

**Mutación C (el texto del rechazo).** Se anuló la guarda de energía de `Repair`:

`csharp
if (false && !(baseVessel.PowerStored > 0))
`

**Resultado C.** `FALLÓ` en la línea 201: el segundo toque siguió devolviendo
`false` (presupuesto 0, `IntegrityRepaired` 0), pero con motivo vacío en lugar
de `"la base no tiene energía"`. La prueba compara el texto exacto de la regla,
no sólo el booleano.

**Restauración.** Verde de nuevo (1 superada) después de cada mutación.

**Observación de método.** `HasDamagedParts` lo comparten la zona y `Repair`, así
que mutarlo golpea dos reglas a la vez; por eso la prueba 2 se auditó con
mutaciones dentro de `Repair` y no de `HasDamagedParts`, para no confundir «la
zona eligió mal» con «la reparación no reparó».

### 3. `ConUnClienteSanoYConCombustibleBajo_LaZonaOfreceReabastecer` — muerde

**Regla declarada.** Con la visitante sana y el tanque vacío, la zona ofrece
`RefuelFromBase` con el nombre `"Reabastecer desde base"`, y activarla llena el
tanque hasta la capacidad total.

**Mutación A.** `HasDamagedParts` devolvió siempre `true`:

`csharp
return true; // en BaseRules.cs:206
`

**Resultado A.** `FALLÓ` en la línea 223: la zona ofreció `RepairFromBase` a una
visitante entera. La convivencia se mide por el lado que a esta prueba le toca:
la reparación no le roba el toque al reabastecimiento cuando no hay nada que
reparar.

**Mutación B.** Se pidió un trasvase de cantidad cero, que deja la zona y el
nombre intactos y rompe sólo el movimiento:

`csharp
TransferResult result = BaseRules.Refuel(baseSimulator, client, 0.0);
`

**Resultado B.** `FALLÓ` en la línea 226 con el motivo
`"la cantidad tiene que ser positiva"`: la parte de extremo a extremo (el
combustible termina en la visitante) no depende sólo de la aserción del nombre.

**Restauración.** Verde de nuevo (1 superada) las dos veces.

## Cobertura del ítem 73

**Qué cambió.** La elección de la nave cliente pasó a preferir, en una sola
pasada por la flota, la visitante más cercana que `BaseRules.CanServe` acepte, y
sólo cae a la más cercana del mismo cuerpo y después a la más cercana de
cualquier cuerpo para producir un motivo concreto:

`csharp
if (distance < servableDistance && BaseRules.CanServe(baseSimulator, candidate, out _))
`

**Por qué las tres pruebas no lo ven.** Las tres arman la flota con **una sola**
visitante (`Fleet(baseSimulator.World, baseSimulator, clientSimulator)`). Con una
sola candidata, las tres preferencias de `ClosestVisitor`
(`servable ?? sameBody ?? anyBody`) devuelven la misma nave, así que quitar el
filtro `CanServe` es indistinguible: **las tres siguieron verdes** con la regla
anulada (fila 8). El ítem 73 es una regla de **selección entre varias** naves;
una flota de una no puede medirla.

**Sonda A: visitante fuera de alcance.** Se cambió temporalmente `Served(3.0)`
por `Served(8.0)` en la prueba 3. Las aserciones de la zona (líneas 223 y 224)
**pasaron**: la zona siguió ofreciendo `RefuelFromBase`, y el fallo llegó recién
en el `TryActivate` de la línea 226 con `"está a 8.0 m y el máximo es 5 m"`. Es
decir: en este árbol alejar a la visitante **no** devuelve el suelte, que es
exactamente lo que el `TODO.md` ítem 73 describe como pendiente y sigue marcado
sin cerrar. El cambio aplicado hoy sólo ordena la elección entre varias naves;
no exige, para ofrecer servicio, que la visitante esté en condiciones.

**Sonda B: el escenario que sí pinnea el cambio.** Se agregó temporalmente a la
prueba 3 una segunda visitante **más cercana y en vuelo** (`FlightMode.Physics`
a 2 m), dejando la servible a 3 m, con la misma aserción de siempre
(`TryActivate` verdadero y el tanque de la servible lleno):

- Con el código actual: **verde**. `ClosestVisitor` eligió la servible a 3 m
  pese a la más cercana en vuelo.
- Con `&& BaseRules.CanServe(...)` quitado: `FALLÓ` en el `TryActivate` con
  `"la nave visitante no está apoyada en el suelo"`, porque la zona intentó
  servir a la nave en vuelo.

**Aserciones que volverían significativa la cobertura del ítem 73** (no se
aplicaron; el encargo pide no arreglar):

1. **Selección (lo que el código ya hace):** en la flota, una visitante más
   cercana pero no servible (en vuelo, o en otro cuerpo) y una servible más
   lejos; la prueba debe exigir que el servicio se aplique a la servible (masa
   de combustible o integridad en la servible, y la no servible intacta). El
   `Assert.True(TryActivate)` y el `Assert.Equal(capacity, client.FuelMass)` que
   ya existen bastan **si el escenario tiene dos naves**; verificado con la
   sonda B.
2. **Condición para ofrecer servicio (lo que el código todavía no hace):** con
   una única visitante fuera de alcance, `Assert.Equal(ActivationAction.ReleaseBase, zone.Action)`
   y `Assert.Equal("Soltar base", zone.Name)`. Hoy esa aserción **falla** (la
   zona ofrece reabastecer), lo que confirma que la mitad del ítem 73 que pide
   «con visitante fuera de alcance la zona vuelve a ofrecer soltar» no está
   implementada en este árbol.

## Límites de esta auditoría

- Se aplicaron entre una y tres mutaciones por prueba, siempre dentro de la
  regla que la prueba nombra. No se recorrieron todas las guardas de
  `BaseRules`; por ejemplo `MaxServiceDistance`, el apoyo de la visitante y el
  cuerpo central tienen sus propias pruebas en `BaseServeTests`, fuera de este
  encargo.
- Las pruebas comparten los ayudantes `Served`, `LandedAt` y `FillTank`. Si esos
  ayudantes dejasen de producir el estado que dicen (apoyo, distancia), varias
  pruebas podrían caer a la vez, pero este método no lo detecta porque muta la
  regla, no el ayudante.
- La fila 8 y las dos sondas del ítem 73 no son auditorías de una prueba contra
  su regla: son pruebas de cobertura de un cambio. La sonda B requirió modificar
  temporalmente el escenario de la prueba 3 y se restauró; no se dejó ninguna
  aserción nueva.
- El texto del motivo se auditó sólo en la rama de energía agotada (fila 5). Las
  ramas de `CanServe` ya estaban auditadas en `PRUEBAS-DIENTES-BASES.md`.

## Key Learnings

- **Una prueba de selección necesita más de un candidato.** El ítem 73 cambia
  *cuál* nave se elige; con una flota de una sola visitante la mutación es
  invisible aunque la prueba sea correcta y muerda su propia regla. La cobertura
  no se mide por cantidad de aserciones sino por el escenario: sin un competidor
  no servible, la preferencia no tiene contra qué compararse.
- **Mutar la rama, no el predicado compartido, cuando el predicado es de dos.**
  `HasDamagedParts` decide la zona y la reparación al mismo tiempo. Mutarlo
  prueba que la zona cambió de acción, pero no dice nada de si `Repair` reparte
  bien. Las preguntas «eligió mal» y «reparó mal» se separan mutando cada una en
  su lugar.
- **`IntegrityRepaired > 0` como condición de éxito adelanta el diagnóstico.** La
  reparación en cero hace fallar el `Assert.True(TryActivate)` de la línea 180
  antes de llegar a los números; las aserciones numéricas quedan ocultas hasta
  que se muta sólo el cobro. Una falla en la primera aserción no prueba que las
  siguientes midan: hay que aislar la mutación para saberlo.
- **El texto del motivo es lo que distingue un rechazo de un no-op.** Con la
  guarda de energía anulada, `TryActivate` siguió devolviendo `false` y un motivo
  vacío; sólo la comparación exacta con `"la base no tiene energía"` detecta que
  la regla desapareció. Un `Assert.False` a secas habría seguido verde.
- **Una prueba que pinnea dos ramas en el mismo método muere en la primera.** La
  prueba 1 falla en la línea 152 con una mutación y en la 158 con la inversa:
  cubre las dos ramas, pero el mensaje de fallo siempre habla de la primera. Al
  leer un `FALLÓ` conviene preguntarse qué aserciones posteriores nunca se
  evaluaron.

## Corrección del 29/11/2026 (padre)

La sonda A se hizo sobre un árbol anterior al arreglo del ítem 73. Con el código vigente,

ServableVisitor devuelve 
ull cuando la única visitante está fuera de alcance, y la zona
ofrece «Soltar base»: la verificación directa sobre el árbol actual lo confirma.

La mutación «quitar CanServe del filtro» **sí está cubierta**, pero por las dos pruebas que
gregó ese arreglo en BaseServeTests (ConLaVisitanteFueraDeAlcance_… y
ConLaVisitanteEnOtroCuerpo_…), no por las tres de la zona de reparación que audita este
informe. Corrida observada: con el filtro quitado, 2 con error / 11 superadas.

La conclusión que sigue en pie: **una regla de selección necesita más de un candidato**. Las
	res pruebas auditadas tienen una sola visitante y por eso no distinguen la preferencia; el
scenario de dos candidatas (la más cercana no servible, la servible más lejos) sigue
siendo la aserción que falta.
