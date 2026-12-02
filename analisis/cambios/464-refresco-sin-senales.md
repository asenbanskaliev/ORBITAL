# Unidad 464 — abrir Ajustes ya no cambia lo guardado

Cierra el defecto que la unidad 462 dejo medido (hallazgo 16 de
`analisis/REVISION-455.md`): `SettingsPanel.Refresh` poblaba los controles
asignando su valor, cada asignacion que cambiaba el control emitia su senal, la
llamada a `Apply` de esa senal escribia `ParachuteDifficulty` con el valor que el
`SpinBox` tenia en ese momento —el minimo, 25— y abrir la pantalla dejaba 0,25 en
memoria y en el archivo del jugador.

Mecanismo: los controles se poblan con los setters sin senal del motor, que este
archivo ya usaba para la casilla de pantalla completa: `SetValueNoSignal` (de
`Range`) para los tres deslizadores y el `SpinBox`, y `SetPressedNoSignal` para
las dos casillas. `Refresh` deja de llamar a `Apply`, porque escribir los ajustes
desde los controles recien poblados redondearia al abrir un valor que no cae en
el paso del deslizador. Las etiquetas de valor las pinta `ShowValues`, que es la
mitad de `Apply` que no escribe los ajustes; `Retranslate` la usa por el mismo
motivo al cambiar de idioma.

Mover un control no cambia: el jugador sigue pasando por `Apply` + `Persist`, que
es lo que mide `MENUTEST ajustes` (`paracaidas_ok=True releido=True
guardado=True`). El margen de la columna queda igual, `alto=671/720 margen=24`:
no se agrego ninguna fila.

## Fragmento para PRUEBAS.md

El `MENUTEST ajustes` no cambia de contenido; la medicion nueva es una linea mas.

`text
archivo: PRUEBAS.md
donde: tabla de banderas, fila de `--menu-test`, antes de `MENUTEST pantallas OK`
antes: `MENUTEST pantallas OK` |
despues: `MENUTEST ajustes_abrir paracaidas=<n>/<n> control=<n> abrir_ok=<bool> archivo_abrir_ok=<bool> cerrar_ok=<bool> archivo_cerrar_ok=<bool> resto_ok=<bool> releido=<bool> ok=<bool>`, `MENUTEST pantallas OK` |
comando: Godot --headless --path game -- --menu-test
`

## Mediciones de esta unidad

Rojo, con la prueba nueva y el panel sin tocar (`--menu-test`, codigo 1):

`text
MENUTEST ajustes_abrir paracaidas=1,35 control=25 abrir_ok=False archivo_abrir_ok=False cerrar_ok=False archivo_cerrar_ok=False resto_ok=False releido=False ok=False
`

Verde, con el refresco sin senales (`--menu-test`, codigo 0):

`text
MENUTEST ajustes_abrir paracaidas=1,35 control=135 abrir_ok=True archivo_abrir_ok=True cerrar_ok=True archivo_cerrar_ok=True resto_ok=True releido=True ok=True
`

El `control=25` del rojo es la causa y no un sintoma: la senal del volumen
escribio `_settings.ParachuteDifficulty` antes de que el `SpinBox` recibiera su
valor, asi que la propia linea del paracaidas leyo 0,25.

## Hallazgo 16 de REVISION-455

La fila puede pasar a `cumplido`: el defecto medido ya no ocurre y lo mide
`MENUTEST ajustes_abrir`. Queda a decision del padre porque ese archivo no es
superficie de esta unidad.
