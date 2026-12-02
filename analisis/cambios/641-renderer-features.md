# 641 — `project.godot`: qué línea manda y cuál se alineó

## Qué línea manda

`game/project.godot:32` (`renderer/rendering_method="gl_compatibility"`) es la que
decide el renderer. `game/project.godot:17` (`config/features`) es una lista de
características que el editor escribe al crear el proyecto; no selecciona el
backend en ejecución.

## Cómo se verificó

1. **En ejecución.** `--hud-test` con ventana, antes del cambio, reportó:

   `text
   OpenGL API 3.3.0 - Build 31.0.101.5186 - Compatibility - Using Device: Intel - Intel(R) Iris(R) Xe Graphics
   `

   El proyecto ya declaraba `"Forward Plus"` en `:17` y aun así el motor corría
   Compatibility. Es decir, la presencia de `Forward Plus` en `features` no
   cambia el renderer: `:32` sí lo hace.

2. **En el código de Godot 4.7.2.** `main/main.cpp` selecciona el renderer con
   `GLOBAL_GET("rendering/renderer/rendering_method")`; `config/features` no
   participa. `editor/project_manager/project_dialog.cpp` (`ok_pressed`)
   escribe `application/config/features` a partir del renderer elegido: para
   `gl_compatibility` agrega el token literal `"GL Compatibility"`.

3. **Dependencias de `config/features`.** La búsqueda en `game/` y `tools/` no
   encontró ningún lector de `config/features` (la única aparición es la línea
   misma de `project.godot`). `tools/verify.ps1` no lo lee ni ninguna escena lo
   consulta.

## Corrección aplicada

Se alineó la declaración con lo que corre, sin tocar `:32`:

`text
antes:  config/features=PackedStringArray("4.7", "C#", "Forward Plus")
despues: config/features=PackedStringArray("4.7", "C#", "GL Compatibility")
`

## Lo que NO se hizo: cambiar a Forward Plus es decisión aparte del propietario

Elegir Forward Plus es la opción (b) de `D-12` /
`analisis/DECISIONES-PENDIENTES.md` y del ítem `TODO.md:767`; no la toma esta
unidad. Su consecuencia: Forward Plus exige backend RenderingDevice
(Vulkan, Direct3D 12 o Metal) y una GPU compatible; la máquina de medición es
una **Intel Iris Xe integrada**, sin VRAM dedicada fiable, y todas las
mediciones gráficas registradas (C20, C23, la puerta de píxeles de `--hud-test`)
se hicieron sobre Compatibility/OpenGL. Cambiar a Forward Plus obliga a
re-medirlas y a que C24 vuelva a ligar su manifiesto.

## Evidencia de la verificación

- API antes del cambio: `OpenGL API 3.3.0 - Build 31.0.101.5186 - Compatibility - Using Device: Intel - Intel(R) Iris(R) Xe Graphics` (`HUDTEST OK`, código 0).
- API después del cambio: la misma línea en `analisis\ejecuciones\20261202T022045Z-25495461\16-hud-test-ventana.stdout.txt`.
- Puerta completa: `Correctas! - Con error: 0, Superado: 1220` y
  `verificacion COMPLETA en verde: build, suite y 28 verificaciones de escena.`
- `Get-Process Godot*`: 0 antes y 0 después.

## Registros que el padre puede querer actualizar (no editados aquí)

- `TODO.md:767` / `analisis/DECISIONES-PENDIENTES.md` (`D-12`): la opción (a)
  queda aplicada en `game/project.godot`; el estado de la fila lo cierra el
  padre.
