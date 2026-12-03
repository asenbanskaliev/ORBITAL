# C24: atribución experimental de las diferencias actuales

En [#34](https://github.com/asenbanskaliev/ORBITAL/actions/runs/47009411370) variaron cinco hashes: PCK y dos pares DLL/PDB. Este diagnóstico mantiene intactos los inventarios originales y repite el par limpio con dos condiciones, sin modificar Godot, los proyectos ni el flujo de exportación de producto:

- **Control**: mismo método de #34, con metadatos adicionales.
- **PathMap**: compila y exporta con el prefijo físico de cada checkout mapeado al mismo nombre virtual, sólo en el entorno temporal de esta ejecución. [Documentación oficial de PathMap](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/compiler-options/advanced#pathmap).

Cada condición conserva archivos y hashes originales en `A/B-inventario.json` y `comparacion.json`. El lector compara las cargas del PCK, comprobando su MD5 de índice y publicando SHA-256 de los bytes, basado en [el lector del motor exacto](https://github.com/godotengine/godot/blob/ed1daf0bf/core/io/file_access_pack.cpp#L267-L345). Para DLL/PDB usa metadatos estándar del SDK: cuerpos IL por token/firma, MVID, CodeView, documento y checksum de símbolos. Igualdad de los cuerpos no demuestra equivalencia semántica general: ni compara todo el metadata del ensamblado ni resuelve referencias de tokens. No se extraen archivos al disco desde el PCK ni se conservan binarios como artefactos.

`atribucion.json` separa carga de recursos de orden de índice, y rutas/documentos del PDB de identidad PE. El experimento no aprueba una nueva línea base, no promete reproducibilidad entre máquinas, no modifica TODO 730 y no atribuye los 16.240 bytes históricos sin su inventario.
