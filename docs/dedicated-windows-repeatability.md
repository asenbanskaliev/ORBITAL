# Calibrar Windows dedicado antes de reabrir A/B

No se calibra a base de repetir comparaciones A/B en las mismas máquinas hospedadas. En [Windows 2025](https://github.com/asenbanskaliev/ORBITAL/actions/runs/47641653213) fallaron 6 de 6 pares idénticos y en [Windows 2022](https://github.com/asenbanskaliev/ORBITAL/actions/runs/47642951303) fallaron 5 de 6. Eso impide decidir el límite del 2 %; no acredita que el juego vaya más lento.

## Ejecución optativa

Usar un Windows dedicado o en reposo, con alimentación y configuración constantes, sin compilaciones, otras pruebas ni tareas interactivas simultáneas. Se requiere Git, PowerShell 7, un SDK compatible con la solución `Ors.slnx` y runtime .NET 8. No se instala nada, no se cambian ajustes de Windows y no se inicia el juego. La restauración de dependencias solo se permite al indicar explícitamente `-AllowRestore`; requiere que el operador acepte los orígenes NuGet ya configurados.

Desde una copia conocida del repositorio con ambos commits disponibles, usar un árbol separado y limpio. El script debe quedar fuera de ese árbol; puede guardarse junto a la copia de trabajo habitual:

```powershell
$baseline = '360097dce289d88679de4680df778fe7e7b8f0a7'
git worktree add --detach ..\orbital-baseline $baseline
pwsh -NoProfile -File C:\QA\audit-windows-repeatability.ps1 -RepositoryPath ..\orbital-baseline -EvidencePath C:\QA\orbital-repeatability -AllowRestore
```

Omitir `-AllowRestore` si la solución ya se restauró en ese árbol. La salida debe ser una carpeta nueva. El programa comprueba el SHA antes y después, compila una vez, verifica que los cuatro archivos críticos del binario no cambiaron y ejecuta la suite completa sin restaurar, recompilar ni excluir casos durante la medición. Cada TRX debe tener 1631 casos aprobados, 0 fallos y 0 omitidas. El caso de guardado concurrente R3 se conserva y se registra además del tiempo total.

## Decisión fijada antes de medir

Después de un par de calentamiento que no se puntúa, se ejecutan seis pares alternando XY/YX. Las etiquetas usan el mismo binario y la misma orden. Cada diferencia es `200 × |X−Y| / (X+Y)`, sin redondear para decidir. Si cualquiera supera el 2 %, el proceso termina con código 2 y no se reabren A/B. Una salida 0 solo dice que **el control A/A de esta sesión** fue repetible: luego se ejecuta A/B en condiciones equivalentes y se revisan las demás puertas. Cualquier fallo de precondición o prueba es un error, no un permiso para comparar.

Conservar los 14 TRX, `repeatability.csv`, `pairs.csv`, `summary.json`, `sha256.txt` y `environment.json`. La mediana y el p95 son descriptivos; con seis pares el p95 por rango más próximo coincide con el máximo. El resultado no implica significación estadística universal. Revisar los TRX antes de compartirlos: VSTest puede incluir el nombre del equipo o rutas de la copia.
