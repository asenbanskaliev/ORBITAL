# 19. Comprobar el recorrido antes de dibujar la rampa

**Hipótesis.** Confirmar que no hay choque en la posición cerrada ni en la abierta no basta: puede existir penetración entre ambas. Contrastar un banco de extremos contra la comprobación continua, sin cambiar terreno, vuelo, partidas ni arte.

| Comprobación | Antes (sólo extremos) | Tras corregir |
| --- | ---: | ---: |
| Banco de geometría de rampa, 14 casos | 10 pasan, 4 fallan | Los 14 incluidos en el foco verde |
| Foco conjunto con colisión y vuelo | No corresponde al control rojo | 23 pasan, 0 fallos, 0 omitidas |

El rojo detectó dos cruces con extremos libres (ambos sentidos), un tramo que penetra mientras el roce paralelo debe permitirse y una entrada no finita. También comprobamos una diagonal cuya envolvente toca el casco mientras su recorrido sincronizado no lo hace, un tramo nulo, giros, montaje asimétrico y su espejo, separación entre apoyos bajos y piezas sueltas.

**Modelo de juego.** Se proyectan las piezas unidas en el marco fijo de la rampa. Los intervalos de contacto de la banda baja no se sustituyen por la anchura máxima de la nave. Para una caja que se traslada en línea recta y no gira, sólo hay penetración si todos los ejes coinciden en un intervalo común del movimiento. No se simulan cargas estructurales. La tolerancia geométrica es de `1e-7` unidades del mundo del juego.

**Decisión.** Mantener separado de la etapa visual y de la corrección del arranque. Probar primero un apoyo de desplazamiento recto en el adaptador; una bisagra que gira requiere un barrido específico, no queda certificada por esta prueba. El adaptador debe rechazar geometría ausente/indeterminada y usar la misma trayectoria que el renderizador. Después comprobar en el ejecutable continuidad de posición/velocidad, combustible y liberación tras corte, y sólo entonces acabado. No verificado en escenas ni en suite Windows completa. Sin cambios en `main`.

```sh
dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj --filter 'FullyQualifiedName~LaunchPad|FullyQualifiedName~PropertyCollision|FullyQualifiedName~FlightTests'
```
