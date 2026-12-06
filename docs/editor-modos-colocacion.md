# Modos de colocación

Rejilla mantiene el redondeo hacia la celda inferior. Imán prueba los 16 contactos cercanos más próximos dentro de 0,45 unidades de rejilla y comprueba también el espejo; si no hay encaje, conserva la rejilla y sus avisos. Libre conserva las coordenadas del cursor sin redondeo. La misma función decide guía y clic definitivo; la consulta de piezas usa la posición real para poder borrar o pintar una pieza fraccionaria. El botón del catálogo o M cambia el modo. Se mantiene la simetría y las reglas de carrera y recuperación. Los clics del jugador no colocan fuera de la zona donde se muestra la guía. No se cambia el formato del plano ni el sistema físico.

La guía usa la última posición del evento de ratón en el lienzo. No mezcla la posición física del cursor de la ventana con la posición transformada del clic. Al redimensionar se descarta la muestra anterior.
