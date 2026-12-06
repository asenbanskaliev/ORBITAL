# Balance nominal del catálogo de ORBITAL

El CSV lee en ejecución el catálogo y la tarifa nominal calculada de Carrera,
sin duplicar los datos ni escribir en el juego. Regeneración desde la raíz:

```console
dotnet run --project tools/Ors.Catalog.Balance -c Release -- balance-catalogo.csv
dotnet test tests/Ors.Core.Tests -c Release --filter FullyQualifiedName~CatalogoInvariantesBalanceTests
```

- **Combustible y peso lleno por celda** no son la misma métrica. La celda es
  superficie de la huella 2D; no es densidad volumétrica.
- **Empuje/masa propia llena** es una relación nominal del juego para una
  ficha aislada; no incluye nave, gravedad local, arrastre o carga externa.
- **Δv propio ideal** solo se presenta con empuje y combustible en la misma
  ficha; una celda vacía no significa que la pieza no aporte a una nave.
  Dividir créditos por ese valor solo procede cuando figura ese Δv.
  Precio nominal no significa coste efectivo de desbloqueo.
- Las pruebas acotan invariantes estructurales. No imponen un empuje mínimo ni
  igualan masas, capacidades, costes o tamaños.

## Puntos a revisar sin cambiar el balance

En la base auditada, los cuatro depósitos muestran masa llena/seca de 10.
El **2×8** tiene **45 t de combustible en 16 celdas (2,8125 t/celda)** frente a
**2,25 t/celda** en los otros tres, una diferencia de **25 %**. Si se usa la
masa llena, el contraste es **3,125 frente a 2,5 t/celda**. No implica una
decisión de sustituir valores. Si se decide calibrarlos, comprobar los planos y
partidas de prueba existentes antes de tocar el catálogo.

El **Valiant** tiene aproximadamente **4,44 tf nominales por celda** frente a
**30** del **Hawk**. No es una comparación de rendimiento en vuelo: son fichas
con tamaños y atributos distintos. El indicador se usa para abrir una prueba de
juego, no como umbral de fallo ni como modelo de hardware real.
