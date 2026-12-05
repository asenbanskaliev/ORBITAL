# Oleaje y flotación en ORBITAL

El contacto de vuelo sigue ocurriendo en el nivel medio del mar terrestre. Su
velocidad, energía de entrada y reglas de daño no cambian. A partir del
siguiente subpaso tras el contacto, el casco recibe sustentación repartida
entre dos bandas por pieza. Cada banda estima el volumen sumergido con el
mismo campo de altura que dibuja el borde del océano. Aplicar las fuerzas en
sus posiciones respectivas permite balanceo físico y no necesita fijar la
cota, anular el giro ni añadir un desplazamiento al dibujo. El suelo del
fondo sigue siendo el límite físico anterior.

- **Autorizados por este modelo:** flotación o hundimiento según carga,
  amortiguamiento con respecto al agua que acompaña al planeta, balanceo
  derivado de empujes descentrados. Los empujes y el arrastre están acotados.
- **No modelados:** dinámica de fluidos completa, corrientes, rotura de
  olas, oleaje meteorológico ni adrizamiento mediante bolsas. La salpicadura
  se dibuja a partir del contacto y de cuánto casco entra en agua, sin aplicar
  una segunda fuerza.
- **Contrato de render:** `OceanSurface.HeightOffset` toma ángulo absoluto
  y reloj de simulación, devuelve metros sobre el nivel medio. No modifica
  la cota de contacto ni el contorno físico de terreno. Sólo la Tierra usa
  el campo; otros cuerpos conservan el paso previo.
- **Contacto:** `OceanContactTime` y `OceanContactLongitude` identifican la
  entrada terrestre de la sesión. La longitud es local al planeta; se suma
  su rotación al reloj de render para recuperar el mismo punto. Al cargar
  una nave ya amerizada no aparece un segundo impacto.
- **Desplazamiento:** `OceanImmersion` contiene tiempo, m³ sumergidos y el
  cambio en m³/s. El primer subpaso mide el salto desde entrada; después la
  tasa es firmada, por lo que también indica reflotación. El renderer sólo
  toma el pico positivo al formar la espuma de esa entrada, no cada vez que
  cambia una ola.
- **Pausa y reloj:** sin avance de simulación queda la misma muestra.
  Adelantar con física usa los subpasos habituales; pedir rieles durante
  un amerizaje activo mantiene el estado y vuelve a velocidad real.

Las ideas de dos muestras y flotación se contrastaron con
[Godot Floatable Body](https://github.com/ueshita/godot-floatable-body) y
[Ocean3D Lite](https://github.com/Ocean3D-Org/ocean3d-lite). No se distribuye
código, cuerpos ni recursos de esos proyectos.

## Siguiente corte: bolsas de recuperación, no incluidas aquí

Validar primero una animación independiente. Sólo entra tras amerizaje
terrestre confirmado; no en aire, seco o Luna. El inflado sale de los
anclajes pintados en el morro y sigue la pose real, sin forzarla: cápsula
vertical, lateral e invertida son tres casos separados. Al cargar en agua
no se reproduce el golpe: si no hay guardado explícito del estado visual,
se muestra posición final coherente sin simular un nuevo despliegue. Una
eventual etapa física se audita aparte, con volumen incremental sólo
sumergido y par calculado en el anclaje, no girando el casco a mano.
