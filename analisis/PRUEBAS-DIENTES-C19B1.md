# Pruebas dientes de C19-B, primera tanda

Ítem 670. Las cuatro campañas de la primera tanda de C19-B —`CampaignC02`,
`CampaignC03`, `CampaignC04` y `CampaignC05`— quedaban fuera del cruce de
`tools/cobertura-mutacion.ps1`. El ítem 658 ya había observado una mutación del
oráculo por campaña y la restituyó (`analisis/c19/C19-B1-RESULTADOS.md:119-127`);
acá se reproducen esas cuatro, no se inventan nuevas.

Cada mutación se aplicó **sólo en el oráculo de la prueba**, nunca en `src/`. Se
compiló con el `.csproj` absoluto, se corrió el filtro de la campaña, se pegó el
rojo literal y se restituyó el texto original. La restitución se comprobó con el
SHA-256 del archivo antes y después y con `dotnet build <repo>-worktrees\ors-mutacion-4\Ors.slnx -t:Rebuild`
en 0 errores. Las cuatro mutaciones muerden: ninguna campaña quedó sin diente.

## Renombre de las suites

Los archivos `CampaignCnnTests` se renumeraron por **tarjeta**, no por riesgo
(commit `756d2c7`). Las filas de abajo conservan el rojo y el SHA-256 originales:
sólo cambió el nombre de la suite que las contiene.

- `CampaignC02Tests` (Kepler, R02) es hoy `CampaignC05Tests` (tarjeta C-05).
- `CampaignC03Tests` (momento angular, R03) es hoy `CampaignC04Tests` (C-04).
- `CampaignC04Tests` (vis-viva, R04) es hoy `CampaignC03Tests` (C-03).
- `CampaignC05Tests` (arrastre, R05) es hoy `CampaignC09Tests` (C-09).

La quinta fila es la campaña C-02, que no está en la tanda del 658: cubre R13
—el período medido **sobre el integrador**— y se auditó en el 672.

## Tabla

| # | suite | prueba | mutación | rojo observado | restitución | veredicto |
|---|---|---|---|---|---|---|
| 1 | CampaignC05Tests | `ResiduoDeKepler_EnLasOrbitasExcentricasDelCatalogo_LaAnomaliaMediaAvanzaAN` | `CampaignC05Tests.cs:148` el oráculo `M = E − e·sin E` pasa a `M = E` (se omite `− e·sin E`) | FALLO en `CampaignC05Tests.cs:152`: `residuo de Kepler 1,624E-001 rad (tolerancia 1,0E-011) en Mercury (DefaultSolarSystem.cs:175) instante 1/8 t=2,235748E+005 s a=2,895000E+009 m e=0,2 mu=2,994192E+017 m³/s²: M medido=9,478282238E-001 M esperado=n·t=7,853981634E-001 n=3,512909584E-006 rad/s r=2,557183450E+009 m` | SHA-256 `0FA3FB2E2AC6E933EB230172C730B429BA718EA7EC3A9E915DF2EAFDBE9F8B7D` antes y después | muerde |
| 2 | CampaignC04Tests | `MomentoAngularEspecifico_EnLosCuerposDelCatalogo_EsRaizDeMuPorP` | `CampaignC04Tests.cs:79` el oráculo `sqrt(mu·p)` usa `p = a(1−e)` en vez de `p = a(1−e²)` | FALLO en `CampaignC04Tests.cs:108`: `h medido=2,884693823606438E+013 contra sqrt(mu p)=2,633353131141792E+013 (9,545E-002 relativo, tolerancia 1,0E-012) en Mercury (DefaultSolarSystem.cs:175) instante 1/8 con T=1,788599E+006 s mu=2,994192E+017 m³/s² (g=247 R=3,481700E+007 m, DefaultSolarSystem.cs:149) e=0,2` | SHA-256 `1FE1D2EC74E70B866C47908FFED4BBC471B4EA9D7DA7C352DF3393C8E84C5287` antes y después | muerde |
| 3 | CampaignC03Tests | `VisVivaPeriapsisYPeriodo_EnLosCuerposDelCatalogo_CoincidenConLaLey` | `CampaignC03Tests.cs:114` la vis-viva del oráculo `mu(2/r − 1/a)` pierde el término `1/a` y queda `mu(2/r)` | FALLO en `CampaignC03Tests.cs:121`: `vis-viva: v²=4,002930505120318E+007 contra mu(2/r − 1/a)=8,005861010240640E+007 (5,000E-001 relativo, tolerancia 1,0E-012) en Earth (DefaultSolarSystem.cs:164) a=7,480000E+009 m e=0 mu=2,994192E+017 m³/s², instante 0 con t=0,000000E+000 s r=7,480000000E+009 m` | SHA-256 `B82B6DEC247B0B5BB45E8E95C1DECF7F998B1D85D7D9CA3B130B10FA3367B212` antes y después | muerde |
| 4 | CampaignC09Tests | `Arrastre_EnElBordeDeLaAtmosfera_EsNuloYVuelveAlMetroDeAntes` | `CampaignC09Tests.cs:177` el coeficiente de arrastre del oráculo positivo pasa de `1,5` a `0,75` | FALLO en `CampaignC09Tests.cs:184`: `pérdida medida 5,675938155036420E-007 m/s contra 1,5·A·v²·rho·dt/m = 2,837968578644078E-007 m/s (1,000E+000 relativo, tolerancia 1,0E-005) con A=0,5 m², v=1000 m/s, rho=7,567916209717541E-011 kg/m³, m=5 t y dt=0,05 s` | SHA-256 `1385D25CDAA750FA300096F08DDF6E7F8868D344F5C2AA2EE016FEFFE98DA4E2` antes y después | muerde |
| 5 | CampaignC02Tests | `Periodo_ConElPasoQueEligeLaReglaK_CoincideConLaTerceraLey` | `CampaignC02Tests.cs:188` la regla `k` del paso se desactiva: `k = ceil(1,5·δ(0,05)/0,005)` pasa a `k = 1`, o sea `dt = 0,05 s` | FALLO en `CampaignC02Tests.cs:225`: `Moon (DefaultSolarSystem.cs:237) e=0,1: la regla k deja la cota en 1,892E-002 relativo, por encima de 5,0E-003 (delta(0.05)=1,892E-002, k=1)` — el mensaje completo, con las nueve muestras, está en «Detalle de la mutación 5» | SHA-256 `41D3CB2161FC92A2D2F34FC447D7A5745349FED9C21E0565A0194366805F828F` antes y después | muerde |

## Detalle de la mutación 1 (C-02, Kepler)

La mutación quita el término de la ecuación de Kepler del lado medido. El peor
residuo salta de `1,6e-14` rad medido a `1,624E-001` rad, trece órdenes por
encima de la tolerancia `1e-11`. Cae en Mercury (instante 1/8), el primer cuerpo
con `e = 0,2`, y el rojo nombra la prueba completa.

## Detalle de la mutación 2 (C-03, momento angular)

Con `p = a(1−e)` en Mercurio (`e = 0,2`) el oráculo vale `a(1−e) = 0,8a` y el
medido `a(1−e²) = 0,96a`, así que el error relativo es `9,545E-002`, diez
órdenes sobre `1e-12`. Es la misma fila que registró el 658.

## Detalle de la mutación 3 (C-04, vis-viva)

En `t = 0` (periapsis) la vis-viva completa da `mu(2/r − 1/a) = mu/r` porque
`r = a`; ahí la fórmula circular `mu(2/r)` da el doble y el error es exactamente
`5,000E-001` relativo. La mutación también enciende la invariante circular de los
27 cuerpos con `e = 0` si la vis-viva no cayera primero; cae primero en Earth.

## Detalle de la mutación 4 (C-05, borde de atmósfera)

La mutación del oráculo deja intacto lo medido (`5,675938E-007 m/s`) y baja el
esperado a la mitad (`2,837969E-007 m/s`): error relativo `1,000E+000`, cinco
órdenes sobre `1e-5`. El borde exacto (`rho(H) = 0`) y el corte de `DragModel`
siguen verdes, que es lo correcto: la mutación ataca la magnitud de la pérdida.

## Detalle de la mutación 5 (C-02, período sobre el integrador)

La mutación no toca ninguna aserción: desactiva la regla `k` dejando `k = 1`, con
lo que el paso vuelve a `dt = 0,05 s` y la cota derivada `δ(0,05)/k` deja de
cumplir su objetivo. Se encienden las dos afirmaciones de la prueba: la cota se
sale de `0,5 %` en las **nueve** muestras y el error medido de período se sale de
`1e-5` en **seis** —Luna `e = 0,1`, Marte `e = 0,1` y `e = 0,4`, Tierra
`e = 0,1`, `e = 0,2` y `e = 0,4`—, la peor en `-7,634E-005` (Tierra, `e = 0,4`),
7,6× sobre la tolerancia. Es la misma observación del 666.

Mensaje literal de la aserción, completo:

`text
Moon (DefaultSolarSystem.cs:237) e=0,1: la regla k deja la cota en 1,892E-002 relativo, por encima de 5,0E-003 (delta(0.05)=1,892E-002, k=1)
Moon (DefaultSolarSystem.cs:237) e=0,1: período medido 2,387578332285E+003 s contra T=2π·sqrt(a³/mu)=2,387546588663E+003 s (1,330E-005 relativo, tolerancia 1,0E-005, cota derivada 1,892E-002) con k=1, dt=5,000E-002 s, rp=1,038000E+005 m, a=1,153333E+005 m, mu=1,062480E+010 m³/s² y delta(0.05)=1,892E-002
Moon (DefaultSolarSystem.cs:237) e=0,2: la regla k deja la cota en 2,539E-002 relativo, por encima de 5,0E-003 (delta(0.05)=2,539E-002, k=1)
Moon (DefaultSolarSystem.cs:237) e=0,4: la regla k deja la cota en 5,210E-002 relativo, por encima de 5,0E-003 (delta(0.05)=5,210E-002, k=1)
Mars (DefaultSolarSystem.cs:179) e=0,1: la regla k deja la cota en 2,155E-002 relativo, por encima de 5,0E-003 (delta(0.05)=2,155E-002, k=1)
Mars (DefaultSolarSystem.cs:179) e=0,1: período medido 2,096101363311E+003 s contra T=2π·sqrt(a³/mu)=2,096134874341E+003 s (-1,599E-005 relativo, tolerancia 1,0E-005, cota derivada 2,155E-002) con k=1, dt=5,000E-002 s, rp=2,034000E+005 m, a=2,260000E+005 m, mu=1,037162E+011 m³/s² y delta(0.05)=2,155E-002
Mars (DefaultSolarSystem.cs:179) e=0,2: la regla k deja la cota en 2,892E-002 relativo, por encima de 5,0E-003 (delta(0.05)=2,892E-002, k=1)
Mars (DefaultSolarSystem.cs:179) e=0,4: la regla k deja la cota en 5,934E-002 relativo, por encima de 5,0E-003 (delta(0.05)=5,934E-002, k=1)
Mars (DefaultSolarSystem.cs:179) e=0,4: período medido 3,850935525913E+003 s contra T=2π·sqrt(a³/mu)=3,850845655642E+003 s (2,334E-005 relativo, tolerancia 1,0E-005, cota derivada 5,934E-002) con k=1, dt=5,000E-002 s, rp=2,034000E+005 m, a=3,390000E+005 m, mu=1,037162E+011 m³/s² y delta(0.05)=5,934E-002
Earth (DefaultSolarSystem.cs:164) e=0,1: la regla k deja la cota en 2,605E-002 relativo, por encima de 5,0E-003 (delta(0.05)=2,605E-002, k=1)
Earth (DefaultSolarSystem.cs:164) e=0,1: período medido 1,734192331004E+003 s contra T=2π·sqrt(a³/mu)=1,734241324561E+003 s (-2,825E-005 relativo, tolerancia 1,0E-005, cota derivada 2,605E-002) con k=1, dt=5,000E-002 s, rp=3,779640E+005 m, a=4,199600E+005 m, mu=9,722198E+011 m³/s² y delta(0.05)=2,605E-002
Earth (DefaultSolarSystem.cs:164) e=0,2: la regla k deja la cota en 3,496E-002 relativo, por encima de 5,0E-003 (delta(0.05)=3,496E-002, k=1)
Earth (DefaultSolarSystem.cs:164) e=0,2: período medido 2,069349028299E+003 s contra T=2π·sqrt(a³/mu)=2,069370788868E+003 s (-1,052E-005 relativo, tolerancia 1,0E-005, cota derivada 3,496E-002) con k=1, dt=5,000E-002 s, rp=3,779640E+005 m, a=4,724550E+005 m, mu=9,722198E+011 m³/s² y delta(0.05)=3,496E-002
Earth (DefaultSolarSystem.cs:164) e=0,4: la regla k deja la cota en 7,172E-002 relativo, por encima de 5,0E-003 (delta(0.05)=7,172E-002, k=1)
Earth (DefaultSolarSystem.cs:164) e=0,4: período medido 3,185761517669E+003 s contra T=2π·sqrt(a³/mu)=3,186004752017E+003 s (-7,634E-005 relativo, tolerancia 1,0E-005, cota derivada 7,172E-002) con k=1, dt=5,000E-002 s, rp=3,779640E+005 m, a=6,299400E+005 m, mu=9,722198E+011 m³/s² y delta(0.05)=7,172E-002
`

Restitución: `k` vuelve a
`(int)System.Math.Ceiling(MargenRegla * delta / ObjetivoRegla)` y el SHA-256 del
archivo vuelve a
`41D3CB2161FC92A2D2F34FC447D7A5745349FED9C21E0565A0194366805F828F`, idéntico al de
antes de mutar. `git status --porcelain` no lista `CampaignC02Tests.cs`.

Con la regla en su lugar, el filtro de la campaña da:

`text
dotnet test <repo>-worktrees\ors-mutacion-6\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~CampaignC02Tests"
  Correctas! - Con error:     0, Superado:     2, Omitido:     0, Total:     2, Duración: 2 s - Ors.Core.Tests.dll (net8.0)
`

## Evidencia literal

Las cuatro campañas verdes antes de mutar (filtro de las cuatro, `.csproj` absoluto):

`text
dotnet test <repo>-worktrees\ors-mutacion-4\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~CampaignC02Tests|FullyQualifiedName~CampaignC03Tests|FullyQualifiedName~CampaignC04Tests|FullyQualifiedName~CampaignC05Tests"
  Correctas! - Con error:     0, Superado:     4, Omitido:     0, Total:     4, Duración: 175 ms - Ors.Core.Tests.dll (net8.0)
`

Cada rojo, capturado con el filtro de su campaña:

`text
--filter "FullyQualifiedName~CampaignC02Tests"
  Con error Ors.Core.Tests.CampaignC02Tests.ResiduoDeKepler_EnLasOrbitasExcentricasDelCatalogo_LaAnomaliaMediaAvanzaAN [28 ms]
  residuo de Kepler 1,624E-001 rad (tolerancia 1,0E-011) en Mercury (DefaultSolarSystem.cs:175) instante 1/8
  Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1

--filter "FullyQualifiedName~CampaignC03Tests"
  Con error Ors.Core.Tests.CampaignC03Tests.MomentoAngularEspecifico_EnLosCuerposDelCatalogo_EsRaizDeMuPorP [249 ms]
  h medido=2,884693823606438E+013 contra sqrt(mu p)=2,633353131141792E+013 (9,545E-002 relativo, tolerancia 1,0E-012)
  Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1

--filter "FullyQualifiedName~CampaignC04Tests"
  Con error Ors.Core.Tests.CampaignC04Tests.VisVivaPeriapsisYPeriodo_EnLosCuerposDelCatalogo_CoincidenConLaLey [173 ms]
  vis-viva: v²=4,002930505120318E+007 contra mu(2/r − 1/a)=8,005861010240640E+007 (5,000E-001 relativo, tolerancia 1,0E-012)
  Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1

--filter "FullyQualifiedName~CampaignC05Tests"
  Con error Ors.Core.Tests.CampaignC05Tests.Arrastre_EnElBordeDeLaAtmosfera_EsNuloYVuelveAlMetroDeAntes [294 ms]
  pérdida medida 5,675938155036420E-007 m/s contra 1,5·A·v²·rho·dt/m = 2,837968578644078E-007 m/s (1,000E+000 relativo, tolerancia 1,0E-005)
  Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1
`

Restitución: después de cada mutación se recompiló la solución con
`dotnet build <repo>-worktrees\ors-mutacion-4\Ors.slnx -t:Rebuild` (0 errores)
y se volvió a hashear el archivo. Los cuatro SHA-256 coinciden con los de la
tabla. `git diff --stat` queda vacío sobre los cuatro archivos.

## Recuento

| veredicto | mutaciones | filas |
|---|---:|---:|
| detectadas (al menos un rojo observado) | 5 | 5 |
| supervivientes | 0 | 0 |
| inválidas (no compilan o rompen el arnés) | 0 | 0 |
| **total** | **5** | **5** |

Las cuatro campañas del 658 quedan con al menos una fila de auditoría, y la quinta
—C-02, R13— se sumó en el 672. Mutaciones que no muerden: **ninguna**; las cuatro
que el 658 observó siguen vivas.

## Cruce de `cobertura-mutacion.ps1`

Las cinco filas se contaron y el cruce queda completo: la cifra viva de suites
sin auditoría baja a 0.

`text
pwsh -NoProfile -File <repo>-worktrees\ors-mutacion-4\tools\cobertura-mutacion.ps1
== Inventario del runner
   suites:  165
   pruebas (filas de --list-tests): 1205
== Auditoria
   suites con auditoria: 165 / 165
   suites sin auditoria: 0
   pruebas auditadas: 495 de 1205 (41,1 %)
   veredictos (filas): muerde 781 | diente corto 8 | no muerde 23 | sin clasificar 12
== Cierre del recuento
   495 auditadas + 710 en suites auditadas sin auditar + 0 en suites sin auditar = 1205   [OK]
== Suites sin auditoria (0), orden alfabetico
`
