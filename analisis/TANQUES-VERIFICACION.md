# Verificación de la correspondencia tanque ↔ masa húmeda

Documento de análisis. Comprueba si la asignación de masa húmeda a los tanques
del catálogo, hecha «por orden de tamaño», es consistente o arbitraria.

## Método

El `el modulo de recurso` del juego declara masa húmeda pero no dimensiones. La única
invariante disponible es que, si la masa es proporcional al volumen, la densidad
implícita debe ser constante. Se mide en toneladas por unidad de rejilla
(`masa / (ancho × alto)`), que es lo que el proyecto llama `Volume`.

## Densidades implícitas

| Pieza | Área (W×H) | Húmeda | Densidad |
| --- | ---: | ---: | ---: |
| `tank_1x2` | 2 | 5,00 | **2,500** |
| `tank_2x4` | 8 | 20,00 | **2,500** |
| `tank_2x8` | 16 | 50,00 | **3,125** |
| `tank_4x8` | 32 | 80,00 | **2,500** |

Tres de cuatro coinciden exactamente en 2,500. El desvío es `tank_2x8`, un
**+25 %**. La fracción seca del 10 % se respeta en los cuatro.

## Veredicto

**No fue una asignación arbitraria**: tres coincidencias exactas sobre el mismo
valor no se explican por azar. El desvío es localizado y se corrigió.

## Corrección aplicada

| Pieza | Húmeda antes | Húmeda ahora | Seca | Combustible |
| --- | ---: | ---: | ---: | ---: |
| `tank_2x8` | 50,00 | **40,00** | 4,00 | 36,00 |

El delta-v no cambia: con fracción seca fija la relación húmeda/seca es 10 en
ambos casos, así que `ln(10)` da igual. Lo que cambia es la masa absoluta y por
lo tanto el TWR.

## Hallazgo lateral

La masa de 50 t de la referencia implica un área de 20, que **no pertenece a la
escalera** que forman las otras tres piezas (2, 8, 32, todas ×4). Es decir: la
pieza de 50 t del juego probablemente no sea un 2×8, y nuestro `tank_2x8` es un
escalón intermedio que agregamos nosotros — justamente el que no tenía masa
propia en el referencia.

## Lo que este análisis no prueba

1. **La densidad del juego**: sólo se comprobó la coherencia interna del
   catálogo con sus propios volúmenes. Que 2,5 sea el valor de la referencia es
   inferencia por coincidencia triple, no lectura.
2. **Que dos de las cuatro masas sean de tanques**: 5 y 20 t pertenecen a
   adaptadores, no a tanques de caja. Que la aritmética cierre es un indicio
   favorable, no una prueba.
3. **Los tres tanques procedurales** de la referencia declaran masa 0 y una densidad
   de 2,5 en su módulo de masa, incompatible con las áreas de rejilla. No
   aportan escala.
