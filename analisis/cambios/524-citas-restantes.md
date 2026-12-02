# 524 — las dos citas desplazadas que dejó el 523

## Fragmentos

`text
archivo: analisis/C08-VERIFICACION-VISUAL.md
donde: seccion 0, parrafo «Citas de `UI-433.md` que se movieron en este árbol», tercera linea
antes: `Editor.cs:1494`→`Editor.cs:1598`, `SettingsPanel.cs:78-84`→`SettingsPanel.cs:124-125` y `:260-277`.
despues: `SettingsPanel.cs:78-84`→`SettingsPanel.cs:124-125` y `:260-277`.
`

## Las dos citas re-ancladas

`analisis/UI-433.md:235` citaba `Editor.cs:1494` para `medidas={english.Count}`. Esa
línea hoy es `private static string Flatten(string text) => text.Replace("\n", " / ");`,
el aplanador de la consola, y no imprime nada. La línea viva es `Editor.cs:1598`:

`text
GD.Print($"EDITORTEST ingles_editor medidas={english.Count} " +
`

`analisis/MANUAL-VERDAD.md:129` citaba `Hud.cs:287-294` para «los avisos se borran
solos a los 5 s». Ese rango hoy es el final del comentario de `ControlsText` y el
arranque del método (`Hud.cs:293`), que no borra nada. La línea viva es
`Hud.cs:373-379`:

`text
if (_message.Text.Length > 0)
{
    _messageAge += delta;
    if (_messageAge > 5.0)
    {
        _message.Text = string.Empty;
    }
}
`

La afirmación no cambió en ninguna de las dos filas: sólo la referencia.

## Por qué el fragmento

Re-anclada la cita del editor, el cuadro de citas desplazadas de
`C08-VERIFICACION-VISUAL.md:34` ya no registra ninguna cita vencida de `UI-433.md`
para ese impreso y quedaría avisando de un desplazamiento que no existe. No se
editó el documento porque `C08-VERIFICACION-VISUAL.md` no está en la superficie de
esta unidad: lo aplica el padre con el resto de la tanda.

La de `Hud.cs:287-294` no tenía entrada en ese cuadro, así que no genera fragmento:
`C08-VERIFICACION-VISUAL.md:87` ya citaba la línea viva `Hud.cs:373-379` para los 5 s.
