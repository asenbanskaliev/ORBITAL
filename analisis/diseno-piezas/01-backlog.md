# Backlog de diseño y reglas de separación

La [línea base](00-LINEA-BASE.md) es `360097d`. Los pilotos y bancos no son
cambios aprobados de producto. Cada corte se valida y audita por separado.

| Exp. | Hipótesis o referencia | Corte y decisión inicial |
| --- | --- | --- |
| A · Invariantes | Las 31 fichas respetan identidad, huella y masas válidas. | [#454](https://github.com/asenbanskaliev/ORBITAL/pull/454) establece el inventario; no impone un mínimo de rendimiento arbitrario. |
| B · Propiedades | Masa, centro e inercia no dependen del orden al montar la misma nave válida. | Ensayo separado con oráculo y semilla; [#447](https://github.com/asenbanskaliev/ORBITAL/pull/447) solo acredita encaje y planos. |
| C · Familias | Una regla de juego por celdas reduce una excepción sin forzar uniformidad. | [#455](https://github.com/asenbanskaliev/ORBITAL/pull/455) compara depósitos sin aplicar valores. No hay curva de motores acordada ni migración. |
| D · JSON | Cinco fichas vuelven idénticas y las entradas inválidas se rechazan. | [#457](https://github.com/asenbanskaliev/ORBITAL/pull/457) usa el lector existente; no sustituye el arranque. |
| E · Capacidades | Una capacidad explícita permite aislar un punto de montaje sin romper guardados. | [#453](https://github.com/asenbanskaliev/ORBITAL/pull/453) limita el ensayo al módulo central. No cambia la tubería ni migra el esquema. |
| F · Balance | Comparar piezas equivalentes evita falsos dominados; la búsqueda se contrasta con un oráculo pequeño. | [#458](https://github.com/asenbanskaliev/ORBITAL/pull/458) es un piloto abstracto. No acredita estrategias dominantes del juego ni justifica instalar GeneticSharp. |
| G · Mutación | La suite mata defectos intencionados con una medición reproducible. | [#449](https://github.com/asenbanskaliev/ORBITAL/pull/449) prepara guardado; no acredita todavía clases `*Rules` ni un porcentaje global. |
| H · Rendimiento | Medir tiempo y asignaciones por operación, sin usar la duración de pruebas como indicador. | Benchmark del núcleo por separado; el FPS de escena queda en otro banco. |
| I · Visual | Los recortes SVG no dejan máscaras vacías y los giros conservan la huella de dibujo. | El rasterizador externo es previa; falta comprobar hitboxes y puntos de unión del editor real, y comparar contra una captura nativa. |

No marcar un corte como completado por aparecer en esta tabla. Las ramas que
toquen los mismos archivos se ordenan y se revalidan tras actualizar base.
Los históricos conservan su contenido. Licencia y procedencia se auditan
aparte de las pruebas de compatibilidad; no se reutilizan archivos privados.
