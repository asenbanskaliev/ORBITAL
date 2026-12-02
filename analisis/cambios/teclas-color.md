archivo: PRUEBAS.md
donde: bloque «Total contado con el runner el 29/11/2026», línea del total
antes: Total: 834 casos en 109 suites
despues: Total: 848 casos en 109 suites
comando: dotnet test --list-tests

archivo: PRUEBAS.md
donde: párrafo que explica la suma de la tabla, línea «98 filas que dan 834»
antes: 98 filas que dan 834. La
despues: la suma de la tabla se regenera con el comando de abajo y el runner informa 848. La
comando: dotnet test --list-tests

archivo: PRUEBAS.md
donde: párrafo «El conteo sale de», línea «cierra en 834 sobre 98 filas»
antes: comando) y la columna `Casos` de la tabla cierra en 834 sobre 98 filas (el
despues: comando) y la columna `Casos` de la tabla se regenera para cerrar en 848 (el
comando: dotnet test --list-tests

archivo: PRUEBAS.md
donde: tabla «Fuentes de verdad», fila «Casos y suites»
antes: | Casos y suites | 834 casos en 109 suites | `dotnet test --list-tests`, agrupando por la clase del nombre completo (el comando de «Suites existentes»); la tabla se regenera, no se edita a mano |
despues: | Casos y suites | 848 casos en 109 suites | `dotnet test --list-tests`, agrupando por la clase del nombre completo (el comando de «Suites existentes»); la tabla se regenera, no se edita a mano |
comando: dotnet test --list-tests

archivo: PRUEBAS.md
donde: bloque `text de la sección de suites, fila de `PartColorTests` (línea 139)
antes: | `PartColorTests` | 5 | Color por pieza: un color propio sobrevive el guardado de la partida y el plano, dos piezas del mismo tipo conservan colores distintos, una pieza sin color propio no escribe el campo y vuelve sin color, y un color que no es #RRGGBB se rechaza al cargar. |
despues: | `PartColorTests` | 8 | Color por pieza: un color propio sobrevive el guardado de la partida y el plano, dos piezas del mismo tipo conservan colores distintos, una pieza sin color propio no escribe el campo y vuelve sin color, un color que no es #RRGGBB se rechaza al cargar, el texto guardado es #RRGGBB en mayúsculas y vuelve a entrar, se lee recortando los extremos pero exigiendo el numeral y seis dígitos hexadecimales, y la copia de una pieza conserva su color. |
comando: dotnet test --list-tests --filter "FullyQualifiedName~PartColorTests"

archivo: PRUEBAS.md
donde: tabla «Suites existentes», entre `IntegritySaveTests` y `LineasDelHudEnNavesDeFabricaTests` (la fila sigue faltando: el fragmento `407-teclas.md` la proponía con 12 casos y este la reemplaza con 23)
antes: falta la fila
despues: | `KeyBindingsTests` | 23 | Mapa de teclas: la tabla de fábrica es la escrita y se consulta por acción suelta, el remapeo no toca las demás acciones y rechaza una tecla repetida nombrando la acción que la tiene, atar una acción a su propia tecla no es conflicto, una tecla vacía nombra la misma acción, `Reset` y `ResetAll` vuelven a fábrica, un mapa sin diccionario sigue respondiendo con la fábrica, el archivo conserva y recorta el remapeo y completa las acciones que faltan, rechaza una versión desconocida con su número y devuelve fábrica ante un archivo vacío, roto, nulo o bloqueado. |
comando: dotnet test --list-tests --filter "FullyQualifiedName~KeyBindingsTests"
