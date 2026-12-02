# C22-N12 — Reproducción independiente de la corrección

Ítem 737, subitem (a). `analisis/c22/C22-R-REVISION.md` objeta que de `N12` solo
existe la **medición del defecto**, no una reproducción independiente de la
**corrección**. Este documento cierra esa objeción con una mutación, un rojo
pegado, una restitución con SHA-256 y dos corridas verdes. También mide el límite
que el revisor dejó abierto —partidas v5 sin la foto de carrera— y deja la
decisión de producto al propietario.

No se usó Git. Todo se midió en `<repo>-worktrees\ors-c22-banderas` con
Godot 4.7.2 mono `--headless` y `APPDATA` aislado por corrida bajo
`%LOCALAPPDATA%\Temp\opencode\ors737a-*`. Una ventana Godot por
vez; `Get-Process Godot*` devolvió 0 procesos antes y después de cada corrida.

## Dónde está la corrección

| Punto | Archivo:línea | Papel |
| --- | --- | --- |
| Condición que enciende la marca al cargar | `game/Scripts/FlightIncome.cs:138` | `if (careerMissionsAtSave is int saved && _career.CompletedMissions > saved)` |
| Método completo | `game/Scripts/FlightIncome.cs:132-142` | `MarkLandingPaidIfCareerAdvanced`: compara la foto del archivo con la carrera y marca el vuelo cargado como ya cobrado |
| Consumo de la marca al aterrizar | `game/Scripts/FlightIncome.cs:97-112` | si `flight.LandingPaid`, la consume sin pagar; si no, paga `CareerRules.MissionReward` y la enciende |
| Marca que viaja con la partida | `src/Ors.Core/Persistence/SaveGame.cs:280` | `int? CareerMissions`, opcional, nulo = «el archivo no lo dice» |
| Versión del formato | `src/Ors.Core/Persistence/SaveGame.cs:550` | `CurrentVersion = 6` |
| Llamada al continuar | `game/Scripts/Main.cs:336` | `_income.MarkLandingPaidIfCareerAdvanced(loaded, careerMissionsAtSave)` |
| Llamada al cargar con `F9` | `game/Scripts/Main.cs:4611` | `_income.MarkLandingPaidIfCareerAdvanced(loaded.Vessels[0], loaded.CareerMissions)` |
| Prueba pública del caso | `game/Scripts/SelfTest.C22.cs:292-450` | `C22ReloadDoesNotPayAgain`: guarda en el aire, aterriza, recarga y vuelve a aterrizar; imprime `n12` y `n12b` |

La corrección es la conjunción de dos mitades: la marca `LandingPaid` tiene que
sobrevivir al guardado (`SaveGame.cs:263`) y la carga tiene que encenderla cuando
la carrera avanzó después del archivo. Neutralizar la condición de `:138` deja el
defecto anterior intacto sin tocar nada más.

## Comandos

Build y suite, desde la raíz del worktree:

`text
dotnet build <repo>-worktrees\ors-c22-banderas\Ors.slnx
dotnet test <repo>-worktrees\ors-c22-banderas\Ors.slnx
`

Escena, con `APPDATA` propio y sin ventana:

`text
$env:APPDATA = '%LOCALAPPDATA%\Temp\opencode\ors737a-<caso>'
%LOCALAPPDATA%\Programs\Godot\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe --headless --path <repo>-worktrees\ors-c22-banderas\game res://Scenes/Main.tscn -- --c22-test
`

## A. Defecto reproducido: la corrección neutralizada

Antes de tocar el archivo:

`text
SHA-256 game/Scripts/FlightIncome.cs = 5E46AB5709CBBDA99E2CA986C259FE9F64D251C06E2013A62C9152FA9E779DB7
`

Mutación temporal, una sola línea, en `game/Scripts/FlightIncome.cs:138`:

`text
antes:   if (careerMissionsAtSave is int saved && _career.CompletedMissions > saved)
después: if (careerMissionsAtSave is int saved && _career.CompletedMissions > int.MaxValue)
`

Con la mutación aplicada, el archivo quedó en
`4AE05C1552ECC144C02373142C12198778E89DEFC89AB3EDDCE83476C173A0E2`. El build
compiló sin advertencias ni errores. Salida literal de `--c22-test`:

`text
C22TEST p5 listo=True acelerador=0,000->0,187->0,152 eje=0,187/0,152 giro_a=1 eje_a=1 giro_d=-1 eje_d=-1 suelto=True ok=True
C22TEST p9 antes=True pasos=2 pasos_disco=2 archivo=True partida=True aviso_guarda=True ok=True
C22TEST n8 amerizar modo=Splashed premio=198 esperado=198 saldo=1398 misiones=1 impacto=23,94 ok=True
C22TEST n12 guardar=True cargar=True naves=1 premio1=198 saldo1=1398 premio2=198 saldo2=1596 vuelve_a_cobrar=True ok=False
C22TEST n12b guardar=True cargar=True premio3=198 saldo3=1794 misiones=3 vuelve_a_cobrar=True ok=False
C22TEST FALLIDO
CODIGO=1
`

La línea `n12` muestra el defecto anterior en las dos mitades: la partida
recargada paga otra vez (`premio2=198`, saldo `1398`→`1596`) y la mitad con
guardado intermedio también (`premio3=198`, saldo `1794`, `misiones=3`). El
literal coincide con el rojo histórico de `analisis/cambios/712-f9-no-recobra.md:26-27`,
que hasta ahora era la única medición del defecto.

Restitución: se repuso la expresión original y el hash volvió de
`4AE05C1552ECC144C02373142C12198778E89DEFC89AB3EDDCE83476C173A0E2` a
`5E46AB5709CBBDA99E2CA986C259FE9F64D251C06E2013A62C9152FA9E779DB7`, idéntico al
previo.

## B. Corrección reproducida: código tal como está

Restituido el archivo, con el hash de vuelta en el valor original:

`text
C22TEST p5 listo=True acelerador=0,000->0,184->0,153 eje=0,184/0,153 giro_a=1 eje_a=1 giro_d=-1 eje_d=-1 suelto=True ok=True
C22TEST p9 antes=True pasos=2 pasos_disco=2 archivo=True partida=True aviso_guarda=True ok=True
C22TEST n8 amerizar modo=Splashed premio=198 esperado=198 saldo=1398 misiones=1 impacto=23,94 ok=True
C22TEST n12 guardar=True cargar=True naves=1 premio1=198 saldo1=1398 premio2=0 saldo2=1398 vuelve_a_cobrar=False ok=True
C22TEST n12b guardar=True cargar=True premio3=0 saldo3=1398 misiones=1 vuelve_a_cobrar=False ok=True
C22TEST OK
CODIGO=0
`

Repetida al final del trabajo, después de todas las restituciones, para que la
evidencia verde corresponda al árbol definitivo:

`text
C22TEST p5 listo=True acelerador=0,000->0,182->0,153 eje=0,182/0,153 giro_a=1 eje_a=1 giro_d=-1 eje_d=-1 suelto=True ok=True
C22TEST p9 antes=True pasos=2 pasos_disco=2 archivo=True partida=True aviso_guarda=True ok=True
C22TEST n8 amerizar modo=Splashed premio=198 esperado=198 saldo=1398 misiones=1 impacto=23,94 ok=True
C22TEST n12 guardar=True cargar=True naves=1 premio1=198 saldo1=1398 premio2=0 saldo2=1398 vuelve_a_cobrar=False ok=True
C22TEST n12b guardar=True cargar=True premio3=0 saldo3=1398 misiones=1 vuelve_a_cobrar=False ok=True
C22TEST OK
CODIGO=0
`

Suite en el árbol restituido:

`text
dotnet test <repo>-worktrees\ors-c22-banderas\Ors.slnx
Correctas! - Con error:     0, Superado:  1286, Omitido:     0, Total:  1286, Duración: 6 s - Ors.Core.Tests.dll (net8.0)
`

El par defecto/corrección queda medido por la misma prueba, en el mismo árbol, con
un solo cambio de por medio: la corrección es la que decide entre `premio2=0` y
`premio2=198`.

## C. Límite de v5 sin foto: medido

`analisis/cambios/712-f9-no-recobra.md:13-16` declara que una partida v5 sin el
campo conserva el comportamiento anterior. Eso **no estaba medido**; se midió con
una sonda temporal en `game/Scripts/SelfTest.C22.cs`, restituida después:

1. Se toma el archivo A que la prueba ya escribe con el build actual: vuelo en el
   aire, `CareerMissions` presente y sin `LandingPaid` (todavía no cobró).
2. Se deriva una copia v5 quitando `CareerMissions` y `LandingPaid` (la marca no
   estaba: el vuelo no había cobrado) y bajando `Version` a `5`; el lector acepta
   desde la 1 (`SaveGame.cs:556`).
3. Se carga esa copia con `F9`, se aplica la misma línea de carga y se desciende.

Hash antes y después de la sonda:

`text
SHA-256 game/Scripts/SelfTest.C22.cs con la sonda = 9584EB759171CAA75CE425BFCB74F26E7B9F05AD7452AACB20CE884AB7CE3DDC
SHA-256 game/Scripts/SelfTest.C22.cs restituido     = 342A7ADF7506DE435D7139529598E56EB6401D378E77F58FDE9A26462D276B13
`

El hash restituido coincide con el que ya cita la fila 1 de
`analisis/PRUEBAS-DIENTES-737.md` para este mismo archivo y con el de otro
worktree de la misma rama base (`ors-c22-a-campos`), así que la restitución es
byte a byte, y `Select-String` no encuentra residuos (`legacy`, `n12v5`,
`Sonda temporal`: 0 coincidencias). Salida literal de la sonda:

`text
C22TEST n12 guardar=True cargar=True naves=1 premio1=198 saldo1=1398 premio2=0 saldo2=1398 vuelve_a_cobrar=False ok=True
C22TEST n12b guardar=True cargar=True premio3=0 saldo3=1398 misiones=1 vuelve_a_cobrar=False ok=True
C22TEST n12v5 cargar=True foto=nula premio4=198 saldo4=1596 vuelve_a_cobrar=True
`

Lectura: la carga v5 funciona (`cargar=True`), la foto llega nula (`foto=nula`) y
el aterrizaje vuelve a cobrar (`premio4=198`, saldo `1398`→`1596`). El cobro pasa
por `CareerRules.Award`, que además suma una misión
(`src/Ors.Core/Career/CareerRules.cs:235-236`); el rojo de la sección A lo deja
ver en su propio literal (`misiones=3` tras dos cobros extra). La prueba sigue
dando `ok=True` porque el límite no forma parte de su criterio: es un límite
declarado, no un defecto oculto.

## D. Decisión de producto pendiente (no la tomé)

El revisor pide «decidir si eso es aceptable». Es una decisión del propietario.
Las dos opciones, con su consecuencia medida o deducida del código:

### Opción (a) — Aceptar el límite y documentarlo (statu quo)

Consecuencia medida: una partida v5 sin foto, cargada y aterrizada, vuelve a
cobrar 198 créditos y suma una misión, sin aviso (`premio4=198`, saldo
`1398`→`1596`). Solo alcanza archivos escritos por una compilación anterior a la
6; el primer guardado con el build actual escribe v6 con la foto y el límite
desaparece. Para que ocurra, el jugador tiene que haber cobrado un aterrizaje
**después** de guardar y después recargar ese archivo v5. Nadie pierde progreso:
el error va a favor del jugador.

### Opción (b) — Cerrar el límite: «sin foto» equivale a «la carrera pudo avanzar»

Consecuencia: la carga tendría que marcar el vuelo como ya cobrado cuando
`CareerMissions` es nulo. Eso arregla el crédito de más, pero cualquier partida
v5 cargada **con un aterrizaje real por delante** se quedaría sin sus 198
créditos y sin su misión, porque el archivo nunca declaró la foto y no hay forma
de distinguir los dos casos. Se cambia un defecto de crédito de más por un
defecto de crédito de menos sobre partidas legítimas. Variante (b2): subir
`FirstSupportedVersion` a 6 (`SaveGame.cs:556`) rechaza las v5; el jugador pierde
la partida en el aire salvo que exista un mensaje y un camino de migración.

### Recomendación

(a). El caso solo alcanza archivos heredados, se cura con el siguiente guardado y
su costo máximo es crédito ficticio; (b) castiga partidas legítimas y (b2) rompe
la carga de partidas ya escritas. Si el propietario quiere reducir el caso sin
elegir (b), la mitigación barata es un aviso de HUD al cargar una partida cuya
foto es nula, sin cambiar la economía ni el criterio de la prueba.

## Lo no medido

- **NO_MEDIDO — puerta completa.** No se ejecutó `tools/verify.ps1` en este
  worktree. Causa: el alcance de (a) es `N12`, la puerta corre 31 escenas y su
  cruce contra `README.md` ya es rojo por la cifra de escenas
  (`analisis/PRUEBAS-DIENTES-737.md:117-124`), y la superficie de escritura de
  esta unidad no incluye `analisis/ejecuciones/`. Se ejecutaron el build, la
  suite y la escena `--c22-test` por separado y con sus literales pegados.
- **NO_MEDIDO — camino «continuar».** `Main.cs:336` aplica la misma línea al
  arrancar desde una partida guardada, pero `--c22-test` solo ejercita `F9`
  (`Main.cs:4611`). No se agregó una escena para el arranque.
- **NO_MEDIDO — v5 escrita por un binario v5.** La v5 se derivó del archivo v6
  quitando los dos campos y bajando `Version`. Causa: no hay binario anterior en
  el árbol para producir el archivo con sus bytes reales.
- **NO_MEDIDO — con ventana.** Todas las corridas fueron `--headless`; no se
  midió entrada de teclado físico.

## Key Learnings

- Un defecto medido y su corrección medida no son la misma evidencia: hizo falta
  neutralizar la condición de carga para ver el rojo y restituirla con hash para
  ver el verde.
- El límite de compatibilidad no era una nota de documentación: tiene un literal
  propio (`n12v5... premio4=198 vuelve_a_cobrar=True`) y un costo concreto, 198
  créditos y una misión por recarga de un archivo v5.
- La sonda de medición también es una mutación: se restituye con hash y se
  verifica contra otro worktree, no de memoria.
