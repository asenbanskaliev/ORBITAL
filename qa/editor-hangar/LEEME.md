# Hangar Atlas, estudio visual aislado

Del ejemplo público [Abandoned Spaceship](https://github.com/perfoon/Abandoned-Spaceship-Godot-Demo) se toma la separación por iluminación entre fondo, planos arquitectónicos y área de trabajo, no la escena ni sus recursos. La geometría vectorial y la paleta azul acero y ámbar son originales de ORBITAL. La perspectiva es decorativa, no convierte el editor a 3D.

Godot importa el SVG a una textura opaca. El fondo sustituye un único dibujo plano por un único dibujo de textura, sin nodos de entrada, dependencias, animaciones, sombras dinámicas o pases de postproceso. La cuadrícula opaca, piezas, clics, cámara, guardado y vuelo continúan en sus capas habituales. El prototipo no está dentro de game/; solo un export de evaluación inyecta el gancho, con apagado por defecto.

En Windows Compatibility se capturan A/B del mismo plano (1280×720 ES, 1920×1080 EN), desde un export con datos aislados. El recorrido comprueba también selección, transformaciones, deshacer, guardado y reapertura por ratón y entrada real. Los píxeles muestreados de la zona de trabajo deben permanecer idénticos y la luminancia digital máxima de la decoración se limita en la franja auditada. Se documenta el tiempo entre 120 tramas y el contador de dibujo; no equivale a rendimiento certificado en GPU físicas. No integrar por defecto sin auditoría visual en ambos tamaños.
