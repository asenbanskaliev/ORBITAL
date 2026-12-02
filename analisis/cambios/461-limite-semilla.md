Fragmento de documentacion de la unidad 461 (`refactor(semilla): el largo del texto sale de Maximum`).

`text
archivo: PRUEBAS.md
donde: tabla de suites, fila nueva en orden alfabetico antes de `ThermalTests`
antes: falta la fila
despues: | `TerrainSeedTests` | 28 | Semilla del terreno escrita por el jugador: los digitos se leen como el numero escrito (con espacios y ceros a la izquierda), un texto vacio, con letras, con signo, con separadores o de mas cifras que el tope se rechaza sin inventar un valor, el rango se recorta a 0..999999, el largo del texto sale del tope —con topes de seis, siete y ocho cifras el lector acepta el largo que le corresponde y rechaza un digito mas, el campo de la pantalla toma de ahi su `MaxLength` y ninguno de los dos tiene un seis escrito aparte—, la semilla de fabrica (0) se escribe «0» y 4242 se sigue leyendo y escribiendo igual, y la semilla elegida cambia el relieve mientras la de fabrica reproduce el terreno de siempre. |
comando: dotnet test --list-tests --filter "FullyQualifiedName~TerrainSeedTests"
nota: Reemplaza la fila de `analisis/cambios/440-e2e-acceso.md:37` (16 casos, «de mas de seis cifras», sin el largo derivado). Esa fila no se aplica por separado: se inserta esta.
`

No hay otro documento que corregir: el tope de la pantalla sigue en 999999, asi que la linea del manual «Semilla del terreno, de 0 a 999999» (`400` en `440-e2e-acceso.md`) y la del aviso `difficulty.seedInvalid` (`Localization.cs:301`, `:615`) siguen diciendo la verdad.
