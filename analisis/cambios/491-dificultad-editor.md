# 491 — la pieza del editor se escala con la dificultad del vuelo que abre

## Problema segun la revision 488

El hallazgo #2 dice que la dificultad de la partida tiene dos lectores: el vuelo
compone con `world.Difficulty` (`Main.cs:466`) y el editor escala cada pieza
nueva con `GameFlow.Settings.Difficulty` (`Editor.cs:2301`). De ahi concluye que
continuar una partida Dificil y construir una nave deja piezas con ISP y masa
seca de Normal dentro de un vuelo Dificil.

## Lo que dice el codigo

Tres hechos, cada uno con su linea:

1. **El editor no escala con el mundo de una partida en curso.** `E` en vuelo
   abandona la partida (`docs/MANUAL.md:141`); `Launch` guarda el diseno, deja
   la nave en `GameFlow.PendingVessel` y cambia a `Main.tscn`
   (`Editor.cs:2328-2329`). `Menu.OnBuild` no toca `StartFromSave`
   (`Menu.cs:265`) y solo `OnContinue` lo pone en verdadero (`Menu.cs:286`), asi
   que la escena de vuelo encuentra `wantsSave = false` (`Main.cs:153`).
2. **El vuelo que el editor abre se compone con los ajustes.** Con
   `wantsSave = false`, `Main._Ready` arma
   `FactoryWorld(false, GameFlow.Settings.Difficulty)` (`Main.cs:158`), que
   devuelve `NewGameWorld(..., difficulty)` (`Main.cs:306-309`), y
   `WorldForStart` entrega ese mundo tal cual porque no se continua
   (`Main.cs:335-340`). El mismo nivel que lee el editor es el que escala los
   planetas de esa partida.
3. **El caso nombrado no tiene diferencia observable.** Normal y Dificil declaran
   los mismos multiplicadores de pieza: `IspMultiplier`, `DryMassMultiplier` y
   `EngineMassMultiplier` valen 1.0 en los dos (`DifficultyPreset.cs:327-330` y
   `:346-350`). Solo Realista cambia ISP y masa seca (`:368-371`).

Conclusion: para la partida que el editor abre, los dos lectores ya leen el mismo
nivel, y el caso "piezas de Normal dentro de un vuelo Dificil" no existe: en
Dificil las piezas son las mismas que en Normal. No se cambia el dueno. Cambiarlo
al mundo de una partida abandonada habria dejado piezas de Realista dentro de una
partida nueva Normal, que es el defecto que el item describe al reves.

## Que queda medido

`Editor.ReportPartDifficulty` (linea nueva de `--editor-test`) pone la preferencia
en Realista **en memoria** (no la guarda), coloca por `Place` un motor y un
tanque, y compara cada numero con
`DifficultyPresets.For(Main.FactoryWorld(wantsSave: false,...).Difficulty)`. El
nivel se restaura en el `finally`. El control negativo `separa` exige que los
numeros del preset difieran de los del catalogo: sin eso, la linea podria pasar
midiendo el catalogo.

## Mediciones

Codigo sin mutar:

`text
EDITORTEST dificultad ajustes=Realistic vuelo=Realistic motor=engine_hawk isp=360/360 motor_masa=1,75/1,75 tanque_masa=0,5/0,5 catalogo_isp=240 catalogo_tanque=2 escalada=True separa=True ok=True
EDITORTEST OK
exit=0
`

Mutacion A, `Scaled` a `DifficultyPresets.For(Difficulty.Normal)`: cae.

`text
EDITORTEST dificultad ajustes=Realistic vuelo=Realistic motor=engine_hawk isp=240/360 motor_masa=3,5/1,75 tanque_masa=2/0,5 catalogo_isp=240 catalogo_tanque=2 escalada=False separa=True ok=False
EDITORTEST FALLIDO: dificultad de la pieza: no se escala con la del vuelo que abre el editor
exit=1
`

Mutacion B, `Scaled` a `DifficultyPresets.For(Difficulty.Hard)`: cae igual, y la
linea sale identica a la de Normal (`isp=240/360`). Es la prueba de que "leer la
dificultad de la partida" no distingue Dificil de Normal en las piezas y de que la
premisa del hallazgo #2 no se puede medir con Dificil.

## Hallazgo abierto, fuera de la superficie de esta unidad

La copia escalada no viaja al archivo: el diseno guarda solo el identificador
(`VesselDesignStore.cs:44`) y la partida tambien (`SaveGame.cs:602`); al releer,
la definicion vuelve del catalogo (`VesselDesignStore.cs:96`, `SaveGame.cs:919`).
Una partida Realista pierde el ISP y la masa seca de sus piezas en cuanto se
recarga, por `F9` o al continuar. Arreglarlo pide `src/Ors.Core/Persistence/`,
que esta unidad no toca. El comentario de `Scaled` que afirmaba lo contrario
quedo corregido.

## Fragmento de documentacion

`text
archivo: PRUEBAS.md
donde: tabla de banderas, fila de `--editor-test`, al final de la lista de lineas
antes: `EDITORTEST ingles_editor barra="<linea de estado en ingles>"`, `EDITORTEST medidas_pantalla paleta_ancho=<n>/<viewport> paleta_alto=<n>/<viewport> paleta_margen=<px> status_ancho=<n>/<viewport> status_alto=<n>/<viewport> status_margen=<px> entra=<bool>` |
despues: `EDITORTEST ingles_editor barra="<linea de estado en ingles>"`, `EDITORTEST medidas_pantalla paleta_ancho=<n>/<viewport> paleta_alto=<n>/<viewport> paleta_margen=<px> status_ancho=<n>/<viewport> status_alto=<n>/<viewport> status_margen=<px> entra=<bool>`, `EDITORTEST dificultad ajustes=<nivel> vuelo=<nivel> motor=<id> isp=<n>/<n> motor_masa=<n>/<n> tanque_masa=<n>/<n> catalogo_isp=<n> catalogo_tanque=<n> escalada=<bool> separa=<bool> ok=<bool>` |
comando: Godot --headless --path game res://Scenes/Editor.tscn -- --editor-test
`

`text
archivo: PRUEBAS.md
donde: seccion «Que cuenta cada campo de `--editor-test`», despues del vineta de `ficha_deltav`
antes: `EDITORTEST FALLIDO: ficha de pieza: falta el delta-v propio o aparece una cifra donde no hay propelente`.
despues: `EDITORTEST FALLIDO: ficha de pieza: falta el delta-v propio o aparece una cifra donde no hay propelente`.
  - `dificultad`: la regla con la que el editor escala la pieza nueva. `ajustes` es
    `GameFlow.Settings.Difficulty` y `vuelo` la dificultad del mundo que arma
    `Main.FactoryWorld` para la partida que ese editor abre; `motor` e `isp`/`motor_masa`,
    y `tanque_masa`, comparan la pieza colocada con `DifficultyPresets.For(vuelo).Apply`
    del catalogo; `catalogo_isp`/`catalogo_tanque` son los numeros sin escalar y
    `escalada`/`separa` exigen que el preset se haya aplicado y que difiera del catalogo.
    La preferencia se pone en Realista en memoria y se restaura: la linea no escribe
    `ajustes.json`. Entra en el veredicto: con la escala leyendo otro nivel,
    `--editor-test` cierra con
    `EDITORTEST FALLIDO: dificultad de la pieza: no se escala con la del vuelo que abre el editor`.
comando: Godot --headless --path game res://Scenes/Editor.tscn -- --editor-test
`

No cambia el recuento de la suite del nucleo: la regla vive en la escena y no hay
caso nuevo en `tests/Ors.Core.Tests/`.
