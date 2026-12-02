# 523 — dos textos vencidos: la telemetría del HUD y la cita del editor

## Fragmentos

`text
archivo: analisis/C08-VERIFICACION-VISUAL.md
donde: seccion 0, parrafo «Citas de `UI-433.md` que se movieron en este árbol», segunda linea
antes: `Main.cs:763`→`Main.cs:3440`, `Main.cs:785`→`Main.cs:3117`, `Editor.cs:742-744`→`Editor.cs:846-853`,
despues: `Main.cs:763`→`Main.cs:3440`, `Main.cs:785`→`Main.cs:3117`,
`

## Lo que cambió y por qué

El comentario de `ControlsText` (`Hud.cs:286-287`) afirmaba que «los avisos y la
telemetría siguen en español». Ya no es cierto: la corrida de hoy de
`--hud-test` imprime

`text
HUDTEST ingles_telemetria plano_ancho=535/1280 apoyada_ancho=400/1280 mision_ancho=722/1280 entra=True restan_espanol=ninguna faltan_ingles=ninguna cifras_iguales=True restaurado_espanol=True ok=True
HUDTEST ingles_avisos aborto=True cardan=True sin_motor=True espanol_igual=True ok=True
`

La telemetría entró en la tabla con el ítem 424, las marcas con el 425 y los
avisos de tecla con el 457. El comentario se acotó en vez de borrarse: la deuda
que queda es real y es la misma que declara
`src/Ors.Core/Text/Localization.cs:22`; los avisos que `Main.cs` compone con
texto literal siguen en castellano (R6 de `UI-433.md`). La sustitución mantiene
las dos líneas del comentario para no correr ninguna cita posterior, y
`ControlsText` sigue empezando en `Hud.cs:293`.

La cita de `UI-433.md:236` apuntaba a `Editor.cs:742-744`, que hoy cae dentro de
la prueba de color (la línea en blanco y el arranque de `bool cleared`,
`Editor.cs:743-745`) y no imprime nada. La línea viva es `Editor.cs:846-853`,
que contiene justo lo que la fila declara:

`text
GD.Print($"EDITORTEST medidas_pantalla " +
         $"paleta_ancho={SelfTest.Measure(palette.Size.X)}/{SelfTest.Measure(viewport.X)} " +
`

Re-anclada esa cita, el cuadro de citas desplazadas de
`C08-VERIFICACION-VISUAL.md` ya no tiene que avisar de ella; de ahí el fragmento
de arriba.

## Lo que no se tocó

- `analisis/UI-433.md:235` cita `Editor.cs:1494` para `medidas={english.Count}`,
  que hoy está en `Editor.cs:1598`: es otra cita desplazada, del mismo párrafo,
  y el cuadro de la sección 0 de `C08-VERIFICACION-VISUAL.md` ya la registra. No
  se corrige acá para no dejar medio cuadro sin efecto ni pisar la unidad que la
  tenga asignada.
- `analisis/MANUAL-VERDAD.md:129` cita `Hud.cs:287-294` para «los avisos se
  borran solos a los 5 s»; la línea viva es `Hud.cs:373-379`. El defecto es
  anterior a este ítem y el archivo no está en su superficie.
