# Comprobación del runtime realmente cargado por la exportación

## Hipótesis

El EXE Windows x64 del piloto arranca con el CoreCLR distribuido en su propio
paquete, no con el CoreCLR que instaló el agente de CI. Reportar un runtime
correcto y encontrar una DLL con esa versión en la distribución no basta si no
se observa cuál cargó el proceso.

## Contrato de la prueba

1. Compilar, verificar núcleo con los SDK fijados en #460 y exportar en limpio
   con Godot 4.7.2 Mono, en una celda por TFM.
2. Arrancar en ventana y perfil aislado. Eliminar las variables heredadas
   `DOTNET_*`, `COREHOST_*` y `CORECLR_*`, dejar solo las dos rutas del
   sistema operativo en PATH. No toma variables de entorno de roll-forward.
3. Dentro del proceso real, enumerar módulos de Windows durante el menú y
   publicar el nombre completo del único `coreclr.dll` cargado. La prueba
   compara, con rutas canónicas y sin distinguir mayúsculas, con el único
   CoreCLR encontrado en el paquete. Una ruta hermana ficticia tiene que
   ser rechazada.
4. Capturar SHA-256 y tamaño del EXE, PCK externo, ensamblado del juego,
   runtimeconfig y CoreCLR. Que el EXE tenga la misma huella entre runtimes
   es posible: el PCK es externo y los datos administrados son separados.

## Reproducción y límites

Ejecutar `.github/workflows/qa-dotnet-migration.yml` de esta rama. Comprobar
ambas celdas, el resultado del menú y `native-runtime.json`. En vez de asumir
equivalencia solo por la huella del EXE, comparar los archivos concretos.

Se prueba el origen del CoreCLR cargado en el agente Windows con los SDK
instalados. No se desconectó el agente ni se ejecutó en una máquina limpia
sin runtime registrado: no se acredita un instalador autónomo fuera de esa
configuración. La redefinición de PATH no modifica el entorno padre.
No mide rendimiento, no abre partidas históricas, no prueba móviles ni
cambia los TFM o el runtime por defecto.
