# Auditoría cruzada de A y B

6 de diciembre de 2026. Evidencia comparada, no autorización de fusión.

| Corte | Commit | Pruebas Windows | Fallos / omitidas |
|---|---|---:|---:|
| Línea base | `360097dce289d88679de4680df778fe7e7b8f0a7` | [1631](https://github.com/asenbanskaliev/ORBITAL/actions/runs/47629464138) | 0 / 0 |
| A · [Invariantes](https://github.com/asenbanskaliev/ORBITAL/pull/471) | `185f417563b5862d82fa4fd8c6f721a2d003779a` | [1663](https://github.com/asenbanskaliev/ORBITAL/actions/runs/47636758766) | 0 / 0 |
| B · [Propiedades](https://github.com/asenbanskaliev/ORBITAL/pull/470) | `733610bc8c68f60554f7581571f97a16446a0407` | [1633](https://github.com/asenbanskaliev/ORBITAL/actions/runs/47635921649) | 0 / 0 |

## Catálogo, ejemplos y guardado

Se regeneró la línea base con `dotnet run --project tools/DesignBaseline/DesignBaseline.csproj -c Release -- <salida>`, usando una copia del mismo generador con cada árbol exacto. `cmp` dio código 0 para las dos comparaciones por CSV. Los árboles de `src/Ors.Core` y `game` también son idénticos en los tres commits.

- Catálogo, 31 fichas: `8eafa07e8278e3347ddd982ce6bc5997d3bc17706905939fb5bc2d215f0824c5`.
- Naves de ejemplo, dos diseños en dos estados: `a2c1487dd9dcf7b5880a498537122205d5490040971cffc46b810183bff2ef30`.
- Revisión cruzada del TRX, verificado por SHA-256 del artefacto: 72 casos dirigidos pasan en los dos cortes. Los casos cubren variantes de guardado v1–v7, planos v1, recuperación de respaldo y persistencia de piezas, etapas y masa. Pasan también los diez cortes del proceso por candidato ([A](https://github.com/asenbanskaliev/ORBITAL/actions/runs/47636758690), [B](https://github.com/asenbanskaliev/ORBITAL/actions/runs/47635921590)). Los archivos los generan las pruebas; no se usó un corpus de jugadores.
- El informe automático de mutación sigue reconociendo 557 pruebas con evidencia histórica. Su porcentaje baja por el aumento del denominador; no mide una caída ni una mejora de la tasa de mutantes detectados. Los controles negativos ejecutados de cada corte aportan evidencia específica, no una puntuación global.

## Rendimiento

El [primer ensayo](https://github.com/asenbanskaliev/ORBITAL/actions/runs/47636676614), con un SHA anterior de A, no acreditó el límite del 2 %. La mediana emparejada de pared fue +28,737 % para A y +2,150 % para B. En los TRX verificados, las pruebas nuevas de A sumaron entre 0,839 y 1,173 ms; las de B, entre 248,888 y 385,578 ms. Mientras tanto, una prueba existente de guardado concurrente osciló entre 32,598 y 59,833 s. No se descuenta esa prueba del tiempo de la suite ni se atribuye toda la diferencia a una regresión del juego.

[Repetición con los commits definitivos y las seis permutaciones de orden](https://github.com/asenbanskaliev/ORBITAL/actions/runs/47638766105). La conclusión de GitHub Actions acredita la ejecución; los valores del CSV determinan si se demostró el umbral. Hasta evaluar esa evidencia, no fusionar A ni B ni comenzar D/E. Esta auditoría no certifica una sesión visual ni el recorrido del jugador.
