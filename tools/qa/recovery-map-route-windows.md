# Recorrido nativo: amerizaje con el mapa abierto

Banco local sobre el producto `6c3cdf229b3f15e73070c32c5ba212b7ed93d53b`.
Superponer sólo `game/Diagnostics/RecoveryMapRouteAudit.{cs,tscn}`
en una copia para QA. No distribuir esta exportación como juego normal.

1. Preparar .NET 8 y Godot 4.7.2 mono con sus plantillas de exportación.
2. En la copia: `dotnet build game/Ors.Game.csproj -c Release`.
   Importar y exportar el preset existente `Windows Desktop`; el ejecutable
   de este banco no necesita ningún fichero de usuario.
3. En PowerShell, definir `ORS_RECOVERY_MAP_OUT` como carpeta absoluta nueva y
   vacía. No definir `ORS_RECOVERY_MAP_HEADLESS`. Ejecutar, en ventana real:
   ```powershell
   & $exe --rendering-method gl_compatibility --audio-driver Dummy --fixed-fps 60 --resolution 1280x720 --log-file $log res://Diagnostics/RecoveryMapRouteAudit.tscn
   ```
   Permitir hasta ocho minutos para el vuelo y la escritura de imágenes.
4. Exigir código de salida 0, registro `RECUPERACIONMAPA OK` con
   `salidaPlataforma=True mismoVuelo=True contactoEnMapa=True cabina=True`
   e `imagenes=True`, las cinco PNG, SHA de producto y hashes del ejecutable
   y del PCK. No aceptar una ejecución headless como evidencia visual.
5. Inspeccionar que en `04-cabina-en-pliegue` haya lona en el agua y
   flotadores en curso; en `05-cabina-fase-final`, ningún paño y cinco
   flotadores. Guardar capturas nativas sin mezclar perfiles ni binarios.

El banco prepara cuatro piezas en el editor, no compra elementos ni afirma una
sesión humana. Sigue la puerta real del editor, la activación del vuelo y las
teclas del juego, sin reubicar, reponer combustible, cargar ni avanzar el núcleo
a mano. Acredita un vuelo civil suborbital desde el suelo, no retorno de órbita.
