# Unidad 462 — la fila del paracaidas tiene prueba de escena

Fragmentos para aplicar en una sola pasada al cerrar la tanda. No cambia la
cifra de casos del nucleo: la prueba nueva es de escena (`--menu-test`), asi que
`dotnet test` sigue en 963.

`text
archivo: PRUEBAS.md
donde: tabla de banderas, fila de `--menu-test`, linea `MENUTEST ajustes`
antes: `MENUTEST ajustes volumen=<n>/<texto> calor=<n>/<texto> warp=<n>/<texto> silencio=<bool> bus=<bool> pantalla_completa=<bool> resolucion=<ancho>x<alto> aplicado="<modo real> <ancho>x<alto>" ancho=<ancho>/<viewport> alto=<alto>/<viewport> margen=<px> guardado=<bool> volumen_ok/calor_ok/warp_ok/silencio_ok/video_ok/alto_ok`
despues: `MENUTEST ajustes volumen=<n>/<texto> calor=<n>/<texto> warp=<n>/<texto> paracaidas=<n>/<n> silencio=<bool> bus=<bool> pantalla_completa=<bool> resolucion=<ancho>x<alto> aplicado="<modo real> <ancho>x<alto>" ancho=<ancho>/<viewport> alto=<alto>/<viewport> margen=<px> guardado=<bool> volumen_ok/calor_ok/warp_ok/paracaidas_ok/releido/silencio_ok/video_ok/alto_ok`
comando: Godot --headless --path game -- --menu-test
`

## Mediciones de esta unidad

- Control localizado por nombre: `SettingsPanel` ya nombraba el `SpinBox` como
  `Parachute` (`SettingsPanel.cs:320`) y la prueba lo busca con
  `FindChild("Parachute",...)`. No hizo falta exponer nada.
- Mover el control guarda:
  `MENUTEST ajustes volumen=0,57/57% calor=1,50/x1,50 warp=1/2x paracaidas=1,35/135... paracaidas_ok=True releido=True`.
- Leer al montar: `releido` compara el valor del control contra los 85 %
  guardados antes de abrir la pantalla, no contra una cifra del propio control.
- Margen intacto: `alto=671/720 margen=24`, igual que antes de la unidad; no se
  agrego ninguna fila.

## Defecto abierto que esta unidad no arregla (hallazgo 16 de REVISION-455)

Abrir la pantalla de ajustes con el resto de los controles fuera del valor que
toman al construirse escribe `ParachuteDifficulty` con el minimo del `SpinBox`.
Medido con `--menu-test` en este worktree, antes de escribir la prueba:

`text
SONDA antes_ajuste=0,250 control=25,000
SONDA tras_mover ajuste=0,850 archivo=0,850
SONDA releido=25,000 ajuste_vivo=0,250 archivo=0,250
`

Es decir: el jugador abre Ajustes y su dificultad de paracaidas pasa de 1,00 a
0,25, y el archivo queda con 0,25. La causa es que `Refresh` asigna `_volume`,
`_heat` y `_warp` antes que `_parachute`, y cada asignacion que cambia emite la
senal del control, cuya llamada a `Apply` escribe el paracaidas con el valor que
el `SpinBox` tiene en ese momento. Es el mismo sindrome del hallazgo 16 de
`analisis/REVISION-455.md` (`fix(ajustes): refrescar no dispara guardados`). Por
eso la prueba de esta unidad monta la pantalla con el resto de los controles ya
alineados: asi mide la lectura del valor guardado sin depender de ese defecto.
Los campos `paracaidas_ok` y `releido` van separados para que el arreglo, cuando
se haga, no tenga que reescribir la medicion.
