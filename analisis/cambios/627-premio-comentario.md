# Ítem 627 — el comentario del premio y `COBERTURA-PIEZAS.md`

Los siete fragmentos de `analisis/cambios/625-piezas-vencidas.md` están **aplicados**
en `analisis/COBERTURA-PIEZAS.md` (encabezado, fila «Carrera», §«El catálogo
completo cuesta…», salida del script, sección «Carrera», deuda 2 y «Key
Learnings»), y el comentario de `CareerRules.MissionReward`
(`src/Ors.Core/Career/CareerRules.cs:183-194`) ya dice las cifras vivas.

## No re-aplicar los cierres de los fragmentos 1 y 6 de 625

Esos dos fragmentos cerraban diciendo que el comentario «sigue en 196 y es de otra
unidad». Al corregirlo en este ítem, esa frase quedó falsa. Ya aplicado en el
documento:

`text
archivo: analisis/COBERTURA-PIEZAS.md
donde: cierre de la nota de vigencia (eran las líneas 25-26 del documento)
antes: > `CareerRules.MissionReward` (`CareerRules.cs:183-192`) quedó vencido en 196 y 26
antes: > y es de otra unidad (`src/`).
despues: > `CareerRules.MissionReward` (`CareerRules.cs:183-192`) ya dice 198, 6122 y 25
despues: > (ítem 627).
`

`text
archivo: analisis/COBERTURA-PIEZAS.md
donde: cierre de la deuda 2 (eran las últimas líneas del fragmento 6)
antes: `CareerRules.MissionReward` (`CareerRules.cs:183-192`) sigue diciendo 196,
antes: 6 113 y 26: es una cifra vencida en `src/`, de otra unidad.
despues: `CareerRules.MissionReward` (`CareerRules.cs:183-192`) ya dice 198,
despues: 6 122 y 25 (ítem 627).
`

## Corrección derivada en la misma sección (no estaba en los siete)

El párrafo que explica la cuenta vieja de 19 arrastraba dos cifras derivadas de los
precios anteriores. Medidas hoy con el script de la sección (control: las 25 no
iniciales a precio suelto y las 9 del árbol a precio suelto):

`text
noInicialesPrecioSuelto=4951 gatedPrecioSuelto=1729
ceil((4951 - 1200) / 198) = ceil(18,94) = 19
`

`4888 → 4951` y `1675 → 1729`; la cuenta de 19 vuelos sigue siendo correcta con el
premio de 198. La cola del párrafo citaba `CareerRules.cs:187-192` y
`CareerTests.cs:217` como si fijaran 26: ahora cita `183-192`, `:205` y `:238-241`.
