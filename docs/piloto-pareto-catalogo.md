# Piloto Pareto del catálogo y búsqueda de balance

Dos experimentos deliberadamente separados, sin cambios a las piezas,
al vuelo ni a los guardados. No son un diseño de nave ni un modelo físico.

## Catálogo de producción: caracterizar, no ajustar

El lector acepta el CSV de la herramienta del #454. Recorre todas las fichas;
solo aplica dominancia entre depósitos de la misma huella **orientada**. Para
esa comparación, menos créditos, más capacidad nominal del juego y menos masa
seca son preferibles; se exige igualdad o mejora en las tres métricas y
mejora estricta en alguna. Un empate no se elimina. No se comparan motores,
estructuras y consumibles entre sí: necesitarían roles, objetivos y
restricciones comparables. Los CSV extraídos del catálogo son locales y no
se añaden a este cambio.

No se deduce el balance de una nave, su trayectoria ni su rendimiento al
tomar el valor ideal de una ficha. Tampoco se traduce un diferencial de
densidad entre tamaños a dominancia automática: un depósito puede aportar
más a cambio de ocupar otro espacio.

En el CSV verificado del piloto hay 31 fichas. Ninguna de las cuatro
variantes de depósito tiene otro tanque de idéntica huella orientada, por
lo que no hay un juicio de dominancia para esa familia bajo esta regla.

## Banco de búsqueda con cartas inventadas

Cuatro ranuras de cinco cartas cada una: 625 combinaciones, 229 factibles
con 13 créditos. Se maximiza puntuación ficticia y se minimizan créditos y
penalización de complejidad. Enumerar da 35 **firmas** (triples de métricas)
en el frente exacto; se retienen combinaciones empatadas en el CSV.

| Semilla | Firmas exactas, aleatoria | Firmas exactas, genética | Brecha de puntos, aleatoria / genética |
| --- | ---: | ---: | ---: |
| 7 | 6/35 | 13/35 | 1 / 0 |
| 23 | 8/35 | 18/35 | 1 / 1 |
| 101 | 4/35 | 14/35 | 2 / 0 |

Ambas búsquedas comprueban exactamente 96 combinaciones diferentes por
semilla. El algoritmo genético del piloto emplea torneo, cruce, mutación y
reinicio de diversidad. Selecciona de forma lexicográfica primero por
factibilidad y puntuación, sin pretender representar un algoritmo
multiobjetivo general. El muestreo puede presentar como no dominadas
firmas que el oráculo domina. El informe mide cobertura respecto al
oráculo para no confundir ambos casos.

Para este banco el resultado exacto es barato y la genética solo sirve
como comparación. No se instala GeneticSharp: habría que medirlo frente
a este control con una cuota idéntica y un caso más amplio, idealmente
con recuperación de varias regiones del frente. Tres semillas de cartas
no prueban ninguna estrategia dominante de ORBITAL.

## Reproducción (.NET para exportar; Python 3.10+ para analizar)

Desde el repositorio:

```sh
python -m unittest discover -s tools/balance_jugable -v
python tools/balance_jugable/explorar.py --salida ./resultado-cartas
```

Para añadir el catálogo, en una copia que incluya la herramienta de #454:

```sh
dotnet run --project tools/Ors.Catalog.Balance -c Release -- balance-catalogo.csv
python tools/balance_jugable/explorar.py --catalogo balance-catalogo.csv --salida ./resultado-balance
```

El directorio elegido recibe el frente exacto en CSV, el benchmark en JSON y,
si se dio el catálogo de entrada, la matriz de comparabilidad.
