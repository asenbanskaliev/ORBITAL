# 480 — cifras vencidas: 29 acciones y la pausa que no medía

## Fragmentos

`text
archivo: analisis/ARQUITECTURA-431.md
donde: hallazgo 1, primera linea del cuerpo (linea 32)
antes: `KeyAction` (`KeyBindings.cs:11-42`) tiene 29 acciones y ninguna es `P`, `M`,
despues: `KeyAction` (`KeyBindings.cs:13-51`) tiene 30 acciones y ninguna es `P`, `M`,
comando: $t=Get-Content src/Ors.Core/Settings/KeyBindings.cs; (($t[14..49]) -match '^\s+[A-Z][A-Za-z0-9_]*,').Count
`

El recuento da 30 y 30 distintos: `TimeWarpUp` … `Editor` son 29 y `Gimbal`
(`KeyBindings.cs:50`) es la treinta desde el cardan. El rango del enum se mueve
de `:11-42` a `:13-51` en la misma linea, porque es la misma cita.

## Lo que cambio y por que

El comentario de `KeyMap.ActionKey` (`KeyMap.cs:103`) y los dos del panel
(`SettingsPanel.cs:205`, `:255`) contaban 29 filas de teclas. El enum tiene 30
desde que el cardan agrego `Gimbal`, y no es un numero de adorno: el panel arma
una fila por valor del enum (`SettingsPanel.cs:217-220`) y el comentario de
`KeyMap` promete que la prueba del nucleo exige la clave de cada accion. La
promesa sigue siendo cierta —`LocalizationTests` deriva las claves del enum, no
de una lista escrita a mano (`LocalizationTests.cs:390-397`)—; solo el numero
estaba vencido.

En `analisis/UI-433.md` la fila de la pausa decia «sin ancho/alto» y el hallazgo
R5 afirmaba que `PAUSATEST` «nunca» imprime medidas. Desde el 435 imprime
`PAUSATEST medida ancho=<n>/<viewport> alto=<n>/<viewport> margen=<px>
entra=<bool>`; la corrida del 30/11/2026 dio
`PAUSATEST medida ancho=280/1280 alto=341/720 margen=177 entra=True` con codigo
0. R8 tenia la misma cifra vieja en el recuento de filas visibles, y se corrigio
con la cita viva del scroll y de la fila.

## Lo que no se toco

- `PRUEBAS.md` no tiene todavia la fila de `--pause-test`: la agrega el
  fragmento del 435 y la reescribe el del 475, en ese orden, en la pasada del
  padre. Este fragmento no la toca para no meter un tercer escritor en la misma
  fila.
- `analisis/cambios/421-filas-de-teclas.md:7` y
  `analisis/PRUEBAS-DIENTES-TECLAS-COLOR.md:84` dicen 29 en el relato de lo que
  se hizo entonces: son registros fechados, no afirmaciones sobre el presente.
