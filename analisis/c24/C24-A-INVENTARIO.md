# Inventario C24: evidencia disponible y pendientes

**Estado: inventarios verificados; licencias pendientes.** Los dos directorios
conservados corresponden a las exportaciones primera y segunda de C24-B, no al
artefacto original de C24-A. No hay avisos completos comprobados para distribuir.

## Evidencia anterior

`C24-B-ENTORNO-LIMPIO.md`, sección «Repetición y varianza», registra 191
archivos y 190.576.543 bytes en cada exportación C24-B, y comparación directa
sin diferencias. Son resultados de aquella ejecución, no una nueva verificación.

| Exportación | Directorio conservado |
|---|---|
| Primera C24-B | `%LOCALAPPDATA%\Temp\opencode\ors-c24b-export-730\artifact` |
| Segunda C24-B | `%LOCALAPPDATA%\Temp\opencode\ors-c24b-export-730-second` |

## Verificación actual de SHA256

| Manifiesto | Entradas | Archivos | Desajustes | Adicionales |
|---|---:|---:|---:|---:|
| `C24-A-HASHES-PRIMERO.sha256` | 191 | 191 | 0 | 0 |
| `C24-A-HASHES-SEGUNDO.sha256` | 191 | 191 | 0 | 0 |

Cada línea contiene el hash SHA256 en minúsculas, dos espacios y la ruta
relativa con `/`, desde la raíz correspondiente de la tabla anterior. Se
recalculó cada hash, se revisaron las entradas duplicadas o malformadas y los
archivos ausentes, y se contaron los archivos no incluidos. Estas medidas no
demuestran que un manifiesto represente el C24-A original.

El informe C24-A registra 191 archivos y 190.514.495 bytes, pero solo publica
hashes de seis archivos; C24-B informa que el directorio original ya no existía.
No se puede reconstruir el inventario completo de C24-A a partir de C24-B.

## Pendiente antes de distribuir

1. Obtener de fuentes locales identificables los textos y atribuciones aplicables
   a los componentes efectivamente distribuidos, incluidos terceros del motor y
   del runtime. El borrador leído en el árbol principal contiene enlaces, no los
   textos completos; no acredita cobertura.
2. Incorporar los avisos verificados a una nueva distribución sin modificar las
   dos exportaciones conservadas y comprobar su presencia en el resultado. Una
   nueva exportación y su verificación quedan pendientes. El archivo
   `game/THIRD-PARTY-NOTICES.txt` es un borrador incompleto: solo transcribe un
   aviso local cuya correspondencia exacta con el runtime exportado no se ha
   comprobado.

No se acredita cumplimiento de licencias ni cierre de C24 con esta evidencia.
