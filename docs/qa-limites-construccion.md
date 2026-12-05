# Banco de límites de construcción
 
Este banco demuestra el comportamiento actual del editor. No modifica su área, física ni formatos guardados. Inyecta movimiento, pulsación y liberación desde el singleton de entrada Godot, convirtiendo los puntos lógicos a píxeles de la ventana.
 
- Compara ventana 1280×720 con lienzo 1280×720, ventana 1920×1080 con el mismo lienzo y, como diagnóstico **no predeterminado**, ventana y lienzo 1920×1080. Registra ambos tamaños, la escala y dónde caen Y=18, 19 y 26. Nunca inyecta un clic fuera de la ventana para simular una cámara que no existe.
- Ensaya anclas visibles en bordes y tanque 4×8 normal, girado y reflejado. Distingue ancla dentro de huella completa fuera. Graba el recorte de altura de la pieza aunque acepte su ancla.
- Ctrl+C y Ctrl+V con puntero visible comprueban que el modo Libre no modifica hoy el redondeo del pegado; frontera exacta aceptada y desborde rechazado, frente a clic Libre fraccionario admitido.
- F5/F9 y el servicio real de importar y abrir un plano (sin diálogo nativo de archivos) prueban que las coordenadas externas no se recortan. No simula la selección de archivo con un humano ni toca un perfil existente.
 
Los ensayos pasan si se reproduce la discrepancia descrita, no si la limitación queda corregida.
