# ORBITAL: validación pendiente y decisiones de producto

Corte sobre #41 `fd491538ecebd7f23c394b2be22fefcdf68f153e`. No es una aceptación final. La [puerta integral Windows de #32][gate] verificó 1.291 pruebas, 31 comprobaciones de escena y el ejecutable empaquetado (.NET 11, menú y guardado/reapertura). Los cortes siguientes sirven para las filas que indican, no para sustituir medición en el equipo real ni certificar una release.

## Decisiones del propietario

| Punto | Evidencia y opciones | Recomendación / coste |
| --- | --- | --- |
| **C22 N5: ¿una misión por cada despegue cualificado o una por vuelo ininterrumpido?** | [#40][n5]: misma nave, picos 1.698/1.536 m, dos contactos secos, dos pagos de 198 y dos misiones; el guion pide un pago. El segundo salto **no cualificado** no paga, y repetir un aterrizaje ya pagado por F9 tampoco paga en el formato moderno. | Mantener la regla actual (un nuevo despegue cualificado es otra misión) y corregir el guion. Alternativa: cambiar economía y definir qué abre un vuelo nuevo al revertir, cargar, cambiar de nave o usar el editor. No se ha elegido. |
| **C22 N9: alcance de «casco frágil»** | [#41][n9]: nominal a 11,059 m/s sobrevive (umbral catastrófico 22); con dos RCS pasivos, a 10,986 m/s se destruye (umbral 10). Ambos sobre tierra después del arco de Regreso; diferencia 0,073 m/s. La variante añade 0,10 t y geometría, y el catálogo no permite cambiar sólo el material. | Tomar la variante del componente más débil como validación funcional **si se aprueba ese sentido**. Una comparación puramente de materiales no es reproducible con las opciones actuales. |
| **C22 N12 / 737: partidas v5 sin foto de carrera** | [#32][base] probó F5 en aire, F9 y Continuar sin nuevo cobro en formato moderno. La [sonda histórica v5](c22/C22-N12-REPRODUCCION.md), derivada de v6, volvió a pagar +198 y una misión; no hubo binario nativo v5. Sin foto no se distingue con certeza repetición de aterrizaje de uno por cobrar. | Documentar el límite si prima compatibilidad. Bloquear automáticamente podría negar un premio legítimo; descartar v5 impediría cargar esas partidas. No cambiar lector ni premios implícitamente. |
| **C21 / 739: respaldo de formato futuro** | [#36][integrity]: dos fixtures v99 rechazados (ajustes sin campos conocidos y carrera estricta) sobreviven al primer guardado y desaparecen al segundo. | Conservar bytes opacos fuera de rotación sin intentar cargarlos; decidir nombre, tope/retención y qué pasa si no cabe. Coste: disco y gestión de generaciones; dejar la rotación actual arriesga pérdida irreversible. |
| **C21 / 740: alcance del guardado entre archivos** | [#36][integrity]: corte real **del arnés**, no apagón ni F5, dejó carrera/mejoras nuevas y desafío anterior. Control completo escribió los tres. | Documentar ahora garantía por archivo. Una transacción de lote exige publicación de generación, recuperación de cortes y más pruebas; un cambio de orden o un manifiesto sin recuperación no resuelve la mezcla. |
| **C24 / 730: referencia histórica desaparecida** | [Nota histórica](c24/C24-B-ENTORNO-LIMPIO.md): referencia de 191 archivos, 16.240 bytes no atribuidos; falta el inventario original. [#34][exports] no sustituye esa referencia. | Adoptar explícitamente una referencia actual sólo después de acordar qué diferencias se toleran, o intentar reproducir C24-A con el insumo original si se recupera. No aceptar el delta por defecto. |

## Trabajo que se puede hacer sin esperar al equipo físico

- **C24, siguiente prioridad técnica:** [#34][exports] produjo dos exportaciones limpias del mismo SHA, 204 archivos cada una, 199 idénticos; ambas arrancan. [#35][binary] localizó los cinco hashes distintos: cuatro escenas binarias generadas dentro del PCK son sus únicos payloads distintos; DLL/PDB propios tienen IL y checksums de documentos iguales, pero aún varían MVID/CodeView aun con rutas PDB igualadas por PathMap. Hacer un único diagnóstico acotado: comparar metadatos/UID y estado de esas cuatro escenas, más directorio de depuración y registros PDB de ambos builds. Conservar hashes crudos; si hace falta experimentar, cambiar una variable por pareja sin alterar exportación de producción. Sólo investigar reproducibilidad estricta si cambia una decisión de distribución.
- **C22, regreso orbital continuo:** [#38][soft] acredita 4/4 en un nuevo vuelo suborbital y contacto seco a 3,153 m/s. [#32][base] acredita deórbita/entrada/amerizaje en la misma trayectoria, no seco. Reintentar el recorrido orbital sólo tras predecir una zona seca accesible con combustible y frenado suficientes, sin inyectar estado; no repetir trayectorias húmedas. El criterio histórico sigue abierto.
- Consultar la [matriz completa de C22](c22/C22-A-MATRIZ.md). No repetir una batería extensa para resolver una cuestión de producto. Sigue pendiente la aceptación independiente y, donde el paquete lo exige, la evidencia en ventana.

## Trabajo que requiere un escritorio real

1. **C23-H / X23.** [#33][visual] dio ocho mediciones de escena, pero sólo 1.024×720 de área útil; las cuatro capturas de cliente completo fueron `NO_MEDIDO`. Usar la [receta de ventana](c23/C23-EVIDENCIA-WINDOWS-CI.md) en escritorio desbloqueado y exclusivo con área útil suficiente para 1280×720 y 1920×1080 (incluido marco). Cotejar `Aplicado:` tras cambiarlo en Ajustes, no el argumento CLI. La revisión humana de legibilidad, foco y los puntos de checklist restantes o su excepción explícita son otra decisión.
2. **C20-B / 729.** En la máquina objetivo, con una única ventana, medir baseline y candidato con el instrumento de FPS, no con el microbenchmark del núcleo. Cinco corridas por escenario con calentamiento descartado; criterio fijo: mediana ≥60 FPS y ninguna <60 ([protocolo](c20/C20-B-MEDICION.md), [TODO 729](../TODO.md)). El runner no acredita GPU/controlador ni rendimiento del equipo.
3. **Cierre inesperado del menú.** El menú exportado pasa en [#32][gate]. Falta el repro en el equipo afectado con su GPU/controlador y registros del fallo; no se puede afirmar que haya desaparecido allí. Puede aprovecharse la misma ventana de trabajo físico sin mezclar los veredictos.

**Propuesta:** decidir primero la protección de respaldos 739 por el riesgo irreversible, documentar 740 sin prometer transacciones, y reservar una sola ventana del equipo para las tres verificaciones físicas. En paralelo en GitHub, ejecutar sólo el diagnóstico binario C24 descrito arriba si interesa la reproducibilidad; no tocar `main` ni publicar.

[gate]: https://github.com/asenbanskaliev/ORBITAL/actions/runs/47006628379
[base]: https://github.com/asenbanskaliev/ORBITAL/actions/runs/47006628379/job/143913381847
[visual]: https://github.com/asenbanskaliev/ORBITAL/actions/runs/47008244166/job/143919040123
[exports]: https://github.com/asenbanskaliev/ORBITAL/actions/runs/47009411370/job/143923058508
[binary]: https://github.com/asenbanskaliev/ORBITAL/actions/runs/47010711572
[integrity]: https://github.com/asenbanskaliev/ORBITAL/actions/runs/47011737549/job/143931067225
[soft]: https://github.com/asenbanskaliev/ORBITAL/actions/runs/47013067546/job/143935581725
[n5]: https://github.com/asenbanskaliev/ORBITAL/actions/runs/47014270861/job/143939678377
[n9]: https://github.com/asenbanskaliev/ORBITAL/actions/runs/47014747571/job/143941303623
