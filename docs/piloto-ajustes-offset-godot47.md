# Piloto de entrada de Ajustes (Godot 4.7.2)

Sólo se mueve el encabezado no interactivo de Ajustes: entra desde 10 píxeles
lógicos arriba y se posa en 160 ms. No cambian anclas, tamaño, jerarquía, orden
de foco ni superficie de clic de ningún botón. El movimiento no se copia al
contenedor. No modifica jugabilidad ni añade recursos o dependencias.

Las propiedades OffsetTransformEnabled, OffsetTransformPosition y
OffsetTransformVisualOnly de Control separan el efecto del rectángulo de
la interfaz. Fuente: [Control de Godot 4.7](https://docs.godotengine.org/en/4.7/classes/class_control.html#class-control-property-offset-transform-visual-only).

El piloto está **apagado por defecto**. ORS_SETTINGS_OFFSET_PILOT=1 lo activa
durante la sesión. ORS_SETTINGS_OFFSET_REDUCED=1 conserva la entrada inmediata
incluso con el piloto activo; es una opción de laboratorio, no una nueva
preferencia persistente. El encabezado vuelve al estado sin transformación al
finalizar; cada animación pertenece a su propio nodo y se descarta al cerrar Ajustes.

## Reproducción

- Base: e157fadc10e9a0eb651bcbccc9b20c3cb8dcba0c.
- El banco **Windows** se ejecuta en candidate/orbital-godot47-settings-offset
  o por despacho, con un ejecutable recién construido. Su punto de entrada QA vive
  sólo en la exportación de prueba; monta el menú real y abre Ajustes con
  eventos de ratón. Dos perfiles desechables independientes, 720p ES y 1080p EN.
- Deja antes-fotograma-4.png, despues-fotograma-4.png, reducido-fotograma-4.png,
  despues-estable.png y las huellas SHA-256 del binario y sus recursos. Sólo
  puede cambiar la región del encabezado en el fotograma 4; tanto la modalidad
  reducida como el final estable deben resultar idénticos al original. El banco pulsa
  el selector a cinco píxeles de su borde durante el movimiento, compara rectángulos
  y confirma el foco inicial y su devolución al pulsar Volver, también al cerrar
  antes del final.
- En desarrollo, se puede ejecutar sin capturas. Con Godot Mono 4.7.2, preparar
  un perfil vacío, fijar ORS_SETTINGS_OFFSET_PROFILE y ORS_SETTINGS_OFFSET_OUTPUT,
  importar el proyecto y ejecutar desde la raíz:

      godot --headless --path game --editor --import
      godot --headless --path game --fixed-fps 60 res://Diagnostics/SettingsOffsetAudit.tscn -- --settings-offset-audit

  Con ORS_SETTINGS_OFFSET_EN=1 se ejecuta el segundo tamaño lógico.
  Una pasada sin ventana no certifica el raster, el color ni percepción del
  movimiento. Las capturas son de un piloto, no de una función activa por defecto.
