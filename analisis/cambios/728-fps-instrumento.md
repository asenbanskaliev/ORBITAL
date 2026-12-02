archivo: PRUEBAS.md
donde: bloque "Total contado con el runner el 2/12/2026" (lineas 20-31) y tabla "Suites existentes"
antes:
`
Total: 1213 casos en 172 suites
`
`
Correctas! - Con error:     0, Superado:  1213, Omitido:     0, Total:  1213
`
despues:
`
Total: 1286 casos en 187 suites
`
`
Correctas! - Con error:     0, Superado:  1286, Omitido:     0, Total:  1286
`
comando: `dotnet test <repo>-worktrees\ors-instrumento-fps\tests\Ors.Core.Tests\Ors.Core.Tests.csproj`
nota: el documento ya venia vencido (antes de esta unidad el runner daba 1280 casos en 186 suites); esta unidad suma 6 casos y 1 suite, `ContadorDeCuadrosTests`. Si la tanda cierra con mas pruebas, vale la cifra que de el runner al cerrar, no esta.

archivo: PRUEBAS.md
donde: tabla "Suites existentes", entre las filas de `ClavesUsadasEnElJuegoTests` y `ControlSurfaceTests`
antes: falta la fila
despues: `| ContadorDeCuadrosTests | 6 | Calculo del instrumento de FPS (item 728): con intervalos conocidos los FPS medios son cuadros/ventana y no el promedio de 1/dt, el minimo es el peor cuadro y el percentil pedido es el que se informa; el calentamiento declarado no entra en la cuenta; y una ventana vacia, de un solo cuadro o mas corta que el minimo declarado devuelve el motivo con las tasas en cero, sin numero inventado. |`
comando: `dotnet test <repo>-worktrees\ors-instrumento-fps\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~ContadorDeCuadrosTests"`

archivo: PRUEBAS.md
donde: despues de la tabla de banderas de escena (lineas 382-401)
antes: falta la nota
despues: `--fps-instrument` no esta en la lista de `tools/verify.ps1`: mide tiempos entre cuadros de una ventana real (item 728) y lo corre la campaña del item 729. Se lanza sobre `res://Scenes/Main.tscn` (`--path game --quit-after 200000 res://Scenes/Main.tscn -- --fps-instrument`), pide `VSyncMode.Disabled` mientras mide y lo restituye al cerrar, y publica una sola linea `FPSTEST fps_medios/... ventana_s/cuadros...`; con `--headless` publica `FPSTEST NO_MEDIDO` y sale con codigo 2.
comando: ninguno (no hay cifra)

archivo: README.md
donde: linea 115, "**Con prueba ejecutable** (`dotnet test`, 1193 casos..."
antes: `1193 casos` y `de esos 1193, 0 están en Skip` y `cierra en 1193 superadas`
despues: `1286 casos` y `de esos 1286, 0 están en Skip` y `cierra en 1286 superadas`
comando: `dotnet test <repo>-worktrees\ors-instrumento-fps\tests\Ors.Core.Tests\Ors.Core.Tests.csproj`
nota: misma advertencia que arriba: el README ya decia 1193 cuando el arbol tenia 1280. Esta unidad aporta 6 casos.
