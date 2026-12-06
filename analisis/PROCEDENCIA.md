# Procedencia de recursos

Este documento declara de donde sale cada tipo de material que se distribuye
con el proyecto. Es la referencia para decidir si un recurso puede versionarse.

## 1. Regla general

La procedencia debe verificarse por archivo y, en el catálogo, por campo. Una
referencia consultada, un recurso incorporado y un dato de origen pendiente
son tres casos distintos. No incorporar material nuevo sin registrar su origen,
transformaciones y condiciones de uso cuando correspondan.

Los análisis y archivos privados de contraste no se distribuyen. No confundir
esa regla con una afirmación de que todos los recursos públicos ya estén
auditados: las texturas planetarias incorporadas tienen sus propias fichas de
[fuentes y créditos](../game/Assets/PlanetMaps/SOURCES.md).

## 2. Material propio

| Ruta | Que contiene |
| --- | --- |
| `src/Ors.Core/` | Nucleo de simulacion: mecanica orbital, fisica de vuelo, piezas, persistencia, carrera, desafio y reglas de arquitectura. Biblioteca.NET 8 pura, sin dependencias de motor. |
| `game/` | Capa de presentacion en Godot: escenas, HUD, editor de naves, hub de carrera, sandbox, internacionalizacion y avisos de terceros. |
| `tests/Ors.Core.Tests/` | Suite de pruebas del nucleo en xUnit. |
| `tools/` | Herramientas de trabajo del proyecto: verificacion, cobertura por mutacion, copias aisladas y cierre de ciclos. |
| `docs/`, `analisis/` | Documentacion tecnica, protocolos, mediciones y evidencias de ingenieria. |
| `.github/workflows/` | Definiciones de integracion continua. |

## 3. Dependencias de terceros

Los componentes de desarrollo y los que viajan con el ejecutable deben
revisarse por separado. [Los avisos de la distribución](../game/THIRD-PARTY-NOTICES.txt)
identifican Godot y .NET; el propio documento indica pendiente el listado
completo de avisos de terceros del runtime .NET. Verificarlo en el paquete
exportado, no deducirlo de la presencia de este documento.

| Componente | Version | Licencia |
| --- | --- | --- |
|.NET Runtime y SDK | 8.0 | MIT |
| Godot Engine (build mono) | 4.7.2-stable | MIT |
| xUnit | 2.9.2 | Apache-2.0 |
| Microsoft.NET.Test.Sdk | 17.11.1 | MIT |
| xunit.runner.visualstudio | 2.8.2 | MIT |

`NuGet.config` no contiene credenciales: solo fuentes publicas.

## 4. Calibración numérica del modelo

Una fórmula, un valor de balance y el origen de una tabla son cuestiones
distintas. La estabilidad de una cifra cubierta por un test no acredita su
procedencia. En este corte se observan dos clases de anotaciones en
[`PartCatalog.cs`](../src/Ors.Core/Parts/PartCatalog.cs):

| Conjunto | Qué indican los comentarios actuales | Decisión |
| --- | --- | --- |
| Masas y capacidades de depósitos; valores nominales de propulsión y ciertas tolerancias | Se atribuyen a datos de una obra de referencia. El depósito 2×8 está identificado como excepción a la densidad de la familia. | Legado pendiente de contrastar campo por campo. No declarar calibración propia sin un rastro que lo sustente. |
| Capacidad eléctrica, áreas de paracaídas y ángulos de cardán, entre otros | Se describen como calibraciones del proyecto. | Declaración histórica, no certificación: registrar objetivo jugable, método, prueba y revisión que la sustenta. |
| Efemérides y recursos de cartografía | Tienen fuentes propias por conjunto de datos, no son una prueba del origen del catálogo. | Conservar vínculos y créditos específicos. |

### Cómo reemplazar el legado sin romper partidas

1. Congelar la línea base actual por ID y separar valores declarados, valores
   derivados y el resultado medido dentro de ORBITAL.
2. Elaborar una propuesta de balance propio a partir de objetivos jugables:
   tamaño en rejilla, coste, progresión, función y diferenciación. Una regla
   uniforme para una familia es un candidato, no una obligación.
3. Guardar revisión, justificación, referencia permitida si aplica y prueba
   antes/después por campo. No borrar comentarios de procedencia hasta
   documentar la sustitución; el historial no se reescribe.
4. Si cambia un valor, ensayar la compatibilidad con los planos y partidas
   anteriores y equilibrar carrera por separado. Mantener IDs estables y no
   reinterpretar un archivo antiguo en silencio. La conversión a JSON y sus
   campos de capacidad no entran en este cambio documental.

## 5. Recursos sin procedencia verificable

Regla operativa para nuevas incorporaciones: si el origen no está verificado
o no se han comprobado las condiciones de distribución aplicables, el recurso
no se incorpora. Para los recursos existentes sin ficha, registrar la duda y
resolverla antes de una nueva distribución. Esta auditoría no asigna una
licencia al proyecto.

Los informes de contraste y los volcados de analisis que no forman parte del
producto se conservan **solo en el archivo local del proyecto**: no se suben al
repositorio remoto.

## 6. Historial

El historial remoto es nuevo: se construyo sobre el contenido revisado de este
proyecto, con un commit por desarrollo validado. El historial original, con su
traza completa, permanece en el archivo local y no se publica.
