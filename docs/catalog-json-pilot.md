# Piloto de cinco fichas en JSON

El banco exporta **en memoria**, valida y vuelve a cargar un tanque, un motor,
un propulsor sólido, un paracaídas y una estructura. Compara los cinco records
completos, sus IDs y orden y la reexportación. El catálogo compilado, el arranque
y los guardados no cambian. No se publica una segunda copia de cifras heredadas.

El [esquema de exportación](schemas/catalog-five-pilot.schema.json) es
deliberadamente más estricto que la entrada de `PartLibraryLoader`: exige los
campos completos y exactos del exportador y rechaza omisiones, propiedades
desconocidas, repetidas o escritas con otra capitalización. El loader sigue siendo
responsable de los IDs duplicados y de las reglas que conectan varios campos.
Las bibliotecas antiguas pueden seguir omitiendo valores. El pequeño
comprobador de pruebas implementa solo los términos del esquema piloto; una
eventual validación genérica puede usar JsonSchema.Net si se adopta el formato.
No se añade ninguna dependencia ni se declara un formato para mods.

Siguiente puerta, no cubierta: decidir por separado las capacidades explícitas,
la geometría de encaje y su compatibilidad con bibliotecas y planos antiguos.
No incorporar datos al arranque hasta probar fuentes, fallback y compatibilidad.

`dotnet test tests/Ors.Core.Tests --filter FullyQualifiedName~CatalogJsonFivePilotTests`
