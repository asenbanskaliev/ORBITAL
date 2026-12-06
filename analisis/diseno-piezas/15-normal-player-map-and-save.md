# 15. Mapa, guardado y reapertura desde la plataforma

## Prueba y resultado

- [Ejecución nativa en Windows](https://github.com/asenbanskaliev/ORBITAL/actions/runs/47651257663), flujo `37f5bfecd3bfea0f1a6c571b3ad9373daa685c16`, producto `00fa5425199a6c041a11dc9ff0dff3a67f2ca304`. Exportación de `Menu.tscn` sin parches de producto ni interruptores de autotest.
- Artefacto `normal-windows-entry` (15988233478), SHA-256 `813e1bbc667396eb479cc394d2b12454185a2f9f43afc799b84442a7adefb325`. SHA-256 del ejecutable: `63db4ee8e19394eade326137a9ebef249ae6eb06ea3a82c9db0575a45ce587ad`.
- El jugador abre Construir, monta cápsula, tanque y motor, y lanza el diseño hasta la plataforma. Los JSON certifican `capsule_small@0,2:0`, `engine_kolibri@0,-1:0` y `tank_1x2@0,0:0`.
- Revisión de PNG: `07-map.png` muestra Tierra y el marcador de la nave, `08-back-from-map.png` vuelve a la cabina, `09-saved.png` confirma guardado y `10-after-load.png` muestra «Partida cargada». `normal-flight-proof.json` confirma Tierra, estado `Landed`, las mismas tres piezas y SHA-256 del guardado igual antes y después de F9.
- Caso de humo, no recorrido C22 formal: se usaron ratón y atajos X/M/F5/F9. No se midió vuelo, no hubo despegue, y no demuestra persistencia entre dos procesos ni compatibilidad histórica.

## Anomalía abierta, antes de despegar

En cabina aparecen «Suelo: 2,7 m/s» y «ORB-M15 · Ligero 83%» con acelerador al 0 % y consumo mostrado en 0 kg/s. La velocidad instantánea de 0 m/s no descarta un impacto previo. La orientación del morro que se dibuja es global; no prueba un giro del usuario. La inspección del código apunta a la caída de asentamiento al crear la nave, pero la captura no mide el estado de cada pieza antes del primer paso. Reproducir la transición con las mismas piezas, sin mandos, registrando primer contacto, combustible e integridad antes de modificar el juego. Conservar como control un aterrizaje real capaz de producir daño.

## Reproducción

Ejecutar «ORBITAL · Entrada de jugador en Windows» desde la rama de auditoría con escritorio interactivo, o repetir la [versión exacta del flujo](https://github.com/asenbanskaliev/ORBITAL/blob/37f5bfecd3bfea0f1a6c571b3ad9373daa685c16/.github/workflows/audit-player-entry-windows.yml). Verificar el ZIP con `sha256sum`, abrir los cuatro PNG y contrastarlos con los tres JSON. El trabajo no modifica `main`.
