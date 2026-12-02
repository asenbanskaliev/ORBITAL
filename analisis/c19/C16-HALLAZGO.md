# C-16 — Defecto corregido: el cruce de esfera de influencia se salteaba a warp máximo

**Estado: cerrado.** Ítem 663. Árbol `<repo>-worktrees\ors-c16-rojo`.
La campaña se escribió, dio rojo, el defecto se reparó en la misma unidad y la
campaña quedó verde. Lo que sigue conserva el rojo de antes:

`text
entrada C-16: el salto de 12500 s a warp maximo paso por la esfera de la Luna
(SOI 2,402E+7 m, parametro de impacto 1,201E+7 m, t_entrada 439,0 s,
t_salida 1825,9 s) sin que el cuerpo central cambiara; secuencia de cuerpos:
Planeta -> Estrella; tiempo final 1250000,0 s
`

Escrituras de la unidad: este archivo, `tests/Ors.Core.Tests/CampaignC16Tests.cs`,
`src/Ors.Core/Physics/FlightSimulator.cs` y una fila en
`analisis/PRUEBAS-DIENTES-C16.md`. `analisis/c19/C19-CAMPANAS.md` lleva la
corrección de cuenta de la tarjeta y el estado final.

## Qué se midió

| magnitud | antes del arreglo | después del arreglo |
| --- | --- | --- |
| `CurrentBody` al cruzar la esfera de la Luna | `Planeta`, y `Estrella` después | `Luna` en el primer salto |
| secuencia de cuerpos | `Planeta -> Estrella` | `Planeta -> Luna` |
| `StepResult.SphereOfInfluenceChanged` | `false` en los 100 saltos | `true` en el salto del cruce |
| instante del cambio | no hubo; `Time` llegó a `1 250 000 s` | `439 s`, dentro de la cota de un paso de rejilla (`12 500/64 = 195,3 s`) |
| mitad de salida | verde | verde (ahora corta en el cruce, no en el extremo) |

## ¿Era defecto del código o criterio mal puesto?

**Defecto del código.** La prueba no necesitó cambiar de criterio: el criterio
estaba escrito en la función que fallaba.

1. `FlightSimulator.cs:1302-1309` documenta la rejilla con el mismo argumento que
   faltaba para la esfera: «Sin esto, un salto de tiempo acelerado solo se
   comprueba al final… y la nave atraviesa el planeta sin arrastre, sin calor y
   sin choque».
2. `FlightSimulator.cs:1457-1463`, comentario de `ResolveBodyChange`: «Detectar
   solo la salida hace que una nave pase de largo junto a la Luna sin que su
   gravedad haga nada». Es, palabra por palabra, la medición del rojo.
3. `FlightSimulator.cs:1436` decía «durante el salto» sobre una llamada que sólo
   miraba el extremo (`:1437`).
4. `PROGRESO.md:365-372` registra ese mismo comportamiento como defecto ya
   corregido: «La nave pasaba de largo junto a la Luna sin que su gravedad hiciera
   nada».
5. `RailsSafetyTests.cs:9-16` fija el criterio del proyecto: «El salto solo
   comprobaba el punto final».
6. `TransferAutopilot.cs:151-154` pide no avanzar más de 200 s por fotograma «o la
   nave se salta la llegada» al costear hacia un cruce: un parche en un llamador,
   que confirma que el simulador no lo resolvía.
7. Ni `analisis/` ni `docs/` declaran que la esfera se consulte sólo al final; las
   únicas menciones la tratan como hallazgo.

## El arreglo

Tres cambios, ninguno una reescritura de `ResolveBodyChange`:

1. **La muestra que faltaba** (`FlightSimulator.cs:1375`): `IsBlockedAt` termina
   ahora en `IsSphereOfInfluenceCrossedAt(position, time)`, después de superficie,
   atmósfera y radio de timewarp. El helper (`:1395`) es la misma decisión de
   `ResolveBodyChange` —salir de la esfera actual o entrar en la de un hijo—
   muestreada sobre la trayectoria.
2. **El margen de la muestra** (`:1387`, `SphereOfInfluenceSampleMargin = 0.99`):
   el corte cae en el borde de este margen y el cambio de cuerpo tiene que
   encontrar la nave ya adentro (o ya afuera) del margen más angosto
   (`SphereOfInfluenceEntryMargin = 0.999`), sin depender de que el bisectado caiga
   del lado correcto por una fracción de milímetro.
3. **El corte por esfera no vuelve a física** (`:1483`): en la rama de bloqueo,
   `AdvanceOnRails` llama a `ResolveBodyChange` con el estado ya en el instante
   del corte. Si el corte es una esfera, el cuerpo central cambia y el salto sigue
   en rieles, igual que el paso de física (`StepOnce`, `:782`). Si el corte es
   terreno, atmósfera o altura de timewarp, sigue volviendo a física, que es donde
   se resuelven el impacto y el arrastre.

Parar el salto sin cambiar el cuerpo no habría alcanzado: el siguiente salto
volvería a propagar en el marco viejo y la nave quedaría trabada en el borde.

## El verde

`text
dotnet test <repo>-worktrees\ors-c16-rojo\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~CampaignC16"
  Correctas! - Con error:     0, Superado:     1, Omitido:     0, Total:     1, Duración: 20 ms - Ors.Core.Tests.dll (net8.0)

dotnet test <repo>-worktrees\ors-c16-rojo\tests\Ors.Core.Tests\Ors.Core.Tests.csproj
  Correctas! - Con error:     0, Superado:  1194, Omitido:     0, Total:  1194, Duración: 5 s - Ors.Core.Tests.dll (net8.0)

pwsh -NoProfile -File tools/verify.ps1
  [verde] verificacion COMPLETA en verde: build, suite y 28 verificaciones de escena.
  (id de la corrida: 20261201T223648Z-48758e2b; `--moon-test OK`, `--transfer-test OK`,
  `--mixed-test OK`, MIXEDTEST 35/35, README 28; Get-Process Godot* vacio antes y despues)
`

## La mutación

Se quitó la muestra nueva y la campaña cayó:

`text
Physics/FlightSimulator.cs:1375   return IsSphereOfInfluenceCrossedAt(position, time);  ->  return false;
dotnet build...\Ors.Core.Tests.csproj -t:Rebuild          ->  0 Errores
dotnet test...\Ors.Core.Tests.csproj --no-build --filter "FullyQualifiedName~CampaignC16"
  Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 99 ms
  Mensaje de error:
   salida C-16: el salto tiene que cortarse al cruzar la esfera y no en el extremo de 12500 s; termino en 12500,0 s
`

Restitución del texto y `-t:Rebuild`; el hash del archivo es el mismo antes de
mutar y después de restituir:

`text
FlightSimulator.cs SHA-256 antes de mutar:   D607DF75579B923B161EE89BBB99204B6AB0ECDC6CAE39F4659C74D82E8349CA
FlightSimulator.cs SHA-256 al restituir:     D607DF75579B923B161EE89BBB99204B6AB0ECDC6CAE39F4659C74D82E8349CA
dotnet test...\Ors.Core.Tests.csproj --no-build --filter "FullyQualifiedName~CampaignC16"
  Correctas! - Con error:     0, Superado:     1, Omitido:     0, Total:     1, Duración: 111 ms
`

La fila quedó en `analisis/PRUEBAS-DIENTES-C16.md` (§ «Cierre del ítem 663»), que
es lo que el índice de cobertura lee para no dejar la suite sin auditar.

## El coste

La muestra **no corre en el bucle de física**: `IsBlockedAt` sólo se ejecuta desde
`FindBlockingTime`, o sea al empezar un salto en rieles, 64 muestras más hasta 40
llamadas del bisectado cuando hay corte. Por muestra se evalúa un `PositionAt`
(que ya se hacía), una posición del cuerpo actual y la de sus hijos directos —diez
en el catálogo, ninguno en una luna—. El paso de física no cambia.

`--perf-test` no ejercita `AdvanceOnRails`, así que no puede medir este cambio; se
corrió igual, antes y después, como pedía el encargo:

`text
# antes del arreglo (verify id 20261201T223036Z-48758e2b)
PERFTEST fisica29=45,3 us/paso simple_descenso=18,1 us/paso piezas=30/30 valida=True pasos=1000/1000
PERFTEST mecanicas=23,0 us/paso rodadura=5,4 us/paso...
PERFTEST terreno=100 tramos (46,2 us/tramo) consulta=0,04 us/altura...
PERFTEST veredicto digest=ok presupuesto=ok perfil=no
PERFTEST resumen cuerpos=40 piezas=30/30 pasos=5200/5200... digest=1713c240

# después del arreglo, corrida 1 de la máquina cargada
PERFTEST fisica29=145,9 us/paso simple_descenso=56,8 us/paso...
PERFTEST mecanicas=105,6 us/paso rodadura=16,1 us/paso...
PERFTEST terreno=100 tramos (122,5 us/tramo) consulta=0,11 us/altura...
PERFTEST veredicto digest=ok presupuesto=fuera perfil=no

# después del arreglo, corrida 2 (verify id 20261201T223648Z-48758e2b)
PERFTEST fisica29=65,9 us/paso simple_descenso=28,1 us/paso...
PERFTEST mecanicas=29,4 us/paso rodadura=6,6 us/paso...
PERFTEST terreno=100 tramos (55,4 us/tramo) consulta=0,05 us/altura...
PERFTEST veredicto digest=ok presupuesto=ok perfil=no
PERFTEST resumen cuerpos=40 piezas=30/30 pasos=5200/5200... digest=1713c240
`

Dos corridas del **mismo** binario dan `45,3 / 145,9 / 65,9` en el paso de física y
`46,2 / 122,5 / 55,4` en el terreno, que nadie tocó: la dispersión de 2,6× es de la
máquina, no del cambio. El digest del resumen estable —la parte que no depende de
la máquina y la que decide— es `1713c240` en las tres corridas.

Si el coste alguna vez importara, la variante barata es cachear por cuerpo la
lista de hijos directos y su `Orbit`, que hoy se recorre entera en cada muestra
(`_system.Bodies` son 40 en el catálogo). No hace falta para el presupuesto actual.

## Corrección de cuenta de la tarjeta

La tarjeta publicaba `mu = 5e11` y `SOI = 6.03410e7` para la Luna. Con los
literales de entrada de la misma fila —`R = 1e5 m`, `g = 5 m/s²`— la fórmula del
código da `mu = g·R² = 5·(1e5)² = 5e10` y `SOI = 2e8·(5e10/1e13)^0.4 = 2.40225e7 m`;
los números viejos correspondían a `g = 50 m/s²`. La corrección quedó en la tarjeta
(`C19-CAMPANAS.md`, § C-16) con su cuenta al lado, y la campaña conserva los
literales de entrada: `x₀ = 1.5·SOI`, `b = 0.5·SOI`, `sin α = 1/3`,
`t_entrada = 439.0 s`, `t_salida = 1 825.9 s`, `cuerda = 4.16083e7 m` y la cota de
`195,3 s` no cambian de forma. Con esa lectura el salto termina a `1.42e8 m` del
Planeta, que es el `1.40e8` que la tarjeta ya declaraba.

## Key Learnings

- El criterio estaba escrito en el comentario de la función que fallaba: cuando el
  comentario y la llamada no coinciden, el defecto es del código y no hay decisión
  que consultar.
- Un corte que no cambia el cuerpo no es un arreglo: parar el salto en el borde
  deja la nave trabada, porque el siguiente salto propaga otra vez en el marco
  viejo.
- La muestra del corte necesita un margen más ancho que el de la decisión que
  dispara, o el bisectado cae del lado equivocado por una fracción de milímetro y
  el cambio de cuerpo no ocurre.
