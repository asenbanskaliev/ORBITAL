# Ítem 625 — cifras vencidas del premio en `COBERTURA-PIEZAS.md`
los ítems 398 y 400, con el valor viejo tachado y el ítem que las cerró, más la
cuenta del premio medida hoy.

`COBERTURA-PIEZAS.md` no es superficie de esta unidad y arrastra la misma cuenta
vencida (196 créditos, 6 113 de catálogo, 26 aterrizajes). Medición viva del
01/12/2026 con el script de su §«El catálogo completo cuesta 26 aterrizajes»,
corrido con rutas absolutas sobre este worktree:

piezas=30 sueltas=16/3222 mejoras=6/2900 total=6122 premio=198 aterrizajes=25

Y la comprobación por prueba, que fija los mismos seis números en aserciones:

dotnet test <repo>-worktrees\ors-piezas-vencidas\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~PremioDeMision"

Correctas! - Con error:     0, Superado:     2, Omitido:     0, Total:     2, Duración: 128 ms - Ors.Core.Tests.dll (net8.0)

Los valores multilínea van con una clave `antes:` / `despues:` por línea, en
orden, para que no haya que adivinar los saltos de línea.

archivo: analisis/COBERTURA-PIEZAS.md
donde: nota de vigencia del encabezado, líneas 22-26
antes: > completo cuesta 6113 créditos —3213 de piezas sueltas más 2900 de mejoras— y,
antes: > descontados los 1200 iniciales, son 26 aterrizajes de 196; la medición y su
antes: > comando están en «Carrera». Los ítems 93, 94 y 120 de `TODO.md` están cerrados:
antes: > el comentario de `CareerRules.MissionReward` (`CareerRules.cs:187-192`) ya dice
antes: > 26 aterrizajes y `CareerTests.cs:217` fija 26 en la aserción.
despues: > completo cuesta 6122 créditos —3222 de piezas sueltas más 2900 de mejoras— y,
despues: > descontados los 1200 iniciales, son 25 aterrizajes de 198 (ítem 625: eran 6113,
despues: > 26 y 196 antes de las once masas del ítem 398); la medición y su comando están
despues: > en «Carrera». La prueba fija la cuenta entera: 198 (`CareerTests.cs:205`), 3222,
despues: > 2900, 4922 y 25 (`CareerTests.cs:238-241`). El comentario de
despues: > `CareerRules.MissionReward` (`CareerRules.cs:183-192`) quedó vencido en 196 y 26
despues: > y es de otra unidad (`src/`).
comando: dotnet test...\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~PremioDeMision"

archivo: analisis/COBERTURA-PIEZAS.md
donde: tabla «Resumen por frente», fila «Carrera (se puede obtener)», línea 33
antes: | Carrera (se puede obtener) | 30 | 0 | 0 (26 aterrizajes para el catálogo) | 30 |
despues: | Carrera (se puede obtener) | 30 | 0 | 0 (25 aterrizajes para el catálogo) | 30 |
comando: el script de §«El catálogo completo cuesta…»; salida `aterrizajes=25`

archivo: analisis/COBERTURA-PIEZAS.md
donde: título y párrafo de §«El catálogo completo cuesta 26 aterrizajes», líneas 141-149
antes: ### El catálogo completo cuesta 26 aterrizajes (medido el 29/11/2026)
antes: Con la compuerta de mejoras, el catálogo completo no se mide sumando los precios
antes: de las 25 piezas no iniciales: las 9 que entrega el árbol no se compran sueltas y
antes: hay que pagar su mejora. La medición sobre `PartCatalog` y `UpgradeTree` de este
antes: árbol da **3213 créditos de piezas sueltas + 2900 de mejoras = 6113**; menos los
antes: 1200 de `StartingFunds` (`CareerRules.cs:52`) quedan **4913**, que a 196 por
antes: aterrizaje (`CareerRules.cs:198-216`) son **26 aterrizajes**
antes: (`ceil(4913 / 196) = 26`; 25 aterrizajes dan 4900 y faltan 13).
despues: ### El catálogo completo cuesta 25 aterrizajes (medido el 01/12/2026, ítem 625)
despues: Con la compuerta de mejoras, el catálogo completo no se mide sumando los precios
despues: de las 25 piezas no iniciales: las 9 que entrega el árbol no se compran sueltas y
despues: hay que pagar su mejora. La medición sobre `PartCatalog` y `UpgradeTree` de este
despues: árbol da **3222 créditos de piezas sueltas + 2900 de mejoras = 6122**; menos los
despues: 1200 de `StartingFunds` (`CareerRules.cs:54`) quedan **4922**, que a 198 por
despues: aterrizaje (`CareerRules.cs:200-218`) son **25 aterrizajes**
despues: (`ceil(4922 / 198) = 25`; 24 aterrizajes dan 4752 y faltan 170).
comando: dotnet test...\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~PremioDeMision"

archivo: analisis/COBERTURA-PIEZAS.md
donde: «Salida observada» del script, línea 188
antes: sueltas=3213 mejoras=2900 total=6113 premio=196 aterrizajes=26
despues: sueltas=3222 mejoras=2900 total=6122 premio=198 aterrizajes=25
comando: el bloque powershell inmediatamente anterior, con las rutas de este worktree

archivo: analisis/COBERTURA-PIEZAS.md
donde: sección «Carrera», líneas 222-224
antes: la línea `Fondos:` (`Hud.Telemetry.cs:171-172`, `Main.cs:444`). Con 26 aterrizajes se
antes: compra el catálogo completo: **0 piezas inalcanzables por reglas y 0 por
antes: presupuesto**.
despues: la línea `Fondos:` (`Hud.Telemetry.cs:171-172`, `Main.cs:444`). Con 25 aterrizajes se
despues: compra el catálogo completo: **0 piezas inalcanzables por reglas y 0 por
despues: presupuesto**.
comando: el script de §«El catálogo completo cuesta…»; salida `aterrizajes=25`

archivo: analisis/COBERTURA-PIEZAS.md
donde: deuda 2 del cierre, líneas 388-398
antes: 2. **CORREGIDA (29/11/2026, ítem 245) — Techo de 1200 contra 6113: 26
antes:    aterrizajes.** Ya no es un hueco: con los ingresos del punto 1, el catálogo
antes:    completo —3213 de piezas sueltas más 2900 de mejoras— se compra en 26
antes:    aterrizajes de 196 (medición en «Carrera»). El pendiente que quedaba —el
antes:    comentario y la prueba que fijaban 19— lo cerró el ítem 120 de `TODO.md`
antes:    (`- [x] 120`, `TODO.md:256`): el comentario de `CareerRules.MissionReward` ya
antes:    dice «26 aterrizajes a 196 por vuelo» y llama «optimista» a la cifra de 19
antes:    (`src/Ors.Core/Career/CareerRules.cs:189-191`), y
antes:    `PremioDeMision_CubreElCatalogoRestanteEnVuelosFinitos`
antes:    (`tests/Ors.Core.Tests/CareerTests.cs:198`) fija 3_213 + 2_900 − 1_200 en 26
antes:    vuelos (`:214-217`).
despues: 2. **REABIERTA Y RECERRADA (01/12/2026, ítem 625) — Techo de 1200 contra
despues:    6122: 25 aterrizajes.** Las once masas del ítem 398 movieron los precios y
despues:    con ellos el premio: el catálogo completo —3222 de piezas sueltas más 2900
despues:    de mejoras— se compra en 25 aterrizajes de 198 (medición en «Carrera»). La
despues:    prueba `PremioDeMision_CubreElCatalogoRestanteEnVuelosFinitos`
despues:    (`tests/Ors.Core.Tests/CareerTests.cs:222`) fija 3_222 + 2_900 − 1_200 en 25
despues:    vuelos (`:238-241`) y `PremioDeMision_EsElPromedioDeLasPiezasQueLaCarreraNoTrae`
despues:    (`:194`) fija el premio en 198 (`:205`). El comentario de
despues:    `CareerRules.MissionReward` (`CareerRules.cs:183-192`) sigue diciendo 196,
despues:    6 113 y 26: es una cifra vencida en `src/`, de otra unidad.
comando: dotnet test...\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~PremioDeMision"

archivo: analisis/COBERTURA-PIEZAS.md
donde: «Key Learnings», líneas 557-561
antes: - La carrera ya tiene ingresos: `FlightIncome.Observe` paga 196 por aterrizaje
antes:   después de un despegue de 1000 m, y el HUD muestra `Fondos:`. El catálogo
antes:   completo —3213 de piezas sueltas más 2900 de mejoras— cuesta 6113 y son 26
antes:   aterrizajes; la cifra de 19 contaba solo precios de pieza. El comentario de
antes:   `CareerRules.MissionReward` y `CareerTests.cs:217` ya dicen 26 (ítem 120).
despues: - La carrera ya tiene ingresos: `FlightIncome.Observe` paga 198 por aterrizaje
despues:   después de un despegue de 1000 m, y el HUD muestra `Fondos:`. El catálogo
despues:   completo —3222 de piezas sueltas más 2900 de mejoras— cuesta 6122 y son 25
despues:   aterrizajes; la cifra de 19 contaba solo precios de pieza y la de 26 usaba el
despues:   premio viejo de 196. Las dos cifras vivas las fija `CareerTests.cs:205` y
despues:   `:238-241` (ítem 625).
comando: dotnet test...\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~PremioDeMision"
