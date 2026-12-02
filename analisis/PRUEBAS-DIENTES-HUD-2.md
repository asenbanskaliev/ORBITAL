# Pruebas con dientes: las tres líneas nuevas del HUD (tanda 2)

Auditoría por mutación de las tres líneas del HUD que se agregaron después de
`PRUEBAS-DIENTES-HUD.md` y que nunca se habían neutralizado desde producción:
`HUDTEST ancho peor=`, `HUDTEST acople aviso=` y `HUDTEST carenado... aplicada=`.

Método por línea: mutación mínima en el código de producción, recompilación
(`dotnet build Ors.slnx`), corrida sólo de `--hud-test`, registro de la línea que
delata, restauración y corrida final en `HUDTEST OK`. La compilación no dio
errores ni advertencias en ninguna corrida. La prueba es `SelfTest.RunHudTest`
(`game/Scripts/SelfTest.Hud.cs`); no se ejecutó la suite del núcleo.

## Resumen

**Dos de las tres muerden con la mutación pedida.** La línea del ancho no tiene
regla de producción que mutar: el tope de 1000 px es una constante declarada
dentro del autotest (`SelfTest.Hud.cs:1290`), no una regla del HUD. Subirla a
2000 deja la corrida verde por construcción. El tope sí detecta un
ensanchamiento real del texto del HUD, como muestra la mutación complementaria.

| # | Línea | Mutación (archivo:línea) | Corrida | Veredicto |
|---|-------|--------------------------|---------|-----------|
| 1 | `HUDTEST ancho peor=` (tope 1000) | `game/Scripts/SelfTest.Hud.cs:1290`: `const int HudWidthCap = 1000;` → `= 2000;` (única definición del tope; no existe en producción) | `HUDTEST ancho peor=826/1280 tope=2000 margen=1174 ok=True` → `HUDTEST OK`, salida 0 | **SIGUIÓ VERDE** |
| 1b | complemento de 1 | `game/Scripts/Hud.Telemetry.cs:456-457`: se agrega `   cola de ancho para la prueba` a las dos variantes de `state` de la torre (ensancha el peor caso real) | `HUDTEST ancho peor=1077/1280 tope=1000 margen=-77 ok=False` → `HUDTEST FALLIDO`, salida 1 | **Muerde** (el tope mide el texto de producción) |
| 2 | `HUDTEST acople aviso=` | `game/Scripts/Hud.Marks.cs:165`: `=> $"Acople con {guestName}: masa {totalMass:0.00} t.";` → `=> "Acoplado.";` | `HUDTEST acople aviso="Acoplado." esperado="Acople con Modulo: masa 0,60 t." consumado=True masa_antes=0,30 masa_despues=0,60 motivo="" viejo="Acoplado." forzado=True ok=False` → `HUDTEST FALLIDO`, salida 1 | **Muerde** |
| 3 | `HUDTEST carenado... aplicada=` | `game/Scripts/Hud.Telemetry.cs:500`: `double separation = Sim.FairingSeparationSpeed;` → `FairingSplit.SeparationSpeed(1.0);` | `HUDTEST carenado puesto="Carenado: 1 puesto   separa a 2,00 m/s" separado="Carenado: separado   se separo a 2,00 m/s" default="Carenado: 1 puesto   separa a 2,00 m/s"... aplicada=True forzado=True restaurado=True ok=False` → `HUDTEST FALLIDO`, salida 1 | **Muerde** (por las celdas `puesto=`/`separado=`, no por `aplicada=`) |

## Detalle por línea

### 1. Ancho: el tope vive en la prueba

- **No hay regla de producción que mutar.** `HudWidthCap` sólo existe en
  `SelfTest.Hud.cs:1290`; el HUD no impone ancho máximo (no hay
  `CustomMinimumSize`, `Mathf.Min` ni recorte en `game/Scripts/Hud*.cs`). La
  mutación pedida —subir el tope— cae forzosamente en el autotest, y una prueba
  que compara contra su propia constante no puede fallar por eso.
- **Aserción que falta**: el tope debería ser una regla de producción (o, como
  mínimo, derivarse del viewport con un margen documentado y no de un literal
  de la propia prueba). Hoy `widthOk = worstWidth <= HudWidthCap` sólo prueba
  que `826 <= 1000`.
- **Lo que sí cubre**: con el tope en 1000, un ensanchamiento del texto
  producido por el HUD se detecta. La mutación complementaria (una cola de 29
  caracteres en la línea de la torre, que es el peor caso) llevó el peor ancho
  a 1077 y delató con `margen=-77 ok=False`. El margen real hoy es 174 px.

### 2. Aviso de acople: muerde por el texto exacto

- **Regla**: `DockedNotice` arma `Acople con <invitada>: masa <resultante> t.`
  (`Hud.Marks.cs:164-165`) y el vuelo lo publica por `hud.ShowMessage`
  (`Main.cs:1308`).
- **Qué la delata**: `dockNoticeShown` compara el texto del mensaje con
  `dockExpectedNotice`, que usa la masa del anfitrión después de
  `VesselMerge.TryMerge`. Al volver al texto viejo, `aviso="Acoplado."` contra
  `esperado="Acople con Modulo: masa 0,60 t."` da `ok=False`. El rojo local
  (`viejo=`) no lo tapa: también devuelve `"Acoplado."` y `forzado` sigue en
  `True` porque la masa de antes (0,30 t) sigue siendo menor.
- No falta aserción: la comparación es de texto literal, que es lo que el
  jugador ve.

### 3. Carenado: muerde por las celdas; `aplicada=` no es la que delata

- **Regla**: la línea lee la velocidad efectiva del simulador
  (`Hud.Telemetry.cs:500`) y la formatea en las dos variantes: `separa a X m/s`
  y `se separo a X m/s`.
- **Qué la delata**: con la lectura fijada en `FairingSplit.SeparationSpeed(1.0)`
  las dos celdas dicen `2,00 m/s` mientras `fairingSpeed` (perilla en 2,0) vale
  4,00; fallan `fairingAttachedShown` y `fairingSeparatedShown` y el cierre es
  `HUDTEST FALLIDO`.
- **Observación**: `aplicada=True` no cambia. `fairingSpeedApplied`
  (`SelfTest.Hud.cs:861-866`) compara la velocidad de los escombros con
  `fairingSim.FairingSeparationSpeed`, no con el texto del HUD; es una medición
  independiente y correcta, pero el campo `aplicada=` no delata una lectura
  equivocada del HUD. La cadena queda cubierta por transitividad (celdas contra
  propiedad, escombros contra propiedad); si se quiere que `aplicada=` sea el
  delator, la aserción que falta es comparar el número de la celda `separado=`
  contra la velocidad real de los escombros.
- `restaurado=True` con la mutación es correcto: restaura contra las celdas
  mutadas, que coinciden entre sí.

## Restauración

Los 111 `.cs` de `src/` y `game/Scripts/` (sin `obj/` ni `bin/`) tienen el mismo
SHA-256 antes y después; el agregado coincide. Los tres archivos mutados
temporalmente volvieron a su hash de partida.

| Archivo | SHA-256 (antes = después) |
|---------|---------------------------|
| `game/Scripts/Hud.Marks.cs` | `2835D20FFDB0E2F857A5C4F06BE9A89102FD367CD3584AD61D52F0CF62BC7FC2` |
| `game/Scripts/Hud.Telemetry.cs` | `A18E235EF6DE2FA34D3F07E8B727E9088DAF0C4312F149C56BB8F56039CBFAF6` |
| `game/Scripts/SelfTest.Hud.cs` | `FC733CD81315A5296F38F6DBA4F9951BC640BD826514689C7787F55459F7D591` |
| agregado de los 111 `.cs` | `9436E990851E4365B3D674FC2D528563AF9C341065E2E698E305E13AE1119A86` |

El agregado se tomó concatenando, en orden alfabético de ruta, la línea
`<SHA-256>  <ruta relativa>` de cada archivo y aplicando SHA-256 al texto UTF-8.

La corrida final, ya restaurada y recompilada, terminó en `HUDTEST OK` con
código de salida 0, con `ancho`, `torre`, `carenado` y `acople aviso` en `ok=True`.

## Evidencia

`text
dotnet build Ors.slnx: Compilación correcta. 0 Advertencia(s) 0 Errores
--headless --path game --quit-after 200000 -- --hud-test (base): EXIT=0
  HUDTEST ancho peor=826/1280 tope=1000 margen=174 ok=True
  HUDTEST OK

mutación 1 (SelfTest.Hud.cs:1290, tope 2000): EXIT=0
  HUDTEST ancho peor=826/1280 tope=2000 margen=1174 ok=True
  HUDTEST OK

mutación 1b (Hud.Telemetry.cs:456-457, cola de ancho): EXIT=1
  HUDTEST ancho peor=1077/1280 tope=1000 margen=-77 ok=False
  HUDTEST FALLIDO

mutación 2 (Hud.Marks.cs:165, "Acoplado."): EXIT=1
  HUDTEST acople aviso="Acoplado." esperado="Acople con Modulo: masa 0,60 t." consumado=True masa_antes=0,30 masa_despues=0,60 motivo="" viejo="Acoplado." forzado=True ok=False
  HUDTEST FALLIDO

mutación 3 (Hud.Telemetry.cs:500, SeparationSpeed(1.0)): EXIT=1
  HUDTEST carenado puesto="Carenado: 1 puesto   separa a 2,00 m/s" separado="Carenado: separado   se separo a 2,00 m/s" default="Carenado: 1 puesto   separa a 2,00 m/s" ancho=397/1280 ancho_separado=397/1280 entra=True falta_sin_pieza=True aplicada=True forzado=True restaurado=True ok=False
  HUDTEST FALLIDO

restaurada: EXIT=0
  HUDTEST ancho peor=826/1280 tope=1000 margen=174 ok=True
  HUDTEST carenado puesto="Carenado: 1 puesto   separa a 4,00 m/s"... aplicada=True... ok=True
  HUDTEST acople aviso="Acople con Modulo: masa 0,60 t."... ok=True
  HUDTEST OK
`

## Key Learnings

- Dos de tres muerden. La del ancho no puede morder la mutación pedida porque el
  tope no existe en producción: una prueba que compara contra su propia
  constante es tautológica aunque el umbral mida texto real.
- El aviso de acople muerde por texto literal contra la masa resultante de
  `VesselMerge.TryMerge`; el rojo local no lo tapa.
- `aplicada=` no es el campo que delata el carenado: la lectura equivocada se ve
  en las celdas `puesto=`/`separado=`, porque `fairingSpeedApplied` compara los
  escombros con el simulador, no con el texto del HUD.
