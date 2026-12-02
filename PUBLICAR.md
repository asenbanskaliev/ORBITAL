# Publicación de ORBITAL

El [repositorio](https://github.com/asenbanskaliev/ORBITAL) ya es público y su
rama principal es `main`. El [traspaso inicial](TRASPASO-GITHUB.md) explica
qué se publicó, qué se dejó fuera y por qué.

## Antes de publicar una versión

1. Desde una copia limpia, ejecuta `pwsh -File tools/verify.ps1` con la versión
   de Godot documentada. Comprueba los jobs de Núcleo, escenas y exportación
   para el mismo commit en [GitHub Actions](https://github.com/asenbanskaliev/ORBITAL/actions).
   Un resultado con escenas omitidas no equivale a una verificación completa.
2. Prueba el artefacto exportado en Windows y registra el commit, la ejecución
   y las comprobaciones realizadas. Una exportación verde no certifica por sí
   sola el arranque en un equipo limpio.
3. Revisa lo que se distribuirá: archivos generados, datos privados,
   procedencia de recursos y avisos de terceros. Conserva los avisos que
   correspondan; consulta `game/THIRD-PARTY-NOTICES.txt`. La elección de una
   licencia para los materiales propios corresponde al mantenedor.
4. Abre una PR con los cambios y la evidencia. No publiques una versión ni
   fusiones en `main` sin la aprobación del mantenedor.

Para compilar y ejecutar pruebas, empieza por el [README](README.md).
Para consultar decisiones y deuda abiertas, usa [TODO.md](TODO.md).
