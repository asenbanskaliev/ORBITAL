# Repetición aislada de la sesión de recuperación

Banco original en [#450](https://github.com/asenbanskaliev/ORBITAL/pull/450), SHA `8eaefc38e250f3034ee170eb9aca17ef9f238d3a`, Windows anterior [47631547434](https://github.com/asenbanskaliev/ORBITAL/actions/runs/47631547434). Línea actual observada: `00fa5425199a6c041a11dc9ff0dff3a67f2ca304`.

El contrato de prueba reproduce los tres blobs de código del banco original en un árbol de trabajo temporal y no incorpora ese código en el juego normal. Se mide el núcleo en el checkout normal y se ejecutan las dos resoluciones con la misma exportación QA. El piloto crea el navío en editor, lo guarda y reabre, pulsa el flujo de lanzamiento y prepara **la entrada a 1.000 m** en la misma escena. Verifica apertura parcial y completa, amerizaje y guardado/reapertura dentro de sesión. No acredita despegue, reentrada desde órbita, reapertura tras reiniciar la aplicación o arte nuevo de lona y flotadores. #433 y #440 siguen fuera. No se toca el formato de guardado, el catálogo ni la física. Los perfiles son temporales.

**Reproducción:** usar el workflow `audit-recovery-session-overlay-windows.yml` de la rama del banco; verificar manifiesto, TRX, las doce capturas y las trazas de los dos modos. Esperar una ejecución exacta antes de certificar esta repetición.
