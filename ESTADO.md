# ESTADO.md — Estado del proyecto

Página de entrada. Verificada el 2/12/2026. Cada cifra lleva el comando que la
produce; lo que no se pudo comprobar está marcado como **no determinado**. Los
documentos largos se enlazan, no se copian.

## 1. Qué es

- **Orbital Rocket Simulator (ORS)**: simulador de vuelo espacial 2D.
- **`src/Ors.Core`**: biblioteca.NET 8 pura, sin dependencias de motor.
- **`game/`**: capa de presentación en Godot 4.7.2 mono que consume el núcleo.
- **`Ors.slnx`**: agrupa el núcleo, el juego y `tests/Ors.Core.Tests`.
- Arquitectura y decisiones: `ARQUITECTURA.md`.

## 2. Cómo compilar y probar

`powershell
dotnet build Ors.slnx                                    # solución completa
dotnet test                                              # suite del núcleo
dotnet test --filter "FullyQualifiedName~FlightTests"    # una suite
dotnet test --list-tests                                 # inventario de casos
pwsh -File tools/verify.ps1                              # build + suite + escenas
  pwsh -File tools/verify.ps1 -Perfil                         # el perfil de rendimiento decide
pwsh -File tools/verify.ps1 -SoloNucleo                  # build + suite
pwsh -File tools/verify.ps1 -SinEscenas                  # salteo declarado
pwsh -File tools/verify.ps1 -RutaGodot '<ruta al exe>'   # Godot explícito
`

`tools/verify.ps1` devuelve 0 solo si pasó todo; si no encuentra Godot **sale
con código 2 y enumera las escenas que no corrió**. Estrategia y criterios de
escritura de pruebas: `PRUEBAS.md`.

## 3. Cifras de referencia histórica

Esta tabla conserva una medición local. Para resultados posteriores, consulta
[los jobs de GitHub Actions](https://github.com/asenbanskaliev/ORBITAL/actions)
por rama y commit, o ejecuta los comandos de la tabla. No se combinan cifras
históricas de mutación con recuentos de una ejecución más reciente.

| cifra | valor | comando que la produce |
| --- | ---: | --- |
| Casos de prueba | 1220 | `dotnet test --list-tests` |
| Suites | 176 | ídem, agrupando por el cuarto segmento del nombre completo |
| Resultado de la suite | 1220 superadas, **0 omitidas**, 0 errores, 1220 en total | `dotnet test`: `Con error: 0, Superado: 1220, Omitido: 0, Total: 1220` |
| Casos aplazados | **0 hoy**: los diez casos de C15 que quedaron en `Skip` se levantaron en el ítem 584 y pasan | `dotnet test`; la historia de cada uno, en `PRUEBAS.md` «Casos aplazados con `Skip`» |
| Banderas de autotest | 29 únicas (30 coincidencias) | `Select-String -Path game/Scripts/*.cs -Pattern '"--[a-z0-9-]+"' -AllMatches` y valores únicos |
| Piezas del catálogo | 30 | `Select-String -Path src/Ors.Core/Parts/PartCatalog.cs -Pattern '^\s+Id = "'` |
| Autotests de escena | 28 (25 en `SelfTest.cs` + `--menu-test` + `--editor-test` + `--hub-test`) | `pwsh -File tools/verify.ps1 -ListarEscenas` (una bandera por línea) |
| Suites con auditoría por mutación | **176 de 176** (amplitud: las 176 suites tienen al menos una fila); **509 de 1220** pruebas auditadas, 41,7 % (profundidad) | `pwsh -File tools/cobertura-mutacion.ps1`; el recuento queda en `analisis/AUDITORIAS-POR-MUTACION.md:108-162` |

## 4. Qué está cerrado

Una línea por área; la evidencia es la suite que lo fija o la bandera que lo corre.

- **Vuelo**: órbita, separación, predicción y reversión — `FlightTests`, `TrajectoryPredictorTests`, `RevertTests`.
- **Física**: integrador, arrastre, calor y órbitas analíticas — `PhysicsTests`, `ThermalTests`, `OrbitalTests`.
- **Sandbox de vuelo**: cinco casillas que el jugador enciende desde el menú de pausa —combustible infinito, sin gravedad, sin arrastre atmosférico, piezas irrompibles y sin daño por calor— más el relleno de tanques; el estado es de la partida y el HUD avisa cuando hay alguna encendida — `SandboxOptions`, `game/Scripts/SandboxPanel.cs`, `SandboxTests` (13 casos) y las líneas `sandbox` de `--pause-test`, `--fleet-test` y `--save-test`.
- **Bases**: anclar, reabastecer, reparar y soltar — siete suites `Base*` y `--base-test`.
- **Carrera y economía**: fondos, precios, mejoras y desafíos — `CareerTests`, `UpgradeTests`, `--career-test`.
- **Hub de carrera**: pantalla `res://Scenes/Hub.tscn` con el saldo, los tres desafíos del catálogo y las seis mejoras agrupadas por sus tres ramas; lee `carrera.json`, `mejoras.json` y `desafios.json` y no escribe ninguno — `game/Scripts/Hub.cs`, `--hub-test`.
- **HUD**: franja, telemetría en los dos idiomas, piezas, motivos y fases del núcleo, topes de ancho, bitácora y su podado — `--hud-test` (treinta y cinco familias).
- **Editor**: catálogo, paleta, diseños, tienda, tutorial y la barra en los dos idiomas — `--editor-test`.
- **Persistencia**: partida, flota, piezas, recursos y anclaje — `PersistenceTests`, `SaveAllPartsTests`, `FleetSaveTests`.
- **Paracaídas y agua**: dos fases, amerizaje y rieles sobre el mar — `ParachuteTests`, `WaterTests`, `RailsWaterTests`.
- **Aterrizaje**: tolerancia de patas con y sin mejora — `PrecisionLandingTests`.
- **Sonido**: señales sintetizadas, sin archivos de audio — `SoundBankTests`.
- **Tutorial**: construcción y vuelo, con pasos que avanzan solos; el progreso completado viaja en la partida y no se vuelve a empezar - `TutorialTests`, `--editor-test`, `--save-test`.

## 5. Qué está abierto

Los ítems `[ ]` de `TODO.md` (fuente única; se actualizan al cerrar cada unidad).
Agrupados por frente:

- **Publicación** (ítem 173): el repositorio ya es público; sigue pendiente
  decidir la licencia de los materiales propios y revisar el contenido distribuido.
- **Herramientas** (ítem 190, cerrado): el índice de auditorías ya no se
  actualiza a mano; `tools/cobertura-mutacion.ps1 -Actualizar` reescribe el
  recuento y los dos bloques de huecos desde los informes y `--list-tests`
  (`TODO.md:324`).
- **Cableado** (ítem 194, cerrado): `Vessel.ApplyReactionTranslation`
  (`src/Ors.Core/Parts/Vessel.cs:806`) **sí tiene llamador de producción**:
  `src/Ors.Core/Physics/FlightSimulator.cs:640`
  lo invoca en cada paso con el eje traslacional del RCS. Corregido el 1/12/2026
  (ítem 586); esta página lo declaraba huérfano.
- **Capa de juego** (ítems 196 y 197, cerrados): **0 huérfanos reales** —los dos
  del ítem 196 se borraron, `AUDITORIA-CABLEADO-JUEGO-2.md:16`— y trece miembros
  que solo llaman los autotests.
- **Esta página** (ítem 198): cubierta por este documento; la casilla en
  `TODO.md` queda a cargo del cierre de la unidad.

## 6. Auditorías por mutación

<!-- inicio cifras de auditoria -->
**176 de 176 suites** tienen al menos una mutación observada. Esa cifra mide
**amplitud**: dice que las 176 clases de prueba tienen alguna fila de auditoría, y
nada más. La **profundidad** es otra medida: **509 de 1220 pruebas** (41,7 %)
tienen un mutante propio que las pone en rojo. Por eso **711 pruebas siguen sin
fila propia**: viven en una suite ya auditada y ninguna mutación las tocó, así
que `176 / 176` **no** significa «todo auditado»: mide amplitud, no profundidad.
Las seis suites que el ítem 608 sumó a la auditoría (`FuzzSolarSystemTests`,
`FuzzStructureTests`, `PropertyActivationZoneTests`, `PropertyCollisionTests`,
`PropertyCareerFundsTests` y `ClavesUsadasEnElJuegoTests`, 18 pruebas) ya tienen
su fila: hoy no queda ninguna suite sin auditoría. El índice registra 848 filas de
auditoría sobre esas 509 pruebas y **0 huecos abiertos**: las 41 filas de
veredicto flojo tienen corrección posterior en su informe o un ítem `[x]` de
`TODO.md` que las cierra. El recuento está en
`analisis/AUDITORIAS-POR-MUTACION.md:108-162` y los dos bloques de huecos en
`analisis/AUDITORIAS-POR-MUTACION.md:290-353`; el
script informa «suites con auditoria: 176 / 176», «suites sin auditoria: 0» y
cierra en «509 auditadas + 711 en suites auditadas sin auditar + 0 en suites
sin auditar = 1220 [OK]».
<!-- fin cifras de auditoria -->

## 7. Estado de publicación

- **Repositorio y rama**: [ORBITAL](https://github.com/asenbanskaliev/ORBITAL)
  es público y `main` es su rama principal. La publicación inicial está descrita
  en [TRASPASO-GITHUB.md](TRASPASO-GITHUB.md).
- **Licencia del proyecto**: no hay `LICENSE` en la raíz y no se presume una
  licencia de reutilización. Los avisos de terceros son independientes y se
  conservan junto a los recursos que correspondan.
- **Próximas publicaciones**: seguir la [lista de comprobación](PUBLICAR.md).

## 8. Qué NO está verificado

- **El material de referencia dla referencia medida vive fuera de este worktree**
  (, `analisis/PROCEDENCIA.md:31-32`): ninguna cita a
  `el ensamblado de referencia` se puede revalidar aquí.
- **Las cifras de la referencia son transcripciones**: se leyeron en otra máquina y no
  hay copia de la referencia en el repositorio.
- **Los tiempos de `--perf-test` dependen de la máquina** (`PRUEBAS.md:293-296`); solo
  el resumen con `digest` es comparable byte a byte.
- **Los autotests de escena requieren Godot 4.7.2 mono instalado**. La corrida de
  esta página fue completa el 2/12/2026: `pwsh -File tools/verify.ps1` cerró en
  «verificacion COMPLETA en verde: build, suite y 28 verificaciones de escena»; una de
  las 28, `--hud-test`, se corre con ventana porque su familia de píxeles no mide sin
  framebuffer (ítems 615 y 649).
  Sin Godot el script sale con código 2 y enumera las escenas que no corrió.
- **La suite del núcleo y las 28 escenas** sí se corrieron para esta página
  (`dotnet test`, 1220 superadas y 0 omitidas sobre 1220; `verify.ps1`, 28 de
  28); el render solo lo mira `--hud-test`, que la puerta corre con ventana.
