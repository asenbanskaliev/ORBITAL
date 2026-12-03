# C21 / TODO 739: pruebas propuestas para proteger respaldos de versiones futuras

**Propuesta condicionada, no política adoptada.** Documento sobre `a7e19e29ed2e096512f64997d237d490e33a984e` (#47). No se implementa archivado, no se cambian lectores ni escrituras, y no se ejercen perfiles de jugadores. TODO 740 y la atomicidad de varios archivos quedan fuera.

## Línea base y fixtures que no deben sustituirse

La [sonda #36](https://github.com/asenbanskaliev/ORBITAL/blob/fcb883021875ae91bfaeae49d948237259e2dd16/tests/C21IntegrityProbe/Program.cs), [CI exacta](https://github.com/asenbanskaliev/ORBITAL/actions/runs/47011737549/job/143931067225), usa Windows, un perfil temporal por escenario, vivo roto y el siguiente respaldo, escrito con `File.WriteAllText` sin saltos añadidos:

| Perfil | Contenido literal de `.bak` | Oráculo del lector antiguo |
|---|---|---|
| `ajustes.json` | `{"Version":99,"FutureOnly":{"sentinel":"ors-c21-settings-v99"}}` | Predeterminados y `fallback=false`; inválido para este lector, **no** prueba que rechace todo v99. |
| `carrera-futura.json` | `{"Version":99,"Funds":9500,"UnlockedParts":[],"CompletedMissions":8}` | `CareerException` con vivo roto; la excepción pública puede corresponder al vivo, así que **no** identifica por sí sola el motivo del rechazo del respaldo. |

Ambos SHA-256 aparecen tras el primer guardado válido y desaparecen tras el segundo. La sonda calcula el hash de los bytes inicialmente escritos; reutilizar esos bytes como referencia, no su JSON recodificado. Los dos procesos de #36 demuestran el corte 740, **no** prueban por sí solos 739 entre procesos. Para adjudicar «versión futura» a cada formato, añadir controles con misma forma y versión admitida y con basura sin versión; la detección propuesta no debe inferir futuro de cualquier excepción ni confiar sólo en la extensión. Ajustes con campos conocidos y `Version:99` es un caso de caracterización separado: no asumir su resultado ni cambiar su lector para satisfacer esta propuesta.

## Matriz condicional para una política de conservación

Dos procesos reales **A** y **B**, mismos archivos en un directorio temporal con canario verificado, cada uno abre por rutas normales; no se comparten cachés. En cada frontera registrar PID, resultado informado, hash/longitud de vivo, respaldo rotatorio y copias protegidas, además de entradas temporales; no registrar contenidos privados. No se fija el nombre de la copia protegida: el arnés la identifica mediante la interfaz que tenga la decisión aprobada y coteja inventario por hash.

| ID | Secuencia aislada | Aserción verificable si se elige conservar |
|---|---|---|
| F1 | Para cada fixture: A comprueba el rechazo con vivo roto, guarda generación válida A y sale. B abre, lee A, guarda generación válida B y vuelve a leer. | Si los guardados informan éxito, B debe leer la generación correspondiente. Tras el segundo, una copia opaca byte a byte coincide con el original, fuera de la rotación; respaldo ordinario, cuando válido, conserva la generación anterior. El lector antiguo no puede cargar la copia opaca: repetir lectura en un duplicado sin vivo ni respaldo legibles. |
| F2 | B reintroduce exactamente el mismo fixture como `.bak` después de que A lo protege y provoca su desplazamiento nuevamente. Un perfil separado usa bytes distintos con misma versión. | El idéntico no multiplica generaciones protegidas; dos contenidos distintos no se confunden por compartir versión, según la retención acordada. Comparar SHA-256 y longitud, y bytes cuando el hash coincide. |
| F3 | Dos procesos en perfil nuevo intentan un guardado sobre el mismo v99; barrera antes de competir, sin garantizar que ambos consigan el cerrojo. | Nunca se pierde el último original ni quedan copias opacas incompletas; mismos bytes no generan duplicados. Los resultados respetan las reglas existentes de exclusión y los errores se distinguen de guardado verificado. |
| F4 | Perfiles separados: respaldo válido de cada formato y respaldo genéricamente corrupto (JSON roto o sin versión interpretable). | El primero aún permite recuperación y rotación normal, sin archivo opaco adicional. El segundo no se promociona como versión futura ni se carga; no imponer un nuevo destino a la corrupción común. |
| F5 | Limitar cuota/espacio de manera determinista o denegar sólo el destino de archivo en entorno Windows aislado. Repetir con corte real de A antes y después de publicar la copia; B reabre y repite. | Se conserva al menos una copia completa con el hash original; nunca se reemplaza el único original antes de verificar publicación. La respuesta debe respetar lo acordado (p. ej., abortar visiblemente o aplazar la rotación mientras el original sobrevive), sin informar archivado verificado cuando no lo hubo. El error sintético o el proceso muerto no prueban recuperación ante apagón físico. |

Controles mínimos de la medición: F1 debe detectar el rojo original justo en el segundo guardado de ambos fixtures; F4 debe seguir pasando con respaldo válido; F5 debe acreditar que la operación concreta recibe el error esperado antes de evaluar sus efectos. Denegar permisos de verdad sólo en el temporal del runner; una excepción inyectada puede servir de prueba unitaria, **no** sustituye la interacción real con disco. Para fallos de espacio, usar un volumen de prueba limitado y pequeño, no llenar el disco del runner. No diseñar F5 como ensayo de transacción entre archivos; cada escenario mide una sola ruta.

## Decisiones que faltan

| Pregunta | Consecuencia |
|---|---|
| ¿Conservar o aceptar la rotación actual? | Conservar evita pérdida irreversible y ocupa disco; aceptar implica documentar explícitamente el comportamiento medido y no pedir verde de conservación. No inferir aceptación por silencio. |
| ¿Qué formato se distingue como futuro? | Carrera permite comprobar versión de forma estricta. Ajustes requiere decidir si su criterio se amplía o si ciertos documentos quedan ambiguos; ampliar demasiado puede archivar basura. |
| ¿Nombre, alcance y retención/tope? | Una generación visible es fácil de encontrar; varias retienen más historial, con coste y reglas de limpieza. Nombres por contenido pueden facilitar detección de duplicados pero son menos legibles. El límite de 1 MiB del lector no es un presupuesto de archivado: copiar opacos no equivale a cargarlos. |
| ¿Qué pasa sin permiso o espacio? | Abortar preserva el original pero impide ese guardado; permitir guardar conservando el original puede aplazar la rotación normal y exige explicarlo. No elegir prioridad ni eliminación automática sin autorización. |

Siguiente paso sólo tras la decisión: convertir estas ramas en aserciones exactas, ejecutar primero el rojo acotado y luego revisar una implementación independiente. Esta propuesta no cierra 739.
