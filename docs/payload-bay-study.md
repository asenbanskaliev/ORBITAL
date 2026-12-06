# Piloto: robot civil dentro de una bahía

Este candidato aísla un contrato comprobable en el núcleo. **No añade una
pieza al catálogo, una puerta al editor ni un despliegue durante el vuelo.**
Nunca se presenta como si esas acciones ya existieran en el juego.

## Diagnóstico en main d4f369f

- Robot civil compacto: una sonda encima de una rueda y una batería encima
  de la otra. Ocupa 2×2, suma 4,5 t, almacena 120 unidades de energía y
  declara generación de 0,5 unidades por segundo. El plano abre y es válido
  como vehículo independiente.
- Carenado de catálogo: ocupa todo su rectángulo 2×2. Poner el mismo robot
  encima del rectángulo crea cuatro solapes; añadir una tercera rueda crea un
  diseño 3×2 y deja esa rueda por fuera, pero no hay una validación de vano
  porque no hay bahía. Ambos planos se pueden guardar sin que pasen la
  validación estructural exigida para lanzar.
- «Separar carenado» desprende el elemento como escombro. En la probeta,
  la nave pierde las 0,1057 t del carenado; no aparece otro vehículo en la
  flota. La recarga no vuelve a unir el carenado desprendido.

## Contrato del banco

El vano experimental es [0,2] × [0,2] en coordenadas locales. Se comprueba
la huella completa de cada pieza ya girada. Se permiten los bordes exactos,
no se autoriza el desbordamiento ni se fuerza el encaje. El robot ha de ser
un diseño completo, conectado y sin solapes. Su plano pertenece a la bahía
hasta liberarlo; abrir y liberar son dos operaciones distintas. Abrir no
pierde masa ni clona nada. Liberar devuelve un único plano reconstruido,
resta su masa de la carga y deja una marca persistente que impide volver a
liberarlo desde el mismo estado guardado. Cargar una partida anterior a la
liberación sigue siendo restaurar otro estado, no un registro global.

El formato del banco lleva identificador y versión propios; no modifica los
de planos ni de flota. Guarda un plano, no el estado activo de un vehículo
(baterías gastadas, combustible en vuelo, posición y velocidad no se copian).

## Paso continuo de la carga

[Ver los tres estados del boceto original](payload-bay-study.svg): puerta
cerrada, puerta abierta con el robot sujeto y salida despejada. El panel
exterior se dibuja fuera del recorrido de salida. El boceto no es una
captura ni incorpora paneles al catálogo.

Se prueba en coordenadas del juego una puerta derecha de ancho útil fijo en
el eje vertical, sin girar el robot al salir. El barrido de todas las
huellas debe quedar libre desde el interior hasta que salga la última
pieza. Una puerta estrecha, un obstáculo cerca de la boca o un obstáculo
al final del recorrido se rechazan. El contacto exacto por el borde no
se considera solape. El diagnóstico no suelta el robot.

## Siguiente puerta de integración

La futura pieza debe tener un ID nuevo, mostrar medidas interiores, incluir
un soporte real y dar un motivo de rechazo legible. La nave portadora deberá
contar masa y centro de masa del robot sin convertir sus partes en las de la
nave. Abrir deberá conservar la sujeción. Liberar exigirá salida despejada y
creará una única entrada de flota, con identificación propia y guardado
atómico junto con la marca de liberación; un fallo de persistencia no debe
perder ni duplicar el robot. Revisar también rotación, montaje lateral,
puerta obstruida, recarga antes/después, duplicado de herramientas de editor
e importación de diseños anteriores. El carenado legado conserva su acción
de separación y no se transforma en bahía al cargar un plano viejo.

```text
dotnet test tests/Ors.Core.Tests --filter "FullyQualifiedName~PayloadBay|FullyQualifiedName~FairingSplit"
```
