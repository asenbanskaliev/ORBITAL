# Ronda paralela del catálogo · estado y puertas

Base de comparación `360097d`. **No hubo fusiones.** Una prueba ejecutada en
un borrador no cambia el catálogo activo. Un workflow saltado no cuenta como
comprobación. No se editaron informes históricos ni se cambiaron decisiones
de producto.

| Frente | Resultado verificado | Puerta pendiente |
| --- | --- | --- |
| A · Invariantes y parejas | [#454](https://github.com/asenbanskaliev/ORBITAL/pull/454) 31 fichas reproducibles, 32 controles en Linux. [#452](https://github.com/asenbanskaliev/ORBITAL/pull/452) 466 casos focales locales y CI de núcleo, juego y persistencia en verde. | No confundir contacto de cuadrícula con separación en vuelo. |
| B · Masa, centro e inercia | [#461](https://github.com/asenbanskaliev/ORBITAL/pull/461) 1.632/1.632 Windows, sin omitidas; catálogo y ejemplos idénticos. Auditor independiente comprobó el TRX y repitió la propiedad de 200 muestras. | Masas y centros diádicos pequeños: no tensionan el redondeo por orden. Ampliar a decimales y montajes no columna; no se ha demostrado el 2 % ni mutación global. |
| C · Familias | [#455](https://github.com/asenbanskaliev/ORBITAL/pull/455) compara cuatro depósitos sin cambiar sus definiciones. Normalizar 2×8 en esa hipótesis quitaría 20 % de su reserva actual. | No adoptar un cambio de balance sin pruebas de ejemplos y guardados anteriores. |
| D · JSON | [#457](https://github.com/asenbanskaliev/ORBITAL/pull/457) paridad de cinco fichas. [Segundo pase](04-schema-cross-check.md) 10/10 controles; esquema y lector no son intercambiables. | No añadir el paquete ni activar carga por defecto. |
| E · Capacidades | [#453](https://github.com/asenbanskaliev/ORBITAL/pull/453) CI núcleo, juego y persistencia verde; solo consulta del punto de montaje del módulo central. | Los bancos visuales específicos no corrieron. No ampliar aún a carenado, globo, tubería ni otras reglas. |
| F · Balance | [#458](https://github.com/asenbanskaliev/ORBITAL/pull/458) compara equivalentes y prueba búsqueda en cartas de juego ficticias. | No demuestra estrategia dominante en ORBITAL ni justifica instalar GeneticSharp. |
| G · Mutación | [#467](https://github.com/asenbanskaliev/ORBITAL/pull/467) prueba dirigida a AdaptationRules en cola de Windows. | Distinguir mutantes detectados, supervivientes, sin cobertura y no compilables. No sustituir el valor global por el resultado de un archivo. |
| H · Rendimiento | [#462](https://github.com/asenbanskaliev/ORBITAL/pull/462) desarrolla un benchmark aislado. [#463](https://github.com/asenbanskaliev/ORBITAL/pull/463) repite en Windows mejoras de mediana en catálogo y subpaso. | No acredita el 2 % general ni rendimiento de escena. |
| I · Visual | [#456](https://github.com/asenbanskaliev/ORBITAL/pull/456) 31 máscaras externas repetibles; [#468](https://github.com/asenbanskaliev/ORBITAL/pull/468) contrasta puntos en el editor para un montaje. | Windows nativo del #468 pendiente en esta revisión; no extrapolar a las 31. |

## Separación de la migración

[#464](https://github.com/asenbanskaliev/ORBITAL/pull/464) validó en su SHA
`fa2f6be7` que ambos ejecutables cargan CoreCLR desde su propia carpeta de
exportación, con entorno de host limpio. No equivale a instalar el destino por
defecto ni a certificar una máquina sin .NET. El banco de fotogramas #466
rechazó el primer bloque con una medición real pero resolución efectiva
`1028x720` frente a `1280x720`; esa sola pasada no permite comparar runtimes.
