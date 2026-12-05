# Edición de naves: historial, búsqueda y protección del borrador

- Deshacer y rehacer: flechas en el catálogo, Ctrl+Z/Ctrl+Y o Ctrl+Mayús+Z. La colocación en espejo es una edición. El color, borrado, vaciado y apertura de plano también se pueden revertir. No se revierten compras, premios ni el progreso persistente.
- Historial en memoria de 32 estados por pila y 8192 piezas por pila como máximo. Una nave mayor que el presupuesto no conserva esa transición; no se salta por encima de una transición no guardada. No modifica el formato de planos.
- Buscar por nombre, identificador, familia o función, sin distinguir mayúsculas ni tildes; todos los términos deben coincidir. Las familias y categorías sin coincidencias se ocultan. Escribir no activa atajos de construcción.
- Escape pide confirmar si el borrador difiere del último guardado o cargado. No protege contra el cierre forzoso del proceso o del sistema. F5 no sobrescribe el plano con un borrador vacío.
- Lanzar exige que el guardado termine correctamente. Si falla, se abre el detalle con el motivo y no cambia la escena.

El banco de núcleo usa 1200 operaciones de edición reproducibles, comparación del diseño, identificadores y masa. El banco nativo prueba el ratón, teclado, ambos idiomas y una ruta de guardado inválida. No equivale a una sesión con jugadores nuevos.
