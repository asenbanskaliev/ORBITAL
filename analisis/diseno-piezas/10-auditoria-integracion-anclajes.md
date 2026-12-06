# Auditoría posterior a la fusión del banco de anclajes

06/12/2026. [PR #468](https://github.com/asenbanskaliev/ORBITAL/pull/468), squash `f8803d5501fe6cbf6a4f70e465c7c7efbdadf049`. El banco de QA no incorpora código ni recursos a la compilación normal.

- [Banco nativo en Windows](https://github.com/asenbanskaliev/ORBITAL/actions/runs/47643364392): ensayos 720p ES y 1080p EN, dos contactos, rechazo en los dos puntos originales al desplazar la pieza de control, dos siluetas y cero píxeles fuera de la zona tolerada en las huellas auditadas. No cubre las 31 fichas ni mide FPS.
- [Núcleo posterior](https://github.com/asenbanskaliev/ORBITAL/actions/runs/47643685831) y [juego/exportación](https://github.com/asenbanskaliev/ORBITAL/actions/runs/47643685834) en verde. La verificación `pwsh -File tools/verify.ps1 -SoloNucleo` pasó 1631/1631, cero fallos y cero omitidas.
- Repetición posterior: mismo generador `dotnet run --project tools/DesignBaseline/DesignBaseline.csproj -c Release -- <salida>`, misma tabla de 31 fichas y dos naves (dos estados). `cmp` retorna 0 contra la línea base para ambos CSV. Catálogo SHA-256 `8eafa07e8278e3347ddd982ce6bc5997d3bc17706905939fb5bc2d215f0824c5`; ejemplos `a2c1487dd9dcf7b5880a498537122205d5490040971cffc46b810183bff2ef30`. No cambian masas, centros, inercias ni balance registrados.

En paralelo, [control A/A Windows Server 2022](https://github.com/asenbanskaliev/ORBITAL/actions/runs/47642951303): 14 corridas de 1631 casos, sin fallos ni omitidas. Sin calentamiento, diferencias simétricas de pared 4,75 %, 3,32 %, 9,89 %, 3,11 %, 9,89 % y 1,60 %. Cinco pares idénticos sobrepasan el 2 %. No habilita reabrir A/B; el entorno es hospedado, no un equipo dedicado.
