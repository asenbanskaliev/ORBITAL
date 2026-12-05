# Vuelo dentro de Vista Sistema

Desde la Vista de planetas pulsa **Mapa de vuelo**. Cambia el modelo mostrado, pero no la selección, el encuadre ni los mandos. Esa opción es distinta de cerrar Vista Sistema o de volver a la cabina. La Vista de planetas sigue sin mostrar naves ni trayectorias del juego.

En el mapa de vuelo, el triángulo ámbar marca el morro y la flecha abierta azul, el movimiento respecto al cuerpo que está centrado. La línea discontinua es la predicción del simulador si no aplicas empuje; no es una orden ni una trayectoria de aterrizaje. El círculo y el nombre verdes sólo aparecen cuando el predictor realmente encuentra un cambio de esfera de influencia. La órbita y la nave pueden cruzarse en pantalla sin estar en el mismo sitio al mismo tiempo. No marca colisiones ni confirma aterrizajes. En atmósfera no se dibuja la trayectoria orbital prevista.

La solución no traslada las posiciones aproximadas NASA/JPL al modelo jugable, ni añade cambios de gravedad o física. El predictor sólo cubre sus tramos disponibles; no avisar de un encuentro no prueba que sea imposible.

## Comprobación nativa pendiente

Desde la misma exportación Windows, iniciar `--main-compact-map-test` con `ORS_QA_SYSTEM_LIVE=1`, `ORS_QA_SYSTEM_SKY_AB=1`, directorio absoluto en `ORS_QA_SYSTEM_OUT` y `ORS_QA_SYSTEM_RUN` en `720es`, `960es` y `1080en`. Debe emitir `SYSTEMFLIGHT OK` y conservar las cuatro nuevas capturas por tamaño: Carta sin ruta, encuentro lunar previsto, avance con el reloj acelerado y entrada en la influencia lunar comprobada por el simulador. Son escenas preparadas, no un viaje completo ni prueba de cabina.

## Muestreo de la ruta

La vista de vuelo del sistema refina las cuerdas de la trayectoria según el error del punto medio proyectado (0,75 px) y la longitud de los tramos visibles (48 px). El presupuesto queda limitado a 513 evaluaciones por tramo de predicción; en zoom extremo puede alcanzar ese límite sin cumplir el umbral. Se recorta cada cuerda al área visible, incluso si ambos extremos quedan fuera. Los puntos inválidos separan la ruta. Los guiones mantienen 8 px de trazo y 5 px de separación. No cambia la órbita ni el predictor y no se modifica la Vista de planetas.
