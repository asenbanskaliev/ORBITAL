# Dientes del cursor sintético de color (743)

El autotest inyecta movimiento y después despacha `C`, pero con ventana la búsqueda
consultaba el cursor físico de Windows. La posición explícita acompaña sólo a la
tecla sintética; el teclado del jugador conserva la consulta real.

## RED previo

Con el cursor físico en el cliente `(950,350)`, fuera del tanque:

`text
EXIT=1
EDITORTEST color pintada=ninguno catalogo=#9ea8b2 dibujada=False guardada=True deshecha=False ciclos=0 vacia=True ok=False
EDITORTEST FALLIDO: color por pieza: C no pinta, el editor no lee el color propio o el diseno no lo conserva
GodotDespues=0
`

## Tabla de dientes

| bandera | caso | mutación | rojo observado | restitución | veredicto |
|---|---|---|---|---|---|
| `--editor-test` | `EDITORTEST color`, ventana con cursor físico fuera del tanque | En `game/Scripts/Editor.cs:2482`, reemplazar `PaintUnderPointer(_syntheticPointer)` por `PaintUnderPointer`. | `EXIT=1`; `EDITORTEST color pintada=ninguno catalogo=#9ea8b2 dibujada=False guardada=True deshecha=False ciclos=0 vacia=True ok=False`; `EDITORTEST FALLIDO: color por pieza: C no pinta, el editor no lee el color propio o el diseno no lo conserva`. | Restituir `_syntheticPointer`; SHA-256 de `Editor.cs` `35B8BF737203378FD2DA41796EE2964D596EDF6F87A9E0E2B264F234D4118397`, idéntico al de la corrida verde. | muerde |

## Controles verdes

`text
ESCENARIO=ventana-fuera GodotAntes=0
EXIT=0
EDITORTEST color pintada=#3A6EBE catalogo=#9ea8b2 dibujada=True guardada=True deshecha=True ciclos=6 vacia=True ok=True
EDITORTEST aviso_texto aviso="Color de la pieza: #3A6EBE." mostrado=True salto=True no_barra=True ok=True
EDITORTEST OK
GodotDespues=0

ESCENARIO=headless-fuera GodotAntes=0
EXIT=0
EDITORTEST color pintada=#3A6EBE catalogo=#9ea8b2 dibujada=True guardada=True deshecha=True ciclos=6 vacia=True ok=True
EDITORTEST OK
GodotDespues=0

ESCENARIO=ventana-sobre GodotAntes=0
EXIT=0
EDITORTEST color pintada=#3A6EBE catalogo=#9ea8b2 dibujada=True guardada=True deshecha=True ciclos=6 vacia=True ok=True
EDITORTEST OK
GodotDespues=0
`

## Aceptación final integrada

Después de resolver el conflicto documental de integración se repitieron la
puerta completa y la suite desde `<repo>`. El registro íntegro quedó en
`%LOCALAPPDATA%\Temp\opencode\ors-743-final-verify.txt`.

`text
pwsh -NoProfile -File.\tools\verify.ps1
Correctas! - Con error:     0, Superado:  1286, Omitido:     0, Total:  1286, Duración: 8 s - Ors.Core.Tests.dll (net8.0)
readme: 28 verificaciones de escena, coincide con las escenas
[verde] verificacion COMPLETA en verde: build, suite y 28 verificaciones de escena.

dotnet test.\Ors.slnx
Correctas! - Con error:     0, Superado:  1286, Omitido:     0, Total:  1286, Duración: 7 s - Ors.Core.Tests.dll (net8.0)

GODOT_ANTES=0
GODOT_DESPUES=0
VERIFY_EXIT=0 TEST_EXIT=0
`
