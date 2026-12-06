# Compatibilidad de guardados entre .NET 8 y .NET 11

## Hipótesis

Al cambiar el runtime, el mismo conjunto de archivos del juego se restaura con
el mismo estado y las mismas salidas normalizadas. Esta comprobación no cambia
el formato, no usa partidas personales y no certifica el arranque en Windows
de los lectores de consola.

## Corpus con procedencia comprobada

| Archivo local | Origen | Control |
| --- | --- | --- |
| `save-v6.json` | `individual.json`, [escritor histórico ejecutado](https://github.com/asenbanskaliev/ORBITAL/actions/runs/47566828891), commit del escritor `d8c077c` | Se carga v6 y la salida normalizada se vuelve a leer. |
| `fleet-v6.json` | `flota.json`, mismo escritor y paquete | Se restablecen las dos naves; se compara la huella de cada estado normalizado. |
| `save-v7.json` | `720-es/sesion/perfil-sesion/partida.json`, [sesión nativa en Windows](https://github.com/asenbanskaliev/ORBITAL/actions/runs/47631547434) | Se carga v7 amerizado y se vuelve a leer su salida normalizada. |
| `design-windows.json` | `720-es/sesion/central-diseno.json`, misma sesión | Conserva los tres IDs y el JSON reexportado es estable. |

Se comprobó SHA-256 de los ZIP antes de extraer solo estos datos de prueba.
No se incluyen archivos de partida en el repositorio. El v6 está recién
generado por un escritor histórico real; no procede del historial de un
jugador. El v7 fue generado por el juego mediante una sesión automatizada.
No se acredita una migración de archivos reales de usuarios ni la reapertura
del paquete .NET 11 en Windows por este banco de consola.

## Comandos y resultado

Compilar `Ors.Core.csproj` Release en el piloto #460, una vez normal con
`net8.0` y otra con `-p:OrsDotNetPilot=11`. El comando usa la raíz del
proyecto de núcleo donde viven ambos binarios ya compilados:

```text
dotnet run --project tools/RuntimeCompatibility -p:CoreProjectDir=<raiz-nucleo> -- <entradas> > results-net8.json
dotnet run --project tools/RuntimeCompatibility -p:CoreProjectDir=<raiz-nucleo> -p:OrsDotNetPilot=11 -- <entradas> > results-net11.json
cmp results-net8.json results-net11.json
```

Ejecutar cada comando con el runtime correspondiente disponible. Usar la
salida del programa, sin banners del SDK. En Linux aislado se ejecutaron los
lectores con **8.0.34** y **11.0.0**. La comparación `cmp` salió 0: ambos
produjeron exactamente el mismo informe para los cuatro archivos. El
[control nativo Windows](https://github.com/asenbanskaliev/ORBITAL/actions/runs/47632601141)
es evidencia separada: ambas celdas registraron 1.631 pruebas con 0 fallos y
0 omitidas y ejecutaron el menú del juego con su runtime declarado.

**Decisión:** conservar este resultado como compatibilidad acotada, no como
autorización para migrar por defecto. Quedan fuera rendimiento, archivos
personales históricos, prueba del paquete aislado y editor interactivo.
