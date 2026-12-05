# Composición del cielo de vuelo

Variante experimental independiente de #340. La reducción de franjas no mejoró p95 a 1080p. Esta variante reúne el gradiente y las dos capas de nubes en una textura reutilizable de 448×224, sin cambiar sus campos de iluminación o deriva. Usa composición alfa y vuelve al gradiente original cuando no hay nubes. La prueba existente mantiene el límite p95; falta medir también el coste de regeneración durante un vuelo en movimiento, no sólo la escena inmóvil. No incorporar hasta validar ambos perfiles y capturas.
