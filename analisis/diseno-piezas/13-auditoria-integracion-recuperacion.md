# Auditoría posterior a la integración del banco de recuperación

[PR #472](https://github.com/asenbanskaliev/ORBITAL/pull/472), squash `1c4a0e4a7d2954b1735a4d439510dd9ed7399def`. Solo se añadieron el workflow optativo y el informe. El árbol `game` conserva `c9fa51de80b29f2402048c73e9eea56098926970` y el núcleo `aa46aeee12788c783a665fbd3a4df7e3a75ca06e`.

- [Banco nativo exacto](https://github.com/asenbanskaliev/ORBITAL/actions/runs/47646848636): 720p ES y 1080p EN, módulo de tres velas, entrada preparada a 1.000 m, despliegue parcial y completo, amerizaje y reapertura de la misma sesión. No acredita despegue, recuperación en el ejecutable normal, ni lona/flotadores candidatos.
- [Suite posterior](https://github.com/asenbanskaliev/ORBITAL/actions/runs/47649200987) y [juego/exportación posterior](https://github.com/asenbanskaliev/ORBITAL/actions/runs/47649200955) correctos. `pwsh -File tools/verify.ps1 -SoloNucleo` confirma 1631/1631, cero fallos, cero omitidas.
- Catálogo y ejemplos regenerados con el mismo generador `dotnet run --project tools/DesignBaseline/DesignBaseline.csproj -c Release -- <salida>`. `cmp` devuelve 0 para ambas comparaciones con la base. Catálogo 31 fichas SHA-256 `8eafa07e8278e3347ddd982ce6bc5997d3bc17706905939fb5bc2d215f0824c5`; dos naves en dos estados SHA-256 `a2c1487dd9dcf7b5880a498537122205d5490040971cffc46b810183bff2ef30`.
