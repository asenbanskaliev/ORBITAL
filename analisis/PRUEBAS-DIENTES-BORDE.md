# Pruebas dientes del borde de `MathUtil.PositiveAngle`

Ítem 659. La suite `PositiveAngleBordeTests` (4 casos, ítem 656) quedaba sin fila
de mutación y `pwsh tools/cobertura-mutacion.ps1` la informaba como la única
suite sin auditar (`157 / 158`). Este informe aplica dos mutaciones sobre
`PositiveAngle` en `src/Ors.Core/Numerics/MathUtil.cs`, pega el rojo de cada una,
restituye el archivo y verifica su SHA-256. Ninguna prueba se modificó en el ítem 659.

Ítem 662. Dos de los cuatro casos no morían con ninguna de las cuatro mutaciones
probadas. Se agregaron dos casos nuevos —`PositiveAngle_MasDeUnaVuelta_ReduceAlRango`
(teoría de cuatro entradas) y `PositiveAngle_TresVueltasNegativasMenosUnPoco_QuedaJustoDebajoDeTau`—
con sus filas 3 y 4. No se borró ni se debilitó ningún caso existente y no se tocó
`src/`: el arreglo del 656 sigue igual.

Método por fila: (1) reemplazo exacto de una sentencia de producción, (2)
`dotnet test <repo>-worktrees\ors-mutacion-3\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter
"FullyQualifiedName~Ors.Core.Tests.PositiveAngleBordeTests"` (compila y corre la
suite entera, 4 casos), (3) restitución byte a byte desde la copia leída antes de
mutar y verificación del SHA-256 del archivo completo.

El código auditado, tal como está hoy (`MathUtil.cs:45-52`):

`csharp
public static double PositiveAngle(double angle)
{
    angle %= Tau;
    // Un negativo diminuto (-1e-16) suma Tau y redondea a Tau; el borde
    // superior del rango es abierto, asi que ese caso vuelve a cero.
    double wrapped = angle < 0 ? angle + Tau: angle;
    return wrapped >= Tau ? 0.0: wrapped;
}
`

## Tabla

| # | suite | prueba | mutación (archivo:línea) | rojo observado | restitución | veredicto |
|---|-------|--------|--------------------------|----------------|-------------|-----------|
| 1 | PositiveAngleBordeTests | `PositiveAngleBordeTests.PositiveAngle_NegativoQueRedondeaATau_QuedaEnRangoCeroTau` | `MathUtil.cs:47-51` se quita la guarda del borde: `return wrapped >= Tau ? 0.0: wrapped;` → `return angle < 0 ? angle + Tau: angle;` (el `return` previo al 656) | `Con error...QuedaEnRangoCeroTau(entrada: -9,9999999999999998E-17)` y `...(entrada: -1E-300)`; mensaje: `entrada=-1E-16 r=6,283185307179586 r==Tau=True: devolvio Tau`; `PositiveAngleBordeTests.cs:line 21`; `Con error: 2, Superado: 2` | SHA-256 idéntico | muerde los dos casos del borde negativo |
| 2 | PositiveAngleBordeTests | `PositiveAngleBordeTests.PositiveAngle_NegativoQueRedondeaATau_QuedaEnRangoCeroTau` | `MathUtil.cs:51` `wrapped >= Tau` → `wrapped > Tau` (el borde superior abierto se compara como cerrado) | `Con error...QuedaEnRangoCeroTau(entrada: -9,9999999999999998E-17)` y `...(entrada: -1E-300)`; mensaje: `entrada=-1E-16 r=6,283185307179586 r==Tau=True: devolvio Tau`; `PositiveAngleBordeTests.cs:line 21`; `Con error: 2, Superado: 2` | SHA-256 idéntico | muerde los dos casos del borde negativo |
| 3 | PositiveAngleBordeTests | `PositiveAngleBordeTests.PositiveAngle_MasDeUnaVuelta_ReduceAlRango` | `MathUtil.cs:47` se quita `angle %= Tau;` | caen los cuatro casos de la teoría y el del ítem 662: `entrada=15,707963267948966 r=0 esperado=3,141592653589793: no redujo al resto de una vuelta`; `entrada=-15,707963267948966 r=-9,42477796076938: fuera de [0, Tau)`; `PositiveAngleBordeTests.cs:line 60` y `line 65`; `Con error: 5, Superado: 4` | SHA-256 idéntico | muerde la reducción modular |
| 4 | PositiveAngleBordeTests | `PositiveAngleBordeTests.PositiveAngle_TresVueltasNegativasMenosUnPoco_QuedaJustoDebajoDeTau` | `MathUtil.cs:47` `angle %= Tau;` → `angle -= Tau;` (restar una sola vuelta) | `entrada=-18,84955592253876 r=-18,84955592253876: quedo por debajo de cero`; `PositiveAngleBordeTests.cs:line 79`; `Con error: 6, Superado: 3` | SHA-256 idéntico | muerde la diferencia entre `% Tau` y un único `-= Tau` |

Las dos mutaciones muerden, y las dos muerden por el mismo caso: la teoría del
borde negativo. Los dos hechos de la suite (`PositiveAngle_VueltasCompletas_DevuelvenCero`
y `PositiveAngle_CeroNegativo_QuedaEnCero`) siguieron verdes en las dos corridas,
y también en las dos sondas de la sección siguiente.

## Evidencia literal

Verde de partida, sin mutación, con el árbol intacto:

`text
Correctas! - Con error:     0, Superado:     4, Omitido:     0, Total:     4, Duración: 97 ms - Ors.Core.Tests.dll (net8.0)
`

Rojo de la fila 1 (guarda del borde eliminada):

`text
  Con error Ors.Core.Tests.PositiveAngleBordeTests.PositiveAngle_NegativoQueRedondeaATau_QuedaEnRangoCeroTau(entrada: -9,9999999999999998E-17) [2 ms]
  Mensaje de error:
   entrada=-1E-16 r=6,283185307179586 r==Tau=True: devolvio Tau
  Seguimiento de la pila:
     at Ors.Core.Tests.PositiveAngleBordeTests.PositiveAngle_NegativoQueRedondeaATau_QuedaEnRangoCeroTau(Double entrada) in <repo>-worktrees\ors-mutacion-3\tests\Ors.Core.Tests\PositiveAngleBordeTests.cs:line 21
  Con error Ors.Core.Tests.PositiveAngleBordeTests.PositiveAngle_NegativoQueRedondeaATau_QuedaEnRangoCeroTau(entrada: -1E-300) [< 1 ms]
  Mensaje de error:
   entrada=-1E-300 r=6,283185307179586 r==Tau=True: devolvio Tau
  Seguimiento de la pila:
     at Ors.Core.Tests.PositiveAngleBordeTests.PositiveAngle_NegativoQueRedondeaATau_QuedaEnRangoCeroTau(Double entrada) in <repo>-worktrees\ors-mutacion-3\tests\Ors.Core.Tests\PositiveAngleBordeTests.cs:line 21

Con error! - Con error:     2, Superado:     2, Omitido:     0, Total:     4, Duración: 5 ms - Ors.Core.Tests.dll (net8.0)
`

Rojo de la fila 2 (`>=` → `>`):

`text
  Con error Ors.Core.Tests.PositiveAngleBordeTests.PositiveAngle_NegativoQueRedondeaATau_QuedaEnRangoCeroTau(entrada: -9,9999999999999998E-17) [3 ms]
  Mensaje de error:
   entrada=-1E-16 r=6,283185307179586 r==Tau=True: devolvio Tau
  Seguimiento de la pila:
     at Ors.Core.Tests.PositiveAngleBordeTests.PositiveAngle_NegativoQueRedondeaATau_QuedaEnRangoCeroTau(Double entrada) in <repo>-worktrees\ors-mutacion-3\tests\Ors.Core.Tests\PositiveAngleBordeTests.cs:line 21
  Con error Ors.Core.Tests.PositiveAngleBordeTests.PositiveAngle_NegativoQueRedondeaATau_QuedaEnRangoCeroTau(entrada: -1E-300) [< 1 ms]
  Mensaje de error:
   entrada=-1E-300 r=6,283185307179586 r==Tau=True: devolvio Tau
  Seguimiento de la pila:
     at Ors.Core.Tests.PositiveAngleBordeTests.PositiveAngle_NegativoQueRedondeaATau_QuedaEnRangoCeroTau(Double entrada) in <repo>-worktrees\ors-mutacion-3\tests\Ors.Core.Tests\PositiveAngleBordeTests.cs:line 21

Con error! - Con error:     2, Superado:     2, Omitido:     0, Total:     4, Duración: 7 ms - Ors.Core.Tests.dll (net8.0)
`

## Restitución

Cada corrida restauró `MathUtil.cs` desde la copia leída antes de la primera
mutación y comparó el SHA-256 del archivo completo. Las cuatro restauraciones
dieron el mismo hash, antes y después del `Rebuild` de cierre:

`text
MathUtil.cs, SHA-256 antes de la primera mutación: 4E42AC829E22BB13A60F1F1252B22AB79A6B142269A7A4CC346DF67EB710315E
MathUtil.cs, SHA-256 al cerrar el barrido:         4E42AC829E22BB13A60F1F1252B22AB79A6B142269A7A4CC346DF67EB710315E
dotnet build <repo>-worktrees\ors-mutacion-3\Ors.slnx -t:Rebuild:  1 Advertencia(s) / 0 Errores  (Tiempo transcurrido 00:00:06.73)
`

El barrido del ítem 662, en `<repo>-worktrees\ors-angle-fuerte`, partió del
mismo hash y lo restituyó tras cada mutación, con `-t:Rebuild` entre medio:

`text
MathUtil.cs, SHA-256 del arbol antes de las sondas: 4E42AC829E22BB13A60F1F1252B22AB79A6B142269A7A4CC346DF67EB710315E
MathUtil.cs, SHA-256 sin `angle %= Tau;`:           4276B8126C87ABF32EC82E9784A6A57B017B7218AA363372658978B7BC700E58
MathUtil.cs, SHA-256 con `angle -= Tau;`:           B2574EFB7FC9FCA8CC1DD9DE0719C5C301C9AC46B16BBE217E9BE2E150EB18E3
MathUtil.cs, SHA-256 al restituir cada vez:         4E42AC829E22BB13A60F1F1252B22AB79A6B142269A7A4CC346DF67EB710315E
dotnet build <repo>-worktrees\ors-angle-fuerte\tests\Ors.Core.Tests\Ors.Core.Tests.csproj -t:Rebuild:  1 Advertencia(s) / 0 Errores
`

## Lo que no muerde

Dos sondas más, corridas y revertidas igual que las dos filas de la tabla: las
dos **siguieron verdes** y dejan medido qué parte de `PositiveAngle` esta suite no
fija.

1. Se quitó `angle %= Tau;` (`MathUtil.cs:47`) dejando el resto intacto. Los cuatro
   casos siguieron verdes: la suite no fija la reducción modular más allá de una
   vuelta, porque sus entradas son 0, ±Tau y dos negativos diminutos, y en todas
   ellas el `%` y la guarda del borde dan el mismo resultado. Un `PositiveAngle(2.5 * Tau)`
   mutado devuelve `0` en vez de `0.5 * Tau` sin que ningún caso lo note.

   `text
   Correctas! - Con error:     0, Superado:     4, Omitido:     0, Total:     4, Duración: 6 ms - Ors.Core.Tests.dll (net8.0)
   `

2. Se cambió el sentido de la vuelta: `angle + Tau` → `angle - Tau` (`MathUtil.cs:50`).
   Cayó el mismo caso del borde por el otro extremo (`r=-6,283185307179586: quedo por
   debajo de cero`) y **no** cayó `PositiveAngle_VueltasCompletas_DevuelvenCero`: el
   `angle %= Tau;` previo convierte `-Tau` en `-0.0`, que no entra en la rama
   negativa. Es decir, la vuelta completa negativa no distingue el signo de la
   corrección.

   `text
   Con error! - Con error:     2, Superado:     2, Omitido:     0, Total:     4, Duración: 7 ms - Ors.Core.Tests.dll (net8.0)
   `

Conclusión medida: de los cuatro casos, **sólo la teoría del borde negativo tiene
dientes**; los dos hechos (`PositiveAngle_VueltasCompletas_DevuelvenCero` y
`PositiveAngle_CeroNegativo_QuedaEnCero`) no cayeron con ninguna de las cuatro
mutaciones aplicadas, y sus aserciones se satisfacen incluso cuando el valor
devuelto es `-0.0` (`Assert.Equal(0.0, r, 12)` lo acepta). No se agregaron filas
`no muerde` a la tabla para no abrir dos huecos nuevos en el índice por dos casos
que el ítem 659 no pidió tocar: queda declarado acá y en `TODO.md` como deuda.
El ítem 662 cerró esa deuda con dos casos nuevos (filas 3 y 4): la reducción
modular ya muerde. Los dos hechos del cero se conservan como casos de rango.

## Lo que agregó el ítem 662

Reproducción del hueco, con el árbol de esta unidad y la suite original del 656
(cuatro casos): se quitó `angle %= Tau;` y los cuatro siguieron verdes, incluidos
los dos hechos que el ítem señalaba.

`text
Correctas! - Con error:     0, Superado:     4, Omitido:     0, Total:     4, Duración: 8 ms - Ors.Core.Tests.dll (net8.0)
`

Con los casos nuevos en su lugar, la misma mutación deja ver qué moría y qué no:
los cinco casos nuevos caen, los cuatro originales —los dos hechos y la teoría del
borde— siguen verdes (`Con error: 5, Superado: 4`, fila 3).

El signo del cero **no** se afirma. `PositiveAngle(-0.0)` devuelve `-0.0` hoy:
es el mismo valor que `0.0`, cumple `r >= 0.0` y `r < Tau`, y
`Assert.Equal(0.0, r, 12)` lo acepta. El contrato declarado es el intervalo
`[0, 2*pi)`, que no dice nada del bit de signo. Afirmarlo con
`double.IsNegative(r)` o con su negación convertiría una decisión de
implementación en contrato, y el ítem no pide ninguna de las dos. Queda declarado:
los dos hechos del cero fijan el rango, no el signo.

La entrada `-3 * Tau - 1e-16` que sugería el ítem no sirve para eso: a 18,85, un
ulp vale ~3,6e-15, así que `-3*Tau - 1e-16` colapsa a `-3*Tau` y no distingue
nada. La fila 4 usa `-3 * Tau - 1e-9`, que sobrevive al redondeo, deja resto
`-1e-9` y resulta en `Tau - 1e-9`.

## Key Learnings

- El borde del rango es lo único que la suite fijaba de verdad: quitar la guarda o
  cerrar la comparación cae por el mismo caso y con el mismo mensaje, `r==Tau=True`.
- La reducción modular (`angle %= Tau;`) no tenía diente: quitarla dejaba los cuatro
  casos verdes. La fila 3 la cubre con `2,5*Tau` y la fila 4 separa `% Tau` de un
  único `-= Tau`.
- Los dos hechos del cero siguen sin diente y no se endurecen: `-0.0` pasa
  `Assert.Equal(0.0, r, 12)` y el contrato del intervalo no fija el signo del cero.
  Convertir esa decisión en aserción sería inventar contrato.
