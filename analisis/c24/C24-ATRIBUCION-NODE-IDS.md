# C24: atribución de los cuatro bytes por escena en el PCK de Windows

**Hallazgo comprobado en dos artefactos conservados: los cuatro bytes de cada
escena corresponden al ID interno del nodo raíz, no al UID del recurso ni al
UID de su script. El export no es idéntico bit a bit.** Este análisis no tocó
Godot, el preset, el PCK ni la elegibilidad de distribución.

## Evidencia leída

| Artefacto | SHA del flujo | SHA-256 del ZIP | SHA-256 del PCK |
|---|---|---|---|
| [15655050461](https://github.com/asenbanskaliev/ORBITAL/actions/runs/46969777996/artifacts/15655050461), PR #7 | `a000e785b22e717ae68810cf83fecc9e1e47d004` | `6d01233633af463d5955cdcc116cb8d55a619a5cd02a50cf9e63a9f8971c8701` | `c1775ec03823e8ac8fe8a01397ea88234cd625daf82fe3b6e13864c0a4fab24b` |
| [15655745596](https://github.com/asenbanskaliev/ORBITAL/actions/runs/46971325908/artifacts/15655745596), PR #10 | `0bc0402e437d3f4728f656f81019409b0bee7667` | `91d82766783b923a7a4a3eeaa0c64761bd4d0948d5dfec858ec97e7c9e9f2014` | `1a82dcd2dce6ea941df39008fde78a55eaf2a6719fc0fe87d7af4f88340630d9` |

Se descargaron los ZIP por el conector de Actions. En memoria se leyó el
directorio PCK v4 de Godot 4.7.2 y se validaron límites y MD5 de las entradas.
Las cuatro escenas tienen el mismo tamaño entre artefactos y cada una difiere
únicamente en estos índices base cero del **payload original de la escena**.
La clave serializada es `node_ids`: Variant STRING (5), longitud 9 y
`node_ids\0`; a continuación, Variant PACKED_INT32_ARRAY (32), longitud 1
y el único entero little-endian de cuatro bytes.

| Escena | Tamaño | Índices inclusivos | Bytes #7 | Bytes #10 | Blob Git del .tscn |
|---|---:|---|---|---|---|
| Hub | 802 | 626–629 | `26 97 09 56` | `5d 99 44 4b` | `233928515c43dbeb195fad575546c577e8f7d02c` |
| Main | 677 | 501–504 | `2d ae 6d 15` | `ed 92 6f 0c` | `29b47a8f18f36af9882a1b30a606aa887a5ef2da` |
| Menu | 804 | 628–631 | `30 03 2c 11` | `b8 76 43 33` | `f3437998fc8bf9f12d220b6feae3d432216e3483` |
| Editor | 681 | 505–508 | `b4 f4 80 5c` | `9f ba ec 3d` | `e138f9b5fc9a51d5c5d49f7213030ff79ea5a4de` |

Los cuatro blobs coinciden en #7, #10, #43 y la base de este documento. Cada
fuente tiene un único nodo y su etiqueta `[node]` carece de `unique_id`.
El par #7/#10 **no es de un mismo SHA**: se usa para la atribución del campo
con las mismas fuentes de escena y el mismo motor, no para concluir nada
nuevo sobre sus DLL/PDB. En el [par controlado de #43](https://github.com/asenbanskaliev/ORBITAL/pull/43)
del mismo SHA se registraron cuatro bytes por escena fuera de los UID
raíz/externo, pero allí solo se conservaron inventarios y recuentos, no
los payloads para verificar sus offsets. Ambos resultados son compatibles.

## Cadena en el código oficial exacto de Godot

1. El [lector textual](https://github.com/godotengine/godot/blob/ed1daf0bf001b61586d9930840f2f1394092c079/scene/resources/resource_format_text.cpp#L187-L216)
   deja el ID de nodo sin asignar si no se declaró `unique_id`.
2. El [exportador](https://github.com/godotengine/godot/blob/ed1daf0bf001b61586d9930840f2f1394092c079/editor/export/editor_export_platform.cpp#L1067-L1097)
   instancia y vuelve a empaquetar el PackedScene al convertir TSCN a SCN.
3. En ese repaquetado, [SceneState asigna los IDs ausentes](https://github.com/godotengine/godot/blob/ed1daf0bf001b61586d9930840f2f1394092c079/scene/resources/packed_scene.cpp#L1099-L1123)
   con `ResourceUID::create_id()`; esa función [obtiene bytes aleatorios](https://github.com/godotengine/godot/blob/ed1daf0bf001b61586d9930840f2f1394092c079/core/io/resource_uid.cpp#L113-L132).
   No es la variante determinista `create_id_for_path()`.
4. [PackedScene guarda los IDs en `_bundled`](https://github.com/godotengine/godot/blob/ed1daf0bf001b61586d9930840f2f1394092c079/scene/resources/packed_scene.cpp#L1811-L1837);
   el [escritor binario](https://github.com/godotengine/godot/blob/ed1daf0bf001b61586d9930840f2f1394092c079/core/io/resource_format_binary.cpp#L1839-L1879)
   serializa el entero dentro del array.

## Qué queda separado

El par del mismo SHA de #43 detectó MVID y CodeView distintos aunque
coincidieran los 2.561 + 1.839 cuerpos IL y checksums de documentos. Eso no
prueba identidad de todo el contenido administrado, ni atribuye la causa a
los IDs de Godot. Según la [documentación del compilador C#](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/compiler-options/code-generation#deterministic),
el MVID determinista depende de todos los insumos, incluidas rutas/argumentos,
referencias y Source Link. La prueba siguiente, si se autoriza, debe comparar
las invocaciones reales de Roslyn, sus rutas mapeadas y los insumos de publish;
no solo volver a comparar IL. No se propone cambiar el SDK, alternar
`Deterministic` a ciegas ni normalizar bins después del hecho.

Para aislar el PCK en un ensayo controlado, se pueden fijar IDs positivos
únicos en los cuatro nodos **solo en dos copias desechables** y comparar
PCK crudo entre dos exports del mismo SHA, conservando el control previo.
Eso probaría esa posible solución, no cerraría la diferencia administrada.
Esta PR no aplica esa modificación, no acepta la diferencia histórica, no
cambia ninguna regla de entrega y no prolonga la CI.
