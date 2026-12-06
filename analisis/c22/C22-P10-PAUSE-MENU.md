# C22 P10 — Volver al menú desde la pausa

**Alcance:** adaptación aislada del tramo de pausa de #20 a
`e157fadc10e9a0eb651bcbccc9b20c3cb8dcba0c`. Solo instrumentación de prueba.
No incluye el salto, su aterrizaje ni la recompensa del candidato histórico.

| Campo | Condición ejecutable |
| --- | --- |
| Escena inicial | `Main.tscn`, vuelo sin pausa, partida nueva de fábrica. |
| Configuración | Perfil nuevo y separado por proceso (XDG en Linux), Godot 4.7.2 mono. |
| Seed | 0, verificada sobre `Main._world.TerrainSeed` y registrada. |
| Entradas | Escape (pulsación y suelta) y clic izquierdo (pulsación y suelta) en el centro del botón localizado `pause.menu`, a través de `Input.ParseInputEvent`. |
| Reloj | Ejecución con `--fixed-fps 60`; espera por señal de fotograma. |
| Checkpoints | Vuelo sin pausa → pausa real abierta → botón visible, habilitado y dentro del viewport → cambio real de escena. |
| Estados esperados | `Main` sin pausa al inicio, `Main` en pausa tras Escape, `Menu` de `res://Scenes/Menu.tscn` al final. |
| Éxito | Todos los checkpoints y código 0; el control negativo mantiene el mismo criterio pero envía clic derecho y debe salir 1. |
| Timeout | 180 fotogramas para el cambio de escena; 45 s para el proceso local. |

## Reproducción Linux

Ejecutar desde el repositorio con .NET 8 y Godot 4.7.2 mono en PATH:

```bash
dotnet build game/Ors.Game.csproj -c Debug
godot --headless --path game --editor --import
for variant in red green; do
  profile="$(mktemp -d)"
  flags=()
  if [[ "$variant" == red ]]; then flags+=(--c22-pause-menu-wrong-button); fi
  status=0
  XDG_DATA_HOME="$profile/data" XDG_CONFIG_HOME="$profile/config" XDG_CACHE_HOME="$profile/cache" \
    timeout 45 godot --headless --path game --fixed-fps 60 res://Scenes/Main.tscn \
    -- --c22-pause-menu-test "${flags[@]}" > "pause-$variant.log" 2>&1 || status=$?
  printf '%s exit=%s\n' "$variant" "$status"
  grep '^C22PAUSEMENU' "pause-$variant.log"
done
```

La ruta se verifica en la escena Godot ejecutada, no en un doble de pruebas.
Este ensayo no incluye exportación, imágenes ni entrada de ventana nativa de
Windows, ni cierra el recorrido de 36 casos. La prueba no cambia el callback
real de menú ni las escenas/configuraciones del producto.

## Resultado local en esta revisión

| Corrida | Código | Evidencia |
| --- | ---: | --- |
| Clic derecho | 1 | Pausa abierta en fotograma 3; no abrió `Menu.tscn` en 180 fotogramas. |
| Clic izquierdo | 0 | Pausa abierta en fotograma 3; llegó al menú en 1 fotograma tras el clic. |

La compilación Debug terminó con 0 errores y 0 avisos. Tras entrar al menú,
la comprobación de recuperación de partida registró `IOException` en el
entorno Linux restringido; el menú siguió su ruta de fallback. No se
acredita persistencia con esta prueba.
