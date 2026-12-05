# Banco de orientación: motor líquido y propulsor sólido

El editor ya conserva la orientación de la pieza y la usa para dibujarla y
calcular su huella. La fuerza en la vía normal usa el eje de la nave. Esta
variante experimental permite que una prueba elija el eje local de la pieza,
conservando los cuartos representados y aplicando el cardán alrededor de dicho
eje. Ningún ajuste de juego, guardado ni llamada normal selecciona la variante.

La cobertura, el encendido, etapas y predicción se conservan; el diagnóstico no
demuestra que al encender en vuelo se pueda usar un motor girado. No se debe
activar la variante en producción antes de pactar el comportamiento de las
piezas orientadas y revisar cobertura, visuales, asistentes y consumo como
conjunto. No abrir un plano existente y cambiar su significado en silencio:
conservar el modelo antiguo para planos y vuelos existentes, y evaluar un
modelo explícito para planos nuevos y copias migradas por elección del jugador.

Los casos prueban fuerzas y par en el simulador ficticio, no hardware real.
