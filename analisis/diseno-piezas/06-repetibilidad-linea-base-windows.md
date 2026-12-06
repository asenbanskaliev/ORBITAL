# Repetibilidad de la línea base en Windows

**Conclusión:** no usar este entorno de CI para arbitrar una diferencia del 2 % en el tiempo total de la suite. No se modificó ni se reabrió A o B.

[Control A/A (47641653213)](https://github.com/asenbanskaliev/ORBITAL/actions/runs/47641653213): ambos lados son la línea base `360097dce289d88679de4680df778fe7e7b8f0a7`, mismo binario y comando en el mismo agente Windows. Alternó el orden de las etiquetas y excluyó un bloque de calentamiento. Las 14 corridas ejecutaron 1.631 pruebas con cero fallos y cero omitidas. El artefacto 15985080421 contiene los TRX y CSV originales; SHA-256 publicado por GitHub: `160fdd1dcee0be297e346a7a8fbe2611a330b3466c47db283491d0dd6f740ab3`.

| Par | X, tiempo total (s) | Y, tiempo total (s) | Diferencia simétrica absoluta |
|---:|---:|---:|---:|
| 1 | 34,108 | 33,209 | 2,67 % |
| 2 | 44,684 | 32,757 | 30,80 % |
| 3 | 32,033 | 33,303 | 3,89 % |
| 4 | 77,099 | 36,448 | 71,60 % |
| 5 | 39,153 | 31,435 | 21,87 % |
| 6 | 30,183 | 29,220 | 3,24 % |

**Seis de seis pares excedieron el 2 % sin ningún cambio de código.** La diferencia es `200 × |X−Y| / (X+Y)`. Esto distingue un problema de repetibilidad del banco, no demuestra que los candidatos estén dentro del umbral. Los [resultados A/B](05-dictamen-rendimiento-ab.md) quedan registrados, sin fusión.

**Para reproducir:** usar el [workflow de control](https://github.com/asenbanskaliev/ORBITAL/blob/8138c6e823fa85688c1811d1f113c46b50d1d7cd/.github/workflows/audit-baseline-repeatability.yml). Antes de reabrir A/B, repetirlo en un Windows dedicado con una configuración fijada y comprobar que el control resuelve el margen; entonces repetir los candidatos con la suite completa en ese mismo entorno. No excluir pruebas ni interpretar la duración xUnit sumada como tiempo total.
