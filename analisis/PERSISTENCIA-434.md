# Persistencia 434 — re-verificación de C10

Auditoría de solo lectura sobre `<repo>-worktrees\ors-persistencia-434` (30/11/2026).
Comprueba los cuatro bloques que el guardado ganó después de cerrar C10
(`World` 411, `GravityRing` y `VesselSave.Crew` 418, `Tutorials` 423) y los
ajustes que ganó (`Fullscreen`/`Resolution` 410, `UiLanguage` 413, mapa de
teclas 407). Sin cambios de código ni pruebas nuevas.

## 1. Ida y vuelta por bloque

| Bloque | Con valor → releído | Sin bloque → fábrica | Compatibilidad | Veredicto |
|---|---|---|---|---|
| `World` (411) | `WORLDTEST 4 dificultad=Hard semilla=4242 releida=Hard/4242... ok=True` | `UnaPartidaSinMundo_LeeElMundoPorDefecto` (Normal/semilla 0); sonda: `vieja:ReadWorld => OK dif=Normal semilla=0` | Partida v2 sin bloque abre: `vieja:Load => OK cuerpo=Earth piezas=1` | **defecto en la ruta de flota** (§5, D1) |
| `GravityRing` (418) | `GravityRingTests` 347-354 (ω, pedido y frenado); sonda de flota: `cargado omega=0.6283 pedido=True frenando=False` | `UnaPartidaSinElGiroDelAnillo_AbreConElAnilloQuieto` (`GravityRingTests.cs:386-388`) | Sin bloque abre con anillo quieto; un anillo nunca tocado no escribe bloque (`:394-397`) | correcto |
| `VesselSave.Crew` (418) | `ElTripulanteAfuera_SobreviveAlGuardadoConSuOxigeno` (`CrewEvaTests.cs:282`); sonda: `crew-cargada miembros=1 nombre=Ana oxigeno=900 estado=Inside` | `UnaPartidaSinTripulacion_CargaConElRosterVacio` (`CrewEvaTests.cs:330`) | Sin bloque, roster vacío; en flota viaja por nave (`Crew_de_la_nave_1 miembros=1... nave2_miembros=0`) | correcto |
| `Tutorials` (423) | `ElProgresoDeTutoriales_ViajaEnLaPartidaYSeRelee`; `SAVETEST 6` | `UnaPartidaSinProgresoDeTutoriales_AbreEnFabrica`; `SAVETEST 6 sin_bloque=0` | En flota vive en el sobre y se relee: `Tutorials_de_la_flota flight=True` | correcto (riesgo declarado en §3) |
| `Fullscreen`/`Resolution` (410) | `GuardarYCargar_ConservaPantallaYResolucion`; sonda: `pantalla=True resolucion=2560x1440` | `UnArchivoSinCamposDeVideo_ConservaLoDemas`; sonda: `volumen=0.35 pantalla=False resolucion=1280x720 idioma=Spanish` | Archivo viejo conserva el resto y estrena fábrica | correcto |
| `UiLanguage` (413) | `ElIdiomaElegido_SeGuardaYSeReleeDelArchivo`; sonda: `idioma=English` | `UnArchivoSinCamposDeVideo_ConservaLoDemas`; sonda `idioma=Spanish` | Texto o número desconocido cae en español (`UnIdiomaDesconocidoEnElArchivo_CaeEnEspanol`) | correcto |
| Mapa de teclas (407) | `GuardarYCargar_ConservaElRemapeo`; sonda: `T=Z Comma=Comma` | `UnArchivoVacio_LanzaConSuMotivo` + `Load` tolerante (`KeyBindingsStore.cs:89-105`) | Versión desconocida: `FromJson` rechaza, `Load` devuelve fábrica | correcto |

## 2. Escenas (líneas literales)

`Godot_v4.7.2-stable_mono_win64_console.exe --headless --path game -- <bandera>`.

`--save-test` (código de salida 0):

`text
SAVETEST 1 vigente cuerpo=Moon posicion_error=0,000000 dentro=True ok=True
SAVETEST 2 roto archivo_fuera=True cargado_de=Moon cargado_a=Earth dentro=True posicion_error=0,000000 velocidad_error=0,000000 ok=True
SAVETEST 3 vuelo guardado=True/True archivo=True fuera=True combustible_gastado=0,500000 t alejado=954992,89 m etapa=0->1 cargado=True/True combustible_error=0,000000 t posicion_error=0,000000 m tiempo_error=0,000000 s etapa_cargada=0 piezas_pegadas=True borrado=True aviso_carga="Partida cargada." ok=True
SAVETEST 4 tabla otra_tecla=False/False sin_partida=True/False aviso="Todavia no hay ninguna partida guardada (F5 para guardar)." ok=True
SAVETEST 5 danado=True/False naves=nula aviso="No se pudo cargar: La flota guardada no es JSON valido." sin_naves=True/False aviso="No se pudo cargar: La flota guardada no tiene naves." escena_intacta=True ok=True
SAVETEST 6 tutorial nuevo=True guardado=True/True releido=True sin_bloque=0 ok=True
SAVETEST OK
`

`--fleet-test` (código de salida 0):

`text
FLEETTEST 1 abandono empuje=0,0 giro=0,0 traccion=0,0 traslado=0,0 activa=Siguiente lateral=0,000000 m/s giro_medido=0,000000 combustible=0,0000 t caida=3,666/3,666 m/s ok=True
FLEETTEST 2 relevo segunda=Tercera tercera=Control vuelta=Abandonada orden=True limpieza_sigue=True valida=True motivo="" ok=True
FLEETTEST 3 a pie salida=True fuera=True empuje=0,0 giro=0,0 traccion=0,0 traslado=0,0 campos_limpios=True combustible=0,0000 t giro_medido=0,000000 deriva=0,000000 m apoyada=True ok=True
FLEETTEST 4 carga empuje=0,0 giro=0,0 traccion=0,0 traslado=0,0 campos_limpios=True anterior_limpia=True lateral=0,000000 m/s giro_medido=0,000000 combustible=0,0000 t caida=3,666/3,666 m/s ok=True
FLEETTEST 5 mando empuje=0,75 giro=-1,0 traccion=1,0 traslado=1,0 copia_sin_cambios=True ok=True
FLEETTEST 6 mapa naves=3/3 activa=1 tenues=2 separadas=True ok=True
FLEETTEST OK
`

`--revert-test` (código de salida 0):

`text
REVERTTEST 1 corto transcurrido=40,02 s habilitado=True largo_cerrado=True restaurado_t=0,84 modo=Landed posicion_error=0,000000 m combustible_gastado=0,0100 t combustible_error=0,000000 t abandonado=199539,04 m profundidad=0,00 s instancia_nueva=True ok=True
REVERTTEST 2 largo transcurrido=200,02 s habilitado=True restaurado_t=0,84 posicion_error=0,000000 m igual_al_corto=0,000000 m ok=True
REVERTTEST 3 corte transcurrido=5,02 s cerrado=True inventado_cerrado=True rechazo=True ok=True
REVERTTEST 3 motivo="No se puede revertir a 30 s: el vuelo no alcanzó ese corte o el punto no es uno de los documentados (30 s y 180 s)."
REVERTTEST 4 tecla f4=True antes_de_30s=True restaurado_t=0,84 otra_tecla=False pila_vacia=True/True ok=True
REVERTTEST 5 limite cortes=30/180 s profundidad=0,00 s foto=1 ok=True
REVERTTEST OK
`

`--mixed-test` (código de salida 0):

`text
MIXEDTEST nave=Mixta piezas=11 unidas=11 masa=40,97 valida=True apoyada=True
MIXEDTEST 1 booster encendido=True empuje=60,0 etapa=0/0 sigue_quemando=True liquido_obedecio=True ok=True
MIXEDTEST 2 rueda rodado=20,000 m/s traccion_contacto=40,97 tf sin_contacto=0,00 motivo="la rueda no toca el suelo" ok=True
MIXEDTEST 1b booster subida=37,9 m velocidad=17,1 m/s carga=8,00->6,80 t empuje_tras_apagar=7,4 m/s empuja=True
MIXEDTEST 3 globo densidad=0,0030 sustentacion=11,6 kN gas=85,5->84,5 s vacio=True ok=True
MIXEDTEST 4 aleta par=8,993 kNm giro=0,015449 esperado=0,015448 vacio=True ok=True
MIXEDTEST 5 tuberia montada=True tanques_extra=True tanque=18,00->17,50 t ok=True
MIXEDTEST 5b trasvase etapa=0 movido=4,50/4,50 t abajo=18,00->13,50 t arriba=0,00->4,50 t masa=28,40->28,40 t centro=4,581->5,215 m segunda="El destino ya está lleno." ok=True
MIXEDTEST 5c trasvase_demo arriba=18,00 t nace_lleno=True activa=36,00 t lanzamiento=0,00 "El destino ya está lleno." quemada="El destino ya está lleno." activa=18,00->18,00 t separada="no hay un tanque arriba de la etapa activa" hace_algo=0/3 con_hueco=9,00/9,00 t ok=True
MIXEDTEST 6 aborto intacta=True unidas=11->1 sueltas=10 escombros=10 impulso=5,00/5,00 m/s ok=True
MIXEDTEST 7 vuelo modo=Physics altura=1579->1567 m velocidad=96,5 m/s escombros=10 ok=True
MIXEDTEST 8 rcs empuje=0,262/0,262 m/s desplazamiento=0,068/0,066 m combustible=0,0063 t bateria=0,52 giro=0,000000 suelta=True ok=True
MIXEDTEST 9 rcs lateral eje=1/0 mapa=True teclas=True rueda=True empuje=0,000000,0,262/0,262 m/s desplazamiento=0,068/0,066 m combustible=0,0063 t bateria=0,52 giro=0,000000 sin_propulsores=0,000000 m/s ok=True
MIXEDTEST 10 tiempo sube=2/3 baja=1/2 real=0 piso=0 otra_tecla=True ok=True
MIXEDTEST 11 teclas pausa=True destino=True ejecutar=True transferir=True eva=True ok=True
MIXEDTEST 17 remapeo fabrica=True ata=True fabrica_muda=True nueva_hace=True escala=1->2 conflicto=True conflicto_intacto=True guardado=True restaurado=True ok=True
MIXEDTEST OK
`

(Se omiten de `--mixed-test` las líneas 11a-16a, que son de mecánicas ajenas a la
persistencia; la sección de persistencia es `MIXEDTEST 17`, el mapa de teclas.)

Evidencia de soporte, `--world-test` (código de salida 0):

`text
WORLDTEST 4 dificultad=Hard semilla=4242 releida=Hard/4242 terreno_igual=True vuelo=True archivo_borrado=True ok=True
WORLDTEST OK
`

Suite: `dotnet test Ors.slnx --no-build` →

`text
Correctas! - Con error:     0, Superado:   887, Omitido:     0, Total:   887, Duración: 1 s - Ors.Core.Tests.dll (net8.0)
`

Las diez suites de los bloques (`WorldSettingsTests`, `GravityRingTests`,
`TutorialTests`, `CrewEvaTests`, `GameSettingsTests`, `VideoSettingsTests`,
`KeyBindingsTests`, `FleetSaveTests`, `PersistenceTests`,
`PersistenceGuardTests`):

`text
Correctas! - Con error:     0, Superado:   112, Omitido:     0, Total:   112, Duración: 122 ms - Ors.Core.Tests.dll (net8.0)
`

Las pruebas citadas, una por una (`--logger "console;verbosity=detailed"`):

`text
Correctas Ors.Core.Tests.WorldSettingsTests.UnMundoIlegible_SeRechazaAlReleerlo [39 ms]
Correctas Ors.Core.Tests.TutorialTests.UnaPartidaSinProgresoDeTutoriales_AbreEnFabrica [4 ms]
Correctas Ors.Core.Tests.WorldSettingsTests.ElMundo_ViajaConLaPartidaYSeReleeAlCargar [10 ms]
Correctas Ors.Core.Tests.WorldSettingsTests.UnaPartidaSinMundo_LeeElMundoPorDefecto [< 1 ms]
Correctas Ors.Core.Tests.VideoSettingsTests.GuardarYCargar_ConservaPantallaYResolucion [53 ms]
Correctas Ors.Core.Tests.VideoSettingsTests.UnArchivoSinCamposDeVideo_ConservaLoDemas [< 1 ms]
Correctas Ors.Core.Tests.TutorialTests.ElProgresoDeTutoriales_ViajaEnLaPartidaYSeRelee [4 ms]
Correctas Ors.Core.Tests.GravityRingTests.UnaPartidaSinElGiroDelAnillo_AbreConElAnilloQuieto [56 ms]
Correctas Ors.Core.Tests.GravityRingTests.ElGiroDelAnillo_SobreviveAlGuardado [7 ms]
Correctas Ors.Core.Tests.FleetSaveTests.GuardarYCargar_ArchivoReal [14 ms]
Correctas Ors.Core.Tests.KeyBindingsTests.GuardarYCargar_ConservaElRemapeo [< 1 ms]
Correctas Ors.Core.Tests.GameSettingsTests.ElIdiomaElegido_SeGuardaYSeReleeDelArchivo [16 ms]
Correctas Ors.Core.Tests.CrewEvaTests.ElTripulanteAfuera_SobreviveAlGuardadoConSuOxigeno [31 ms]
Correctas Ors.Core.Tests.CrewEvaTests.UnaPartidaSinTripulacion_CargaConElRosterVacio [< 1 ms]
`

## 3. Datos inválidos

Sondas sobre la API pública (`ReadWorld`/`Load`/`ReadTutorials`) con la misma
partida base (`{ "Version": 2,... "capsule_small" }`), mutando un solo bloque.

| Bloque | Entrada | Observado | Efecto |
|---|---|---|---|
| `World` | `"World": "Hard"` | `World:texto:ReadWorld => La partida guardada no es JSON valido.` | rompe `ReadWorld` y la carga de vuelo (el bloque no es objeto) |
| `World` | `Difficulty: "Imposible"` | `ReadWorld => La partida declara la dificultad 'Imposible', que no existe en esta compilacion.` / `World:dif-inexistente:Load => OK cargo` | sólo se rechaza el mundo; el vuelo carga igual porque no lo consume (`Main.cs:255-262` cae al mundo de los ajustes) |
| `GravityRing` | `AngularVelocity: -1.0` | `La partida tiene un valor negativo en 'AngularVelocity'.` | rompe la carga entera |
| `GravityRing` | `"GravityRing": "gira"` | `La partida guardada no es JSON valido.` | rompe la carga entera |
| `Crew` | `OxygenSeconds: -5` | `El tripulante 'Ana' tiene un valor negativo en 'OxygenSeconds'.` | rompe la carga entera |
| `Crew` | `State: "Volando"` | `El tripulante 'Ana' declara el estado 'Volando', que no existe en esta compilacion.` | rompe la carga entera |
| `Crew` | `"Crew": "Ana"` | `La partida guardada no es JSON valido.` | rompe la carga entera |
| `Tutorials` | `"Tutorials": [1, 2]` | `ReadTutorials => El progreso de tutoriales de la partida no tiene un formato valido.` / `Load => La partida guardada no es JSON valido.` | rompe la carga de vuelo entera aunque el vuelo no lea el bloque; el juego arranca con tutorial de fábrica (`GameFlow.cs:281-285`) |
| `Tutorials` | id `"inventado"` | `La partida marca como completado el tutorial 'inventado', que no existe.` | rompe `ReadTutorials` |
| `Tutorials` | id `null` | `La partida tiene un tutorial completado sin identificador.` | rompe `ReadTutorials` |
| Ajustes | `UiLanguage: "Klingon"` | `idioma=Spanish volumen=0.8` (el archivo entero cae a fábrica) | declarado en `GameSettingsTests.cs:172-190` |
| Ajustes | `Resolution: {4000,3000}` | `resolucion=1280x720` | recorte, no rechazo |
| Teclas | `Version: 99` | `Version de teclas 99 no soportada (se esperaba 1).` | `FromJson` rechaza; `Load` devuelve fábrica |

Los rechazos de `GravityRing` y `Crew` están declarados en el código
(`SaveGame.cs:1125-1142`, `:1076-1089`): se prefiere rechazar la partida a
restaurar un estado inservible. Se registran como **riesgo declarado**: un solo
valor fuera de rango en cualquiera de los dos bloques impide cargar la partida
completa, sin recuperación parcial.

## 4. Crecimiento del archivo de partida

Medido con la DLL compilada (`src/Ors.Core/bin/Debug/net8.0/Ors.Core.dll`):
misma `SaveGame` de 3 piezas, `SaveGameService.ToJson`, bytes UTF-8.

| Variante | Bytes | Delta |
|---|---:|---:|
| Base sin los cuatro bloques | 1368 | — |
| Base + `World` (Hard/4242) | 1440 | +72 |
| Base + `Tutorials` (2 ids) | 1460 | +92 |
| Base + `GravityRing` (5 campos) | 1518 | +150 |
| Base + `Crew` (2 tripulantes, uno en EVA) | 1864 | +496 |
| Todo junto | 2178 | **+810 (+59 %)** |

Cada fila intermedia agrega **sólo** ese bloque a la base. El delta de `World`,
`Tutorials` y `GravityRing` es constante (314 B) y no crece con la nave; la
medición de `Crew` (496 B) es de dos tripulantes, uno de ellos en EVA con sus
seis componentes de estado escritos.

## 5. Defectos

### D1 — El bloque `World` no viaja en el archivo de flota (defecto)

`FleetSaveService.Capture` guarda un `SaveGame` por nave (`FleetSave.cs:74-90`),
así que `World` queda **dentro de cada nave**; el sobre de la flota sólo lleva
`Version`, `Vessels` y `Tutorials` (`FleetSave.cs:16-35`). `Main.LoadSolarSystem`
lee el mundo de `GameFlow.SavePath` con `ReadWorld` (`Main.cs:248-253`), y sobre
un archivo de flota ese lector devuelve el mundo por defecto:

`text
raiz: Version,Vessels,Tutorials
ReadWorld_del_archivo_de_flota dif=Normal semilla=0 (el mundo guardado era Hard/4242)
`

Como la dificultad fija la escala de los cuerpos —`Hard` 2 y `Realistic` 20
(`WorldSettingsTests.cs:143-145`)— y la semilla cambia el relieve, reabrir una
flota guardada en `Hard` reconstruye el
sistema en `Normal`: la nave vuelve sobre otro suelo y a otra altura. No hay
error ni aviso: el valor de fábrica es indistinguible de una partida vieja.

**Unidad propuesta.** `fix(persistencia): el mundo viaja en el archivo de flota`.
Archivos: `src/Ors.Core/Persistence/FleetSave.cs` (bloque `World` en el sobre o
lectura del primer `Vessels[i].World`), `src/Ors.Core/Persistence/SaveGame.cs`
(`ReadWorld` reconoce las dos formas), `tests/Ors.Core.Tests/FleetSaveTests.cs`,
`game/Scripts/SelfTest.Fleet.cs`. Prueba: flota de 2 naves con `Hard/4242` →
`ReadWorld(ToJson(Capture(fleet)))` devuelve `Hard/4242`; flota vieja sin bloque
→ `Normal/0`; una línea de `--fleet-test` que publique la dificultad releída.

### D2 — «Continuar» sobre una partida de flota entrega una nave vacía (defecto)

`Menu.OnContinue` pone `GameFlow.StartFromSave = true` (`Menu.cs:249-262`) y
`Main._Ready` carga con el lector de **una sola nave** (`Main.cs:145`,
`SaveGameService.LoadFile`). Sobre un sobre de flota ese lector no falla:
deserializa un `SaveGame` con los valores por defecto y devuelve una nave sin
piezas.

`text
arranque:SaveGameService.LoadFile(flota) => OK cuerpo=Earth nave=Nave piezas=0 masa=0
F9:FleetSaveService.LoadFile(flota)      => OK naves=2 piezas=2
`

Cuando el jugador tiene dos naves en vuelo, `F5` escribe el sobre de flota
(`Main.cs:1667-1673`), y al reiniciar «Continuar» pierde la flota entera sin
mensaje: arranca con una nave vacía en `(0,0)` sobre la Tierra. El camino `F9`
sí abre el sobre, así que el defecto está sólo en el arranque. No lo causan los
bloques nuevos, pero invalida la compatibilidad que C10 declara: la escena
`--fleet-test` no recorre este camino (sólo `F9` y el núcleo).

**Unidad propuesta.** `fix(escena): Continuar abre el archivo de flota`.
Archivos: `game/Scripts/Main.cs` (línea 145: usar un lector que acepte las dos
formas, como `FleetSaveService.LoadFile`), `game/Scripts/SelfTest.Fleet.cs`.
Prueba: escribir un sobre de 2 naves en una ruta temporal, cargarlo por el mismo
auxiliar que usa `_Ready` y exigir `2 naves` y `piezas>0`; conservar un caso de
partida individual con 1 nave. Sin cambios en el núcleo: `FleetSaveService`
ya lee las dos formas.

## 6. Riesgos declarados (no defectos)

- Un valor no finito o negativo en `GravityRing`/`Crew` rechaza la partida
  completa; no hay carga parcial ni cuarentena del bloque.
- Un `Tutorials` mal tipado rompe también la carga de vuelo, aunque el vuelo no
  consuma el bloque (§3); es el comportamiento que declaró el 423.
- `GameSettings.CurrentVersion` (`GameSettings.cs:12`) no se escribe ni se lee:
  el archivo de ajustes no tiene versión y la compatibilidad depende sólo de la
  tolerancia de `FromJson`.
- Una tecla repetida en el archivo de teclas devuelve **todo** el mapa a fábrica
  (`KeyBindings.cs:166-188`); declarado, pero pierde el remapeo entero.
- La medición de crecimiento (§4) usa una nave de 3 piezas; el delta absoluto de
  los bloques es constante, el porcentaje no.

## Key Learnings

- La ida y vuelta de los cuatro bloques funciona en la partida individual; la
  ruta de flota es la que perdió `World` (se escribe por nave, se lee del sobre).
- Un lector tolerante que devuelve fábrica ante un archivo que no reconoce
  convierte una pérdida de datos en silencio: `ReadWorld` sobre una flota no
  falla, devuelve `Normal/0`.
- `Continuar` y `F9` usan lectores distintos del mismo archivo; C10 no tenía
  escena que recorriera el arranque.
