# A/B de una sola capa en el editor · #446

## Evidencia antecedente

GitHub Actions 47650002058 completado con éxito, workflow
`678de471f860db542e8493369af47d6c2990280b`, candidato
`a81898b9b3dd2729a00efd1c007c5b15be6dd565`. Artefacto 15987209451
`tank-p95-windows` verificado byte a byte:
`3a4da6789c3282cdcdf53d5b7d6a8fa30dc32b6ceb249001fc2bc34432e42889`.
El manifiesto declara el EXE SHA-256
`63db4ee8e19394eade326137a9ebef249ae6eb06ea3a82c9db0575a45ce587ad`
y las huellas de todos los archivos de exportación. Los ocho bloques
son intervalos de `SceneTree.ProcessFrame` de 96 cuadros, no duración GPU.
A/B original cambia simultáneamente volumen de depósito, separador,
arte montado del Hawk y remate de cápsula, así que **no atribuye coste a
ninguna pieza**. La rama ejecuta el editor a 1080p, no el despegue/flight.

| Depósito | Δ de medianas de p95 por bloque | Δ de máximos de p95 por bloque |
| --- | ---: | ---: |
| 2×4 | +0,866 % | +3,616 % |
| 4×8 | −0,663 % | −0,188 % |

Ni el delta de medianas ni el máximo entre bloques prueban por sí mismos
cumplimiento/incumplimiento del 2 %.

## Siguiente banco: un solo interruptor

El candidato de producción no se edita ni se fusiona. En un checkout
temporal exacto de `a81898b9` se superpone únicamente
`game/Scripts/Editor.AssemblyJointsAudit.cs`. El juego candidato sigue
sin cambiar en cualquier ejecución normal (los ajustes se habilitan
por entorno tras terminar el banco de auditoría original).

- B siempre mantiene las cuatro capas candidatas (mask=0).
- A cambia exactamente una según el eje: tanque=1, separador=2,
  Hawk=4 (arte **montado en editor**, no tobera en vuelo), remate=8.
- Las capturas internas deben cambiar píxeles en el objetivo y ninguno
  en los interiores de las otras tres piezas, sin guardar archivos extra.
  El guardado lógico, masa, presupuesto y banco original quedan intactos.
- Cada par se cronometra en bloques ABBABAAB y opcionalmente BAABABBA
  en otro proceso. El log conserva el orden original de muestras, p95,
  máscara de los cuatro interruptores y 96 observaciones por bloque.
  Se descartan bloques que reconstruyan las texturas de tanque.
- Ejecución inicial sugerida: eje `tank`, 2×4 y 4×8, ambos órdenes, 1080p.
  Repetir con `seat` si queda duda y con `separator` y `hawk` para
  descartar compensaciones. Si el agregado excede el presupuesto y
  ningún caso aislado lo reproduce, probar interacciones; no sumar
  deltas de distintas corridas como si fueran aditivos.
- Para un informe de verdad del lanzamiento, unir un banco del editor
  y otro banco del juego, con escenario y métricas independientes.
  No tratar este banco como FPS ni como perfil de despegue.

### Comandos Windows

Desde un checkout temporal limpio fijado al SHA exacto del candidato,
usando este kit desde una carpeta separada:

```powershell
python <kit>/overlay.py .
git diff --name-only
dotnet build game/Ors.Game.csproj -c Release
& $godot --headless --path game --editor --import
& $godot --headless --path game --export-release "Windows Desktop" "$env:TEMP/ORS-Isolation/OrbitalRocketSimulator.exe"
pwsh -File <kit>/run-isolated.ps1 -Executable "$env:TEMP/ORS-Isolation/OrbitalRocketSimulator.exe" -Output "$env:TEMP/ors-tank-2x4-forward" -Lane tank -Tank tank_2x4
pwsh -File <kit>/run-isolated.ps1 -Executable "$env:TEMP/ORS-Isolation/OrbitalRocketSimulator.exe" -Output "$env:TEMP/ors-tank-2x4-reverse" -Lane tank -Tank tank_2x4 -Reverse
```

Crear primero el directorio de exportación y usar rutas de salida
nuevas. En CI, además de la comprobación del EXE en el script, conservar
los hashes previos/posteriores de **toda** la exportación igual que el
workflow antecedente. No ejecutar varios benchmarks en la misma máquina
a la vez.

### Verificado / no verificado

Superposición de una sola ruta y `git diff --check` en verde;
`dotnet build -c Release game/Ors.Game.csproj -m:1` Linux 0 avisos / 0
errores. Parser acepta fixture sintético consistente y rechaza el mismo
fixture si B cambia el bit del remate. **No se ha medido el nuevo A/B**:
la sesión no ofrece Windows nativo/capturas físicas. No verificado en
escenas ni en Windows; falta ejecutar el kit, no existe p95 nuevo.
