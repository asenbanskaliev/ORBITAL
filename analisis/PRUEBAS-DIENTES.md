# Pruebas con dientes

Verificación por mutación de seis pruebas críticas (ítem 48 de `TODO.md`).

Una prueba **muerde** si falla al neutralizar la regla que dice verificar. Una
prueba que sigue verde con la regla desactivada no verifica nada: existe,
compila y da falsa confianza. Ya pasó una vez en este proyecto con la guarda de
`HasControl` del aborto, que estaba escrita y ninguna prueba medía.

## Método

Por cada prueba:

1. Se leyó la prueba y la regla que declara verificar.
2. Se neutralizó la regla con el cambio mínimo: comentar la guarda, devolver el
   valor sin condición, reemplazar el dato por una constante.
3. Se corrió **sólo esa prueba**, con
   `dotnet test --filter "FullyQualifiedName~<Nombre>"`, un caso por corrida.
   La suite completa no se ejecutó.
4. Se restauró el código y se repitió la corrida `--filter` para confirmar que
   vuelve a verde.
5. Al terminar, `git status --short` y `git diff` no muestran cambios: el árbol
   quedó idéntico al de partida, sin mutaciones.

Las seis pruebas estaban verdes antes de empezar y quedaron verdes al terminar.

## Resumen

**Cinco de las seis pruebas muerden. Una no muerde:**
`AbortTests.ElAbortoApagaLosMotoresDeLaEtapa`.

| # | Prueba | Regla mutada | Mutación aplicada | Corrida | Veredicto |
|---|--------|--------------|-------------------|---------|-----------|
| 1 | `AbortTests.ElAbortoApagaLosMotoresDeLaEtapa` | `AbortRules.Abort` apaga los motores de la etapa antes de cortar la nave | Se comentó `vessel.SetEngines(false);` en `AbortRules.Abort` (`src/Ors.Core/Parts/AbortRules.cs:254`) | `SIGUIÓ VERDE` (1 superada) | **No muerde** |
| 2 | `BoosterTests.UnBoosterEncendido_NoSeApaga` | Pedir "motores apagados" no apaga un booster de combustible sólido | En `Vessel.SetEngines`, rama `SolidFuel`, se agregó `else if (!on) part.EngineOn = false;` (`src/Ors.Core/Parts/Vessel.cs:1356`) | `FALLÓ` (`Assert.True` en línea 119) | **Muerde** |
| 3 | `TractionTests.SinContactoConElSuelo_LaRuedaNoTracciona` | Sin contacto con el suelo la rueda no entrega tracción | `TractionRules.WheelThrust`: se quitó la condición `onGround` (`=> IsWheel(definition) ?..., `src/Ors.Core/Parts/TractionRules.cs:115`) | `FALLÓ` (`Assert.Equal` de 9 decimales en `result.Thrust`) | **Muerde** |
| 4 | `ThermalTests.Calor_UnaPiezaFueraDeTolerancia_InvalidaLaNave` | La tolerancia térmica se compara contra la de **cada pieza**, no contra un valor global | `Vessel.OverheatedPart`: `part.Temperature > part.Definition.HeatTolerance` pasó a `part.Temperature > 6000.0` (el nivel del escudo; `src/Ors.Core/Parts/Vessel.cs:280`) | `FALLÓ` (`Assert.Same`: devolvió nulo) | **Muerde** (con límite, ver abajo) |
| 5 | `BuoyancyTests.UnaNaveMuyPesada_SeHunde` | El empuje de Arquímedes sobre el volumen desplazado nunca iguala el peso de una nave más densa que el agua | `Buoyancy.Force`: `magnitud = vessel.TotalMass * gravity * 2.0` en lugar de `DisplacedVolume * fraction * density * gravity` (toda nave flota; `src/Ors.Core/Physics/Buoyancy.cs:176`) | `FALLÓ` ("una nave más densa que el agua sigue bajando") | **Muerde** |
| 6 | `PartIntegrityTests.ImpactarUnaAleta_RompeLaAletaYNoLaNave` | La tolerancia de impacto se evalúa **por pieza** (la aleta de 8 m/s cede, la cápsula de 12,5 m/s aguanta el mismo golpe) | `FlightSimulator.ApplyImpactDamage`: `part.Definition.CrashTolerance` pasó a la constante `12.5` (`src/Ors.Core/Physics/FlightSimulator.cs:758`) | `FALLÓ` ("la aleta golpeó el suelo y tiene que desprenderse") | **Muerde** |

Reparto: las cuatro primeras son las obligatorias. Las dos propias son la 5
(flotabilidad, regla física) y la 6 (tolerancia de impacto por pieza, dato del
catálogo alimentando la física).

## 1. `ElAbortoApagaLosMotoresDeLaEtapa` — no muerde

**Regla declarada.** El comentario de `AbortRules` dice que el aborto apaga los
motores de la etapa activa **antes** de cortar la nave, como la referencia: si se
cortara primero, la etapa que se va quedaría empujando. La implementación es
`vessel.SetEngines(false)` en `Abort`, más `part.EngineOn = false` en el
`Detach` privado.

**Mutación 1 (la regla, mínima).** Se comentó `vessel.SetEngines(false);`.

Resultado: `SIGUIÓ VERDE`. La guarda se puede borrar sin que ninguna prueba lo
note.

**Mutación 2 (control, para caracterizar).** Además se comentó
`part.EngineOn = false;` en `AbortRules.Detach`.

Resultado: `FALLÓ` en
`Assert.All(vessel.Parts.Where(p => p.Definition.IsEngine), engine => Assert.False(engine.EngineOn))`.

**Diagnóstico.** La prueba no distingue "apagar la etapa" de "desprender la
etapa". Todas las piezas que `Abort` apaga son exactamente las que desprende, y
`Detach` ya deja `EngineOn = false` en cada una. Por eso:

- las dos aserciones de empuje (`ActiveThrust == 0` y `CurrentThrust(1.0) == 0`)
  se satisfacen por el desprendimiento: un motor desprendido no empuja, esté
  encendido o no;
- la aserción de la bandera `EngineOn` queda viva, pero también la satisface
  `Detach`, no la orden de apagar.

La orden `SetEngines(false)` es, hoy, código que ninguna prueba respalda — el
mismo patrón que la guarda de `HasControl`.

**Qué le falta.** Un motor de la etapa activa que **sobreviva** al corte. Con
eso, "empuje cero después del aborto" deja de ser explicable por el
desprendimiento y pasa a medir la orden.

**Aserción que la volvería significativa.** Montar un motor líquido arriba de la
cápsula, de modo que quede del lado que se queda volando, y afirmar que sigue
unido y que quedó apagado:

`csharp
var vessel = WithEscapeTower;
PartInstance arriba = vessel.AddPart(PartCatalog.Require("engine_hawk"), 0, 8);
vessel.SetEngines(true);

AbortResult result = AbortRules.Abort(vessel);

Assert.True(result.Aborted);
Assert.True(arriba.Attached, "el motor de arriba sobrevive al corte");
Assert.False(arriba.EngineOn, "y la orden de apagar motores lo alcanza igual");
`

La aserción se midió con una sonda temporal sobre esta misma nave: con la guarda
presente el motor queda `attached=True, EngineOn=False`; con
`vessel.SetEngines(false)` comentado queda `attached=True, EngineOn=True`, así
que el `Assert.False(arriba.EngineOn)` falla. Es decir: esa aserción sí muerde.
Con el motor de arriba, además, `Assert.Equal(0.0, vessel.ActiveThrust, 9)` deja
de ser trivial.

No se tocó la prueba: queda como ítem aparte.

## 2. `UnBoosterEncendido_NoSeApaga` — muerde

La regla es que la ignición del booster es única e irreversible: `SetEngines`
no lo apaga, sólo el agotamiento lo detiene. La mutación convierte el booster en
un motor líquido más (`EngineOn` sigue el pedido del piloto).

Falló en la primera aserción posterior al apagado,
`Assert.True(BoosterRules.Ignited(booster))`, y de ahí en cascada habrían caído
`IsBurning`, el empuje y el consumo. La prueba mide la asimetría que dice
medir.

## 3. `SinContactoConElSuelo_LaRuedaNoTracciona` — muerde

La regla vive en `TractionRules.WheelThrust`, que es la única fuente del
`available` de `Vessel.ApplyTraction`: quitando `onGround` la rueda entrega sus
0,5 tf en el aire y el resultado deja de informar el rechazo.

Falló en `Assert.Equal(0.0, result.Thrust, 9)`. Mide la regla de la referencia
(toda la fuerza del `el modulo de rueda` vive dentro de `OnCollisionStay2D`) y no sólo
el mensaje.

## 4. `Calor_UnaPiezaFueraDeTolerancia_InvalidaLaNave` — muerde, con un límite

Se eligió esta prueba porque es la única de `ThermalTests` que consulta
`HeatTolerance`; `analisis/PROCEDENCIA.md` fija el dato en 400 / 1000 / 6000 °C
según la pieza (`HeatModule.heatTolerance`).

Con un valor global de 6000 °C (el nivel del escudo) un tanque a 401 °C deja de
invalidar la nave y la prueba falla en `Assert.Same(tank, vessel.OverheatedPart)`.
La comparación por pieza está protegida.

**Límite.** La prueba es autorreferente: fija la temperatura con
`tank.Definition.HeatTolerance + 1` y compara contra lo que devuelve el mismo
dato. Verifica que `OverheatedPart` consulte la tolerancia de la pieza, pero no
que el valor de esa tolerancia sea el correcto: si el catálogo pasara el tanque
de 400 a 6000 °C, esta prueba seguiría verde. Hoy **ninguna prueba fija los
niveles 400 / 1000 / 6000**: en `tests/` las únicas apariciones de
`HeatTolerance` son esta comparación relativa y el 800 °C del anillo de
gravedad en `GravityRingTests`.

**Aserción que falta (ítem aparte).** Una prueba de datos que ancle los tres
niveles documentados:

`csharp
Assert.Equal(400.0, PartCatalog.Require("tank_2x4").HeatTolerance, 9);
Assert.Equal(1000.0, PartCatalog.Require("capsule_small").HeatTolerance, 9);
Assert.Equal(6000.0, PartCatalog.Require("heat_shield_2x1").HeatTolerance, 9);
`

## 5. `UnaNaveMuyPesada_SeHunde` — muerde

Regla física: el empuje es el peso del volumen desalojado, así que una nave más
densa que el agua se hunde porque el empuje nunca alcanza a igualar su peso. La
mutación reemplazó ese empuje por `masa * gravedad * 2`, que hace flotar a
cualquier nave.

Falló en `Assert.True(sim.VerticalSpeed < 0.0)`. Las dos primeras aserciones
(densidad media mayor que el agua y `CanFloat == false`) siguen verdes con la
mutación, porque miden el cálculo estático y no la flotación; la parte de
simulación es la que muerde, y es la que importa.

## 6. `ImpactarUnaAleta_RompeLaAletaYNoLaNave` — muerde

Regla de datos alimentando física: cada pieza tiene su propia tolerancia de
impacto (aleta 8 m/s, cápsula 12,5 m/s según `PROCEDENCIA.md`), así que un mismo
golpe de ~12 m/s se lleva la aleta y deja viva la cápsula. La mutación usó una
tolerancia global de 12,5 m/s.

Falló en la aserción de la aleta ("la aleta golpeó el suelo y tiene que
desprenderse"): con la tolerancia de la cápsula, la aleta sobrevive. La prueba
distingue la evaluación por pieza de un umbral único, que es lo que declara
verificar.

## Pendientes que salen de esta auditoría

1. `AbortTests.ElAbortoApagaLosMotoresDeLaEtapa` no mide la orden de apagar
   motores: agregar el motor que sobrevive al corte y las dos aserciones del
   punto 1.
2. Ninguna prueba fija los niveles de tolerancia térmica 400 / 1000 / 6000 °C:
   agregar la prueba de datos del punto 4.

Ninguna de las dos se implementó acá: este documento sólo audita.

## Cómo reproducir

`powershell
# Una sola prueba, sin correr la suite
dotnet test --filter "FullyQualifiedName~ElAbortoApagaLosMotoresDeLaEtapa"
`

Cada mutación se aplicó a mano, se corrió el filtro, se restauró el archivo y se
volvió a correr para confirmar el verde. Al cierre, `git status --short` no
mostraba cambios además de este documento.

## Key Learnings

- **Cinco de seis muerden.** La que no muerde es la del aborto, y el motivo es
  estructural: la prueba observa únicamente piezas que el propio aborto
  desprende, y desprender ya apaga. Una regla sobre lo que sobrevive no se puede
  medir mirando lo que se va.
- **Un mismo efecto observable puede tener dos causas.** `ActiveThrust == 0`
  después del aborto se explica por desprendimiento o por apagado; mientras las
  dos existan, la aserción no elige. Para que una prueba muerda, la mutación
  tiene que dejar la regla como única causa del resultado.
- **Las pruebas autorreferentes no anclan datos.** `tolerancia + 1` verifica la
  comparación pero no el valor. Los números que vienen de la referencia o de una
  calibración declarada necesitan una prueba que los escriba con su cifra.
- **La mutación mínima no siempre es la obvia.** En el aborto, borrar la guarda
  dejó el verde; hubo que borrar también el apagado del desprendimiento para ver
  que la bandera `EngineOn` sí estaba cubierta por otra vía. Probar la segunda
  mutación es lo que separa "no muerde" de "muerde por el camino equivocado".
- **La tabla de una auditoría vale por el detalle de la mutación.** "No muerde"
  solo es accionable si se puede repetir el cambio exacto que no rompió nada.
## Corrección del 29/11/2026 (padre)

La prueba 1 de esta tabla **ya no está en el estado que describe el informe**. La versión auditada tenía
sólo el motor de la etapa, que el propio aborto desprende; AbortRules.Detach ya apaga las piezas que corta,
así que las tres aserciones quedaban satisfechas por el desprendimiento y la orden SetEngines(false) era
invisible.

La prueba actual (AbortTests.cs:121-157, ítem 54 de TODO.md) monta un ngine_hawk **del lado que
sobrevive** al corte. Con essel.SetEngines(false) comentado (AbortRules.cs:258) falla en la línea 147
con «la orden de apagar motores alcanza también al motor que se queda». Muerde.

La cita de este informe (AbortRules.cs:254) está corrida: la orden vive en la 258.