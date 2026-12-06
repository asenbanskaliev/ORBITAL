# Dictamen de rendimiento de A y B

6 de diciembre de 2026. **No fusionar los candidatos de esta ronda.** Las pruebas nuevas detectan defectos que antes pasaban, pero estos commits no acreditan el margen de rendimiento exigido. Se conservan las ramas y los informes. No se toca `main`.

## Hipótesis y protocolo

Comparar línea base `360097d`, A `185f417` y B `733610b` en la misma máquina virtual Windows. [Workflow bajo el commit de medición](https://github.com/asenbanskaliev/ORBITAL/blob/918196dbb7d0ca593e8034e32690b589ef43b34b/.github/workflows/audit-paired-parts-windows.yml) y [ejecución 47638766105](https://github.com/asenbanskaliev/ORBITAL/actions/runs/47638766105). Una ronda de calentamiento excluida y las seis permutaciones de A/B/base una vez cada una. Se compila antes de medir. Para reproducir, ejecutar el workflow a partir del commit enlazado, con las tres revisiones fijadas, o repetir sus pasos en un Windows dedicado.

```powershell
dotnet build Ors.slnx -c Release --nologo
dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj -c Release --no-build --no-restore --nologo --logger trx
```

Artefacto 15983379919, ZIP verificado contra el SHA-256 devuelto por GitHub: `c464b968a91c63bc5e53038c0dbc87812580a6b93f562a4bfae6001b970e875b`. Los 21 TRX confirman el total esperado, cero fallos y cero omitidas. Motor de pruebas net8.0. El margen se juzga con el tiempo total de pared; los TRX sirven para diagnosticar, no para descontar pruebas del tiempo total.

| Variante | Casos en cada corrida | Mediana de la diferencia emparejada | Peor par |
|---|---:|---:|---:|
| Base | 1.631 | referencia | referencia |
| A | 1.663 | +10,848 % | +40,412 % |
| B | 1.633 | +14,653 % | +127,551 % |

| Bloque sin calentamiento | Base (s) | A (s) | B (s) |
|---:|---:|---:|---:|
| 1 | 44,397 | 62,338 | 48,680 |
| 2 | 52,876 | 55,172 | 120,320 |
| 3 | 47,777 | 49,617 | 61,847 |
| 4 | 66,829 | 60,551 | 54,968 |
| 5 | 55,986 | 73,042 | 46,844 |
| 6 | 49,956 | 58,625 | 59,776 |

## Hallazgo y límites

Las nuevas pruebas suman 1,037–1,503 ms por corrida A y 275,572–421,414 ms por corrida B según los TRX. La prueba existente `R3_VeinteRondasDeDosEscritoresEnLaMismaRuta_ConservanLosDosGuardados` varió de 36,455 a 61,940 s solo en la base; en el peor bloque de B duró 108,735 s. Los controles incluyen todos los casos y las ramas no alteran producción, pero esto no distingue con precisión una diferencia de ≤ 2 % en la suite. No es evidencia de que el juego vaya un 10–15 % más lento. No se excluyeron rondas, no se cambió la prueba existente y no se reclasifica el riesgo a posteriori.

La [auditoría cruzada](04-auditoria-cruzada-ab.md) documenta catálogo y naves de ejemplo idénticos, guardado compatible en muestras generadas y los controles negativos. Esta prueba de tiempos no verifica escenas interactivas ni condiciones de publicación. Para reabrir el corte: fijar de antemano el estimador y la tolerancia de repetibilidad, medir primero base contra sí misma en un Windows dedicado, y repetir A/B conservando la suite completa cuando ese control permita resolver un 2 %. D/E siguen pendientes de A y B.
