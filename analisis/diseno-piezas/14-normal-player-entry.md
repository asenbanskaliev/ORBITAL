# Recorrido normal de jugador: menú, editor y plataforma

[Windows 47649994854](https://github.com/asenbanskaliev/ORBITAL/actions/runs/47649994854). Código exacto del juego `00fa5425199a6c041a11dc9ff0dff3a67f2ca304`; workflow probador `9cc3dc6c9dde2d4bd07160e235619a6e46d5b512`. Se usa la exportación normal, con `Menu.tscn` de entrada, sin flags de autoprueba del juego ni superposición de escenas QA. Ventana nativa capturada de 976 × 656 y perfil efímero.

- El ZIP 15987801925 se descargó y comprobó contra `3b8e21d3151c5bdd0fdd9c3661ee8c8e76028b8e101b8ee71c3c29add50aeacf`. El ejecutable permanece con SHA-256 `63db4ee8e19394eaade326137a9ebef249ae6eb06ea3a82c9db0575a45ce587ad`.
- Los clics del ratón del sistema abren Construir, seleccionan y montan tanque, motor y cápsula. Se desactiva la simetría inicial con X. Al pulsar Lanzar, el plano que escribe el juego contiene `capsule_small` en (0,2), `tank_1x2` en (0,0) y `engine_kolibri` en (0,-1). Rotación cero en los tres.
- La captura posterior muestra la misma nave en la plataforma, altura 0 m y velocidad 0 m/s, con mandos de vuelo. También muestra una alerta inicial de tripulación y daño del motor. Una captura no demuestra que esa alerta persista ni su causa.
- Se espera a dos fotogramas consecutivos del menú y del editor antes de actuar. El intento anterior 47649220150 capturó una ventana gris y no acreditó un fallo al abrir el editor. Los puntos de espera distinguen la pantalla gris de las dos vistas correctas.

**Límite:** no se encendió el motor ni se despegó. No es aceptación de vuelo, 60 FPS ni recuperación. [Siguiente tramo, mapa/guardado/reapertura](https://github.com/asenbanskaliev/ORBITAL/actions/runs/47650861813). Conservar el vínculo al archivo guardado y las capturas del mismo proceso; no presentar otro proceso como continuación.
