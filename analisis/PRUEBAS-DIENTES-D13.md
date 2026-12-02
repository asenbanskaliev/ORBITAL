# Pruebas dientes D-13: calibración de los tres umbrales de atraque

`D-13` ordena calibrar `2 m`, `2 m/s` y `10°` **con pruebas independientes**, y
escribir el valor calibrado **antes** de la tabla de bordes de `C-13`, sin
ajustarlo después para aprobar. Esta unidad mide los tres con oráculos que no
son el umbral y no toca `src/`. La calibración se escribe en
`tests/Ors.Core.Tests/DockingThresholdCalibrationTests.cs`, una prueba por
umbral.

## Veredicto

| umbral | oráculo | banda que permite | publicado | veredicto |
| --- | --- | --- | --- | --- |
| distancia | geometría de la rejilla y del contacto entre cajas | 1,0 m a 2,0 m | 2,0 m | **calibrado, en el techo exacto** |
| velocidad relativa | paso de física con el motor más débil y tolerancia de impacto de la pieza más frágil | 1,729412 m/s a 2,5 m/s | 2,0 m/s | **calibrado** |
| ángulo | semiancho de la cara del puerto a la máxima distancia de acople | 0,358099° a 14,477512° | 10,0° | **calibrado** |

## Las cuentas

**Distancia.** La rejilla mide 1 m por celda (`CoverageRules.cs:19-21`) y
`PartInstance.LocalCenter` suma `Width` y `Height` como metros
(`PartInstance.cs:148`), así que el único puerto del catálogo, 1×1
(`PartCatalog.cs:650-658`), ocupa una celda. `VesselCollision` separa las cajas
que se solapan (`VesselCollision.cs:130-146`), así que dos puertos no pueden
quedar a menos de medio ancho más medio ancho:

`text
contacto = 1,0/2 + 1,0/2 = 1,0 m      (caras tocándose)
techo    = 1,0 + una celda vacía = 2,0 m   (una celda de hueco ya se ve)
publicado 2,0 m  ∈ [1,0; 2,0]            margen sobre el piso 100 %, sobre el techo 0
`

El valor cae en el borde superior: **no admite aumento**. Es el único punto de
los tres con margen cero y la razón es geométrica, no elegida: el techo es la
celda.

**Velocidad relativa.** La nave más liviana que puede atracar y maniobrar es
`sonda` 3,0 t (`PartCatalog.cs:90`) + `engine_kolibri` 0,5 t y 15 tf
(`:186-188`) + `tank_1x2` 0,5 t secas (`:124`) + puerto 0,2 t (`:656`) + RCS
0,05 t (`:262`), o sea **4,25 t secas**: es el peor caso de aceleración. Un paso
de física es `MaxPhysicsStep = 0,05 s` (`FlightSimulator.cs:82`) y el traslado
del RCS abre la válvula entera sin escalado analógico (`Vessel.cs:823-830`):

`text
salto del motor = 15 tf · 9,8 / 4,25 t · 0,05 s = 1,729412 m/s
salto del RCS   = 1,5 tf · 9,8 / 4,25 t · 0,05 s = 0,172941 m/s
piso de control = 1,729412 m/s     (el salto más grueso: por debajo, un paso salta el umbral)
techo           = 2,5 m/s          (CrashTolerance del RCS, la pieza más frágil: PartCatalog.cs:267)
publicado 2,0 m/s ∈ [1,729412; 2,5]   +15,6 % sobre el piso, −20 % bajo el techo
`

**Ángulo.** La cara del puerto mide una celda, o sea un semiancho de 0,5 m. En el
peor caso los puertos están a la máxima distancia que la regla acepta y el eje
de uno se desplaza lateralmente `d·sin θ`; cuando ese desplazamiento supera el
semiancho, el eje pasa al lado de la cara:

`text
techo = asin(0,5 / 2,0) = 0,252680 rad = 14,477512°
piso  = 2,5 rad/s² · 0,05 s · 0,05 s = 0,00625 rad = 0,358099°   (un paso de giro a tope)
publicado 10,0° ∈ [0,358099; 14,477512]   margen sobre el techo 30,9 %
`

El piso de giro usa la autoridad por defecto `2,5 rad/s²`
(`FlightSimulator.cs:209`) con `torque = eje·autoridad·inercia`
(`Vessel.cs:784`).

## Qué afirma cada prueba

- `DockingThresholdCalibrationTests.DistanciaDeAtraque_CalibradaContraLaGeometriaDelPuerto`
- `DockingThresholdCalibrationTests.VelocidadDeAtraque_CalibradaContraElEmpujeMinimoYElPasoDeFisica`
- `DockingThresholdCalibrationTests.AnguloDeAtraque_CalibradaContraLaGeometriaDelPuerto`

Cada una hace tres cosas: imprime la cuenta en el mensaje de toda aserción,
comprueba que el valor publicado cae dentro de la banda derivada y comprueba el
comportamiento de `DockingRules.CanDock` en el borde congelado al ±1 %
(`1,99`/`2,01` m, `1,99`/`2,01` m/s, `9,9`/`10,1`°) y en los dos extremos
geométricos de la banda. Las aserciones de comportamiento son las que atan la
calibración a `src/`: si la constante cambia, dejan de cumplirse.

## Mutación

La mutación se aplicó sobre el **oráculo de la prueba**, porque `src/` está fuera
de la superficie escribible de esta unidad. Es un diente de oráculo en la
taxonomía de `C19-R2` §1: demuestra que la aserción está viva y que el valor
esperado no es gratis.

| suite | prueba | mutación | rojo observado | restitución | veredicto |
|---|---|---|---|---|---|
| DockingThresholdCalibrationTests | DockingThresholdCalibrationTests.DistanciaDeAtraque_CalibradaContraLaGeometriaDelPuerto | `double techo = contacto + ancho;` → `contacto + medioAncho;` (techo 2,0 → 1,5 m) | `la distancia publicada deja más de una celda de hueco visible. cuenta: medio ancho 0,5 m; contacto 1 m; techo = contacto + una celda 1 m = 1,5 m; publicado 2 m` / `Con error! - Con error: 1, Superado: 0, Omitido: 0, Total: 1` | literal restituido a `contacto + ancho`; enfocado verde otra vez (`Total: 3`) | muerde |
| DockingThresholdCalibrationTests | DockingThresholdCalibrationTests.VelocidadDeAtraque_CalibradaContraElEmpujeMinimoYElPasoDeFisica | `double dt = FlightSimulator.MaxPhysicsStep;` → `double dt = 1.0;` | `cuenta: masa seca 4,25 t; paso 1 s; salto del motor 34,588235294117645 m/s; salto del RCS 3,458823529411765 m/s; piso 34,588235294117645 m/s; techo 2,5 m/s (tolerancia más frágil); publicado 2 m/s` / `Con error! - Con error: 1, Superado: 0, Omitido: 0, Total: 1` | literal restituido a `FlightSimulator.MaxPhysicsStep`; enfocado verde otra vez (`Total: 3`) | muerde |
| DockingThresholdCalibrationTests | DockingThresholdCalibrationTests.AnguloDeAtraque_CalibradoContraLaGeometriaDelPuerto | `double distanciaPeor = DistanciaPublicada;` → `DistanciaPublicada + puerto.Width;` (2,0 → 3,0 m) | `el ángulo publicado desalinea los ejes más de lo que la cara del puerto admite. cuenta: semiancho 0,5 m; distancia peor 3 m; techo asin(0,5/3) = 9,594068226860461°; piso de un paso 0,35809862195676456°; publicado 10°` / `Con error! - Con error: 1, Superado: 0, Omitido: 0, Total: 1` | literal restituido a `DistanciaPublicada`; enfocado verde otra vez (`Total: 3`) | muerde |

## Evidencia literal

`text
dotnet test <repo>-worktrees\ors-d13-calibracion\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~DockingThresholdCalibration"
  Correctas! - Con error:     0, Superado:     3, Omitido:     0, Total:     3, Duración: 24 ms - Ors.Core.Tests.dll (net8.0)
`

## Límites declarados

- La banda de la velocidad es un intervalo de **admisibilidad**, no un valor
  único: dos hechos independientes la acotan por abajo y por arriba, y `2,0`
  cae adentro. La calibración no afirma que `2,0` sea el óptimo, porque no hay
  oráculo que lo fije.
- La banda de la distancia gasta todo su margen: `2,0 m` es exactamente el
  techo. Un aumento no tiene defensa geométrica.
- El cambio transitorio del oráculo se hizo sólo en
  `tests/Ors.Core.Tests/DockingThresholdCalibrationTests.cs`, que es superficie
  de esta unidad. `src/` quedó sin cambios.

## Key Learnings

- Los tres umbrales publicados caen dentro de una banda medida con geometría y
  dinámica, no con el propio número: los tres quedan calibrados y la distancia
  queda en el borde exacto.
- El oráculo más útil fue el más cercano al producto: la tolerancia de impacto
  del catálogo para la velocidad y la celda de la rejilla para la distancia.
- Un diente de oráculo demuestra que la aserción está viva, no que el código de
  producción la haga pasar; esa distinción queda escrita en la tabla.
