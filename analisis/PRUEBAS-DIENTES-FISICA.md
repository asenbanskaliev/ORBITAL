# Pruebas con dientes: física

Verificación por mutación de las seis pruebas de las reglas de física que se
cambiaron en esta tanda: fricción por carga, pendiente en la rodadura,
enfriamiento en el vacío, escombros del carenado, cobertura al cambiar de etapa
y fusión del estado al acoplar. Una prueba **muerde** si falla al neutralizar la
regla que dice verificar; si sigue verde con la regla desactivada, existe,
compila y no mide nada.

## Método

Por cada prueba:

1. Se leyó la prueba y la regla que declara verificar en `TractionRules`,
   `FlightSimulator`, `ThermalModel`, `Vessel` o `VesselMerge`.
2. Se neutralizó la regla con el cambio mínimo: una constante en cero, una
   línea anulada, el operador opuesto. Sin tocar las aserciones.
3. Se corrió **sólo esa prueba**, con
   `dotnet test tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~<Clase>.<Método>"`,
   una corrida por caso. La suite completa no se ejecutó.
4. Se restauró el código y se repitió la misma corrida para confirmar que
   vuelve a verde.
5. Al terminar cada restauración, `git status --short` no mostró cambios en
   archivos versionados ni nuevos. El árbol quedó idéntico al de partida.

Las seis pruebas estaban verdes antes de empezar y volvieron a verde después de
cada restauración.

## Resumen

**Seis de seis muerden** con la mutación directa de su regla. Ninguna quedó
verde con la regla neutralizada. Pero dos de ellas tienen el diente corto: una
segunda mutación, más fina, las deja pasar (detalle en la sección siguiente).

| # | Prueba | Regla mutada | Mutación aplicada | Resultado | Veredicto |
|---|--------|--------------|-------------------|-----------|-----------|
| 1 | `TractionTests.LaTraccionCreceConLaCarga` | `WheelThrust` = coeficiente × carga de la rueda | `? FrictionCoefficient * WheelMass` en `src/Ors.Core/Parts/TractionRules.cs:203`: empuje fijo de 0,5 tf, sin mirar la carga | `FALLÓ` en `TractionTests.cs:750` (`Expected: 48,08`, `Actual: 0,5`) | **Muerde** contra el empuje fijo; **no fija la magnitud** de la carga |
| 2 | `TractionTests.EnUnaPendiente_LaGravedadEmpujaHaciaAbajo` | `StepRolling` suma la componente tangencial de la gravedad | `speed += gravityAlong * 0.0;` en `src/Ors.Core/Physics/FlightSimulator.cs:833` | `FALLÓ` en `TractionTests.cs:513` (`Expected: -0,07968104546583242`) | **Muerde** |
| 3 | `ThermalTests.EnElVacio_UnaPiezaCalienteSeEnfria` | Sin densidad, cada pieza unida pasa por `CoolInVacuum` | `CoolInVacuum(part.Temperature, 0.0)` en `src/Ors.Core/Physics/FlightSimulator.cs:494`: sin paso, no enfría | `FALLÓ` en `ThermalTests.cs:323` (`paso 0: 900 no bajó de 900`) | **Muerde**; acota la constante sólo por orden de magnitud |
| 4 | `FairingSplitTests.AlSepararElCarenado_QuedanEscombros` | `SeparateFairing` convierte cada fragmento en escombro con `AddDebris` | Se reemplazó la llamada por `_ = fragment;` en `src/Ors.Core/Physics/FlightSimulator.cs:1377` | `FALLÓ` en `FairingSplitTests.cs:137` (`Expected: 2`, `Actual: 0`) | **Muerde** |
| 5 | `CoverageTests.AlAvanzarDeEtapa_NoSeEnciendeUnMotorTapado` | `AdvanceStage` enciende la etapa nueva sólo por `SetEngines`, que consulta `CoverageRules` | Se reemplazó `SetEngines(true);` por un encendido directo (`part.EngineOn = true`) en `src/Ors.Core/Parts/Vessel.cs:1377` | `FALLÓ` en `CoverageTests.cs:92` (`Assert.False(motor.EngineOn)`: `Expected: False`, `Actual: True`) | **Muerde** |
| 6 | `DockingTests.AlFusionar_LaTemperaturaEsLaMayor` | `CombineState` deja la mayor de las dos temperaturas | `System.Math.Min(...)` en lugar de `System.Math.Max(...)` en `src/Ors.Core/Physics/VesselMerge.cs:116` | `FALLÓ` en `DockingTests.cs:275` (`Expected: 900`, `Actual: 0`) | **Muerde** contra la inversión; **no distingue el máximo de una copia** |

## Segunda vuelta: mutaciones finas

Una mutación que conserva la forma de la regla pero cambia su contenido. Estas
son las que separan un diente de verdad de una aserción que sólo compara la
producción consigo misma.

| Prueba | Mutación fina | Resultado | Lectura |
|--------|---------------|-----------|---------|
| 1 | `WheelLoad` divide por `wheels * 2.0` (`TractionRules.cs:186`): la carga queda a la mitad, pero sigue siendo proporcional a la masa | `SIGUIÓ VERDE` | La prueba calcula la carga esperada con el mismo `WheelLoad` que usa la producción, así que cualquier error de escala dentro de esa función le es invisible |
| 3 | `VacuumCoolingTau = 200.0` (`ThermalModel.cs:66`) | `SIGUIÓ VERDE` | La prueba acota la constante por banda, no la fija: `tau = 1000` falla (`quedó en 493,93`) y `tau = 200` pasa |
| 6 | `target.Temperature = source.Temperature;` (`VesselMerge.cs:116`) | `SIGUIÓ VERDE` | La pieza añadida nace a 0, así que `Max(0, invitado)` y `copia del invitado` dan el mismo número |

### Qué aserción las volvería significativas

**1. `LaTraccionCreceConLaCarga`.** La carga se escribe con un número
independiente de `WheelLoad`. En el arnés de la prueba la gravedad es
`MathUtil.G0`, así que `WheelLoad(masa, G0, 1)` vale exactamente la masa: una
aserción como
`Assert.Equal(heavy.TotalMass * TractionRules.FrictionCoefficient, heavyPull.Thrust, 9)`
fallaría con la carga a la mitad y seguiría documentando el modelo. La prueba
actual sólo comprueba proporcionalidad, que una escala equivocada conserva.

**3. `EnElVacio_UnaPiezaCalienteSeEnfria`.** Un valor puntual en un instante
fijo, en vez de un techo amplio. La prueba ya recorre 600 s de vacío paso a paso;
una aserción como
`Assert.Equal(900.0 * System.la exponencial(-600.0 / 150.0), shield.Temperature, 3)`
fijaría los 150 s declarados y haría fallar `tau = 200`. Las aserciones de orden
(`VacuumCoolingTau > CoolingTau`, `> HeatingTau`) y el techo del 10 % sólo
descartan valores absurdos.

**6. `AlFusionar_LaTemperaturaEsLaMayor`.** La prueba no puede distinguir `Max`
de una copia, porque la pieza que recibe el estado es nueva y está a 0: el
máximo de 0 y la temperatura del invitado es la temperatura del invitado. Para
que la aserción signifique algo tiene que combinar dos temperaturas ya
existentes, y ese caso hoy no es alcanzable por el flujo público
(`TryMerge` agrega instancias nuevas y el control de solapamiento prohíbe dos
piezas en la misma celda). En los hechos la prueba mide "la temperatura del
invitado sobrevive al acople", que es un comportamiento válido y observable,
pero no el que su nombre declara. Volverla significativa pide una fusión que
herede estado de una pieza que ya ocupa la celda, o una prueba directa de la
combinación con destino precargado; mientras el destino nazca en cero, el `Max`
es inobservable.

## Detalle por prueba

### 1. `LaTraccionCreceConLaCarga` - muerde (endurecida el 29/11/2026)

> **Actualizacion.** Se agrego la asercion que faltaba y la mutacion fina ya no sobrevive:
> `Assert.Equal(heavy.TotalMass * TractionRules.FrictionCoefficient, heavyPull.Thrust, 9)`
> falla en `TractionTests.cs:757` con `Expected 48,08 / Actual 24,04` cuando `WheelLoad` divide
> por `wheels * 2.0`. El detalle de abajo queda como estaba escrito entonces.

**Regla declarada.** La tracción es fricción, no un empuje fijo: la misma rueda
entrega `FrictionCoefficient` por la carga que lleva encima, y la nave pesada
arrastra más porque su peso repartido es mayor.

**Mutación.** Se reemplazó la carga por la masa de referencia de la rueda:

`csharp
? FrictionCoefficient * WheelMass   // src/Ors.Core/Parts/TractionRules.cs:203
`

**Resultado.** `FALLÓ` en la línea 750, la aserción exacta del empuje:
`Expected: 48,08` (la carga de la nave pesada) contra `Actual: 0,5` (la
constante). Las dos naves sacaron el mismo empuje, que es exactamente el
comportamiento fijo que la regla vino a reemplazar.

**Segunda mutación.** `WheelLoad` dividiendo por `wheels * 2.0` dejó la prueba
en verde: la carga esperada y la carga usada salen de la misma función.

**Restauración.** Verde de nuevo (1 superada), `git status --short` limpio.

### 2. `EnUnaPendiente_LaGravedadEmpujaHaciaAbajo` — muerde

**Regla declarada.** La rodadura sostiene el peso con el suelo, pero en una
cuesta la vertical no es perpendicular al terreno: la parte que la superficie
no absorbe tira pendiente abajo. El paso suma esa componente antes de aplicar
el freno de la rueda, y el freno es el tope de la rueda quieta.

**Mutación.** Se anuló el término de pendiente:

`csharp
speed += gravityAlong * 0.0;   // src/Ors.Core/Physics/FlightSimulator.cs:833
`

**Resultado.** `FALLÓ` en la línea 513, la ley medida en un paso:
`Expected: -0,07968104546583242`, la velocidad que deja la gravedad tangencial
menos el freno. Sin el término de pendiente la velocidad medida no puede dar
ese número.

**Segunda mutación.** `SlopeAcceleration` con `sine = slope` en lugar de
`slope / sqrt(1 + slope²)` también `FALLÓ`: la prueba recalcula el seno por su
cuenta a partir de la pendiente del terreno, así que fija la forma de la
fórmula, no sólo su presencia. Además exige el tope por los dos lados: la cuesta
suave queda aparcada sin moverse un milímetro y la empinada se desliza a más de
1 m/s.

**Restauración.** Verde de nuevo (1 superada), `git status --short` limpio.

### 3. `EnElVacio_UnaPiezaCalienteSeEnfria` — muerde

**Regla declarada.** Fuera de la atmósfera no hay aire que se lleve el calor,
pero la pieza irradia: con densidad cero cada pieza unida pasa por
`CoolInVacuum` y su temperatura baja de forma monótona hasta el ambiente, más
despacio que con aire.

**Mutación.** Se anuló el paso de enfriamiento:

`csharp
part.Temperature = ThermalModel.CoolInVacuum(part.Temperature, 0.0);  // FlightSimulator.cs:494
`

**Resultado.** `FALLÓ` en la línea 323, en el primer paso del bucle:
`paso 0: 900 no bajó de 900`. Con `deltaTime` cero `CoolInVacuum` devuelve la
temperatura actual, así que la pieza se quedó caliente para siempre: es el
comportamiento que la regla vino a corregir.

**Segunda mutación.** `VacuumCoolingTau = 1000.0` también `FALLÓ`
(`diez minutos deberían dejarla bajo 90 °C; quedó en 493,93`), pero
`VacuumCoolingTau = 200.0` `SIGUIÓ VERDE`. La prueba acota la constante entre
los 30 s del aire y algo por debajo de los 260 s que pide el techo del 10 %; no
fija los 150 s declarados.

**Restauración.** Verde de nuevo (1 superada), `git status --short` limpio.

### 4. `AlSepararElCarenado_QuedanEscombros` — muerde

**Regla declarada.** Los fragmentos del carenado no desaparecen: pasan a la
lista de escombros con cuerpo propio, la nave que sigue volando pierde su masa
y las piezas quedan desprendidas.

**Mutación.** Se cortó la creación de escombros dejando la separación intacta:

`csharp
foreach (PartInstance fragment in fragments)
{
    _ = fragment;   // src/Ors.Core/Physics/FlightSimulator.cs:1377
}
`

**Resultado.** `FALLÓ` en la línea 137: `Expected: 2`, `Actual: 0`. Las
aserciones previas (la activación devuelve verdadero y sin motivo) siguieron
pasando: el carenado se partió, pero los fragmentos se perdieron. La prueba
distingue "se partió" de "quedaron los escombros", que es justo lo que su nombre
declara; la aserción de masa posterior ya no llega a ejecutarse.

**Restauración.** Verde de nuevo (1 superada), `git status --short` limpio.

### 5. `AlAvanzarDeEtapa_NoSeEnciendeUnMotorTapado` — muerde

**Regla declarada.** El encendido automático de la etapa nueva no es una puerta
trasera de la cobertura: `AdvanceStage` pasa por `SetEngines`, y `SetEngines`
consulta `CoverageRules`. Un motor tapado sigue apagado.

**Mutación.** Se reemplazó la delegación por un encendido directo de los motores
de la etapa nueva:

`csharp
foreach (var part in _parts)
{
    if (part.Attached && part.IsEngine && part.StageIndex == ActiveStageIndex)
    {
        part.EngineOn = true;
    }
}
`

en `src/Ors.Core/Parts/Vessel.cs:1377`, en el lugar de `SetEngines(true);`.

**Resultado.** `FALLÓ` en la línea 92: `Assert.False(motor.EngineOn)` con
`Expected: False` y `Actual: True`. La etapa avanzó igual
(`ActiveStageIndex == 1` siguió pasando), así que lo que la prueba mide es el
encendido del motor tapado, no el avance.

**Segunda mutación.** Quitar la guarda dentro de `SetEngines`
(`part.EngineOn = on;` en `Vessel.cs:1418`) también `FALLÓ`. La prueba golpea
por los dos caminos: el que saltea `SetEngines` y el que saltea la cobertura.

**Restauración.** Verde de nuevo (1 superada), `git status --short` limpio.

### 6. `AlFusionar_LaTemperaturaEsLaMayor` - no es un diente corto: la regla no tiene superficie observable

> **Verificado el 29/11/2026.** El destino de `CombineState` es la copia nueva que `AddPart`
> crea para la pieza del invitado (`VesselMerge.cs:62-71`, `Vessel.cs:396`), no la pieza del
> anfitrion, y `PartInstance.Temperature` nace en 0 (`PartInstance.cs:121`) sin API publica para
> precargarla. Sobre un dominio no negativo, `Max(0, x) == x`: no existe entrada publica que
> separe `Max` de una copia. La prueba conserva valor (fija que la temperatura del invitado
> sobrevive), no puede fijar que sea la mayor sin inventar un estado fuera de dominio.

**Regla declarada.** El calor del invitado no se pierde al acoplar y el
anfitrión no se enfría: la fusión se queda con la mayor de las dos temperaturas.

**Mutación.** Se invirtió el operador:

`csharp
target.Temperature = System.Math.Min(target.Temperature, source.Temperature);
`

en `src/Ors.Core/Physics/VesselMerge.cs:116`.

**Resultado.** `FALLÓ` en la línea 275: `Expected: 900`, `Actual: 0`. La pieza
fusionada quedó fría.

**Segunda mutación.** `target.Temperature = source.Temperature;` `SIGUIÓ VERDE`.
El destino de la combinación es una instancia recién creada por `AddPart`, con
temperatura 0, así que `Max(0, invitado)` y la copia del invitado coinciden
siempre. La prueba no puede distinguir el máximo de una copia, y por eso el
diente está en la dirección del operador, no en la regla "la mayor".

**Qué la volvería significativa.** Una fusión que combine dos temperaturas ya
existentes. Hoy no existe ese caso en el flujo público: `TryMerge` agrega
instancias nuevas y el control de solapamiento prohíbe dos piezas en la misma
celda, así que ninguna pieza hereda estado de otra. La aserción tendría que
apoyarse en una combinación con destino precargado (o en una fusión que herede
el estado de la pieza que ya ocupa la celda); mientras el destino nazca en cero,
el `Max` es inobservable y la prueba mide, en los hechos, que la temperatura del
invitado sobrevive.

**Restauración.** Verde de nuevo (1 superada), `git status --short` limpio.

## Límites de esta auditoría

- Se aplicó **una** mutación directa por prueba, la más cercana a la regla que
  la prueba nombra, y una segunda sólo donde el resultado de la primera dejaba
  una duda razonable sobre la fuerza del diente (pruebas 1, 3 y 6).
- No se recorrieron las guardas laterales de cada regla: por ejemplo el tope
  `MaxRollingSpeed`, el rechazo por batería vacía o `MaxAngleError` del atraque
  los cubren otras pruebas del mismo archivo que quedaron fuera del encargo.
- Las pruebas comparten ayudantes (`WithWheel`, `LandedAt`, `EnVuelo`,
  `MergeAtPortCell`) que construyen el estado de partida; si un ayudante dejase
  de producir el estado que dice, varias pruebas podrían caer a la vez, pero
  este método no lo detecta porque muta la regla, no el ayudante.
- La prueba 2 mide la ley exacta en un paso, con la gravedad del punto de apoyo;
  no se auditó si el escenario elegido por `SteepestAscent` sigue existiendo si
  cambia el generador de relieve: la prueba lo busca en cada corrida en vez de
  fijar un ángulo, así que un cambio del relieve la haría fallar por escenario
  antes que por regla.

## Key Learnings

- **Seis de seis muerden, pero dos muerden de costado.** La mutación directa
  (empuje fijo en la 1, `Min` en la 6) las hace fallar; la mutación fina que
  conserva la forma de la regla las deja pasar. Un "6/6" sin segunda vuelta
  habría sido un veredicto optimista.
- **Comparar la producción consigo misma no fija magnitudes.** La prueba 1
  calcula la carga esperada con `TractionRules.WheelLoad`, la misma función que
  usa el código: cualquier escala equivocada dentro de ella es invisible. La
  prueba 3 recalcula el seno con su propia fórmula y por eso sí fija la forma
  del término de pendiente; esa es la diferencia entre una aserción que mide y
  una que acompaña.
- **Una regla cuyo destino siempre nace en cero no se puede probar como
  "máximo".** `Max` y copia son la misma función sobre `(0, x)`. La prueba 6
  documenta que la temperatura del invitado sobrevive, pero el `Max` de
  `CombineState` es inobservable por el flujo público: un buen candidato a
  simplificar o a cubrir con un caso que precargue el destino.
- **Los techos amplios acotan, no fijan.** El `< 90 °C en diez minutos` de la
  prueba 3 acepta cualquier constante entre unos 31 y 260 s; fijar los 150 s
  declarados pide un valor exacto en un instante exacto.
- **La cobertura al cambiar de etapa muerde por los dos caminos.** Saltear
  `SetEngines` desde `AdvanceStage` y quitar la guarda dentro de `SetEngines`
  fallan los dos, así que la prueba no depende de por dónde entre la regresión.
- **El árbol quedó idéntico.** Cada mutación se restauró y se volvió a correr la
  misma prueba; `git status --short` quedó limpio después de cada restauración y
  al terminar.
