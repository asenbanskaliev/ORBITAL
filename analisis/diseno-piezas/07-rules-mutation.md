# Piloto de mutación de la adaptación visual

**Hipótesis.** Las pruebas focales distinguen al menos una variación del criterio de adaptación de anchura que usa el editor. No se evalúa rendimiento, propulsión, persistencia ni puntuación global. No se tocan las reglas del producto, ni se incorporan dependencias en tiempo de ejecución.

**Alcance.** Solo `src/Ors.Core/Parts/AdaptationRules.cs`, con `AdaptationTests` y `DesignGeometryPreviewTests` como observadores. Se parte de `360097d` y se vuelve a ejecutar el control sin mutaciones en el mismo agente Windows. El piloto manual del ítem 4 de TODO.md sirve de antecedente; no se presupone que todo mutante automático deba morir.

**Reproducción.** Ejecutar el flujo `.github/workflows/qa-adaptation-rules-mutation.yml`; ahí están los comandos exactos y la configuración aislada de Stryker.NET 4.12.0. El primer paso usa:

```powershell
dotnet test Ors.Core.Tests.csproj --filter 'FullyQualifiedName~AdaptationTests|FullyQualifiedName~DesignGeometryPreviewTests' --results-directory evidence --logger 'trx;LogFileName=adaptation-control.trx'
```

El control no omite casos. El informe JSON de Stryker se conserva junto al TRX y un resumen con SHA-1 del commit y categorías observadas. No se impone umbral de puntuación. Un sobreviviente no implica por sí mismo un defecto: puede ser equivalente, superar el alcance del selector de pruebas o señalar una aserción ausente.

| Evidencia | Resultado inicial |
|---|---|
| Control focal sin mutaciones | Pendiente de la ejecución nativa; no se asigna un recuento anticipado. |
| Categorías de mutantes | Pendientes; distinguir detectados, supervivientes, sin cobertura, agotados, no compilables e ignorados cuando aparezcan. |
| Cambios en reglas, guardados y catálogo | Ninguno en este borrador. |

**Riesgos y decisión.** No comparar la cifra focal con la del piloto de guardado #449 ni extrapolar al proyecto. Ordenar los supervivientes por contrato y revisar si son equivalentes antes de proponer pruebas nuevas. No verificado en escenas Godot; solo auditoría del núcleo. No fusionar por tener verde el lanzador.
