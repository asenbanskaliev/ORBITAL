# Piloto de familia de depósitos por huella

Este banco compara el balance nominal del editor con una **hipótesis de juego
no aplicada**. Lee las fichas actuales en ejecución; no copia una tabla externa.
Usa celdas, no volumen tridimensional ni propiedades de propelentes reales.
La relación del escenario se eligió para comparar con la pauta de la familia,
no como evidencia de procedencia independiente de esos valores.

- Presupuesto lleno = número de celdas × 2,5 unidades nominales por celda.
- Presupuesto vacío = presupuesto lleno × 10 %; reserva = lleno − vacío.
- La auditoría muestra exceso actual respecto de la propuesta y cambio
  respecto del valor actual por separado; los dos porcentajes no tienen el
  mismo denominador.
- Se prueban las cuatro huellas, la invariancia al giro, la aditividad de
  la huella y el rechazo de coeficientes o tamaños no válidos.

```sh
dotnet test tests/Ors.Core.Tests --filter FullyQualifiedName~TankGridBalancePilotTests --logger "console;verbosity=detailed"
```

Las líneas `BALANCE_JUEGO` muestran comparación por pieza. Una desviación no
demuestra que la ficha actual sea peor o que la normalizada sea mejor. Tampoco
resuelve procedencia, concede derechos de redistribución, ni comprueba efectos
en misiones, Carrera o partidas. Antes de aplicar otra curva se necesita una
prueba de balance jugable y compatibilidad por ID y versión. No cambia
`PartCatalog`, guardados ni física; no abarca motores.
