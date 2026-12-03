# C21: evidencias actuales para decidir 739 y 740

[C21-B3 (ítem 733)](C21-B3-EJECUCION.md) reconstruyó un arnés con SDK 8.0.404 y sin Godot. Observó `futuro primer=True / segundo=False` y, al matar al escritor entre documentos, `fondos=3821 mejorasNuevas=True desafiosViejos=True`. Sus seis requisitos eran por archivo. La suite y export actual no sustituyen esas observaciones: exportación con reinicio valida una partida completa y C22 N12 valida no recobrar un premio, no una transacción entre tres documentos.

| Decisión | Qué revalida la sonda Windows del SHA actual | Qué queda por decidir |
|---|---|---|
| **739, respaldo futuro** | Crea un archivo vivo corrupto y deja v99 en `.bak`. Demuestra rechazo del respaldo y busca su SHA-256 tras dos escrituras válidas en todos los archivos de esa ruta. Ajustes usa un futuro sin campos conocidos (no declara que se rechace *todo* v99 de ajustes); Carrera añade caso con lector que valida versión. | Conservar opacos de una versión futura sin reutilizarlos como estado viejo, o aceptar la pérdida al volver a una versión anterior. Recomendación: conservar la copia fuera de la rotación; definir nombre y límite antes de tocar la política. |
| **740, corte multiarchivo** | Dos escritores en procesos separados y perfiles distintos: en el primero se mata realmente al proceso tras confirmar carrera y mejoras y antes de desafíos; el otro termina el lote. Un lector nuevo usa los tres lectores del núcleo y rechaza cualquier lectura de respaldo en este escenario. | Restringir la promesa a archivo individual y documentar el caso, o diseñar una escritura/recuperación de lote. Un manifiesto por sí mismo no hace la transacción atómica: habría que fijar orden, generación publicada y recuperación; para endurecimiento no bastaría un cambio de orden. |

El arnés reproduce la secuencia de APIs que midió C21-B3; **no es un corte eléctrico, un clic F5 ni una afirmación de que F5 escribe carrera/mejoras**. En el juego, F5 guarda partida y después progreso de desafíos; carrera y mejoras tienen otros momentos de escritura. No se infiere que el corte real tenga siempre el mismo efecto.

```pwsh
dotnet run --project tests/C21IntegrityProbe --configuration Release --disable-build-servers
```

Todos los perfiles son temporales, se crean y eliminan por cada ejecución, y no leen archivos reales del jugador. El verde certifica que se ejecutaron las observaciones (la fila del corte puede mostrar mezcla o una generación coherente) y el control normal; **no acepta las condiciones ni exige conservar la pérdida**. No se cierra 739/740, no se cambia código del juego ni se repiten las rondas y la suite de C21-B3.
