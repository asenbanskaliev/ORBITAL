# C22: un candidato orbital seco, con comprobación previa

[#30](https://github.com/asenbanskaliev/ORBITAL/pull/30) conserva dos trayectorias húmedas. No se reutiliza como base. Ambas usaron la misma nave terrestre de cinco piezas, costa de 892 s, punto de frenada `−0,511846 rad` y reserva real de 4,028 t antes de la maniobra.

| Evidencia | Periapsis apuntado | Periapsis real | Entrada prevista | Longitud real cerca del final | Contacto | Combustible final |
|---|---:|---:|---:|---:|---:|---:|
| [47003346488](https://github.com/asenbanskaliev/ORBITAL/actions/runs/47003346488/job/143901698038) | 0 m | −179,733 m | 1,682128 rad | ≈2,548 rad | Agua, 2,710 m/s | 2,485 t |
| [47004047165](https://github.com/asenbanskaliev/ORBITAL/actions/runs/47004047165/job/143904190831) | −10.000 m | −10.191,511 m | 1,284937 rad | ≈2,081 rad | Agua, 2,867 m/s | 2,375 t |

La comprobación preliminar transcribió el [generador del juego](../../src/Ors.Core/World/TerrainGenerator.cs) y su [nivel de mar](../../src/Ors.Core/World/DefaultSolarSystem.cs) en aritmética de sólo lectura (Normal, Earth, semilla 0, 360 muestras positivas para fijar nivel, ángulo firmado para consultar el suelo). Clasificó agua en ambos contactos observados y encontró tierra continua aprox. en **2,1657–2,2869 rad**, incluida la interpolación del candidato **−6.900 m → ≈2,226 rad**. La diferencia real entre entrada estimada y zona de contacto en los antecedentes fue ~0,796–0,866 rad. La interpolación no sustituye la simulación atmosférica ni garantiza el resultado.

Se permite **un** intento. En órbita real y con la reserva prevista se comprueban 171 puntos del corredor firmado entrada prevista + **[0,790; 0,875] rad**, usando `SolarSystem.IsWaterAt`, el mismo criterio que el contacto. Si hay agua, si la costa se desvía, o si el periapsis/reserva no coincide con la calibración, se detiene sin buscar otra trayectoria. Con corredor seco se aplica la misma costa T/R y frenada A/D/W/S, paracaídas F y frenada final real. Sólo se acredita si la misma nave llega seca a `Landed` en Earth con impacto >0 y ≤5 m/s, los cuatro pasos y un único pago ordinario. No se inyectan estados, no se usa el control suborbital como sustituto y no se cambia `main`, física, release ni #30.
