# C20: export y ensayo de laboratorio del testigo warp

No es un release ni un sustituto de la CPU/GPU física. El [#32](https://github.com/asenbanskaliev/ORBITAL/pull/32) es el paquete de producto de referencia y permanece intacto. Este export procede sólo de **#53, 480ad0a28dc92dc3083f7b58134e646dd9d3fc93**. No intercambiar manifiestos ni atribuirle cifras de #32.

## Export de laboratorio

En Windows x64, preparar un checkout nuevo y limpio en ese SHA, .NET SDK 11.0.100 y editor/plantillas Godot 4.7.2 Mono oficiales. Ejecutar el script de esta rama de procedimiento contra el checkout del SHA anterior. Los destinos Package y Evidence deben ser nuevos, independientes y estar fuera del checkout. No usar partidas o perfiles del jugador.

~~~powershell
$env:DOTNET_ROLL_FORWARD = 'LatestMajor' # sólo arranque del editor Mono
pwsh -NoProfile -File tools/export-c20-fps-lab.ps1 -SourceRoot C:\bench-source -GodotConsole C:\Godot\Godot_v4.7.2-stable_mono_win64_console.exe -Package C:\evidence\ORBITAL-FPS-WARP-LAB-ONLY -Evidence C:\evidence\ORBITAL-FPS-WARP-LAB-metadata
~~~

El script comprueba SDK y árbol, usa el preset Windows Desktop, valida .NET 11 estable integrado y la versión nativa del EXE. Inventaría tamaño y SHA-256 de cada archivo y exige inventario sin cambios después de cuatro procesos con perfiles aislados: arranque normal, opción de testigo huérfana, despacho FPS con testigo apagado y con testigo encendido. Los dos últimos son headless y deben terminar con código 2, log NO_MEDIDO, cero cuadros y sin FPS ni muestra warp. Confirman la entrada del export, **no** que el testigo funcione en una ventana física. Por fuente, el despacho sólo llama al instrumento con --fps-instrument y sólo lee --fps-warp-witness en escenario warp; el flag huérfano no habilita la medición. La ejecución de CI elimina el binario y conserva sólo logs y manifiesto, sin ZIP de juego.

Antes de la sesión física, producir el paquete localmente por este procedimiento, archivar ambos metadatos exactos si hay un hash diferente por recompilación, y pasar al banco el SHA #53 y el hash del EXE realmente verificado. Un README o manifiesto de una compilación distinta no autentica el paquete local. Mantener el binario de laboratorio fuera de canales públicos. Esto no sustituye la puerta C24 ni reivindica una distribución final.

## Coste del testigo en el PC objetivo (no ejecutado)

1. Usar las condiciones del [preflight Windows](WINDOWS-SESION-FISICA.md): equipo físico de referencia, 1280×720, GL Compatibility, sin VSync forzado ni tope, cuenta dedicada y sesión exclusiva. Un único export de laboratorio verificado por hash, misma configuración y preset, perfiles nuevos equivalentes por proceso. No abrir grabadores, C23, otras escenas ni builds. Programar este contraste **después** de la campaña 729 independiente y antes de las pruebas de menú/capturas, con reposo entre bloques.
2. En ambos controles usar la misma argv nativa (ventana, resolución, renderizador, max FPS y log separado), y la misma argv del escenario --fps-instrument --fps-escenario=warp --fps-ventana-s=10. **A** omite --fps-warp-witness, **B** lo añade. Conservan el mismo setup de escena y calentamiento. Nunca comparar con #32, con vuelo ni con una ejecución headless. Calentar una vez por variante (descartada), luego 6 pares secuenciales predeterminados AB, BA, AB, BA, AB, BA, con pausa igual fuera de cada proceso. Guardar logs, manifiesto, hash, entorno y orden, sin borrar pares desfavorables.
3. En B exigir evidencia del testigo durante toda la ventana medida; si falla, conservar y marcar el par no concluyente. En A, exigir línea FPS válida, exit 0, condiciones correctas y ausencia del testigo. A no acredita por sí solo órbita warp sostenida: declarar la asimetría; si no hay evidencias comparables, no estimar sobrecoste. No inyectar un segundo instrumento por cuadro en A ni usar vídeo como sustituto. No mezclar estos pares con las cinco medidas de aceptación de 729.
4. Informar medias A/B por par, diferencia emparejada **B − A en ms/cuadro** (1000/FPS de cada variante), mediana y rango, con carga y cualquier ruido/deriva. Un pequeño valor negativo dentro de la dispersión no demuestra una mejora. Si el coste es material respecto a la resolución/dispersión observada, no extrapolar FPS del artefacto con testigo al producto ni corregirlos restando un promedio. Los resultados pertenecen al binario, flags y entorno que realmente se ejecutaron. No mover el umbral ni declarar una medición a partir del ensayo headless.
