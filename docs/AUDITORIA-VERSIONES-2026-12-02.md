# Auditoría de versiones de ORBITAL

Fecha: 2 de diciembre de 2026. Base validada: `8c325f8`. Inventario y
comprobación en [GitHub Actions](https://github.com/asenbanskaliev/ORBITAL/actions/runs/46954074794).
No se actualizaron dependencias.

| Componente | Evidencia actual | Decisión propuesta |
| --- | --- | --- |
| SDK de compilación | La CI instala 8.0.428, pero `dotnet --info` seleccionó 11.0.100. No hay `global.json` en la raíz y `Ors.slnx` requiere SDK 9.0.200 o posterior. | Evaluar fijar un SDK .NET 10 LTS en una PR propia manteniendo inicialmente el destino del juego; comprobar que compila, prueba y exporta. |
| Runtime exportado | Los tres proyectos apuntan a `net8.0`. `Ors.Game.runtimeconfig.json` identifica Microsoft.NETCore.App **8.0.34** y el ZIP incluye CoreCLR. | No usar el binario de CI como versión pública definitiva. Calificar el salto a un runtime soportado por separado. |
| Godot | Motor Mono y SDK 4.7.2; `GodotSharp`, `GodotSharpEditor` y `Godot.SourceGenerators` resuelven a 4.7.2. | Mantener esta versión como control para el fallo del menú. Godot 4.8 anuncia .NET 10, pero su RC no sustituye una versión estable. |
| NuGet y pruebas | Núcleo sin paquetes; pruebas con Microsoft.NET.Test.Sdk 17.11.1, xUnit 2.9.2 y adaptador 2.8.2, más 11 paquetes transitivos. La consulta de avisos de esa restauración no devolvió paquetes afectados. | Conservar el informe de resolución; añadir archivos de bloqueo cuando se acuerde fijar dependencias. Actualizar xUnit y el adaptador por separado, conservando descubrimiento, filtros y TRX. |
| Herramientas de CI | Windows Server 2025, PowerShell 7.6.10. Checkout, setup-dotnet y upload-artifact v4 generan avisos de Node 20; GitHub los ejecuta sobre Node 24. | Actualizar las acciones en un cambio separado, sin confundirlo con una migración del motor. |
| Avisos del ZIP | 191 archivos; la inspección no localizó archivos separados de licencia/avisos. | Verificar y adjuntar avisos de los componentes realmente presentes antes de considerar una publicación. |

La ausencia de hallazgos de NuGet es una fotografía del grafo restaurado y
las fuentes consultadas, no certifica el runtime, el ejecutable ni futuras
resoluciones. .NET 8 y .NET 9 terminaron soporte el 10/11/2026; .NET 10 LTS
tiene soporte hasta el 14/11/2028 según la
[política de Microsoft](https://dotnet.microsoft.com/es-es/platform/support/policy/dotnet-core).
Referencias: [formato SLNX](https://learn.microsoft.com/en-us/dotnet/core/compatibility/sdk/10.0/dotnet-new-sln-slnx-default)
y [Godot 4.8 RC](https://godotengine.org/article/release-candidate-godot-4-8-rc-1/).

Antes de aprobar cambios: repetir la [línea base de Godot](https://github.com/asenbanskaliev/ORBITAL/actions/runs/46951700024),
probar el arranque con ventana, la carga/guardado y el binario extraído en
Windows limpio. Registrar por separado qué cubre GitHub y qué requiere el
equipo que presentó el cierre original.
