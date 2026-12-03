# C23: evidencia visual reproducible en Windows

Esta ejecución no sustituye [C23-H](C23-VISUAL.md) ni repite la aceptación manual de C08. Consulta [C23-B](C23-B-EJECUCION.md) y su corrección posterior de X17: una resolución solicitada en CLI no prueba la resolución aplicada desde Ajustes. La puerta integral de #32 ejecuta las escenas una vez; no solicita estas dos resoluciones ni conserva capturas de cliente.

| Evidencia | Producida por el flujo | Reserva |
|---|---|---|
| X6, X8, X9, X10 | `HUDTEST mapa_banda/franja_centro/franja_pixeles/aviso` en ventana y APPDATA aislado | X9 usa el SubViewport original con el renderizador real y geometría de la banda; no prueba la oclusión física del escritorio. |
| X11, X12 y geometría de X14 | `MENUTEST aviso`, `EDITORTEST medidas_pantalla`, `PAUSATEST medida`, ambas solicitudes | Mediciones del lienzo; no se acredita legibilidad de glifos ni composición del velo. |
| Menú/HUD inicial con cliente exacto | PNG de CopyFromScreen en sesión interactiva, no reescalado, con rectángulo de cliente DPI-aware y hash | Es artefacto para revisar, no un aprobado de X1–X5, X16/X17 o accesibilidad. Sin cliente completo y primer plano, `NO_MEDIDO`. |
| X13, X15, X18–X34 | No medidos por este flujo | Faltan los estados visuales específicos, otras resoluciones/tamaños, cambios vía Ajustes (X23), foco/teclados y revisión humana; los defectos/huecos históricos de idiomas no se reclasifican. |
| FPS y cierre de menú en el equipo afectado | No medidos | Requieren equipo y contexto originales. |

## Repetición en Windows

Con SDK del repositorio y Godot 4.7.2 Mono, abrir PowerShell dentro del checkout y ejecutar:

```powershell
$godot = 'C:\ruta\Godot_v4.7.2-stable_mono_win64_console.exe'
dotnet build Ors.slnx --nologo
$env:DOTNET_ROLL_FORWARD = 'LatestMajor'
& $godot --headless --path game --editor --import
./tools/c23-visual-evidence.ps1 -Godot $godot
```

Usar escritorio desbloqueado y exclusivo con área útil suficiente para **todo** el cliente. No abrir ventanas sobre el juego; para `1920x1080` usar un escritorio mayor si no caben decoraciones. `resumen.txt` distingue `ESCENA_OK` de `CAPTURA` y `NO_MEDIDO`. Las dimensiones declaradas por `HUDTEST` son las del instrumento/lienzo, no el cliente. Para comprobar X23, repetir **manualmente** con el ajuste in-game, leer `Aplicado:` y cotejar con el cliente real; no usar la captura de arranque como sustituto. Cada proceso usa perfil temporal propio y se cierra sin tocar el perfil del jugador.
