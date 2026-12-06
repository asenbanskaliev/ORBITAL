# Cuatro depósitos: auditoría funcional de editor

El banco opt-in prueba `tank_1x2`, `tank_2x4`, `tank_2x8` y `tank_4x8`
en el mismo export Windows, en 720p ES y 1080p EN. Para cada ID:

1. Selecciona por el nombre visible del catálogo, coloca con giro de 90°
   y verifica que ancho y alto se intercambian en la huella.
2. Restablece el giro, activa el espejo y comprueba cada huella y coordenada.
3. En Mis planos, rechaza un nombre sólo con espacios, guarda una copia
   con nombre Unicode y vuelve a entrar a la biblioteca.
4. Selecciona el plano guardado, prueba que cancelar el reemplazo conserva
   el borrador activo, confirma y verifica los tres depósitos reabiertos,
   los bytes del archivo y que no se escribe sobre el borrador guardado.

No compara estilos, no depende de la rama visual #434 y no prueba daño,
vuelo, gas, consumo ni persistencia de una partida en vuelo. No modifica
las rutas de edición, guardado ni sus compilaciones habituales.
