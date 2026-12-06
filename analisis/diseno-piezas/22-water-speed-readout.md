# 22. Diferenciar velocidad sobre el mar y velocidad de impacto

**Hipótesis.** En el banco 47659262204 el panel al amerizar muestra unos 46 m/s aunque el aviso mida un impacto de 4,9 m/s. La lectura superior usa el módulo de la velocidad en el marco del cuerpo; el impacto ya usa la velocidad relativa a la superficie. La rotación es parte del primer valor, no del segundo. Tampoco se debe igualar una velocidad actual a un contacto pasado.

**Corte.** Añadir una lectura de superficie que reutiliza la misma transformación existente. La cabina compacta amerizada etiqueta «Vel. superficie»; el aviso de impacto, la velocidad de vuelo, las componentes del panel de datos, el integrador, el guardado y la física del agua permanecen como antes. La lectura toma la superficie de corrotación, no la velocidad de una ola.

| Contraste | Antes | Después |
| --- | ---: | ---: |
| Tres controles de lectura (flotación en corrotación, movimiento relativo 3 y −4 m/s, rodadura) | 2 fallos, 1 aprobado | Los tres aprobados |
| Foco conjunto con co-rotación, flotación y gravedad de contacto | — | 17/17, 0 omitidas |
| Compilar Godot C# Linux | — | 0 avisos, 0 errores |

```sh
dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj --filter 'FullyQualifiedName~SurfaceSpeedReadout|FullyQualifiedName~CoRotation|FullyQualifiedName~Buoyancy|FullyQualifiedName~GravedadDeContacto'
dotnet build game/Ors.Game.csproj
```

**Pendiente:** inspeccionar la etiqueta y el ancho del panel de cabina en 720p ES y 1080p EN, y comprobar reapertura y transición al vuelo sin mezclarlo con el nuevo arte de tela. No verificado en escenas ni listo para fusionar.
