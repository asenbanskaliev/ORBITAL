# ORBITAL: una sesión Windows para FPS, capturas y cierre del menú

**Preflight; no es una ejecución.** No acredita FPS, legibilidad ni reproducción/corrección del cierre. Los tres resultados se evalúan por separado.

## Preparación fuera de la ventana FPS

- **Producto:** [#32, SHA dfc9eff45b881d1022117f45f88ee0c3c4e02949](https://github.com/asenbanskaliev/ORBITAL/pull/32). [Checkpoint verde](https://github.com/asenbanskaliev/ORBITAL/actions/runs/47006628379) · [ZIP Windows x64](https://github.com/asenbanskaliev/ORBITAL/actions/runs/47006628379/artifacts/15672906109) · [manifiesto separado](https://github.com/asenbanskaliev/ORBITAL/actions/runs/47006628379/artifacts/15671969842). Registrar IDs, digest y SHA. Si caduca el artefacto, reconstruir/verificar desde el mismo SHA o declarar un candidato nuevo.
- **Banco:** [#13, SHA 5c48279ced4c58640bdf88e89716ccaeec7c73a7](https://github.com/asenbanskaliev/ORBITAL/pull/13), [plan y fixtures Windows en verde](https://github.com/asenbanskaliev/ORBITAL/actions/runs/46976110306). No lanzó Godot. El banco original etiqueta su evidencia con **#11**, no con #32, aunque recibe el binario como argumento.
- **Compatibilidad estática #11 → #32:** coinciden los blobs Git de SelfTest.Fps.cs, SelfTest.cs, project.godot y export_presets.cfg: respectivamente 9f77c6a5…, b1866388…, 277f021b… y aeb174aa…. El EXE exportado enruta las banderas tras la separación --; no añadir escena posicional ni --headless. Esto acredita fuente, no el funcionamiento del EXE en una sesión real.
- **Capturas:** [#33, SHA 6db4995b85bfd380eb3ef3b34a1a258030d74413](https://github.com/asenbanskaliev/ORBITAL/pull/33), apilado directamente sobre #32, sólo añade workflow, documentación y herramienta visual. [Su CI](https://github.com/asenbanskaliev/ORBITAL/actions/runs/47008244166) pasó ocho mediciones de lienzo lógico y dejó cuatro intentos de PNG en NO_MEDIDO: área útil 1024×720, insuficiente para el cliente exacto.
- **Baseline:** el [protocolo anterior](c20/C20-B-MEDICION.md) no identifica un binario válido como baseline. #11 no se convierte en baseline por ser ancestro. Sin designación previa y campaña independiente con condiciones iguales, reportar únicamente #32 contra 60 FPS, no una mejora porcentual. La versión vieja conocida del menú sería control del incidente, no baseline de rendimiento.
- **Equipo:** consola local en el i7-1165G7 (4/8), Iris Xe, 11,65 GiB, Windows 11 10.0.26200; PowerShell 7.2+, cuenta dedicada sin datos personales ni partidas, alimentación estable, sin VSync forzado ni limitador/overlay, reposo y escritorio desbloqueado. Para el bloque visual, el área útil debe superar el tamaño de cliente **sumando** las decoraciones, principalmente a 1920×1080; si no cabe, registrar NO_MEDIDO. No cambiar pantalla ni configuración a mitad del FPS. Un PC distinto no califica FPS.
- **Preparar primero:** sacar checkouts separados y limpios de #13 y #33; extraer ZIP/manifiesto en directorios nuevos del equipo autorizado; preparar SDK de global.json, Godot 4.7.2 Mono, build e importación de #33 antes de la ventana, cerrar esas tareas y dejar el equipo reposar. Crear evidencia fuera del repo y de la carpeta de partidas. No usar VM/RDP ni lanzar CI, builds, grabador local u otras ventanas durante la campaña.

### Verificar el paquete y etiquetar correctamente el banco

En PowerShell 7, ajustar las rutas. Estos comandos no arrancan el juego. La copia local cambia **sólo** la etiqueta fija #11 → #32 y registra ambas huellas. El hash esperado procede del manifiesto separado, no se aprende del EXE sometido a prueba.

~~~powershell
$root = 'C:\ORBITAL-evidencia\sesion-01'
$package = 'C:\ORBITAL-artifacts\pr32-extraido'
$manifest = 'C:\ORBITAL-artifacts\manifest-pr32\windows-notices-manifest.json'
$checkout13 = 'C:\ORBITAL-checkouts\pr13'
$candidate = 'dfc9eff45b881d1022117f45f88ee0c3c4e02949'
$oldLabel = '6ca4c122e778b97a746910d6af10fa186ab56d5f'
$originalBlob = '2cdb75a216180497a7b947e31c578a002d641f79'
$exeName = 'OrbitalRocketSimulator.exe'
$ErrorActionPreference = 'Stop'
if (Test-Path -LiteralPath $root) { throw 'Usar un directorio de evidencia nuevo.' }
$expected = (Get-Content -LiteralPath $manifest -Raw | ConvertFrom-Json -AsHashtable)['final']['files']
$items = @(Get-ChildItem -LiteralPath $package -File -Recurse -Force)
if (!$expected -or $items.Count -ne $expected.Count -or !$expected.Contains($exeName)) {
    throw 'El directorio no coincide con el manifiesto de #32.'
}
foreach ($item in $items) {
    $relative = [IO.Path]::GetRelativePath($package, $item.FullName).Replace('\','/')
    $observed = (Get-FileHash -LiteralPath $item.FullName -Algorithm SHA256).Hash
    if (!$expected.Contains($relative) -or $item.Length -ne $expected[$relative]['size'] -or
        $observed -ine $expected[$relative]['sha256']) { throw "Archivo no verificado: $relative" }
}
$hash = $expected[$exeName]['sha256']
$exe = Join-Path $package $exeName
$head = git -C $checkout13 rev-parse HEAD
if ($LASTEXITCODE -ne 0 -or $head -ne '5c48279ced4c58640bdf88e89716ccaeec7c73a7') { throw 'Checkout #13 incorrecto.' }
$body = @(git -C $checkout13 show 'HEAD:tools/measure-c20-fps.ps1')
if ($LASTEXITCODE -ne 0 -or [regex]::Matches(($body -join [char]10),$oldLabel).Count -ne 1) {
    throw 'No se encontró la única etiqueta #11.'
}
$sourceBlob = git -C $checkout13 rev-parse 'HEAD:tools/measure-c20-fps.ps1'
if ($LASTEXITCODE -ne 0 -or $sourceBlob -ne $originalBlob) { throw 'Blob incorrecto.' }
$null = New-Item -ItemType Directory -Path $root
$runner = Join-Path $root 'measure-c20-fps-pr32-local.ps1'
# Leer el objeto Git, nunca ejecutar un fichero de trabajo modificado.
# Sustituir solamente la etiqueta, preservando la estructura del script.
$local = ($body -join [char]10).Replace($oldLabel, $candidate) + [char]10
[IO.File]::WriteAllText($runner, $local, [Text.UTF8Encoding]::new($false))
[pscustomobject]@{
  Candidate = $candidate; Artifact = 15672906109; ManifestArtifact = 15671969842
  ManifestSha256 = (Get-FileHash -LiteralPath $manifest -Algorithm SHA256).Hash
  ExeSha256 = $hash; SourceBlob = $sourceBlob
  LocalRunnerSha256 = (Get-FileHash -LiteralPath $runner -Algorithm SHA256).Hash
} | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $root 'procedencia.json') -Encoding utf8
$plan = & $runner -PlanOnly | ConvertFrom-Json
if ($plan.Candidate -ne $candidate -or $plan.Runs.Count -ne 42) { throw 'Plan no corresponde a #32.' }
& $runner -SelfTest
~~~

## Cronología de una sesión, sin superponer procesos

1. **FPS primero**, con área útil suficiente a 1280×720 y sin otros procesos del juego. En esa misma consola, sólo después de confirmar físicamente todas las condiciones:

   ~~~powershell
   & $runner -Executable $exe -ExpectedExeSha256 $hash -OutputDirectory (Join-Path $root 'fps-pr32') -ConfirmConditions
   ~~~

   Son 42 ejecuciones secuenciales: 7 escenarios × (1 lanzamiento de calentamiento descartado + 5 medidos), con 2 s de calentamiento interno y 10 s de medida de cada proceso. Reservar más de 9 min: sólo las ventanas acumulan al menos 8 min 24 s, más arranques y comprobaciones. No pulsar teclas, grabar con el equipo ni tomar capturas mientras mide.

   - Conservar plan, entorno/carga, CSV de las 42, JSON de resumen y logs saneados. Calificar vuelo como métrica primaria sólo con cinco medias válidas, mediana ≥60 y ninguna media <60; publicar mínimo, máximo y rango junto con la mediana y reportar los otros escenarios por separado. Un 60.000 redondeado ambiguo no es un aprobado. Ante contaminación, conservar el dato como exploratorio y repetir **toda** la campaña en otra ventana, no sustituir filas desfavorables.
   - **Warp:** una fila con escenario=warp no certifica el estado. El instrumento llama a TeleportToOrbit(), que puede avisar de un fallo y retornar; luego pide índice de warp y activa mapa sin acreditar que órbita y warp siguieron activos. No calificar en #32 automáticamente, aunque los números superen 60. Para cerrar de forma reproducible, usar un candidato instrumentado y verificado que, en la **misma corrida y ventana**, confirme éxito del teletransporte, cuerpo/altitud y estado orbital, índice/factor efectivo >1 y mapa activo al inicio y final, y registre pérdidas de estado durante la ventana sin E/S por cuadro (acumular en memoria; emitir al final). Emitir NO_MEDIDO si falla un predicado y añadir fixtures positivos/negativos del parser. Una reconstrucción es otro binario: declarar su SHA/hash y repetir toda la campaña si va a sustituir a #32 como candidato. Una captura posterior o un ensayo manual separado sólo sirve de diagnóstico; no adjudicarle los FPS previos.
2. **Cierre inesperado del menú, después del último proceso de FPS.** Pedir o confirmar versión vieja/hash, modo de arranque original (acceso directo, EXE exportado o editor), síntomas, pasos, perfil y configuración. Reproducir esa secuencia en el PC afectado, sin flags de FPS y sin --headless; probar el artefacto viejo fiable sólo si se dispone de él y se autoriza el control, y después #32 bajo el mismo contexto. Incluir arranque en frío, ruta exacta al menú y salida deliberada separada de un cierre inesperado; anotar hora, versión, backend, resolución, paso, código de salida cuando sea observable (el lanzador puede no devolver el del hijo) y sólo los eventos de Application Error/WER del EXE y ventana de tiempo. No copiar perfiles completos; si los ajustes o partida son imprescindibles, utilizar una copia local expresamente autorizada y preservarla intacta. Si el control viejo no está o no falla, reportar «no reproducido bajo estas condiciones», no «arreglado». Un MENUTEST verde en CI no certifica este incidente.
3. **Capturas C23 al final.** Desde el checkout de #33 ya compilado e importado:

   ~~~powershell
   pwsh -NoProfile -File tools/c23-visual-evidence.ps1 -Godot C:\Godot\Godot_v4.7.2-stable_mono_win64_console.exe -Evidence C:\ORBITAL-evidencia\sesion-01\visual
   ~~~

   Una ventana a la vez, sin otros trabajos y escritorio visible; comprobar ambas resoluciones. La herramienta produce medidas de menú, HUD, editor y pausa; sólo intenta PNG de cliente completo para **menú y HUD inicial**. Aceptar una captura automática únicamente si marca CAPTURA, con tamaño exacto, primer plano, cliente completo y SHA-256; NO_MEDIDO no se sustituye ampliando ni recortando. Para editor y pausa, estados adicionales y cambios reales desde Ajustes, tomar capturas aparte del cliente y registrar tamaño aplicado, tema/idioma y estado. Mirar manualmente legibilidad y composición; no convertir escena verde o PNG en aceptación humana. Puede hacerse en otro escritorio adecuado si la pantalla de referencia no tiene área útil suficiente, marcando lugar y equipo; **nunca** trasladar la calificación FPS a otra máquina.

### Qué conservar y compartir

- Procedencia, tabla por bloque, CSV/JSON y logs de los procesos de prueba saneados, dimensión/hash de PNG y sólo la región del cliente. Revisar la imagen antes de compartir: no debe incluir avisos ni otras ventanas.
- No subir ZIP ajeno, perfil, partida, directorios temporales completos, credenciales, número de serie, volcado de memoria ni exportación global del Event Viewer. Si hay caída, limitarse a entradas acotadas y transcribir sólo tiempos, módulo/código de error y mensaje saneado. No publicar automáticamente.
- Estado inicial: **FPS NO_MEDIDO; warp no acreditado; capturas físicas y revisión humana pendientes; cierre de menú original pendiente.**
