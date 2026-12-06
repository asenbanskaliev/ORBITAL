# I · Huella y contactos visibles del par de patas

## Hipótesis y aceptación

La colocación simétrica permite ver ambas marcas donde dos patas de
aterrizaje de 1×2 se unen lateralmente al tanque 2×4 del editor. Al colocar
el par, el cambio de píxeles se limita a las huellas previstas, dentro de una
región local y con 3 píxeles de tolerancia de borde. Usa el dibujo y los
eventos del editor del juego, sin añadir marcas artificiales. Un segundo
encuadre mueve el par dos celdas: las marcas antiguas tienen que desaparecer
y las nuevas aparecer en el lugar recalculado. Los centros esperados salen
de la geometría del montaje, no de la función que dibuja los contactos.
El control detecta un desfase de posición sin invalidar la unión lógica.

## Método y resultados

| Control | Antes | Candidato |
| --- | --- | --- |
| Geometría y marca visible | #443 comprueba colocación y avisos; #424 registra las 31 piezas y recortes | Mide el píxel de unión a los dos lados y rechaza el encuadre desplazado; pendiente de ejecutar en Windows. |
| Silueta montada | Los recortes #424 no contrastan una escena base | Diferencia de raster contra tanque sin patas; verifica el interior de las dos huellas y el descarte fuera; pendiente en Windows. |

La tarea `qa-native-anchors-windows.yml` crea un árbol de trabajo temporal,
incorpora ahí las tres piezas del banco desde `tools/visual/native-anchor-audit/`
y verifica que el árbol original del juego siga limpio. Solo la copia compila
`dotnet build game/Ors.Game.csproj -c Release --nologo`, importa y exporta
la escena diagnóstica con Godot 4.7.2 Mono, y ejecuta el mismo paquete dos
veces (720p ES y 1080p EN). Exige `ANCLAJESNATIVOS OK`, tres PNG por
resolución y manifiesto con SHA. La sustitución de la escena de entrada es
sólo temporal durante la exportación QA. El banco no entra en la compilación
ni en la exportación normal. Hay que validar en escenas la revisión exacta
que incorpora este aislamiento.

## Riesgos y decisión

Una máscara diferencial incluye silueta y guías de borde; no es una máscara
física ni prueba hitboxes poligonales, daños, vuelo, giros, zoom o guardado.
Los umbrales de contraste son locales al banco y no una norma estética.
Controlar que el render mantenga el resultado en ambas escalas. No prueba
las 31 piezas: amplía el método a partir de un montaje sencillo. No fusionar
ni cambiar el arte por este piloto.
