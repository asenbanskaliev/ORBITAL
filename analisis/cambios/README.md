# Fragmentos de documentación

Cada unidad que invalide un documento deja acá un archivo con **su nombre** y las
filas exactas que hay que cambiar. El padre los aplica todos juntos al cerrar la
tanda, en una sola pasada, y los borra.

## Formato

Un bloque por cambio, separado por una línea en blanco:

`text
archivo: PRUEBAS.md
donde: fila de `--hud-test` en la tabla de banderas
antes: <texto exacto tal como está hoy, o "falta la fila">
despues: <texto exacto que debe quedar>
comando: <el comando que produce la cifra, si el cambio es una cifra>
`

## Reglas

- **`antes` es literal.** Si el texto no aparece igual en el documento, el padre
  no puede aplicarlo y el fragmento se rechaza.
- **Una cifra va con su comando.** Sin comando, no entra.
- **No edites el documento vos mismo.** Un documento con un solo escritor no
  genera conflictos; hoy `PRUEBAS.md` se editó seis veces en un día justamente
  por esto.
- **No borres fragmentos ajenos.** El padre limpia el directorio al aplicar.
