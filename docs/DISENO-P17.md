# Diseño de P17 — Recursos tipados y transferencia

Documento de diseño, previo a la implementación.

## Decisión: tabla tipada por pieza

Se evaluaron dos alternativas.

**A. Un enum de recurso indexa en cada pieza un arreglo denso de cantidades; la
capacidad por tipo vive en la definición inmutable.** `Fuel` sobrevive como alias
que reenvía a la tabla, así que ninguna llamada existente se edita.

**B. Mantener `Fuel` y agregar un segundo escalar paralelo.**

Se elige **A**. B no ahorra el enum —la transferencia necesita una identidad de
recurso para la regla «sólo mismo recurso»— y en cambio duplica seis caminos por
recurso: masa por pieza, masa total, chequeo de etapa, flujo másico, drenaje y
persistencia. El arreglo denso mantiene el costo O(piezas) con índice constante,
mientras que un diccionario obligaría a hashear en cada paso, y el recálculo de
masa corre en cada drenaje.

En P17 sólo se puebla `Fuel`. No se agrega un segundo tipo porque todavía no tiene
consumidor, y la energía eléctrica ya tiene su camino propio y probado.

## Dónde viven los datos

| Nivel | Cambio |
| --- | --- |
| `PartDefinition` | capacidad por recurso; `FuelCapacity` queda como derivada |
| `PartInstance` | arreglo de cantidades; `Fuel` reenvía; `Clone` copia el arreglo |
| `PartFile` (diseños) | mapa de capacidades; `FuelCapacity` como alias heredado |
| `PartSave` (partidas) | mapa de cantidades; `Fuel` como alias de lectura; versión 2 |
| Migración | se aceptan v1 y v2; v1 se lee por el alias |

Nota de deuda: `PartSave` no guarda la carga de la batería, así que una batería
vuelve llena al cargar. El mapa nuevo es su lugar natural.

## Consumo

Un único primitivo con recurso, cantidad y etapa explícitos. Motores y RCS pasan
por él.

Tres cosas están mal hoy:

1. **El RCS no filtra por etapa**: drena de cualquier tanque unido mientras el
   comentario promete «tanques de la etapa activa».
2. **El RCS se comporta como motor principal**: `IsEngine` es «empuje > 0», y el
   propulsor declara empuje e ISP, así que suma empuje, flujo y Δv, y se enciende
   con el lanzamiento.
3. **Doble recálculo de masa por paso**: lo hacen el drenaje de tanques y el
   consumo de combustible.

## Transferencia

Primitiva tanque→tanque y un envoltorio entre naves.

Reglas, en orden: sólo naves que cumplan las condiciones de atraque; sólo el mismo
recurso; tope de capacidad del destino; cálculo primero y mutación después, para
que no haya drenaje infinito en un paso. No se llama desde el bucle de simulación:
es comando del jugador.

**Observación importante:** el atraque hoy *fusiona* las naves y saca la absorbida
de la flota. La transferencia «entre naves» existe sólo mientras son dos naves
distintas; después es el caso tanque→tanque. La API correcta es la primitiva con
envoltorio, no una segunda lógica.

## Compatibilidad

| Elemento | Destino |
| --- | --- |
| `Fuel`, `FuelCapacity` | Se conservan como alias |
| `ConsumeFuel`, `DrainTanks`, `MassFlow` | Se conservan; delegan en el primitivo |
| `VesselMerge` | Se adapta: copia todos los recursos, no sólo combustible |
| `PartSave`, `PartFile` | Se adaptan: mapa nuevo, versión 2, alias de lectura |
| Consumo del RCS | Se corrige a propósito: filtra por etapa |
| RCS como motor | Se corrige a propósito: deja de contar como motor |
|

## Plan de pruebas

| # | Caso | Criterio |
| --- | --- | --- |
| 1 | El combustible se lee como recurso | Las suites actuales siguen verdes sin editarlas |
| 2 | Un tanque arranca lleno según su capacidad | Coincide con el catálogo; una pieza sin tanque da 0 |
| 3 | Transferir no supera la capacidad del destino | El sobrante queda en origen |
| 4 | Transferir conserva la masa total | Sólo cambia la distribución |
| 5 | Transferir sin atraque se rechaza | Movimiento 0 y motivo |
| 6 | Transferir atracadas mueve el combustible | Suma conservada |
| 7 | Transferir a un tanque sin capacidad se rechaza | Movimiento 0 |
| 8 | El RCS drena sólo la etapa activa | Con combustible sólo en otra etapa, no gira |
| 9 | Guardar y cargar conserva cada recurso | v2 conserva cantidades; v1 carga por alias |
| 10 | Un recurso desconocido se rechaza | Mensaje claro |

Incrementos: 1-2 (modelo, sin cambio de conducta) → 3-4 (tanque a tanque) → 5-7
(entre naves) → 8 (corrección del RCS, en rojo primero porque hoy falla) → 9-10
(formatos). Cada incremento deja la suite verde.

## Riesgos

1. **Migración de formatos.** Subir la versión con comparación exacta invalida toda
   partida y todo diseño existente. Mitigación: aceptar 1 y 2, migrar el alias en
   lectura y escribir el caso 9 antes del salto de versión.
2. **Ambigüedad atraque-fusión.** Una API sólo para naves separadas queda sin uso
   tras la fusión; una sólo intra-nave no cumple el criterio. Mitigación: primitiva
   tanque→tanque como base, envoltorio que valida el atraque.
3. **Costo en el bucle.** La masa se recalcula dos veces por paso y se lee en cada
   fuerza. Mitigación: arreglo denso, un solo recálculo al final del drenaje, y
   medir antes y después con el método de P13.
