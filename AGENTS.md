# AGENTS.md — Instrucciones para agentes

## Identidad del producto

- **Nombre oficial**: ORBITAL ROCKET SIMULATOR.
- **Abreviatura**: ORS.
- **Lema internacional**: Build. Launch. Explore.
- **Lema en español**: Construye. Despega. Explora.
- **Prefijo de código**: `Ors` (`Ors.Core`, `Ors.Game`, `Ors.Core.Tests`).
- **Palabras clave para descripciones comerciales**: Rocket Simulator, Space
  Simulator, Rocket Builder, Orbital Mechanics, 2D Space Simulator, Realistic
  Rocket Physics, Space Exploration.

ORS es un simulador de vuelo espacial 2D propio, con mecánica orbital,
construcción de naves, editor, hub de misiones, sandbox y persistencia. El
código, los gráficos, el sonido y los datos del proyecto son propios.

## Reglas del proyecto

1. Todo el código, los identificadores y los nombres de archivo van en inglés.
   Los comentarios, la documentación y los mensajes de commit van en español.
2. No se marca un objetivo como completado sin evidencia ejecutable
   (`dotnet test` en verde, salida de un comando, captura de un error corregido).
3. No se inventan resultados de pruebas ni cifras: cada una sale de un comando
   o de un informe del repositorio.

## Procedencia de recursos

- Solo se versiona material propio o material cuya licencia permita la
  distribución. La licencia queda anotada junto al recurso.
- Ante procedencia no verificable, el recurso **no se versiona** y el hecho se
  documenta en el informe o en la cola de trabajo (`TODO.md`).
- Los componentes de terceros que sí se distribuyen se declaran en
  `game/THIRD-PARTY-NOTICES.txt`: hoy, Godot Engine 4.7.2-stable mono y el
  runtime de.NET 8, ambos bajo licencia MIT.

## Estructura

`
Ors.slnx
src/Ors.Core/          biblioteca.NET 8 pura, sin dependencias de motor
game/                  capa de presentación Godot 4.7.2 mono
tests/Ors.Core.Tests/  pruebas xUnit del núcleo
docs/                  material de apoyo y manual del jugador
analisis/              informes de auditoría, dictámenes y evidencia medida
tools/                 scripts de verificación y mantenimiento
`

La capa de presentación Godot se agrega como proyecto separado y consume
`Ors.Core`; el núcleo nunca referencia Godot.

## Comandos

`powershell
dotnet build              # compila la solución
dotnet test               # ejecuta todas las pruebas
dotnet test --filter "FullyQualifiedName~FlightTests"
`

La verificación completa (build, suite y autotests de escena) está en un solo
comando:

`powershell
pwsh -File tools/verify.ps1
`

Godot 4.7.2 mono se instala en la carpeta por usuario de Windows:

`
%LOCALAPPDATA%\Programs\Godot\Godot_v4.7.2-stable_mono_win64\
`

`%LOCALAPPDATA%` es la carpeta de datos de tu usuario. `tools/verify.ps1` busca
el binario en `-RutaGodot`, en la variable `GODOT`, en el `PATH` y en las
carpetas habituales de instalación, así que no hace falta fijar la ruta a mano.

## Convenciones de código

- Unidades del dominio: longitud en metros, masa en toneladas, empuje en
  toneladas-fuerza, ISP en segundos, tiempos en segundos.
- Aritmética en `double`. Nunca `float` en el núcleo: las distancias orbitales
  superan los 10^8 m y `float` pierde precisión.
- Angulos en radianes; se normalizan con `MathUtil.NormalizeAngle`.
- Ningún namespace propio puede llamarse `System`, `Math` ni `Godot`. Un
  módulo numérico llamado `Math` tapó `System.Math` en todo el proyecto y costó
  una tanda de errores; por eso el módulo se llama `Numerics`.
- Tampoco se permiten miembros llamados `System` o `Math` en una clase: tapan
  el namespace y rompen cualquier `System.Math.X` del mismo archivo.

## Flujo de trabajo (ODD + TDD)

1. Definir el objetivo y el criterio de aceptación verificable.
2. Si el comportamiento es nuevo, escribir primero la prueba que falla.
3. Implementar hasta que pase.
4. Ejecutar la suite completa antes de dar el trabajo por cerrado.
5. Registrar el avance en `PROGRESO.md`.

## Añadir una prueba

1. Crear o abrir el archivo correspondiente en `tests/Ors.Core.Tests/`.
2. Nombrar el método en español, describiendo la regla verificada:
   `OrbitaCircular_TienePeriodoCorrecto`.
3. Usar tolerancias explícitas en las comparaciones de punto flotante.
4. Si la prueba necesita una nave, reutilizar `TestVessels`.

## Commits

Formato convencional en español, por ejemplo:

`
feat(nucleo): agregar guiado de ascenso orbital
fix(fisica): el empuje consumia combustible de los motores
docs: documentar la procedencia de los recursos
`

Sin atribución a herramientas ni co-autores automáticos.
