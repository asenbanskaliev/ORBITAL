# Registro de commits

Identificador de cada commit de trabajo, para que la tanda sea trazable sin
depender del historial de una rama concreta. Se actualiza en el commit
siguiente al que registra.

## Tanda de consolidacion del 02/12/2026 (tras la incidencia de copia accidental)

| # | Commit | Tarea | Archivos | Verificacion |
|---|---|---|---|---|
| 1 | `b212283` | C20 | `game/Scripts/SelfTest.Fps.cs`, `game/Scripts/SelfTest.Save.cs`, `game/Scripts/SelfTest.cs`, `analisis/c20/C20-PROTOCOLO.md`, `analisis/c20/C20-B-MEDICION.md` | 5/5 corridas validas en vuelo, lanzamiento, mapa, warp y flota; `dotnet test` 1289/1289; menu 3/5 con un `0xC0000005` sin resolver |
| 2 | `2ab244d` | C21 | `game/Scripts/SelfTest.C21.cs`, `game/Scripts/SelfTest.cs` | build sin errores, canario `user://` y rechazos verificados; campanas de 120, 600 y 1800 s pendientes |
| 3 | `d64df28` | C24 | `analisis/c24/C24-A-HASHES-PRIMERO.sha256`, `analisis/c24/C24-A-HASHES-SEGUNDO.sha256`, `analisis/c24/C24-A-INVENTARIO.md` | 191 entradas por pasada, 0 desajustes, 0 extras, bytes identicos |
| 4 | `d563423` | C24 (licencias) | `game/THIRD-PARTY-NOTICES.txt` | licencia MIT del runtime.NET 8.0.28 verificada contra el paquete local; avisos del runtime y de Godot pendientes |
| 5 | `f73217e` | Proceso | `analisis/COLA-UNIDADES.md`, `tools/copia-aislada.ps1` | `copia-aislada.ps1` ejecutado: destino fuera del repo, `RUTA.txt` escrito, nombre invalido con codigo 1 |
| 6 | `565c087` | Decisiones | `analisis/DECISIONES-APROBADAS-02DIC.md` | decision registrada; `nvidia/minimaxai/minimax-m3.1-flash` verificado `active` |
| 7 | `10aa683` | Tareas | `TODO.md` | estados de 733, 736, 742 y 743 contrastados con su evidencia |
| 8 | este commit | Registro | `analisis/REGISTRO-COMMITS.md` | el identificador de este commit se obtiene con `git log -1` |

El identificador del commit 8 no puede figurar en el archivo que el crea: queda
en el informe de traspaso y en el historial limpio de GitHub.

## Commits del historial limpio de GitHub

El repositorio remoto `ORBITAL` recibe un historial nuevo, construido sobre el
contenido revisado de este repositorio y con los mismos criterios de unidad.
Sus identificadores se registran en `TRASPASO-GITHUB.md`.
