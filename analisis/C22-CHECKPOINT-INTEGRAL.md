# Checkpoint integral: Windows, .NET 11 y C22

El punto de partida es [#31, `d6d83ec`](https://github.com/asenbanskaliev/ORBITAL/pull/31), descendiente directo por historial de [la fase 1 con .NET 11 y empaquetado](https://github.com/asenbanskaliev/ORBITAL/commit/6ca4c122e778b97a746910d6af10fa186ab56d5f) (90 commits por delante, cero por detrás). Se excluye el experimento rojo #30. La configuración fija SDK 11.0.100 sin roll-forward ni previews; exporta con Godot 4.7.2 Mono y verifica el runtime estable .NET 11 integrado.

| Alcance | Puerta del mismo SHA | Prueba o límite |
|---|---|---|
| Núcleo y escenas | Juego / Escenas | `tools/verify.ps1`: compilación, suite completa y verificación Godot. No se relanzan la compilación y la suite corta que duplica. |
| Exportación Windows x64, avances persistentes | Juego / Exportación | Ejecutable real, CoreCLR 11 y motor verificables, MENUTEST en runner, F5/lectura en dos procesos, empaquetado con avisos/manifiesto. Artefacto de CI, no publicación de release. |
| Editor, vuelo, progresión y guardado | C22 base | Ruta real de menú/editor, controles, revert, 1.000 m, paracaídas, contacto, recompensa, HUD, F5; persistencia del desafío con y sin F5 y compra F7. N2: desconexión y solape formado de forma real, ambos rechazados al pulsar Enter. N3: pieza bloqueada. N4/N6: sin pago; N5: segundo contacto del mismo vuelo; N11: archivo inválido sin progreso; N12 moderno: F9/Continuar sin pago doble. |
| Desafíos 10 km, órbita, descenso, N8 | C22 base | Orden 5→10 km, 40 km y órbita; deórbita/entrada; amerizaje sin acreditar contacto terrestre. No equivale a completar Regreso. |
| Tutoriales editor y vuelo | Dos puertas C22 | Secuencias con controles reales y reapertura persistente en procesos independientes. |
| N7 destrucción | C22 N7 | Desafío activo falla al destruir la nave; un desafío anterior completado conserva sus pasos y no concede otro pago. |
| N10 orden del regreso | C22 N10 | Órbita guardada por F5; partida rápida nueva prueba contacto seco que cumple los predicados tardíos, pero no adelanta el despegue pendiente ni paga. No equivale a regreso completo. |
| Regreso orbital seco ≤5 m/s y N9 | **Pendientes** | [#30](https://github.com/asenbanskaliev/ORBITAL/pull/30) obtuvo amerizajes; faltan el contacto seco suave tras el arco orbital y el impacto duro con condición de regreso activa. |
| Guardados históricos v5 | **Decisión pendiente; intacto** | N12 prueba formato moderno solamente. No implica compatibilidad histórica ni cambia la política de migración. |
| FPS/rendimiento y menú en máquina física | **Pendientes** | Runner prueba el menú exportado y escenas; no acredita FPS, GPU/controlador ni verifica el cierre inesperado original en el equipo afectado. |

El checkpoint llama seis flujos ya existentes desde una sola ejecución, cada uno con perfiles aislados y checkout del mismo SHA de cabeza. La instrumentación de estabilidad informativa no es parte de esta puerta ni de la aceptación de rendimiento físico.
