# Segundo pase del piloto de esquema del catálogo

**Hipótesis.** El esquema de exportación piloto de [#457](https://github.com/asenbanskaliev/ORBITAL/pull/457)
y el lector de bibliotecas tienen responsabilidades distintas. Un validador
independiente debe detectar diferencias antes de decidir cualquier uso al arrancar.
No se cambia el catálogo ni se publica una copia de valores.

**Banco.** El esquema se tomó del SHA `547261256744fdceaf79c0ee0672a979313484a5`.
El lector y el exportador fueron los de la base `360097d`. En una consola
temporal net8.0 se cargó el esquema Draft 2020-12 con JsonSchema.Net 9.7.0,
se exportaron en memoria las mismas cinco fichas del piloto y se modificó un
solo elemento por control. Se ejecutó `dotnet run --project SchemaCross.csproj
--no-restore` tras instalar la dependencia solo en la consola temporal.
La salida fue **10/10** en Linux. No verificado en escenas.

| Estímulo | Esquema 2020-12 | Lector del juego |
| --- | --- | --- |
| Original | Acepta | Acepta |
| Ancho cero, categoría ajena o versión 2 | Rechaza | Rechaza |
| Campo desconocido, altura ausente o menos de cinco fichas | Rechaza | Acepta |
| Versión escrita como 1.0, ID repetido o ISP cero en una ficha de motor | Acepta | Rechaza |

El esquema comprueba forma y el lector conserva reglas de dominio y de lectura
antigua. Para el piloto estricto se requieren ambos controles: validar solo
con el esquema dejaría pasar duplicados y no garantiza que el lector acepte
el número de versión. Las discrepancias son deliberadas entre canales,
no tres regresiones del catálogo compilado.

**Dependencias y decisión.** El `.nuspec` del paquete exacto apunta a
`OSMFEULA.txt`, que distingue el código fuente MIT de las condiciones de sus
binarios publicados. La consulta se limita a este banco aislado, no se añade al
repo ni al arranque; cualquier incorporación exige revisar condiciones y
tamaño. [Paquete 9.7.0](https://www.nuget.org/packages/JsonSchema.Net/9.7.0)
y [documentación del validador](https://docs.json-everything.net/schema/basics/).
Mantener el piloto de cinco fichas como diagnóstico hasta decidir la semántica
de cada canal y demostrar paridad con bibliotecas de versiones anteriores.
