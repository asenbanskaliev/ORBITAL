# Atlas: candidato de tema mate

El cambio es de lectura, no de contenido: grafito cálido en lugar de negro,
texto marfil, categorías en gris cálido y ámbar reservado al aviso de estructura.
Las superficies pierden borde metálico, brillo y degradados. Al pasar o pulsar
un botón cambia su valor tonal; el teclado conserva un contorno de foco claro
que no depende del ámbar de aviso.

La alternativa se activa con `-- --editor-matte-preview` en la exportación
de prueba. Sin el argumento se mantiene la interfaz actual. Solo cambia el
catálogo y los paneles de construcción, no la tienda, el mapa, el vuelo, los
planos, el hangar ni el suelo. No añade fuentes, iconos ni dependencias.

Referencias de implementación: [StyleBoxFlat](https://docs.godotengine.org/en/stable/classes/class_styleboxflat.html),
[estados de Button](https://docs.godotengine.org/en/stable/classes/class_button.html) y
[contraste WCAG 2.2](https://www.w3.org/WAI/WCAG22/Understanding/contrast-minimum.html)
como criterio de diseño, sin afirmar certificación. Windows conserva las
capturas de enfoque y ventana reducida y dispara entradas de teclado y ratón.
