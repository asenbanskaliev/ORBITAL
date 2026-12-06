# A. Invariantes por ficha del catálogo

**Hipótesis.** Cada ficha debe ser descubrible como un caso separado y un dato inválido debe provocar un fallo que identifique la ficha y su campo, sin fijar una segunda tabla de balance.

**Aislamiento.** Contra `360097dce289d88679de4680df778fe7e7b8f0a7`, el PR #454 en `e91889f0bfa3f67285f5117ea0d477d85cdeb222` agrega cinco archivos e incluye un ejecutable que genera el balance. Este candidato agrega solo el banco de pruebas y este informe. Las fichas se descubren con `MemberData` por ID serializable; la unicidad, el acceso por ID, la identidad visible, la huella y las magnitudes numéricas se comprueban sin copiar los valores del catálogo. La cuenta exacta de fichas se protege ya en `SaveAllPartsTests`.

## Evidencia local y comparación

| Señal | Antes | Después |
| --- | --- | --- |
| Casos independientes de ficha en esta clase | No existe | 31 más un caso de unicidad/acceso |
| Detección del defecto sembrado | Sin este diagnóstico | 1 fallo previsto de 32, identifica `capsule_small: DryMass=0`; fichero de producto restaurado byte a byte |
| Invariantes y persistencia dirigida (Linux) | Sin la clase nueva | 57 ejecutadas, 0 fallos, 0 omitidas; 106 ms informados por el runner |
| Recompilación local de la solución | Línea base 00 | 0 errores y 0 avisos, 15,56 s informados por MSBuild |
| Catálogo y naves de ejemplo | 31 fichas, 2 naves por 2 estados | CSV idénticos byte a byte a la línea base |
| Carga y reserialización de fixtures | v1–v7 sintéticos; plano ejercitado en Windows | Salida idéntica a la línea base en cada caso |

Los CSV, regenerados con el mismo lector de línea base, dieron SHA-256 `8eafa07e8278e3347ddd982ce6bc5997d3bc17706905939fb5bc2d215f0824c5` (catálogo) y `a2c1487dd9dcf7b5880a498537122205d5490040971cffc46b810183bff2ef30` (ejemplos). Los fixtures v1–v7 son mínimos y sintéticos: v1 usa el alias escalar, v2–v7 usan el mapa de recursos. Informan sobre rutas de lectura y normalización, no sobre todas las características de formatos históricos ni partidas personales. Se comparó además la normalización de un plano del control Windows de recuperación. No cambia el esquema ni se pide migración.

### Reproducción

```sh
dotnet build Ors.slnx -m:1 -t:Rebuild -c Release -p:NuGetAudit=false
dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj -c Release --no-build --filter 'FullyQualifiedName~PartCatalogInvariantTests|FullyQualifiedName~SaveAllPartsTests|FullyQualifiedName~SaveVersionTests|FullyQualifiedName~ResourceSaveTests|FullyQualifiedName~FleetCompatibilityTests'
git diff 360097d -- src/Ors.Core game
```

Para el negativo, solo en una copia descartable, poner a cero la masa seca de la ficha `capsule_small` sin modificar el banco, correr el filtro `FullyQualifiedName~PartCatalogInvariantTests` con compilación y restaurar el archivo original. El negativo no forma parte del candidato.

**Riesgos y decisión.** Ningún archivo de producto, dependencia, ID ni fixture del repositorio cambia. El negativo mide una detección concreta, no una puntuación global de mutación. El tiempo dirigido local no se compara con el tiempo total de otro agente: la puerta de suite completa en Windows y cualquier veredicto temporal del 2 % se leen por separado. Pendiente el segundo pase independiente sobre este candidato exacto; conservar como borrador, sin fusión. No verificado en escenas.

## Segunda pasada: propulsión declarada

La revisión independiente detectó que `IsEngine` se deriva de `Thrust > 0`:
no es un oráculo para exigir empuje mayor que cero. Se probó el mismo defecto
sembrado en motor principal (`engine_kolibri`) y en el propulsor de maniobra
(`rcs_thruster`), antes y después del ajuste. El catálogo no cambia.

| Misma mutación temporal: empuje nominal cero | Resultados dirigidos |
| --- | --- |
| Antes de corregir la prueba | 32/32, falso verde |
| Con categoría declarada Engine o Rcs | 30/32, dos fallos previstos que identifican la ficha y el campo |

Se conservó la comprobación previa del impulso específico para cualquier ficha
reconocida como propulsora. En Engine y Rcs, tanto empuje como impulso específico
se exigen positivos aun si la definición deja de ser reconocida por `IsEngine`.
Los demás registros siguen admitiendo cero. Se verificó el blob original del
catálogo después de restaurarlo. La CI completa del SHA anterior no acredita
esta revisión: se requiere una ejecución nueva y una revisión del cambio.
