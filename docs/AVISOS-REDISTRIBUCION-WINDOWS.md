# Avisos de terceros del ZIP de ORBITAL para Windows

Estado: diagnóstico y candidato de empaquetado verificados. No se publica el
binario ni se cambia la licencia de ORBITAL.

## Evidencia del corte

Se descargó e inspeccionó íntegramente el
[ZIP de CI 15650902014](https://github.com/asenbanskaliev/ORBITAL/actions/runs/46964298250/artifacts/15650902014)
del SHA `35ccbea1b61d216b092bfe5e2bdf6c0f65dec4e7`, sin ejecutar su binario.
SHA-256 del ZIP:
`ebf1bab7131e09321ee1fc4ccf65b84821457a7e25a9495f278d31d1d808cbbf`.

- El ZIP contiene 204 archivos. La raíz contiene `OrbitalRocketSimulator.exe`
  y `OrbitalRocketSimulator.pck`. No contiene archivos **separados** cuyo nombre
  identifique una licencia, copyright, autores o avisos. Esto no comprueba el
  contenido interno del PCK ni la eventual pantalla de créditos.
- `data_Ors.Game_windows_x86_64/Ors.Game.runtimeconfig.json` declara
  `net11.0` y `Microsoft.NETCore.App` **11.0.0** incluido, no solo el SDK de CI.
  `Ors.Game.deps.json` contiene `runtimepack.Microsoft.NETCore.App.Runtime.win-x64/11.0.0`,
  `GodotSharp/4.7.2`, `Ors.Game/1.0.0` y `Ors.Core/1.0.0`. Esta lista no
  sustituye el inventario de librerías nativas de la plantilla ni de recursos.
- `game/THIRD-PARTY-NOTICES.txt` aún describe .NET **8.0.28** y declara
  pendiente el texto completo de sus avisos. El workflow sube `export/` y,
  en este corte, no copia avisos explícitamente a ese directorio.

## Archivos que debe incluir el siguiente candidato

| Destino propuesto dentro del ZIP | Fuente de los bytes |
| --- | --- |
| `licenses/Godot-4.7.2/LICENSE.txt` | [LICENSE.txt del tag 4.7.2-stable](https://github.com/godotengine/godot/blob/4.7.2-stable/LICENSE.txt). |
| `licenses/Godot-4.7.2/COPYRIGHT.txt` | [COPYRIGHT.txt del mismo tag](https://github.com/godotengine/godot/blob/4.7.2-stable/COPYRIGHT.txt), con avisos de los componentes del motor. |
| `licenses/Godot-4.7.2/AUTHORS.md` | [AUTHORS.md del mismo tag](https://github.com/godotengine/godot/blob/4.7.2-stable/AUTHORS.md), referenciado por la licencia. |
| `licenses/dotnet-11.0.0/LICENSE.TXT` | `LICENSE.TXT` extraído de [Microsoft.NETCore.App.Runtime.win-x64 11.0.0](https://www.nuget.org/packages/Microsoft.NETCore.App.Runtime.win-x64/11.0.0); SHA-256 `d7a68596ab69b06f51ca278a6545148e4269a9381c26d597c13df5d88e08cf5b`. |
| `licenses/dotnet-11.0.0/THIRD-PARTY-NOTICES.TXT` | `THIRD-PARTY-NOTICES.TXT` extraído del mismo paquete; SHA-256 `e3a241a6cf35167d82bf7e081de9641c59d10d2dbd8824409817bed31980d407`. |
| `THIRD-PARTY-NOTICES.txt` | Índice que enumere componentes y versiones efectivamente incluidos y remita a los textos que acompañan al binario. No sustituir textos completos por enlaces. |

SHA-256 de los textos extraídos del tag de Godot:

- `LICENSE.txt`: `b0435e3b3e4e55238f05f4b306f30524a1b2e20147810d436eaa554fa6855c80`.
- `COPYRIGHT.txt`: `cb1980c88089573bcacd7221d777c689bb8bbd778799f24c27fca0fe5f774d6d`.
- `AUTHORS.md`: `6ca51d335b9de108ea53c5621e820c187d98c6faf92e14c8413ddb946b5e56cf`.

El [paquete GodotSharp 4.7.2](https://www.nuget.org/packages/GodotSharp/4.7.2)
declara MIT, con copyright de colaboradores de Godot y origen en el commit
`ed1daf0bf001b61586d9930840f2f1394092c079`; no lleva un texto de licencia
separado. Identificar también GodotSharp en el índice de los avisos, con el
texto de Godot de la misma versión como referencia.

Paquete de runtime comprobado mediante su
[descarga oficial](https://api.nuget.org/v3-flatcontainer/microsoft.netcore.app.runtime.win-x64/11.0.0/microsoft.netcore.app.runtime.win-x64.11.0.0.nupkg):
SHA-256 `1acb5da59cd994d3d50c9c52a9701bc8342948a1d8e4165f49bedf267c286b36`.
Para .NET se prefieren los archivos de la distribución exacta; no tomar los
de `main` ni reescribir saltos de línea de los archivos copiados del paquete.
Los dos textos coinciden con el tag `v11.0.0` del runtime al normalizar los
saltos de línea; los hashes de la tabla son del paquete, no del repositorio.
La [guía de Godot 4.7](https://docs.godotengine.org/en/4.7/about/complying_with_licenses.html)
describe incluir archivos acompañantes en distribuciones de escritorio y
recuerda auditar también los recursos.

## Criterios de validación del siguiente corte

1. Vincular fuentes a su versión y registrar sus hashes. Verificar de forma
   separada si la copia de `GodotSharp.dll` y cualquier componente nativo o
   recurso adicional necesita atribución propia; no presumir que el manifiesto
   de dependencias de .NET enumera todo el contenido del PCK o del ZIP.
2. Generar los avisos **junto al ejecutable** en el directorio de distribución,
   no solo en el repositorio. Antes de subir el ZIP, fallar si falta un archivo
   obligatorio, está vacío, no coincide con su fuente o no concuerda con la
   versión de `runtimeconfig.json`. Mantener la licencia del código propio
   como una decisión aparte.
3. Descargar el ZIP resultante, comprobar sus rutas y hashes y abrir el
   ejecutable extraído en Windows. Registrar SHA, run, ID de artefacto,
   digest y resultado. No marcarlo como candidato a publicación hasta revisar
   también la procedencia de recursos y el recorrido de aceptación pendiente.

Este documento no certifica el cumplimiento de todas las licencias. No
modifica workflows, no elige licencia para ORBITAL y no publica un binario.

## Reproducción del candidato

Con Python 3.11 o posterior y acceso a los orígenes oficiales, sobre el ZIP
de CI exacto indicado arriba:

```sh
python3 tools/stage-windows-notices.py original.zip staged.zip windows-notices-manifest.json \
  --expected-original-sha256 ebf1bab7131e09321ee1fc4ccf65b84821457a7e25a9495f278d31d1d808cbbf
```

El script no ejecuta ni sobrescribe el ZIP de entrada. Verifica los hashes de
las fuentes, contrasta los metadatos de .NET y GodotSharp, conserva los bytes de
cada archivo y compara el manifiesto completo después de reabrir el ZIP final.
Cada entrada incluye ruta relativa, tamaño descomprimido y SHA-256. El flujo
de prueba en esta rama conserva **solo** el manifiesto y no sube el ZIP final.

La [ejecución 46970466691](https://github.com/asenbanskaliev/ORBITAL/actions/runs/46970466691)
comprobó **204 archivos originales idénticos** (203.797.033 bytes
descomprimidos) y **6 nuevos avisos** (207.426 bytes). El
[manifiesto permanente](evidence/windows-notices-pr5-manifest.tsv) permite
reconstruir ambos inventarios sin depender de la caducidad del artefacto.
El SHA-256 del ZIP candidato de esa ejecución es
`44ed03d110187a7673cfdea31bc9e171e74847b67366765761bb53f2c18598da`.

Para una futura integración, conservar esta comprobación de archivos y
vincular el empaquetado a la versión efectiva de la plantilla nativa que
descargue CI: los metadatos de GodotSharp no prueban por sí solos la versión
del motor nativo de otro ZIP. Ninguno de estos pasos inspecciona el interior
del PCK, sustituye la auditoría de recursos de juego ni activa una publicación.
El flujo con ese artefacto histórico es una prueba de esta rama, no una
dependencia permanente de la entrega.
