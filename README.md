# ORBITAL ROCKET SIMULATOR

**Construye. Despega. Explora.** — *Build. Launch. Explore.*

Simulador de vuelo espacial 2D en C#. El núcleo (`Ors.Core`) es una biblioteca.NET 8 sin motor gráfico; `Ors.Game` es la capa de presentación en Godot 4.7.2
mono que lo consume. La versión declarada es `0.1.0`
(`game/project.godot`).

## Qué hace

| Área | Qué resuelve |
| --- | --- |
| Vuelo orbital | Órbitas analíticas (Kepler), propagación del tiempo acelerado, nodos de maniobra, transferencias entre cuerpos, pilotado de ascenso, reingreso, aterrizaje y destrucción por impacto. |
| Construcción de naves | Catálogo de piezas, montaje por etapas, masa, centro de masa, inercia, empuje, consumo de combustible y delta-v. |
| Editor | Colocación, rotación, simetría, paleta, tienda de mejoras, tutorial de construcción y guardado de diseños. |
| Hub de misiones (carrera) | Pantalla `res://Scenes/Hub.tscn` con saldo, desafíos y mejoras; economía, precios y árbol de progresión. |
| Sandbox | Cinco opciones desde el menú de pausa: combustible infinito, sin gravedad, sin arrastre atmosférico, piezas irrompibles y sin daño por calor. |
| Persistencia | Partida, flota, piezas, recursos, anclaje, ajustes y mapa de teclas, con validación previa, respaldo `.bak` y protección ante escrituras simultáneas. |

## Requisitos

- **SDK de.NET 8** (el proyecto apunta a `net8.0`).
- **Godot 4.7.2 mono**, solo para jugar y para los autotests de escena. El
  núcleo y las pruebas no lo necesitan: `Godot.NET.Sdk` 4.7.2 está publicado en
  nuget.org y `NuGet.config` declara únicamente esa fuente, así que la primera
  restauración requiere conexión.

## Compilar

`powershell
dotnet build Ors.slnx
`

## Ejecutar

`powershell
godot --path game
`

La escena principal es `res://Scenes/Menu.tscn` (`game/project.godot`); el resto
del árbol —renderizador, HUD, pausa— se construye por código. Antes hay que
compilar: la capa de presentación usa `Godot.NET.Sdk`.

## Probar

`powershell
dotnet test                                              # toda la suite del núcleo
dotnet test --filter "FullyQualifiedName~FlightTests"    # una suite
dotnet test --list-tests                                 # inventario de casos
`

`dotnet test` no abre ventana: la capa de juego (render, entrada, audio) se
verifica con los autotests de escena o con revisión manual guiada.

### Verificación completa

`powershell
pwsh -File tools/verify.ps1                # build + suite + escenas
pwsh -File tools/verify.ps1 -SoloNucleo    # solo build + suite
pwsh -File tools/verify.ps1 -SinEscenas    # idem, salteo declarado
pwsh -File tools/verify.ps1 -Perfil        # el presupuesto de rendimiento decide
pwsh -File tools/verify.ps1 -ListarEscenas # imprime las escenas y sale
pwsh -File tools/verify.ps1 -RutaGodot '<ruta al ejecutable de Godot 4.7.2 mono>'
`

`tools/verify.ps1` compila, corre la suite y lanza cada escena con su autotest.
Hay tres códigos de salida: `0` (todo pasó), `1` (falló el build, la suite o
una escena) y `2` (la verificación no pudo correrse entera; por ejemplo, porque
falta Godot: en ese caso el script enumera las escenas que no corrieron y
ofrece `-SinEscenas` para saltearlas a propósito). El binario se busca, en este
orden, en `-RutaGodot`, en la variable `GODOT`, en el `PATH` y en las carpetas
habituales de instalación.

### Autotests de escena

Cada escena tiene su bandera y devuelve código de salida:

`powershell
godot --headless --path game -- --autotest
`

La lista viva la imprime `pwsh -File tools/verify.ps1 -ListarEscenas`, una
bandera por línea. Todas corren sin ventana salvo `--hud-test`, que mide los
píxeles de la nave y necesita framebuffer, por eso se abre con ventana.

## Estructura del repositorio

| Ruta | Contenido |
| --- | --- |
| `Ors.slnx` | Solución con el núcleo, el juego y las pruebas. |
| `src/Ors.Core/` | Biblioteca.NET 8 pura: física, órbitas, mundo, piezas, persistencia, ajustes, telemetría, texto, carrera y tutoriales. Sin dependencias de motor. |
| `game/` | Capa de presentación en Godot 4.7.2 mono: escenas, renderizador, HUD, menús, editor, hub y audio. |
| `tests/Ors.Core.Tests/` | Pruebas xUnit del núcleo. |
| `docs/` | Manual del jugador y diseños de mecánica. |
| `analisis/` | Informes de auditoría, dictámenes de los ciclos, evidencia medida y matrices de mutación. |
| `tools/` | Scripts de verificación, cierre de tanda y mantenimiento. |
| `ESTADO.md`, `PLAN.md`, `TODO.md`, `PRUEBAS.md`, `ARQUITECTURA.md` | Estado vivo, plan por megatandas, cola de trabajo, estrategia de pruebas y decisiones de arquitectura. |

## Estado de la línea de trabajo

- La línea usa identificadores de ciclo **C01 a C24**. Los doce primeros
  cerraron en la fase previa (tag `fase-c01-c12`) y C13 a C18 llegaron a una
  cuarta aceptación independiente, aprobada, con el criterio de «ningún P0/P1
  confirmado y abierto» (`analisis/C18QUATER-VALIDACION.md`).
- El paquete en curso trabaja **PRE19 y C19 a C24**: física, rendimiento,
  persistencia, recorrido de jugador, criterios visuales y exportación.
- **Ningún ciclo de ese paquete puede declarar PASS**: la firma de los 39
  criterios está en 0 (`analisis/pre19/PRE19-I.md`, ítem 734 de `TODO.md`) y la
  auditoría de los 29 trabajos marca NO o PARCIAL en cada ciclo
  (`analisis/AUDITORIA-29-TAREAS.md`). Un entregable completo no es un PASS: un
  ciclo exige requisitos obligatorios, evidencia, revisión por alguien distinto
  del autor y resolución de defectos.
- La cola viva está en `TODO.md`; hoy tiene siete ítems abiertos: mediciones
  pendientes, trabajo de instrumentación y decisiones del propietario.

## Limitaciones conocidas

- **Publicación**: falta `LICENSE` (sin ella el repositorio queda con todos los
  derechos reservados) y hay datos personales en `PROGRESO.md`; qué documentos
  internos suben sigue sin decidirse (`ESTADO.md`).
- **Ningún ciclo con PASS**: las mediciones del paquete en curso están
  incompletas. El contraste contra 60 FPS quedó `NO_MEDIDO` (ítem 729), la
  última medición registrada del ciclo C23 deja 9 de 34 criterios visuales con
  veredicto medido y la matriz de recorrido de jugador sigue en 0 de 36 casos
  ejecutables (ítem 742).
- **Persistencia**: el PR #395 protege las versiones futuras explícitas del
  archivo vivo y del respaldo con copias verificadas SHA-256, sin eliminar los
  datos desconocidos (ítem 739). El PR #396 publica primero un diario íntegro
  para recuperar conjuntamente las compras del editor (carrera, mejoras y
  desafíos). Los lectores de esta compilación completan la transacción antes
  de acceder al progreso; los archivos independientes no son atómicos para
  lectores externos. El PR #400 extiende el diario a partida y desafíos;
  el #401 verifica diez terminaciones reales del proceso y la recuperación
  de una sola generación. El #402 añade ranuras de vuelo, autoguardado
  configurable y transferencia de partidas; el #404, transferencia de planos.
  Las ranuras no revierten la carrera ni los desafíos globales. Falta la
  revisión externa y no se acredita resistencia a cortes eléctricos físicos.
- **Exportación**: el exportador de Godot no emite el archivo de licencias, hay
  que redactarlo aparte (ciclo C24, tarea C24-A), el entorno limpio sigue
  abierto (ítem 730) y la regresión sobre el binario exportado no encontró
  regresión exacta, pero dejó `--save-test` interrumpido y nueve escenas con
  escena propia abortadas (ítem 731).
- **Escenas**: `--hud-test` necesita ventana; el resto corre sin ventana. Sin
  Godot 4.7.2 mono la puerta no puede correr las escenas. El autotest de color
  por pieza pasa en headless y falla con ventana (ítem 738).
- **Cifras**: el conteo de casos y de suites cambia con cada tanda y los
  documentos del repositorio guardan fotos distintas. La fuente es
  `dotnet test --list-tests`; `PRUEBAS.md` fija el comando y el criterio de
  desempate entre documentos.
- **Restauración**: `NuGet.config` declara solo nuget.org, así que la primera
  restauración necesita conexión.

## Documentación

| Archivo | Contenido |
| --- | --- |
| `docs/MANUAL.md` | Manual del jugador: cómo se juega, controles, piezas, mecánicas y dificultades. |
| `ESTADO.md` | Página de entrada: qué es, cómo compilar, cifras al día, qué está cerrado y qué no. |
| `PLAN.md` | Plan por megatandas y cola de trabajo. |
| `TODO.md` | Cola viva de unidades y deuda declarada. |
| `PRUEBAS.md` | Estrategia de pruebas, suites, verificación sin ventana y fuentes de verdad. |
| `ARQUITECTURA.md` | Módulos, flujo de simulación y decisiones. |
| `analisis/` | Auditorías, dictámenes de los ciclos y evidencia medida. |
| `tools/` | `verify.ps1` (puerta de verificación), `cerrar.ps1` (cierre de tanda) y `cobertura-mutacion.ps1` (auditoría por mutación). |
