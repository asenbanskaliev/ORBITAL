# Criterios de experiencia y diseño de ORBITAL

El catálogo de métodos aportado por el responsable se convierte en criterios de trabajo, sin añadir dependencias de diseño al juego.

| Método | Aplicación comprobable |
| --- | --- |
| Double Diamond | Definir el problema del jugador y comparar alternativas antes de sustituir una pantalla completa. |
| Lean UX y RITE | Una hipótesis, una modificación pequeña, capturas comparables, prueba real y corrección. RITE requiere participantes humanos; no atribuirlo a los bancos automáticos. |
| Evaluación heurística y recorrido cognitivo | Revisar visibilidad del estado, siguiente paso, recuperación de errores, consistencia y navegación de teclado desde un perfil vacío. |
| Kano | Proteger primero construcción, vuelo, guardado y accesibilidad; después acabado visual. |
| Sistema de diseño | Reutilizar MenuTheme y estilos de Godot. Inventariar los controles del vuelo y del editor antes de migrar tokens. |
| Accesibilidad | Contraste 4,5:1 para texto normal, icono acompañado de nombre, foco visible, estados no sólo por color, ausencia de recortes y opción de detener animaciones. |

## Evidencia

Cada cambio visual exige comparación a 1280×720 ES, 960×540 ES y 1920×1080 EN, captura de la acción principal y estado de error/pausa; probar ratón, teclado y persistencia cuando corresponda. El banco nativo inspecciona el contraste de los estilos de los botones reales de Inicio, no una paleta escrita aparte. No demuestra todavía lector de pantalla, todas las pantallas ni daltonismo.

## Estudios de jugador

El parámetro explícito `--ux-study` recoge hasta 512 cambios aceptados de vista, pausa y bitácora, con tiempo transcurrido de sesión. Emite al salir una línea JSON local por consola; no envía datos ni escribe perfiles. No recoge teclas, nombres, texto ni identificadores. No se activa por defecto. El contador no usa el reloj acelerado de vuelo. La grabación de sesiones, cuestionarios SUS/GUESS y pruebas de jugadores reales siguen pendientes de consentimiento y participación.

## Herramientas

Penpot/Figma pueden servir para comparar diseños, y un exportador de tokens sólo compensa si reduce duplicidades reales. Mantener por ahora Godot y SVG propios: no introducir nuevas bibliotecas ni cambiar a .po, HDR o extensiones sin una mejora demostrada, versión comprobada, licencia y pruebas. Evitar referencias visuales copiadas de otros juegos.

## Puerta de cierre

No mezclar aceptación automática, auditoría visual y prueba humana. Si un banco falla, conservar su límite y corregir el producto; no certificar todos los objetivos con una sola ejecución parcial.
