# Pruebas con dientes: tercera tanda de banderas de escena

Auditoría por mutación de las tres banderas que el ítem 183 dejó pendientes:
`--autotest`, `--moon-test` y `--base-test`. Se aplicó una mutación mínima en
producción, se recompiló con `dotnet build Ors.slnx`, se corrió **sólo** esa
bandera con `--headless --path game --quit-after 200000 -- <bandera>` y se anotó
la línea que la delata; después se restauró y se confirmó `OK`. **Muerden las
tres de tres.**

## Tabla

| # | bandera | mutación (archivo:línea) | corrida | veredicto |
|---|---------|--------------------------|---------|-----------|
| 1 | `--autotest` | `src/Ors.Core/Parts/PartCatalog.cs:199`: `Thrust = 120` → `1` en `engine_hawk`; la primera etapa no despega | `AUTOTEST fase=PitchOver etapa=0 altura=1505 velocidad=0` / `AUTOTEST FALLIDO`, exit 1 | **Muerde** |
| 2 | `--moon-test` | `src/Ors.Core/Physics/FlightSimulator.cs:1235`: `const double entryMargin = 0.999` → `0.0`; nunca se entra en la esfera de influencia de un cuerpo hijo (la Luna) | `MOONTEST fase=Aborted cuerpo=Earth altura=10446818 excentricidad=0,9272 viaje_h=38,2` / `MOONTEST FALLIDO`, exit 1 | **Muerde** |
| 3 | `--base-test` | `src/Ors.Core/Physics/BaseRules.cs:174`: `simulator.Vessel.IsAnchored = true` → `false` en `Anchor`; la acción se acepta pero no ancla | `BASETEST anclar accion=True anclada=False zona="Anclar base" motivo="" ok=False` / `BASETEST FALLIDO`, exit 1 | **Muerde** |

## Las que no muerden

Ninguna. Las tres mutaciones producen `FALLIDO` con código 1 y la salida nombra
el efecto roto, así que no falta ninguna aserción.

## Corrida sana (árbol restaurado, exit 0)

`text
AUTOTEST fase=Done etapa=1 altura=100006 velocidad=1523
AUTOTEST apoapsis=100023 periapsis=91734 periodo=1678
AUTOTEST OK
MOONTEST fase=Done cuerpo=Moon altura=191213 excentricidad=0,0019 viaje_h=10,9
MOONTEST OK
BASETEST OK
`

## Estado del árbol

Mutaciones restauradas. Los 111 `.cs` de `src/` y `game/Scripts/` (sin `bin/`
ni `obj/`) dan el mismo hash agregado antes y después:
`dbdb9cefd83162ee7ff5b512c26c46103920ccad6a8fe7fefef967ba0a4c39cb`. La suite
de `dotnet test` no se ejecutó. El único archivo nuevo es este informe.

## Key Learnings

- `--autotest` muerde por el empuje: la corrida sana deja `periapsis=91734`
  sobre el umbral de 35 km, y sin despegue el guiado no sale de `Vertical`.
- `--moon-test` ancla el encuentro, no la gravedad: sin entrada a la esfera
  hija el piloto no llega a `BeginCapture` y aborta por vencimiento
  (`fase=Aborted`), con el cuerpo todavía en `Earth`.
- `--base-test` ancla el efecto de la acción, no su aceptación: `accion=True`
  junto a `anclada=False` se delata porque el test compara la bandera y la zona,
  no el resultado devuelto por `Anchor`.
