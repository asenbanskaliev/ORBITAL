# 10 · Piloto de migración a .NET 11

## Hipótesis

Windows x64 puede compilar y ejecutar ORBITAL con .NET 11 estable,
Godot 4.7.2 Mono y las mismas pruebas de núcleo, sin cambiar datos ni
formatos. El piloto no cambia el valor por defecto de los tres proyectos.

Microsoft enumera [.NET 11.0.0 como la estable más reciente](https://dotnet.microsoft.com/es-es/download/dotnet)
y [.NET 8 fuera de soporte](https://dotnet.microsoft.com/es-es/platform/support/policy).
SDK del piloto: 11.0.100; SDK de control: 8.0.428, con SDK 9.0.321
para interpretar el archivo de solución `Ors.slnx` en la celda de control.
[Godot 4.7.2](https://godotengine.org/download/archive/4.7.2-stable/) no se
actualiza en este corte. La exportación
[C# de Godot 4.7](https://docs.godotengine.org/en/4.7/tutorials/scripting/c_sharp/index.html)
para móviles tiene requisitos distintos: no se acredita Android/iOS aquí.

## Reproducción y resultado

| Control | Candidato | Criterio |
| --- | --- | --- |
| `net8.0`, CoreCLR 8 | `OrsDotNetPilot=11`, `net11.0`, CoreCLR 11 | Verificar runtimeconfig, DLL nativa y marcador administrado del ejecutable. |
| Main `360097d`: 1631 casos Windows, sin fallos ni omitidas | Candidato, pendiente de ejecutar | Exigir 1631 o más, sin fallos ni omitidas, y conservar TRX de cada celda. |
| Godot 4.7.2 Mono | El mismo Godot y la plantilla Windows x64 | Menú nativo en ventana y entorno aislado en ambos casos. |
| Sin roll-forward explícito | LatestMajor durante importación/exportación con el editor | No usarlo para tapar un problema de inicio del ejecutable exportado. |

El workflow invoca `dotnet build Ors.slnx -c Release`, `dotnet test Ors.slnx -c Release --no-build`
y `godot --headless --path game --editor --import` y luego
`--export-release "Windows Desktop"`. Finalmente inicia el binario
exportado con `-- --menu-test`. El roll-forward se limita al proceso
de importación/exportación del candidato; no es una política del juego.

## Riesgos y decisión

No fusionar por este pase: falta revisar el entorno de desarrollo
interactivo, ejecutar reapertura cruzada con perfiles antiguos reales,
medir rendimiento en el mismo agente y revisar avisos de distribución del
runtime. No se publica el ejecutable. Los resultados del antiguo
[#4](https://github.com/asenbanskaliev/ORBITAL/pull/4) se consideran
antecedentes, no validación para esta base.

## Primera evidencia y ajuste del control

[Windows, ejecución original](https://github.com/asenbanskaliev/ORBITAL/actions/runs/47632114998)
del candidato `4e6254ac1ad0f8c4f51266ead0998affcab57ecf`:

| Evidencia | Control .NET 8 (SDK 9) | Candidato .NET 11 (SDK 11) |
| --- | --- | --- |
| Suite de núcleo | 1.630/1.631, 0 omitidas | 1.631/1.631, 0 omitidas |
| Fallo | `EscaleraDeRieles_NoReservaMemoriaPorConsulta`: 4.488 bytes observados, esperado 0 | Ninguno |
| Export en ventana | No se ejecutó tras el fallo del control | CoreCLR 11.0.0, `net11.0`, `RUNTIMEPILOT` y `MENUTEST OK` |
| Lanzamientos del mismo programa de referencia | Catálogo 31 filas y 2 naves × 2 estados (control local) | Los dos CSV coinciden byte a byte con .NET 8 (candidato local) |

La única prueba roja del control no se quita ni se modifica. Para la
siguiente ejecución, se reproduce la compilación y prueba del proyecto del
núcleo con SDK 8.0.428, como en la CI habitual. SDK 9 queda únicamente
para `.slnx` y el comando de exportación del control. No se afirma la
causa de la asignación medida.

En Linux se comprobaron también la importación headless y `--menu-test`
con Godot Mono 4.7.2 y .NET 11.0.0, y 21 casos focales del catálogo/JSON.
El menú requirió un `XDG_RUNTIME_DIR` temporal escribible en el sandbox
para sus mutex; ese ajuste no cambia el juego. Dos planos sintéticos se
escribieron y reabrieron en ambos sentidos (8 → 11 y 11 → 8), con JSON
idéntico al reexportar; no son partidas históricas ni perfiles de usuario.
