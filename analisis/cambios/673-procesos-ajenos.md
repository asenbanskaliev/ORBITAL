archivo: PRUEBAS.md
donde: seccion «Verificación sin ventana (capa Godot)», al final del parrafo que hoy termina en «y una diferencia es rojo.»
antes: falta el parrafo (la seccion no dice que pasa cuando la serializacion no se logra)
despues: Si antes de lanzar `--hud-test` hay otro proceso Godot vivo —de otro
  worktree o de otra sesión— la puerta espera un tiempo acotado; si sigue, no
  lanza la escena y la publica `NO_MEDIDO` con el PID y el nombre del proceso
  ajeno, sin sumar un fallo ni cambiar el código de salida (ítem 673). Una fuga
  de la propia corrida —un Godot que lanzó la puerta y quedó vivo— sí es rojo:
  el cierre de esa escena no fue completo.
comando: pwsh -NoProfile -File tools/verify.ps1 -AutopruebaCodigos
