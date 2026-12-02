# Pruebas dientes de D6: limite de archivo de 1 MiB

Item 713. El numero no se discute: lo fijo la medicion de
`analisis/c21/D6-LIMITE.md` (§4): **1 MiB = 1 048 576 B**, 3,59x el peor caso de
estres medido (25 naves completas, 292 111 B) y 181x el `partida.json` real de
5 794 B. Lo que se aplica es la regla que el item pide: un archivo por encima del
limite **no se carga en silencio**, se rechaza con `PlayerFileTooLargeException`,
que nombra el tamano real y el limite; el archivo no se toca y no se aparta.

El limite vive en un solo punto, `PlayerFile.Read`: el archivo vivo y su respaldo
`.bak` son las dos lecturas de la puerta, y las tres lecturas de arranque de
`partida.json` pasan por ahi (`Main.cs:456`, `GameFlow.cs:350`,
`FleetSaveService.cs:263` via `Main.cs:537`).

Metodo por fila: una edicion en `src/Ors.Core/`; `dotnet build` del `.csproj`
absoluto de pruebas con `-t:Rebuild`; `dotnet test` del mismo `.csproj` con
`--no-build` y `--filter "FullyQualifiedName~PlayerFileSizeLimitTests"`;
restauracion del texto original y `-t:Rebuild`. La `Ors.Core.dll` volvio al
SHA-256 de la linea base (`B4050A2F7EC4109F60EF6BA1CE51D39FD252C78D2F062F72248A2DD53FF241E7`),
asi que la restauracion es la misma compilacion.

| # | suite | prueba | rama | mutacion | corrida | rojo observado | veredicto |
|---|---|---|---|---|---|---|---|
| 1 | PlayerFileSizeLimitTests | `PlayerFileSizeLimitTests.ArchivoDeUnMiBConUnByteDeMas_SeRechazaConUnMensajeQueNombraElLimiteYElTamano` | `src/Ors.Core/Persistence/PlayerFile.cs:111` la constante `MaxFileBytes` | `1L * 1024 * 1024` → `int.MaxValue` | FALLO en `PlayerFileSizeLimitTests.cs:79` | `Assert.Throws Failure: No exception was thrown` / `Expected: typeof(Ors.Core.Persistence.PlayerFileTooLargeException)` | muerde |
| 2 | PlayerFileSizeLimitTests | `PlayerFileSizeLimitTests.RespaldoPorEncimaDelLimite_NoSeCargaNiTapaElErrorDelArchivoVivo` | `src/Ors.Core/Persistence/PlayerFile.cs:685` la comprobacion del limite, aplicada al respaldo en `:653` | `MaxFileBytes` de `1 MiB` → `int.MaxValue` | FALLO en `PlayerFileSizeLimitTests.cs:174` | `Assert.Throws Failure: No exception was thrown` / `Expected: typeof(System.IO.InvalidDataException)` | muerde |

Las dos pruebas de control —`ArchivoDeUnMiBExacto_SeCarga` y
`PartidaRealDe5794Bytes_SeCarga`— siguen verdes con la mutacion: el diente es el
rechazo, no el borde. El limite solo cubre las lecturas de la puerta; los otros
ocho archivos del jugador todavia leen por `File.ReadAllText` directo
(`D6-LIMITE.md` §5) y los rutina el item 709.
