archivo: analisis/c00a/herramientas.md
donde: fila 14 de la tabla de herramientas (la de `tools/integrar.ps1`)
antes: | 14 | Integración de unidad | `tools/integrar.ps1` (137 líneas) | commit con rutas explícitas, merge, limpieza | existe | ~5 s |
despues: | 14 | Integración de unidad | `tools/integrar.ps1` (203 líneas) | commit con rutas explícitas, merge, limpieza; cierra con veredicto `INTEGRACION OK` (0) o `INTEGRACION FALLIDA` (1) | existe | ~5 s |
comando: (Get-Content tools/integrar.ps1).Count

archivo: analisis/COLA-UNIDADES.md
donde: fila de `pwsh tools/integrar.ps1` en la tabla de comandos
antes: | `pwsh tools/integrar.ps1 -Ruta <wt> -Rama <rama> -Mensaje <asunto> -Archivos a.cs,b.cs` | Commit con rutas **explícitas**, `merge --no-ff`, borrado de worktree y rama (`integrar.ps1:10-21`). | El commit se armaba con `git add -A`, que arrastra todo lo que haya en el worktree —de ahí que el script prohíba `-A` (`integrar.ps1:20`)—, y un `checkout --theirs` en un conflicto **revirtió dos arreglos** (`integrar.ps1:20`); por eso, ante conflicto, el script para en vez de resolver (`:97-102`). |
despues: | `pwsh tools/integrar.ps1 -Ruta <wt> -Rama <rama> -Mensaje <asunto> -Archivos a.cs,b.cs` | Commit con rutas **explícitas**, `merge --no-ff`, borrado de worktree y rama (`integrar.ps1:10-21`). Distingue tres salidas: `[ok]`, `[aviso]` (no suma) y `[fallo]` (suma); cierra con `INTEGRACION OK` (código 0) o `INTEGRACION FALLIDA` (código 1) (`integrar.ps1:23-28`, `:88-99`). | El commit se armaba con `git add -A`, que arrastra todo lo que haya en el worktree —de ahí que el script prohíba `-A` (`integrar.ps1:15`)—, y un `checkout --theirs` en un conflicto **revirtió dos arreglos** (`integrar.ps1:15`); por eso, ante conflicto, el script para en vez de resolver (`integrar.ps1:180-186`). |
comando: ninguno (no hay cifra)
