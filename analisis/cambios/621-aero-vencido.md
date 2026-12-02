# Unidad 621 —

`analisis/AERO-TERMICA.md` se corrigió en el lugar: es superficie de esta
unidad. Este archivo deja los fragmentos para
que no lo era y hoy cita líneas corridas. Las cifras vivas se midieron sobre el
árbol de `<repo>-worktrees\ors-aero-vencido`.

## Fragmentos

`text
archivo:
donde: fila "Calor" de la tabla, línea 106
antes: igual con aire y en vacío (`ThermalModel.CoolInVacuum`, `:368`); el desprendimiento tolera un 3 % sobre la tolerancia (`Vessel.HeatDetachmentMargin`, `Vessel.cs:314`)
despues: igual con aire y en vacío (`ThermalModel.CoolInVacuum`, `ThermalModel.cs:465-483`); el desprendimiento tolera un 3 % sobre la tolerancia (`Vessel.HeatDetachmentMargin`, `Vessel.cs:421`)
comando: grep -n "CoolInVacuum|HeatDetachmentMargin" src/Ors.Core
`

`text
archivo:
donde: fila "Aerodinámica" de la tabla, línea 116, primera cita
antes: `Vessel.FrontalArea` multiplica el coeficiente de forma (`Vessel.cs:264`, 0,5) por `ThermalModel.ExposedLength` (`Vessel.cs:290-291`)
despues: `Vessel.FrontalArea` multiplica el coeficiente de forma (`Vessel.cs:336`, 0,5) por `ThermalModel.ExposedLength` (`Vessel.cs:362-363`)
comando: grep -n "FrontalShapeCoefficient|double FrontalArea" src/Ors.Core/Parts/Vessel.cs
`

`text
archivo:
donde: fila "Aerodinámica" de la tabla, línea 116, eje real del aire
antes: (`FlightSimulator.cs:654`, ítem 401) y `Vessel.DragArea` (`:300`)
despues: (`FlightSimulator.cs:677`, ítem 401) y `Vessel.DragArea` (`Vessel.cs:372`)
comando: grep -n "FrontalArea(flowAxisLocal)|DragArea =>" src/Ors.Core/Physics/FlightSimulator.cs src/Ors.Core/Parts/Vessel.cs
`

`text
archivo:
donde: fila "Aerodinámica" de la tabla, línea 116, comentario del coeficiente
antes: el coeficiente 0,5 es la forma de referencia (`Vessel.cs:279-284`)
despues: el coeficiente 0,5 es la forma de referencia (`Vessel.cs:328-336`)
comando: sed -n 328,336p src/Ors.Core/Parts/Vessel.cs
`

## Por qué no se tocó

La unidad tenía `analisis/AERO-TERMICA.md` y `analisis/cambios/`. La fila
106 de
alineación de los ítems 392 y 393, y la medición confirma que esa es la lectura
vigente. Lo que quedó corrido son sus citas de línea, que sí entran acá.
