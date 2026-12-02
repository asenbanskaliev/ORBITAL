# C24-C — Regresión del binario exportado

## Criterio fijado antes de las ejecuciones

La regresión exacta exige que el artefacto íntegro arranque y cargue un perfil
aislado, ejecute las autopruebas documentadas que admite sin ventana y produzca
los archivos esperados. Para cada identificador se comparan su salida, errores,
código de salida y efectos observables con el mismo identificador en el árbol.
Una bandera que el export no admita es un hallazgo, no un pase. La prueba de
píxeles de `--hud-test` requiere ventana y queda `NO_MEDIDO` en headless.

## Integridad del artefacto

Inventario de `%LOCALAPPDATA%\Temp\opencode\ors-c24b-export-730\artifact`,
antes de cualquier ejecución:

`text
FILES=191
TOTAL_BYTES=190576543
SHA256 %LOCALAPPDATA%\Temp\opencode\ors-c24b-export-730\artifact\OrbitalRocketSimulator.exe 63DB4EE8E19394EADE326137A9EBEF249AE6EB06EA3A82C9DB0575A45CE587AD
SHA256 %LOCALAPPDATA%\Temp\opencode\ors-c24b-export-730\artifact\OrbitalRocketSimulator.pck F7FBB16ED59C1EF52FE85FCD80D8E51A132C86AE590C9E2FF1B76B1003A6868A
`

Los conteos coinciden con `C24-B-ENTORNO-LIMPIO.md:102-110`. El SHA256 del
ejecutable coincide con `C24-A-EXPORTACION-REAL.md:167-170`, que C24-B declara
igual; el del PCK coincide con `C24-B-ENTORNO-LIMPIO.md:121-127`. Estas
comprobaciones no demuestran la identidad de todos los archivos.

## Ejecuciones y comparación

### Método, aislamiento e identidad de fuente

Se ejecutaron los 27 identificadores headless enumerados por `tools/verify.ps1` y, además, los tres identificadores C22 implementados en `SelfTest.cs`. `--hud-test` no se ejecutó porque su criterio de píxeles exige ventana; `--fps-instrument` tampoco, porque mide una ventana real. No se abrió ninguna ventana Godot.

El build y las escenas del árbol se ejecutaron desde una copia en `%LOCALAPPDATA%\Temp\opencode\ors-c24c-731\tree`; así el worktree no recibió `.godot`, `bin` ni `obj`. Cada ejecución tuvo `APPDATA`, `LOCALAPPDATA`, `USERPROFILE`, `HOME`, `TEMP` y `TMP` propios bajo `%LOCALAPPDATA%\Temp\opencode\ors-c24c-731\runs`. No se leyó ni escribió el perfil real del jugador.

El árbol `ors-c24-b-limpio` ya no existe, por lo que no se pudo hacer una comparación directa contra él. En su lugar se leyeron los documentos de `Ors.Game.pdb` y `Ors.Core.pdb` del artefacto con `System.Reflection.Metadata`: los **149 archivos `.cs` actuales** de `game/Scripts` y `src` tienen el mismo SHA256 que sus 149 documentos PDB; `DIFFERENT_CURRENT=0`. Los otros 79 documentos PDB son archivos generados en `obj`/`.godot`, no fuentes ausentes del juego. Esto mide identidad de las fuentes C#, no usa ni sustituye un SHA de commit.

`text
SOURCE_DOCUMENTS=228
SHA256_MATCH=149
MISSING_CURRENT=79 (todos generados)
DIFFERENT_CURRENT=0
CURRENT_SOURCE_CS=149
`

Motor y SDK observados:

`text
Godot_v4.7.2-stable_mono_win64_console.exe --version
4.7.2.stable.mono.official.ed1daf0bf
EXIT_CODE=0
dotnet --version
10.0.301
DOTNET_EXIT_CODE=0
`

Build final, desde la copia aislada:

`powershell
dotnet build "%LOCALAPPDATA%\Temp\opencode\ors-c24c-731\tree\game\Ors.Game.slnx" "-p:RestoreConfigFile=%LOCALAPPDATA%\Temp\opencode\ors-c24c-731\profile\appdata\NuGet\NuGet.Config" -p:NuGetAudit=false --nologo
`

`text
BUILD_EXIT_CODE=0
Compilación correcta.
    0 Advertencia(s)
    0 Errores
`

Una primera invocación del build dio `MSB1008` porque PowerShell separó el valor de `RestoreConfigFile` como otro proyecto; se corrigió el quoting y el build final anterior es el utilizado. No fue una falla de código ni una ejecución de escena. El generador documental tuvo después dos errores de parseo antes de escribir; se corrigieron, y una revisión de formato eliminó caracteres de escape en textos descriptivos sin alterar los bloques literales.

Forma de los comandos, siempre en primer plano y con perfil nuevo por identificador:

`powershell
# Export
& "%LOCALAPPDATA%\Temp\opencode\ors-c24b-export-730\artifact\OrbitalRocketSimulator.exe" --headless --quit-after 2000 [escena] -- <bandera>
# Árbol copiado
& "%LOCALAPPDATA%\Programs\Godot\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe" --headless --path "%LOCALAPPDATA%\Temp\opencode\ors-c24c-731\tree\game" --quit-after 2000 [escena] -- <bandera>
`

`[escena]` estuvo ausente en las pruebas de la escena principal y fue la indicada por `verify.ps1` para editor, clic, color, mundo, hub y F9. Las tres C22 usaron `res://Scenes/Main.tscn`, exigida por su implementación.

### Resumen de las 30 comparaciones

| Identificador | Export / árbol | Comparación observada | Veredicto |
|---|---:|---|---|
| `--autotest` | 0 / 0 | stdout, stderr, archivos y hashes idénticos | **EXACTO** |
| `--menu-test` | 0 / 0 | stdout, stderr, archivos y hashes idénticos | **EXACTO** |
| `--pause-test` | 0 / 0 | stdout, stderr, archivos y hashes idénticos | **EXACTO** |
| `--burn-test` | 0 / 0 | stdout, stderr, archivos y hashes idénticos | **EXACTO** |
| `--moon-test` | 0 / 0 | stdout, stderr, archivos y hashes idénticos | **EXACTO** |
| `--node-test` | 0 / 0 | stdout, stderr, archivos y hashes idénticos | **EXACTO** |
| `--band-test` | 0 / 0 | stdout, stderr, archivos y hashes idénticos | **EXACTO** |
| `--transfer-test` | 0 / 0 | stdout, stderr, archivos y hashes idénticos | **EXACTO** |
| `--system-test` | 0 / 0 | stdout, stderr, archivos y hashes idénticos | **EXACTO** |
| `--design-test` | 0 / 0 | stdout, stderr, archivos y hashes idénticos | **EXACTO** |
| `--abort-test` | 0 / 0 | stdout, stderr, archivos y hashes idénticos | **EXACTO** |
| `--eva-test` | 0 / 0 | stdout, stderr, archivos y hashes idénticos | **EXACTO** |
| `--mixed-test` | 0 / 0 | stdout, stderr, archivos y hashes idénticos | **EXACTO** |
| `--revert-test` | 0 / 0 | stdout, stderr, archivos y hashes idénticos | **EXACTO** |
| `--teleport-test` | 0 / 0 | stdout, stderr, archivos y hashes idénticos | **EXACTO** |
| `--base-test` | 0 / 0 | stdout, stderr, archivos y hashes idénticos | **EXACTO** |
| `--save-test` | 0 / 0 | export se corta tras el caso 2 y emite excepción; árbol `OK` | **DIFERENCIA / HALLAZGO** |
| `--fleet-test` | 0 / 0 | stdout, stderr, archivos y hashes idénticos | **EXACTO** |
| `--mar-test` | 0 / 0 | stdout, stderr, archivos y hashes idénticos | **EXACTO** |
| `--career-test` | 0 / 0 | stdout, stderr, archivos y hashes idénticos | **EXACTO** |
| `--perf-test` | 0 / 0 | tiempos distintos; digest, conteos y `OK` iguales | **OK EN AMBOS; NO BYTE-EXACTO** |
| `--editor-test` | 1 / 0 | export aborta por override de ruta; árbol ejecuta y pasa | **EXPORT NO EJECUTA LA ESCENA** |
| `--click-test` | 1 / 0 | export aborta por override de ruta; árbol ejecuta y pasa | **EXPORT NO EJECUTA LA ESCENA** |
| `--color-test` | 1 / 0 | export aborta por override de ruta; árbol ejecuta y pasa | **EXPORT NO EJECUTA LA ESCENA** |
| `--world-test` | 1 / 0 | export aborta por override de ruta; árbol ejecuta y pasa | **EXPORT NO EJECUTA LA ESCENA** |
| `--hub-test` | 1 / 0 | export aborta por override de ruta; árbol ejecuta y pasa | **EXPORT NO EJECUTA LA ESCENA** |
| `--f9-test` | 1 / 0 | export aborta por override de ruta; árbol ejecuta y pasa | **EXPORT NO EJECUTA LA ESCENA** |
| `--c22-test` | 1 / 0 | export aborta por override de ruta; árbol ejecuta y pasa | **EXPORT NO EJECUTA LA ESCENA** |
| `--c22-drop-test` | 1 / 0 | export aborta por override de ruta; árbol ejecuta y pasa | **EXPORT NO EJECUTA LA ESCENA** |
| `--c22-reopen-test` | 1 / 0* | export aborta por override; *árbol pasa tras la secuencia con perfil compartido | **EXPORT NO EJECUTA LA ESCENA** |

Los 19 casos `EXACTO` tienen además igual SHA256 en los archivos crudos de stdout y stderr (`RAW_STREAM_HASH_DIFFERENCES=0`). En `--perf-test` cambian las líneas de tiempos; el resumen estable conserva `cuerpos=40`, `piezas=30/30`, `pasos=5200/5200`, `altura_media=1049.864`, `cache=64/64`, `digest=1713c240`, `presupuesto=ok` y `PERFTEST OK`.

## Literales por identificador

### Casos con salida y efectos idénticos

### `--autotest`

Escena principal. Export: código 0, 0,744 s. Árbol: código 0, 1,001 s. Stdout y stderr tienen SHA256 idéntico; stderr está vacío. Los archivos finales de `app_userdata`, incluidos sus hashes, también coinciden. No quedaron archivos en el `TEMP` aislado.

Salida literal, idéntica en export y árbol:
`text
Godot Engine v4.7.2.stable.mono.official.ed1daf0bf - https://godotengine.org

AUTOTEST nave=Demostracion piezas=10 masa=16,92 deltaV=2361
AUTOTEST fase=Done etapa=1 altura=100138 velocidad=1523
AUTOTEST apoapsis=100141 periapsis=91733 periodo=1678
AUTOTEST OK
`
### `--menu-test`

Escena principal. Export: código 0, 1,384 s. Árbol: código 0, 2,108 s. Stdout y stderr tienen SHA256 idéntico; stderr está vacío. Los archivos finales de `app_userdata`, incluidos sus hashes, también coinciden. No quedaron archivos en el `TEMP` aislado.

Salida literal, idéntica en export y árbol:
`text
Godot Engine v4.7.2.stable.mono.official.ed1daf0bf - https://godotengine.org

MENUTEST botones=7 titulo="ORBITAL ROCKET SIMULATOR" naves=2 idioma_arranque=Spanish lema="Construye. Despega. Explora."
MENUTEST naves_ejemplo=servicio=13/True esperadas=13 piezas_ok=True,carga=8/True esperadas=8 piezas_ok=True
MENUTEST geometria ancho=740/1280 alto=538/720 margen=74 entra=True
MENUTEST aviso x=440..840 y=585..645 columna x=510..770 y=237..569 ejemplos x=790..1050 y=237..353 separacion=16 toca=False sin_tocar=True
MENUTEST ingles franja=108 dificultad=15 naves=True carrera=True tabla=True halladas="" ok=True
MENUTEST ajustes_video rotulo="Applied: Minimized 0x0" real="Minimized 0x0" coincide=True refresco=True ok=True
MENUTEST ajustes volumen=0,57/57% calor=1,50/x1,50 warp=1/2x paracaidas=1,35/135 silencio=True bus=True pantalla_completa=True resolucion=1920x1080 aplicado="Minimized 0x0" ancho=520/1280 alto=671/720 margen=24 guardado=True volumen_ok=True calor_ok=True warp_ok=True paracaidas_ok=True releido=True silencio_ok=True video_ok=True alto_ok=True
MENUTEST idioma antes=Spanish elegido=English aplicado=English texto_antes="AJUSTES" texto_despues="SETTINGS" cambio=True filas_cambio=True menu_cambio=True guardado=English
MENUTEST ajustes_fila idioma_antes=Spanish idioma_despues=English etiqueta_antes="Dificultad de paracaidas" tabla_antes="Dificultad de paracaidas" etiqueta_despues="Parachute difficulty" tabla_despues="Parachute difficulty" ok=True
MENUTEST ajustes_dueno mismo_objeto=True tecla=True silencio=True bus=True paracaidas=1,45 volumen=0,33 sobrevive=True guardado=True ok=True
MENUTEST ajustes_abrir paracaidas=1,35 control=135 abrir_ok=True archivo_abrir_ok=True cerrar_ok=True archivo_cerrar_ok=True resto_ok=True releido=True ok=True
MENUTEST teclas shift=True reservada="La tecla Shift esta reservada por el juego." p=True q=True conflicto="La tecla Q ya hace otra cosa." mapa_intacto=True atada=True guardada=True estado=True ok=True
MENUTEST teclas_aviso movidas=1 mapa=True aviso=True repetido=True rechazo=True reasignada=True recargada=True guardado=True limpio=True ok=True
MENUTEST dificultad primero=Normal despues=Realistic guardado=Realistic preset=Realistic isp=1,5 sistema=20 marcada=Realista ok=True
MENUTEST dificultad medida ancho=608/1280 alto=582/720 margen=37 entra=True
MENUTEST silencio tecla=True/True tras_tecla=True restaurado=True silenciado_otra_vez=True tras_volumen=True guardado=True ajuste=True bus=True
MENUTEST semilla campo=4242 elegida=4242 tomada=4242 invalida_conserva=True aleatoria=True alturas_distintas=360/360 diferencia=123258 m guardada=4242 terreno_igual=True ok=True
MENUTEST semilla_continuar continuar=0 conservada=True nueva=4242 aplicada=True otra=0 gastada=True alturas_distintas=360/360 ok=True
MENUTEST dificultad_partida nueva=Hard guardada=Hard pantalla=Normal continuar=Hard radio=629940/629940 perfil=x0,80/x0,85 esperado=x0,80/x0,85 ok=True
MENUTEST escena_dificultad archivo=Hard sistema=Normal ajustes=Normal flota=x0,80/x0,85 esperado=x0,80/x0,85 normal=x1,00 ok=True
MENUTEST escena_campo instalado=Hard defecto=Normal ajustes=Normal flota=x0,80/x0,85 esperado=x0,80/x0,85 tolerancia=x1,50/x1,50 antes=x1,00/x1,00 ok=True
MENUTEST semilla_sistema archivo=ok semilla=4242 dificultad=Realistic alturas_distintas=360/360 como_fabrica=360/360 radio=314970/314970 aviso=True ok=True
MENUTEST pantallas OK
MENUTEST OK
`
Efecto persistente adicional, idéntico en ambos: `ajustes.json.bak`, 265 bytes, SHA256 `1209D06B3CD60F79D28E43F02CDE490CB1FB8513EBBF374454690F2104184C91`.

### `--pause-test`

Escena principal. Export: código 0, 0,457 s. Árbol: código 0, 0,703 s. Stdout y stderr tienen SHA256 idéntico; stderr está vacío. Los archivos finales de `app_userdata`, incluidos sus hashes, también coinciden. No quedaron archivos en el `TEMP` aislado.

Salida literal, idéntica en export y árbol:
`text
Godot Engine v4.7.2.stable.mono.official.ed1daf0bf - https://godotengine.org

PAUSATEST inicio_cerrado=True etiquetas=7 tabla_es=True claves_filtradas=0 esc_abre=True esc_cierra=True esc_reabre=True esc_cierra_dos=True panel_unico=True otra_tecla=True abrir_dos=True cerrar_dos=True tabla_en=True remapeo=True tecla_mapa=True
PAUSATEST medida ancho=280/1280 alto=387/720 margen=131 entra=True ok=True
PAUSATEST forzado ancho=1272/1280 alto=712/720 margen=4 entra=False ok=True
PAUSATEST es="PAUSA | Continuar | Guardar partida  (F5) | Cargar partida  (F9) | Trucos | Volver al editor | Menu principal"
PAUSATEST esperado_es="PAUSA | Continuar | Guardar partida  (F5) | Cargar partida  (F9) | Trucos | Volver al editor | Menu principal"
PAUSATEST en="PAUSED | Resume | Save game  (F5) | Load game  (F9) | Cheats | Back to editor | Main menu"
PAUSATEST tecla_mapa_es="PAUSA | Continuar | Guardar partida  (Z) | Cargar partida  (F8) | Trucos | Volver al editor | Menu principal"
PAUSATEST filtradas=""
PAUSATEST 8 sandbox boton=True casillas=5 estado=True tabla_es=True aviso=True indicador="Combustible infinito, Sin gravedad" indicador_ok=True apagar=True otra_tecla=True esc_cierra=True tabla_en=True alto=379/720 margen=170 entra=True ok=True
PAUSATEST 8 es="TRUCOS | Se guardan con la partida. | Combustible infinito | Sin gravedad | Sin arrastre atmosferico | Sin dano por choque | Sin dano por calor | Rellenar tanques | Volver"
PAUSATEST 8 esperado="TRUCOS | Se guardan con la partida. | Combustible infinito | Sin gravedad | Sin arrastre atmosferico | Sin dano por choque | Sin dano por calor | Rellenar tanques | Volver"
PAUSATEST 8 en="CHEATS | They are saved with the game. | Infinite fuel | No gravity | No atmospheric drag | No collision damage | No heat damage | Refill tanks | Back"
PAUSATEST 9 sandbox_vuelo abre=True partida=True sim=True caida=2,823/0,000000/2,823 m/s entera=True tanques=1 lleno=True aviso=True ok=True
PAUSATEST 9 aviso="Tanques rellenados: 1" esperado="Tanques rellenados: 1"
PAUSATEST OK
`
### `--burn-test`

Escena principal. Export: código 0, 0,37 s. Árbol: código 0, 0,591 s. Stdout y stderr tienen SHA256 idéntico; stderr está vacío. Los archivos finales de `app_userdata`, incluidos sus hashes, también coinciden. No quedaron archivos en el `TEMP` aislado.

Salida literal, idéntica en export y árbol:
`text
Godot Engine v4.7.2.stable.mono.official.ed1daf0bf - https://godotengine.org

BURNTEST fase=Done aplicado=150/150 m/s apoapsis_plan=314798 apoapsis_real=314288 error=0,08 %
BURNTEST OK
`
### `--moon-test`

Escena principal. Export: código 0, 0,514 s. Árbol: código 0, 0,669 s. Stdout y stderr tienen SHA256 idéntico; stderr está vacío. Los archivos finales de `app_userdata`, incluidos sus hashes, también coinciden. No quedaron archivos en el `TEMP` aislado.

Salida literal, idéntica en export y árbol:
`text
Godot Engine v4.7.2.stable.mono.official.ed1daf0bf - https://godotengine.org

MOONTEST fase=Done cuerpo=Moon altura=190153 excentricidad=0,0005 viaje_h=10,9
MOONTEST OK
`
### `--node-test`

Escena principal. Export: código 0, 0,384 s. Árbol: código 0, 0,522 s. Stdout y stderr tienen SHA256 idéntico; stderr está vacío. Los archivos finales de `app_userdata`, incluidos sus hashes, también coinciden. No quedaron archivos en el `TEMP` aislado.

Salida literal, idéntica en export y árbol:
`text
Godot Engine v4.7.2.stable.mono.official.ed1daf0bf - https://godotengine.org

NODETEST dv=400 apoapsis_antes=100000 apoapsis_despues=1298998 quema=21,5s en 87s
NODETEST OK
`
### `--band-test`

Escena principal. Export: código 0, 0,43 s. Árbol: código 0, 0,548 s. Stdout y stderr tienen SHA256 idéntico; stderr está vacío. Los archivos finales de `app_userdata`, incluidos sus hashes, también coinciden. No quedaron archivos en el `TEMP` aislado.

Salida literal, idéntica en export y árbol:
`text
Godot Engine v4.7.2.stable.mono.official.ed1daf0bf - https://godotengine.org

BANDTEST estado_limite rechazada=True orbita=sin orbita prediccion=0 rieles_a_fisica=True modo=Physics posicion_finita=True velocidad_finita=True apoapsis=sin orbita periapsis=sin orbita
BANDTEST OK
`
### `--transfer-test`

Escena principal. Export: código 0, 0,372 s. Árbol: código 0, 0,482 s. Stdout y stderr tienen SHA256 idéntico; stderr está vacío. Los archivos finales de `app_userdata`, incluidos sus hashes, también coinciden. No quedaron archivos en el `TEMP` aislado.

Salida literal, idéntica en export y árbol:
`text
Godot Engine v4.7.2.stable.mono.official.ed1daf0bf - https://godotengine.org

TRANSFERTEST destinos=2 dv=811 salida=595 viaje_h=12,4 espera_h=0,3
TRANSFERTEST OK
`
### `--system-test`

Escena principal. Export: código 0, 0,374 s. Árbol: código 0, 0,483 s. Stdout y stderr tienen SHA256 idéntico; stderr está vacío. Los archivos finales de `app_userdata`, incluidos sus hashes, también coinciden. No quedaron archivos en el `TEMP` aislado.

Salida literal, idéntica en export y árbol:
`text
Godot Engine v4.7.2.stable.mono.official.ed1daf0bf - https://godotengine.org

SYSTEMTEST foco_tierra_hijos=2 luna_px=151 foco_sol_hijos=10 pluton_px=330
SYSTEMTEST OK
`
### `--design-test`

Escena principal. Export: código 0, 0,459 s. Árbol: código 0, 0,572 s. Stdout y stderr tienen SHA256 idéntico; stderr está vacío. Los archivos finales de `app_userdata`, incluidos sus hashes, también coinciden. No quedaron archivos en el `TEMP` aislado.

Salida literal, idéntica en export y árbol:
`text
Godot Engine v4.7.2.stable.mono.official.ed1daf0bf - https://godotengine.org

DESIGNTEST nave="Demostracion" piezas=10/10 masa=68,74/68,74 etapas=2/2 valida=True
DESIGNTEST nave="Nave de servicio" piezas=13/13 masa=17,26/17,26 etapas=1/1 valida=True
DESIGNTEST nave="Carga pesada" piezas=8/8 masa=155,90/155,90 etapas=1/1 valida=True
DESIGNTEST ejemplo_piezas=12/12 faltan=ninguna
DESIGNTEST OK
`
### `--abort-test`

Escena principal. Export: código 0, 0,371 s. Árbol: código 0, 0,574 s. Stdout y stderr tienen SHA256 idéntico; stderr está vacío. Los archivos finales de `app_userdata`, incluidos sus hashes, también coinciden. No quedaron archivos en el `TEMP` aislado.

Salida literal, idéntica en export y árbol:
`text
Godot Engine v4.7.2.stable.mono.official.ed1daf0bf - https://godotengine.org

ABORTTEST torre=True piezas_unidas=4->1 sueltas=3 escombros=3 masa=4,00/4,00 empuje=120,0->0,0 escape=5,00/5,00 m/s
ABORTTEST segundo_aborto=False sueltas=0 motivo="El sistema de escape ya no esta unido: el aborto ya se uso o la torre se perdio."
ABORTTEST OK
`
### `--eva-test`

Escena principal. Export: código 0, 0,377 s. Árbol: código 0, 0,615 s. Stdout y stderr tienen SHA256 idéntico; stderr está vacío. Los archivos finales de `app_userdata`, incluidos sus hashes, también coinciden. No quedaron archivos en el `TEMP` aislado.

Salida literal, idéntica en export y árbol:
`text
Godot Engine v4.7.2.stable.mono.official.ed1daf0bf - https://godotengine.org

EVATEST cuerpo=Moon salida=True propelente=100,0->0,0 giro=1,477 desplazamiento=1,760 consumo=18,00/18,00
EVATEST cuerda cerca=1,760 m lejos=4,020 m vuelve_cerca=True vuelve_lejos=False motivo="el tripulante está a 4 m de la escotilla y el máximo es 3 m"
EVATEST agotado=False motivo="la mochila no tiene propulsión"
EVATEST OK
`
### `--mixed-test`

Escena principal. Export: código 0, 0,593 s. Árbol: código 0, 0,779 s. Stdout y stderr tienen SHA256 idéntico; stderr está vacío. Los archivos finales de `app_userdata`, incluidos sus hashes, también coinciden. No quedaron archivos en el `TEMP` aislado.

Salida literal, idéntica en export y árbol:
`text
Godot Engine v4.7.2.stable.mono.official.ed1daf0bf - https://godotengine.org

MIXEDTEST nave=Mixta piezas=11 unidas=11 masa=40,97 valida=True apoyada=True
MIXEDTEST 1 booster encendido=True empuje=60,0 etapa=0/0 sigue_quemando=True liquido_obedecio=True ok=True
MIXEDTEST 2 rueda rodado=20,000 m/s traccion_contacto=40,97 tf sin_contacto=0,00 motivo="la rueda no toca el suelo" ok=True
MIXEDTEST 1b booster subida=38,2 m velocidad=17,2 m/s carga=8,00->6,80 t empuje_tras_apagar=7,3 m/s empuja=True
MIXEDTEST 3 globo densidad=0,0030 sustentacion=11,6 kN gas=85,5->84,5 s vacio=True ok=True
MIXEDTEST 4 aleta par=27,688 kNm giro=0,016380 esperado=0,016379 vacio=True ok=True
MIXEDTEST 5 tuberia montada=True tanques_extra=True tanque=18,00->17,50 t ok=True
MIXEDTEST 5b trasvase etapa=0 movido=4,50/4,50 t abajo=18,00->13,50 t arriba=0,00->4,50 t masa=28,40->28,40 t centro=4,581->5,215 m segunda="El destino ya está lleno." ok=True
MIXEDTEST 5c trasvase_demo arriba=18,00 t nace_lleno=True activa=36,00 t lanzamiento=0,00 "El destino ya está lleno." quemada="El destino ya está lleno." activa=18,00->18,00 t separada="no hay un tanque arriba de la etapa activa" hace_algo=0/3 con_hueco=9,00/9,00 t ok=True
MIXEDTEST 6 aborto intacta=True unidas=11->1 sueltas=10 escombros=10 impulso=5,00/5,00 m/s ok=True
MIXEDTEST 7 vuelo modo=Physics altura=1580->1568 m velocidad=126,3 m/s escombros=10 ok=True
MIXEDTEST 8 rcs empuje=0,262/0,262 m/s desplazamiento=0,068/0,066 m combustible=0,0063 t bateria=0,52 giro=0,000000 suelta=True ok=True
MIXEDTEST 9 rcs lateral eje=1/0 mapa=True teclas=True rueda=True empuje=0,000000,0,262/0,262 m/s desplazamiento=0,068/0,066 m combustible=0,0063 t bateria=0,52 giro=0,000000 sin_propulsores=0,000000 m/s ok=True
MIXEDTEST 10 tiempo sube=2/3 baja=1/2 real=0 piso=0 otra_tecla=True ok=True
MIXEDTEST 11 teclas pausa=True destino=True ejecutar=True transferir=True eva=True ok=True
MIXEDTEST 11a destino=Moon->Near_Earth_Asteroid->ninguno aviso="Sin destino seleccionado." sin_hijos="Luna no tiene destinos en orbita."
MIXEDTEST 11b ejecutar aviso="Ejecutando 400 m/s: quema de 21,5 s en 87 s" motor=True sin_nodo="No hay ningun nodo planificado (N para crear uno)." sin_motor="Sin motor en la etapa activa no hay quema posible."
MIXEDTEST 11c transferir aviso="Transferencia a Luna iniciada." sin_destino="Elegi un destino con Tab y estate en orbita para transferir." en_suelo="Hace falta estar en orbita para transferir."
MIXEDTEST 11d eva sale="Tripulante 1 salio de la nave." vuelve="Tripulante 1 volvio a bordo." sin_tripulacion="No queda tripulacion a bordo."
MIXEDTEST 12 teclas_vuelo separar=True lanzar=True abortar=True trasvasar=True flota=True ok=True
MIXEDTEST 12a separar etapa=0->2 sueltas=1 escombros=10 sin_etapa=True otra_tecla=True ok=True
MIXEDTEST 12b lanzar apoyada=True modo=Physics motor=True foto=True vuelve_apoyada=True altura=1505,324/1505,294 m ok=True
MIXEDTEST 12c abortar aviso="Aborto: la capsula se separo del cohete (4 pieza(s) sueltas)." sueltas=4 impulso=5,00 m/s escombros=4 rechazo="No se puede abortar: El sistema de escape ya no esta unido: el aborto ya se uso o la torre se perdio." ok=True
MIXEDTEST 12d trasvasar aviso="Trasvasados 4,50 t a la etapa de arriba." abajo=13,50->13,50 t arriba=4,50 t rechazo="No se pudo trasvasar: El destino ya está lleno." ok=True
MIXEDTEST 12e flota aviso="Nave activa: Modulo tecla" activa="Modulo tecla" sin_flota="No hay otras naves en vuelo (Y suelta un modulo de prueba)." sin_naves="No hay otras naves en vuelo (Y suelta un modulo de prueba)." ok=True
MIXEDTEST 15 sonda suelta=True flota=2 distancia=25,00 m aviso="Modulo soltado a 25 m. Acercate despacio y atraca." otra_tecla=True ok=True
MIXEDTEST 15a trasvase sola="No hay otra nave cerca para trasvasar." sin_atraque="No se pudo trasvasar: las naves no estan acopladas: puertos a 15,86 m" acoplada="Trasvasados 0,50 t de combustible." razon="" par=True movido=0,50/0,50 t ok=True
MIXEDTEST 13 nodo crea=True ejes=True sin_pulsar_n=True borrar=True suelo=True otra_tecla=True ok=True
MIXEDTEST 13a nodo prograde=50/0 radial=25/0 deriva_orbita=0,000000 m avi_crear="" aviso="Nodo eliminado." suelo="Para planificar hace falta estar en una orbita."
MIXEDTEST 13b paracaidas despliega=True aviso="Paracaidas desplegados." area=6,00 m2 otra_tecla=True rechazo="No se puede desplegar: no hay ningún paracaídas unido sin desplegar" ok=True
MIXEDTEST 14 vista zoom=True editor=True ok=True
MIXEDTEST 14a zoom dos_mas=1,5625 dos_menos=1,0000 tope=64,00 piso=0,020 otra_tecla=True ok=True
MIXEDTEST 14b editor escena="res://Scenes/Editor.tscn" otra_tecla=True ok=True
MIXEDTEST 16 ventana salto=True plan=True espera=912 s saltado=912 s llego=912 s warp=0->0 aviso="Salto a la ventana: 912 s" ok=True
MIXEDTEST 16a ventana sin_plan aviso="No hay plan de transferencia." saltado=0 s reloj=0 s G_sin_shift=True otra_tecla=True ok=True
MIXEDTEST 17 remapeo fabrica=True ata=True motivo=None fabrica_muda=True nueva_hace=True escala=1->2 conflicto=True motivo_conflicto=Taken conflicto_intacto=True reservada=True motivo_reservada=Reserved reservada_intacto=True guardado=True restaurado=True ok=True
MIXEDTEST 18 cardan tecla=True apagado=True motores=2 aviso="Cardan apagado en 2 motor(es)." otra_tecla=True giro=0,517735/0,360000 rad/s angulo=0,0698/0,0000 guardado=True releidos_apagados=2 ok=True
MIXEDTEST 18a cardan sin_motor=True/0 aviso="La nave no tiene motores con cardan." releido_giro=0,360000 ok=True
MIXEDTEST OK
`
### `--revert-test`

Escena principal. Export: código 0, 0,477 s. Árbol: código 0, 0,689 s. Stdout y stderr tienen SHA256 idéntico; stderr está vacío. Los archivos finales de `app_userdata`, incluidos sus hashes, también coinciden. No quedaron archivos en el `TEMP` aislado.

Salida literal, idéntica en export y árbol:
`text
Godot Engine v4.7.2.stable.mono.official.ed1daf0bf - https://godotengine.org

REVERTTEST 1 corto transcurrido=40,02 s habilitado=True largo_cerrado=True restaurado_t=0,84 modo=Landed posicion_error=0,000000 m combustible_gastado=0,0100 t combustible_error=0,000000 t abandonado=199539,04 m profundidad=0,00 s instancia_nueva=True ok=True
REVERTTEST 2 largo transcurrido=200,02 s habilitado=True restaurado_t=0,84 posicion_error=0,000000 m igual_al_corto=0,000000 m ok=True
REVERTTEST 3 corte transcurrido=5,02 s cerrado=True inventado_cerrado=True rechazo=True ok=True
REVERTTEST 3 motivo="No se puede revertir a 30 s: el vuelo no alcanzó ese corte o el punto no es uno de los documentados (30 s y 180 s)."
REVERTTEST 4 tecla f4=True antes_de_30s=True restaurado_t=0,84 otra_tecla=False pila_vacia=True/True ok=True
REVERTTEST 5 limite cortes=30/180 s profundidad=0,00 s foto=1 ok=True
REVERTTEST OK
`
### `--teleport-test`

Escena principal. Export: código 0, 0,384 s. Árbol: código 0, 0,597 s. Stdout y stderr tienen SHA256 idéntico; stderr está vacío. Los archivos finales de `app_userdata`, incluidos sus hashes, también coinciden. No quedaron archivos en el `TEMP` aislado.

Salida literal, idéntica en export y árbol:
`text
Godot Engine v4.7.2.stable.mono.official.ed1daf0bf - https://godotengine.org

TELEPORTTEST 1 tierra cuerpo=Earth modo=Landed radio=316475,270 esperado=316475,270 altura=0,000000 velocidad=0,000000 longitud=0,462512 motivo="" ok=True
TELEPORTTEST 2 mar muestras=720 mojadas=672 porcentaje=93,3 nivel=1502,181 radio=316472,181 esperado=316472,181 modo_apoyo=Splashed modo_paso=Splashed ok=True
TELEPORTTEST 3 rechazo=True motivo="La nave está destruida." modo=Destroyed quieta=True
TELEPORTTEST OK
`
### `--base-test`

Escena principal. Export: código 0, 0,477 s. Árbol: código 0, 0,58 s. Stdout y stderr tienen SHA256 idéntico; stderr está vacío. Los archivos finales de `app_userdata`, incluidos sus hashes, también coinciden. No quedaron archivos en el `TEMP` aislado.

Salida literal, idéntica en export y árbol:
`text
Godot Engine v4.7.2.stable.mono.official.ed1daf0bf - https://godotengine.org

BASETEST escena nave=Base piezas=4 cuerpo=Moon seca=True apoyada=True valida=True anclada=False zona="Anclar base" ok=True
BASETEST anclar accion=True anclada=True zona="Soltar base" motivo="" ok=True
BASETEST guardado archivo=True anclada=True modo=Landed cuerpo=Moon posicion_error=0,000000 zona="Soltar base" ok=True
BASETEST servicio distancia=3,02 m apoyada=True zona_inicial="Reparar desde base" reparaciones=1 integridad=0,99->1,00 zona="Reabastecer desde base" accion=True motivo="" combustible=0,50->4,50 t base=4,50->0,50 t masa=16,30/16,30 t anclada=True ok=True
BASETEST rechazo distancia=6,04 m zona="Soltar base" servicio=False ok=True
BASETEST rechazo motivo="está a 6.0 m y el máximo es 5 m" ok=True
BASETEST soltar zona_antes="Soltar base" via_flota=True accion=True anclada=False zona="Anclar base" motivo="" ok=True
BASETEST OK
`
### `--fleet-test`

Escena principal. Export: código 0, 0,66 s. Árbol: código 0, 0,765 s. Stdout y stderr tienen SHA256 idéntico; stderr está vacío. Los archivos finales de `app_userdata`, incluidos sus hashes, también coinciden. No quedaron archivos en el `TEMP` aislado.

Salida literal, idéntica en export y árbol:
`text
Godot Engine v4.7.2.stable.mono.official.ed1daf0bf - https://godotengine.org

FLEETTEST 1 abandono empuje=0,0 giro=0,0 traccion=0,0 traslado=0,0 activa=Siguiente lateral=0,000000 m/s giro_medido=0,000000 combustible=0,0000 t caida=3,666/3,666 m/s ok=True
FLEETTEST 2 relevo segunda=Tercera tercera=Control vuelta=Abandonada orden=True limpieza_sigue=True valida=True motivo="" ok=True
FLEETTEST 3 a pie salida=True fuera=True empuje=0,0 giro=0,0 traccion=0,0 traslado=0,0 campos_limpios=True combustible=0,0000 t giro_medido=0,000000 deriva=0,000000 m apoyada=True ok=True
FLEETTEST 4 carga empuje=0,0 giro=0,0 traccion=0,0 traslado=0,0 campos_limpios=True anterior_limpia=True lateral=0,000000 m/s giro_medido=0,000000 combustible=0,0000 t caida=3,666/3,666 m/s ok=True
FLEETTEST 5 mando empuje=0,75 giro=-1,0 traccion=1,0 traslado=1,0 copia_sin_cambios=True ok=True
FLEETTEST 5b continuar naves=2 piezas=10 individual=1/10 archivo_borrado=True ok=True
FLEETTEST 5c arranque archivo=Easy/135791 flota=Easy/135791 sobre=Hard/4242 version_futura=Hard/4242 rechazo=True individual=Hard/4242 nueva=Normal/0 archivo_borrado=True ok=True
FLEETTEST 5d ajuste=Normal partida=Hard calor=x0,80/x0,80 esperado=x0,80/x0,85 paracaidas=x0,85/x0,85 relevo=Dificil 2 tras_relevo=x0,80/x0,85 ok=True
FLEETTEST 5e piloto ascenso=True/True quema=True/True transferencia=True/True anterior_quieta=True relevo=True ok=True
FLEETTEST 5f sandbox dos_naves=True tras_relevo=True nave_nueva=True ok=True
FLEETTEST 5g plan nodo=True/True transferencia=True/True prediccion=True/True vuelta_limpia=True relevo=True ok=True
FLEETTEST 5h bitacora tras_salida=Bitacora-tres+Bitacora-uno tras_carga=Bitacora-carga activa_conserva=True muestras=1 ok=True
FLEETTEST 6 mapa naves=3/3 activa=1 tenues=2 separadas=True ok=True
FLEETTEST 7 sistema naves=3/3 activa=1 tenues=2 separadas=True vista=True ok=True
FLEETTEST OK
`
### `--mar-test`

Escena principal. Export: código 0, 0,371 s. Árbol: código 0, 0,513 s. Stdout y stderr tienen SHA256 idéntico; stderr está vacío. Los archivos finales de `app_userdata`, incluidos sus hashes, también coinciden. No quedaron archivos en el `TEMP` aislado.

Salida literal, idéntica en export y árbol:
`text
Godot Engine v4.7.2.stable.mono.official.ed1daf0bf - https://godotengine.org

MARTEST orden=mar,terreno esperado=mar,terreno
MARTEST mar_radio=316472,181 radio=314970 nivel=1502,181
MARTEST muestras=720 tapadas=67 destapadas=653 cierre=283473
MARTEST OK
`
### `--career-test`

Escena principal. Export: código 0, 0,574 s. Árbol: código 0, 0,663 s. Stdout y stderr tienen SHA256 idéntico; stderr está vacío. Los archivos finales de `app_userdata`, incluidos sus hashes, también coinciden. No quedaron archivos en el `TEMP` aislado.

Salida literal, idéntica en export y árbol:
`text
Godot Engine v4.7.2.stable.mono.official.ed1daf0bf - https://godotengine.org

CAREERTEST desafios activo=challenge_10km,challenge_orbit,challenge_return,challenge_return sembrado=4 nombra=True idioma=Spanish
CAREERTEST desafios rotacion=True siguiente=challenge_orbit aviso="Desafio Alcanzar 10 km: completado Desafio Poner una nave en orbita: Salir de la atmosfera: ascender a 40 km." idioma=Spanish
CAREERTEST hud liberado=True idioma=Spanish
CAREERTEST desafios activo=challenge_10km,challenge_orbit,challenge_return,challenge_return sembrado=4 nombra=True idioma=English
CAREERTEST desafios rotacion=True siguiente=challenge_orbit aviso="Challenge Reach 10 km: complete Challenge Put a ship in orbit: Leave the atmosphere: climb to 40 km." idioma=English
CAREERTEST hud liberado=True idioma=English
CAREERTEST desafios idioma es=True linea_es="Desafio Poner una nave en orbita: Salir de la atmosfera: ascender a 40 km." en=True linea_en="Challenge Put a ship in orbit: Leave the atmosphere: climb to 40 km." foto=True restaurado=True idioma=Spanish
CAREERTEST inicio=1200 plataforma=0 premio=198 esperado=198 ancla=True impacto=1,03 aterrizo=True suave=True saldo=1398 misiones=1 apoyo_sin_premio=True cambio_sin_premio=True salto=0 salto_pico=200 salto_sin_premio=True pago=True guardado=True visible=True linea=Fondos: 1398 creditos
CAREERTEST compra=engine_hawk precio=435 saldo=963 descontado=True
CAREERTEST desafios camino=True linea="Desafio Poner una nave en orbita: Salir de la atmosfera: ascender a 40 km."
CAREERTEST llegada suave desde=3 tope=5,00 impacto=1,48 aterrizo=True paso=True cierra=True
CAREERTEST llegada dura desde=3 tope=5,00 impacto=6,98 aterrizo=True paso=False cierra=False
CAREERTEST lectura tolerancia=1,50 tolerancia_ve=True economia_ve=True fondos=280 mejoras_rotas=True carrera_nueva=True
CAREERTEST respaldo carrera_fondo=900 carrera_respaldo=True carrera_aviso=True carrera_texto="Se cargo carrera.json.bak porque carrera.json no se pudo leer; el archivo danado se aparta como carrera.json.danado al guardar." mejoras_respaldo=True mejoras_aviso=True mejoras_texto="Se cargo mejoras.json.bak porque mejoras.json no se pudo leer; el archivo danado se aparta como mejoras.json.danado al guardar." desafios_respaldo=True desafios_aviso=True desafios_texto="Se cargo desafios.json.bak porque desafios.json no se pudo leer; el archivo danado se aparta como desafios.json.danado al guardar." sano=True
CAREERTEST OK
`
### `--perf-test`

Export: código 0, 0,85 s. Árbol: código 0, 0,951 s. Stderr vacío en ambos. El único archivo final de cada perfil es `logs\godot.log`; difiere porque contiene las mediciones distintas. No quedaron archivos temporales.

Export:
`text
Godot Engine v4.7.2.stable.mono.official.ed1daf0bf - https://godotengine.org

PERFTEST fisica=1,0 us/paso rieles=150,8 us/salto prediccion=1,07 ms  cuerpos=40
PERFTEST fisica29=43,5 us/paso simple_descenso=18,3 us/paso piezas=30/30 valida=True pasos=1000/1000
PERFTEST mecanicas=23,0 us/paso rodadura=5,7 us/paso booster=True globo=True rueda=True pasos=1200/1200 rodadura_pasos=2000/2000
PERFTEST terreno=100 tramos (37,3 us/tramo) consulta=0,04 us/altura altura_media=1049,9 m cache=64/64 acierto=True
PERFTEST veredicto digest=ok presupuesto=ok perfil=no
PERFTEST resumen cuerpos=40 piezas=30/30 pasos=5200/5200 altura_media=1049.864 cache=64/64 acierto=True ok=True digest=1713c240
PERFTEST OK
`
Árbol:
`text
Godot Engine v4.7.2.stable.mono.official.ed1daf0bf - https://godotengine.org

PERFTEST fisica=1,0 us/paso rieles=145,1 us/salto prediccion=1,05 ms  cuerpos=40
PERFTEST fisica29=44,4 us/paso simple_descenso=18,7 us/paso piezas=30/30 valida=True pasos=1000/1000
PERFTEST mecanicas=23,0 us/paso rodadura=5,5 us/paso booster=True globo=True rueda=True pasos=1200/1200 rodadura_pasos=2000/2000
PERFTEST terreno=100 tramos (43,9 us/tramo) consulta=0,06 us/altura altura_media=1049,9 m cache=64/64 acierto=True
PERFTEST veredicto digest=ok presupuesto=ok perfil=no
PERFTEST resumen cuerpos=40 piezas=30/30 pasos=5200/5200 altura_media=1049.864 cache=64/64 acierto=True ok=True digest=1713c240
PERFTEST OK
`
### `--save-test`

Export: código 0, 14,35 s; árbol: código 0, 0,862 s. El export aceptó la bandera y produjo los casos 1 y 2, pero no llegó a `SAVETEST OK`: la excepción interrumpió la prueba y `--quit-after 2000` terminó después el proceso con código 0. El código 0 no es un pase. Solo quedó `logs\godot.log` en cada perfil; no quedaron temporales.

Export, stdout:
`text
Godot Engine v4.7.2.stable.mono.official.ed1daf0bf - https://godotengine.org

SAVETEST 1 vigente cuerpo=Moon posicion_error=0,000000 dentro=True ok=True
SAVETEST 2 roto archivo_fuera=True cargado_de=Moon cargado_a=Earth dentro=True posicion_error=0,000000 velocidad_error=0,000000 ok=True
`
Export, stderr:
`text
ERROR: System.ArgumentException: The path is empty. (Parameter 'path')
   at System.IO.Path.GetFullPath(String path)
   at Ors.Game.SelfTest.RunSaveTest in <repo>-worktrees\ors-c24-b-limpio\game\Scripts\SelfTest.Save.cs:line 267
   at Ors.Game.SelfTest.TryRun in <repo>-worktrees\ors-c24-b-limpio\game\Scripts\SelfTest.cs:line 137
   at Ors.Game.Menu._Ready in <repo>-worktrees\ors-c24-b-limpio\game\Scripts\Menu.cs:line 33
   at Godot.Node.InvokeGodotClassMethod(godot_string_name& method, NativeVariantPtrArgs args, godot_variant& ret)
   at Godot.CanvasItem.InvokeGodotClassMethod(godot_string_name& method, NativeVariantPtrArgs args, godot_variant& ret)
   at Godot.Control.InvokeGodotClassMethod(godot_string_name& method, NativeVariantPtrArgs args, godot_variant& ret)
   at Ors.Game.Menu.InvokeGodotClassMethod(godot_string_name& method, NativeVariantPtrArgs args, godot_variant& ret) in <repo>-worktrees\ors-c24-b-limpio\game\.godot\mono\temp\obj\ExportRelease\win-x64\Godot.SourceGenerators\Godot.SourceGenerators.ScriptMethodsGenerator\Ors.Game.Menu_ScriptMethods.generated.cs:line 140
   at Godot.Bridge.CSharpInstanceBridge.Call(IntPtr godotObjectGCHandle, godot_string_name* method, godot_variant** args, Int32 argCount, godot_variant_call_error* refCallError, godot_variant* ret)
   at: void Godot.NativeInterop.ExceptionUtils.LogException(System.Exception) (:0)
   C# backtrace (most recent ):
       [0] void Godot.GD.PushError(string)
       [1] void Godot.NativeInterop.ExceptionUtils.LogException(System.Exception)
       [2] Godot.NativeInterop.godot_bool Godot.Bridge.CSharpInstanceBridge.Call(nint, Godot.NativeInterop.godot_string_name*, Godot.NativeInterop.godot_variant**, int, Godot.NativeInterop.godot_variant_call_error*, Godot.NativeInterop.godot_variant*)
`
Árbol, stdout:
`text
Godot Engine v4.7.2.stable.mono.official.ed1daf0bf - https://godotengine.org

SAVETEST 1 vigente cuerpo=Moon posicion_error=0,000000 dentro=True ok=True
SAVETEST 2 roto archivo_fuera=True cargado_de=Moon cargado_a=Earth dentro=True posicion_error=0,000000 velocidad_error=0,000000 ok=True
SAVETEST 3 vuelo guardado=True/True archivo=True fuera=True combustible_gastado=0,500000 t alejado=954992,89 m etapa=0->1 cargado=True/True combustible_error=0,000000 t posicion_error=0,000000 m tiempo_error=0,000000 s etapa_cargada=0 piezas_pegadas=True borrado=True aviso_carga="Partida cargada." ok=True
SAVETEST 4 tabla otra_tecla=False/False sin_partida=True/False aviso="Todavia no hay ninguna partida guardada (F5 para guardar)." ok=True
SAVETEST 5 danado=True/False naves=nula aviso="No se pudo cargar: La flota guardada no es JSON valido." sin_naves=True/False aviso="No se pudo cargar: La flota guardada no tiene naves." escena_intacta=True ok=True
SAVETEST 6 tutorial nuevo=True guardado=True/True releido=True sin_bloque=0 ok=True
SAVETEST 7 arranque nueva=Normal/0 continuar=Hard/4242 tutorial_nueva=0 tutorial_continuar=True ok=True
SAVETEST 8 f9 mundo_sesion=Normal archivo=Hard/4242 cargado=Hard/4242 sistema=Hard/4242 tierra_cargada=629940 tierra_archivo=629940 tierra_sesion=314970 perfil=0,800/0,800/1,000 reescrito=Hard/4242 borrado=True aviso="Partida cargada. Se abrio el mundo de la partida." ok=True
SAVETEST 9 sandbox guardado=True/True cargado=True/True otras_apagadas=True v4=False/False piezas=10 borrado=True ok=True
SAVETEST 10a respaldo guardados=True/True individual=True/True respaldo_tras_primero=False respaldo_tras_segundo=True hash_primero=D6FDAE5B00D46BC2094F46A2C7B2594F833B7D94B59871610A6E9B767504C037 hash_respaldo=D6FDAE5B00D46BC2094F46A2C7B2594F833B7D94B59871610A6E9B767504C037 hash_vivo=A1CFD8BA5A10002A74F27BFD94E0321FBF18C808C3BFE0B00515DF1699B1708E respaldo_es_el_anterior=True vivo_distinto=True ok=True
SAVETEST 10b formato sobre=True naves=2/2 respaldo_individual=True una_nave=True respaldo_sobre=True queda_temporal=False borrado=True ok=True
SAVETEST 10c respaldo individual=True flota=True borrado=True aviso="Se cargo partida.json.bak porque partida.json no se pudo leer; el archivo danado se aparta como partida.json.danado al guardar." ok=True
SAVETEST 10d arranque_respaldo naves=1 desde_respaldo=True nombre="Respaldo" mundo=Hard/4242 cuerpos=40 tierra=629940 tierra_fabrica=314970 tutorial_vuelo=True tutorial_construir=False aviso="Se cargo partida.json.bak porque partida.json no se pudo leer; el archivo danado se aparta como partida.json.danado al guardar." hud="Se cargo partida.json.bak porque partida.json no se pudo leer; el archivo danado se aparta como partida.json.danado al guardar." ok=True
SAVETEST 10e control_sano desde_respaldo=False mundo=Easy/77 tutorial_vuelo=False tutorial_construir=True hud="" dos_argumentos=1/Sana avisos_antiguos="Sistema propio invalido, se usa el de fabrica: sistema roto No se pudo cargar la partida: carga rota respaldo desafios carrera" ok=True
SAVETEST OK
`
Árbol, stderr: vacío.

La pila señala `SelfTest.Save.cs:267`:

`csharp
string project = System.IO.Path.GetFullPath(ProjectSettings.GlobalizePath("res://"));
`

En el export esa llamada produce el argumento vacío que `Path.GetFullPath` rechaza; en el árbol la misma fuente completa la prueba. El hallazgo medido pertenece al arnés `--save-test`: esta unidad no midió un fallo equivalente del guardado normal del jugador.

### `--editor-test`

Escena solicitada: `res://Scenes/Editor.tscn`. Export: código 1, 0.269 s; árbol: código 0, 0.859 s. El motor del export aborta antes de cargar el código administrado; esto no demuestra que la bandera falte en la DLL, pero sí que la invocación documentada no puede ejecutarla en este artefacto.

Export, stdout:
`text
Godot Engine v4.7.2.stable.mono.official.ed1daf0bf - https://godotengine.org
`
Export, stderr:
`text
ERROR: Scene path was specified on the command line, but this Godot binary was compiled without support for path overrides. Aborting.
To be able to use it, use the `disable_path_overrides=no` SCons option when compiling Godot.

   at: start (main/main.cpp:4108)
`
Árbol, stdout:
`text
Godot Engine v4.7.2.stable.mono.official.ed1daf0bf - https://godotengine.org

EDITORTEST tienda ingles titulo="UPGRADE SHOP" es_titulo=True castellano_fuera=True castellano_igual=True ok=True
EDITORTEST tienda estados con_saldo=upgrade_rcs compra=True saldo_inicial=1200 bajo=250 costo=250 pago=True sin_saldo=upgrade_thermal costo_sin_saldo=320 rechazada=True saldo=0 intacta=True motivo=True titulo=True
EDITORTEST tienda abierta=True cerrada=True compradas=6/6 archivo=True releidas=6 saldo_inicial=10001200 gastado=2900 saldo=9998300 descontado=True registradas=True piezas=9/9 estado=True fondos=9998300 respaldos=True
EDITORTEST tienda rechazo: No se pudo comprar Control de actitud RCS: la mejora 'upgrade_rcs' ya está comprada.
EDITORTEST catalogo_saldo antes=9998300 suma=3222 despues=9995078 descontado=True
EDITORTEST piezas=10 etapas=1 masa=93,80 valida=True tutorial=completo tutorial_guardado=True
EDITORTEST familias=Tanque (4), Motor (5), Estructura (2)
EDITORTEST adaptado strut_1x1=1->2
EDITORTEST dificultad ajustes=Realistic vuelo=Realistic motor=engine_hawk isp=360/360 motor_masa=1,75/1,75 tanque_masa=0,5/0,5 catalogo_isp=240 catalogo_tanque=2 escalada=True separa=True ok=True
EDITORTEST catalogo=30 paleta=30 seleccionadas=30 faltan=ninguna repetidas=0 texto=ok
EDITORTEST nave_catalogo piezas=30/30 valida=True faltan=ninguna
EDITORTEST diseno piezas=30/30 archivo=True igual=True valida=True aviso="Diseno cargado (30 piezas)."
EDITORTEST clics boton="Cápsula pequeña" rect=12,56/222x31 elegida=True piezas_tras_paleta=0 celda=657,602 colocada=True desvio=True ok=True
EDITORTEST color pintada=#3A6EBE catalogo=#9ea8b2 dibujada=True guardada=True deshecha=True ciclos=6 vacia=True ok=True
EDITORTEST desafios archivo=True pasos=1 desafio=challenge_10km aviso=False segundo=2 cumplido=True respaldo_antes=False respaldo=True respaldo_es_el_anterior=True hash_anterior=2C604BC8995AFB517594E2AC5EC3BD8B72F1F7465881402498F3F9C8B5C2DAC1 hash_vivo=719717A60CF064A651B86430CCF5A365B54C5FA9597E91B232EDE654FDB11609
EDITORTEST carrera estructura=True bloqueado=True comprada=True permitido=True aviso="No se puede lanzar: la pieza 'engine_hawk' no está desbloqueada."
EDITORTEST vuelo estructura=True sin_motor=True sin_combustible=True ambas=True volable=True motor_seco=True sin_booster=True lanzable=True aviso_sin_motor="ESTRUCTURA VALIDA: No vuela: falta un motor. Se puede lanzar igual con Enter." aviso_motor_seco="ESTRUCTURA VALIDA: Listo para lanzar con Enter. Aviso: el motor liquido no tiene combustible."
EDITORTEST ficha_deltav booster=True separador=True cifra="delta-v propio 3549 m/s sin carga"
EDITORTEST aviso_texto aviso="Color de la pieza: #3A6EBE." mostrado=True salto=True no_barra=True ok=True
EDITORTEST ingles_editor medidas=8 restan_espanol=ninguna faltan_ingles=ninguna restaurado_espanol=True motivo_vacio=True ok=True
EDITORTEST ingles_editor barra="Part: Tanque 1×2   rotation 0°   symmetry on   unlocked   family: 4 variants   own delta-v: only on an engine with its own tank / Funds: 1200   missions 0 / Upgrades: none purchased (F7 opens the shop) / Build tutorial: complete. / 3 parts   mass 27,50 t   stages 1   delta-v 0 m/s / STRUCTURE VALID: Ready to launch with Enter. / Left click place   right click delete   R rotate   X symmetry   C part color   Del clear   Enter launch   F5 save design   F9 load   F7 upgrade shop   Esc back"
EDITORTEST ingles_editor motivo_es="ESTRUCTURA INVALIDA: La nave no tiene piezas." motivo_en="STRUCTURE INVALID: The ship has no parts."
EDITORTEST medidas_pantalla paleta_ancho=240/1280 paleta_alto=640/720 paleta_margen=12 status_ancho=1004/1280 status_alto=247/720 status_margen=12 separacion=12 primera="Cápsula pequeña" pieza_ancho=222 pieza_alto=31 barra_alto=8 barra_visible=False tapadas=0 pieza_dentro=True entra=True
EDITORTEST OK
`
Árbol, stderr: vacío.

Archivos finales del export:
- `logs\godot.log`: 340 bytes; SHA256 `0B2253F3C51648519AF1F50725B805F27D082312AB84F47E530C8DD462870D04`.
Archivos finales del árbol:
- `logs\godot.log`: 3837 bytes; SHA256 `029D11212B8F187E0D65DDAD960B3BAB67E879803CD9DE98CCA121269BBCD436`.
No quedaron archivos en el `TEMP` aislado de ninguno.

### `--click-test`

Escena solicitada: `res://Scenes/Main.tscn`. Export: código 1, 0.278 s; árbol: código 0, 0.791 s. El motor del export aborta antes de cargar el código administrado; esto no demuestra que la bandera falte en la DLL, pero sí que la invocación documentada no puede ejecutarla en este artefacto.

Export, stdout:
`text
Godot Engine v4.7.2.stable.mono.official.ed1daf0bf - https://godotengine.org
`
Export, stderr:
`text
ERROR: Scene path was specified on the command line, but this Godot binary was compiled without support for path overrides. Aborting.
To be able to use it, use the `disable_path_overrides=no` SCons option when compiling Godot.

   at: start (main/main.cpp:4108)
`
Árbol, stdout:
`text
Godot Engine v4.7.2.stable.mono.official.ed1daf0bf - https://godotengine.org

CLICTEST marco centro=640,360 nave=315970/0 m error=0,0000 m
CLICTEST 1 sin_alt desplegado=False aviso="Despegue — listo." ok=True
CLICTEST 2 desvio_200 desplegado=False aviso="No hay ninguna pieza de la nave en ese punto." ok=True
CLICTEST 3 alt_clic desplegado=True aviso="Paracaídas 2×1: Desplegar paracaídas." ok=True
CLICTEST OK
`
Árbol, stderr: vacío.

Archivos finales del export:
- `logs\godot.log`: 340 bytes; SHA256 `0B2253F3C51648519AF1F50725B805F27D082312AB84F47E530C8DD462870D04`.
Archivos finales del árbol:
- `logs\godot.log`: 417 bytes; SHA256 `75A72D040893B8405F9BA533318EFE7E0A77CDB79B029613EEE7F437C1336BAD`.
No quedaron archivos en el `TEMP` aislado de ninguno.

### `--color-test`

Escena solicitada: `res://Scenes/Main.tscn`. Export: código 1, 0.273 s; árbol: código 0, 0.784 s. El motor del export aborta antes de cargar el código administrado; esto no demuestra que la bandera falte en la DLL, pero sí que la invocación documentada no puede ejecutarla en este artefacto.

Export, stdout:
`text
Godot Engine v4.7.2.stable.mono.official.ed1daf0bf - https://godotengine.org
`
Export, stderr:
`text
ERROR: Scene path was specified on the command line, but this Godot binary was compiled without support for path overrides. Aborting.
To be able to use it, use the `disable_path_overrides=no` SCons option when compiling Godot.

   at: start (main/main.cpp:4108)
`
Árbol, stdout:
`text
Godot Engine v4.7.2.stable.mono.official.ed1daf0bf - https://godotengine.org

COLORTEST piezas=3/3 primera=#1C5EBA segunda=#D92633 tercera=#CCD6E6 catalogo=#CCD6E6 distintos=True colores_propios=True usa_catalogo=True ok=True
DRAWTEST suelo_piezas=3 suelo_puntos=0 orbita_piezas=0 orbita_puntos=1 orbita_centrado=True zoom_piezas=0 zoom_puntos=1 lado_minimo=1 suelo_cuadrilateros=ok orbita_cuadrilateros=ok zoom_cuadrilateros=ok ok=True
COLORTEST OK
`
Árbol, stderr: vacío.

Archivos finales del export:
- `logs\godot.log`: 340 bytes; SHA256 `0B2253F3C51648519AF1F50725B805F27D082312AB84F47E530C8DD462870D04`.
Archivos finales del árbol:
- `logs\godot.log`: 450 bytes; SHA256 `E657E1B50C15CFE70A458D6D8EB66E3736D9E318AAFEC65281BCD9740DBA5225`.
No quedaron archivos en el `TEMP` aislado de ninguno.

### `--world-test`

Escena solicitada: `res://Scenes/Main.tscn`. Export: código 1, 0.267 s; árbol: código 0, 0.574 s. El motor del export aborta antes de cargar el código administrado; esto no demuestra que la bandera falte en la DLL, pero sí que la invocación documentada no puede ejecutarla en este artefacto.

Export, stdout:
`text
Godot Engine v4.7.2.stable.mono.official.ed1daf0bf - https://godotengine.org
`
Export, stderr:
`text
ERROR: Scene path was specified on the command line, but this Godot binary was compiled without support for path overrides. Aborting.
To be able to use it, use the `disable_path_overrides=no` SCons option when compiling Godot.

   at: start (main/main.cpp:4108)
`
Árbol, stdout:
`text
Godot Engine v4.7.2.stable.mono.official.ed1daf0bf - https://godotengine.org

WORLDTEST 1 semillas=1,2 muestras=360 distintas=360 relieve=1889,82/1889,82 ok=True
WORLDTEST 2 misma_semilla=True sin_semilla=True dificultad_sin_semilla=Normal ok=True
WORLDTEST 3 normal=Normal/314970 realista=Realistic/6299400 escala=20 ok=True
WORLDTEST 4 dificultad=Hard semilla=4242 releida=Hard/4242 terreno_igual=True vuelo=True archivo_borrado=True ok=True
WORLDTEST OK
`
Árbol, stderr: vacío.

Archivos finales del export:
- `logs\godot.log`: 340 bytes; SHA256 `0B2253F3C51648519AF1F50725B805F27D082312AB84F47E530C8DD462870D04`.
Archivos finales del árbol:
- `logs\godot.log`: 457 bytes; SHA256 `994757BA28FB3E74BFEF9AD14B4E9DA1DD262078FF7D249EABB95E5507D6773A`.
No quedaron archivos en el `TEMP` aislado de ninguno.

### `--hub-test`

Escena solicitada: `res://Scenes/Hub.tscn`. Export: código 1, 0.294 s; árbol: código 0, 0.707 s. El motor del export aborta antes de cargar el código administrado; esto no demuestra que la bandera falte en la DLL, pero sí que la invocación documentada no puede ejecutarla en este artefacto.

Export, stdout:
`text
Godot Engine v4.7.2.stable.mono.official.ed1daf0bf - https://godotengine.org
`
Export, stderr:
`text
ERROR: Scene path was specified on the command line, but this Godot binary was compiled without support for path overrides. Aborting.
To be able to use it, use the `disable_path_overrides=no` SCons option when compiling Godot.

   at: start (main/main.cpp:4108)
`
Árbol, stdout:
`text
Godot Engine v4.7.2.stable.mono.official.ed1daf0bf - https://godotengine.org

HUBTEST ingles titulos=3 faltan_ingles=ninguno restan_espanol=ninguno espanol_igual=foto ok=True
HUBTEST saldo archivo=4321 en_archivo=True pantalla=True misiones=True ok=True
HUBTEST desafios catalogo=3 nombres=True cumplido=True pendientes=True activo=True ok=True
HUBTEST mejoras total=6 ramas=3 nombres=True comprada=True sin_comprar=True ramas_ok=True global=True ok=True
HUBTEST escritura intacta=True sin_carrera=True no_rompe=True aviso=True listas=True archivos_ausentes=True
HUBTEST acciones botones=4 ok=True
HUBTEST medida ancho=1200/1280 alto=648/720 margen=24 entra=True
HUBTEST respaldo pasos=2 desde_respaldo=True aviso=True texto="Se cargo desafios.json.bak porque desafios.json no se pudo leer; el archivo danado se aparta como desafios.json.danado al guardar." ok=True
HUBTEST OK
`
Árbol, stderr: vacío.

Archivos finales del export:
- `logs\godot.log`: 340 bytes; SHA256 `0B2253F3C51648519AF1F50725B805F27D082312AB84F47E530C8DD462870D04`.
Archivos finales del árbol:
- `logs\godot.log`: 877 bytes; SHA256 `E18A2E7FAEDD9CA8434ED7FB367C22E7B63CE0182D5B5AEE1CAEEDA149EAC86F`.
No quedaron archivos en el `TEMP` aislado de ninguno.

### `--f9-test`

Escena solicitada: `res://Scenes/Main.tscn`. Export: código 1, 0.274 s; árbol: código 0, 0.763 s. El motor del export aborta antes de cargar el código administrado; esto no demuestra que la bandera falte en la DLL, pero sí que la invocación documentada no puede ejecutarla en este artefacto.

Export, stdout:
`text
Godot Engine v4.7.2.stable.mono.official.ed1daf0bf - https://godotengine.org
`
Export, stderr:
`text
ERROR: Scene path was specified on the command line, but this Godot binary was compiled without support for path overrides. Aborting.
To be able to use it, use the `disable_path_overrides=no` SCons option when compiling Godot.

   at: start (main/main.cpp:4108)
`
Árbol, stdout:
`text
Godot Engine v4.7.2.stable.mono.official.ed1daf0bf - https://godotengine.org

F9TEST carga guardado=True leidas=2 sesion_naves=2 fallas=ninguna borrado=True ok=True
F9TEST OK
`
Árbol, stderr: vacío.

Archivos finales del export:
- `logs\godot.log`: 340 bytes; SHA256 `0B2253F3C51648519AF1F50725B805F27D082312AB84F47E530C8DD462870D04`.
Archivos finales del árbol:
- `logs\godot.log`: 175 bytes; SHA256 `55E06DC8F72909910F35872CB096C25F6B7D93EFA085F0101CE4737A236064BD`.
No quedaron archivos en el `TEMP` aislado de ninguno.

### `--c22-test`

Escena solicitada: `res://Scenes/Main.tscn`. Export: código 1, 0.272 s; árbol: código 0, 1.07 s. El motor del export aborta antes de cargar el código administrado; esto no demuestra que la bandera falte en la DLL, pero sí que la invocación documentada no puede ejecutarla en este artefacto.

Export, stdout:
`text
Godot Engine v4.7.2.stable.mono.official.ed1daf0bf - https://godotengine.org
`
Export, stderr:
`text
ERROR: Scene path was specified on the command line, but this Godot binary was compiled without support for path overrides. Aborting.
To be able to use it, use the `disable_path_overrides=no` SCons option when compiling Godot.

   at: start (main/main.cpp:4108)
`
Árbol, stdout:
`text
Godot Engine v4.7.2.stable.mono.official.ed1daf0bf - https://godotengine.org

C22TEST p5 listo=True acelerador=0,000->0,182->0,149 eje=0,182/0,149 giro_a=1 eje_a=1 giro_d=-1 eje_d=-1 suelto=True ok=True
C22TEST p9 antes=True pasos=2 pasos_disco=2 archivo=True partida=True aviso_guarda=True ok=True
C22TEST n8 amerizar modo=Splashed premio=198 esperado=198 saldo=1398 misiones=1 impacto=23,94 ok=True
C22TEST n12 guardar=True cargar=True naves=1 premio1=198 saldo1=1398 premio2=0 saldo2=1398 vuelve_a_cobrar=False ok=True
C22TEST n12b guardar=True cargar=True premio3=0 saldo3=1398 misiones=1 vuelve_a_cobrar=False ok=True
C22TEST OK
`
Árbol, stderr: vacío.

Archivos finales del export:
- `logs\godot.log`: 340 bytes; SHA256 `0B2253F3C51648519AF1F50725B805F27D082312AB84F47E530C8DD462870D04`.
Archivos finales del árbol:
- `desafios.json`: 227 bytes; SHA256 `719717A60CF064A651B86430CCF5A365B54C5FA9597E91B232EDE654FDB11609`.
- `logs\godot.log`: 634 bytes; SHA256 `92B47619E6F6A55A6B4F4C7E7363DC1396393C33D7B3836AC71CA08C86DE5724`.
- `partida.json`: 4121 bytes; SHA256 `9C9F4C8DC499EFC42EAFEEC9C6B1ED5BE77BEB2B19817FDC3425197A3CD64C19`.
No quedaron archivos en el `TEMP` aislado de ninguno.

### `--c22-drop-test`

Escena solicitada: `res://Scenes/Main.tscn`. Export: código 1, 0.274 s; árbol: código 0, 0.767 s. El motor del export aborta antes de cargar el código administrado; esto no demuestra que la bandera falte en la DLL, pero sí que la invocación documentada no puede ejecutarla en este artefacto.

Export, stdout:
`text
Godot Engine v4.7.2.stable.mono.official.ed1daf0bf - https://godotengine.org
`
Export, stderr:
`text
ERROR: Scene path was specified on the command line, but this Godot binary was compiled without support for path overrides. Aborting.
To be able to use it, use the `disable_path_overrides=no` SCons option when compiling Godot.

   at: start (main/main.cpp:4108)
`
Árbol, stdout:
`text
Godot Engine v4.7.2.stable.mono.official.ed1daf0bf - https://godotengine.org

C22TEST n13 cerrar premio=198 saldo=1398 pasos_memoria=2 desafios=False partida=False carrera=True saldo_disco=1398 aviso="Landing complete: +198 credits. Funds: 1398." aviso_ingles=True ok=True
C22TEST cierre OK
`
Árbol, stderr: vacío.

Archivos finales del export:
- `logs\godot.log`: 340 bytes; SHA256 `0B2253F3C51648519AF1F50725B805F27D082312AB84F47E530C8DD462870D04`.
Archivos finales del árbol:
- `carrera.json`: 194 bytes; SHA256 `C9EEEFA527B18ED6A2834B0194D3D668CD4D4F66152CA16C7170F3D24FB98450`.
- `logs\godot.log`: 291 bytes; SHA256 `A98E513452FD1E8A27D683DF283420CCD7D6CE8F3E217B4D8B0DF99493949A49`.
No quedaron archivos en el `TEMP` aislado de ninguno.

### `--c22-reopen-test`

Escena solicitada: `res://Scenes/Main.tscn`. El export tuvo el mismo aborto de override de ruta, código 1. La primera ejecución del árbol usó un perfil nuevo y falló porque esta prueba espera la carrera persistida por `--c22-drop-test`; no se presenta ese fallo como defecto del juego.

Export, stdout:
`text
Godot Engine v4.7.2.stable.mono.official.ed1daf0bf - https://godotengine.org
`
Export, stderr:
`text
ERROR: Scene path was specified on the command line, but this Godot binary was compiled without support for path overrides. Aborting.
To be able to use it, use the `disable_path_overrides=no` SCons option when compiling Godot.

   at: start (main/main.cpp:4108)
`
Árbol aislado, código 1, stdout:
`text
Godot Engine v4.7.2.stable.mono.official.ed1daf0bf - https://godotengine.org

C22TEST n13 reabrir pasos=0 desafios=False saldo=1200 esperado=1398 misiones=0 partida=False perdido=True conservado=False ok=False
C22TEST reabrir FALLIDO
`
Árbol aislado, stderr: vacío.

Repetición correcta del árbol con el mismo perfil para las dos banderas: `--c22-drop-test` salió 0 y después `--c22-reopen-test` salió 0, ambos con stderr vacío.

Secuencia, `--c22-drop-test`:
`text
Godot Engine v4.7.2.stable.mono.official.ed1daf0bf - https://godotengine.org

C22TEST n13 cerrar premio=198 saldo=1398 pasos_memoria=2 desafios=False partida=False carrera=True saldo_disco=1398 aviso="Landing complete: +198 credits. Funds: 1398." aviso_ingles=True ok=True
C22TEST cierre OK
`
Secuencia, `--c22-reopen-test`:
`text
Godot Engine v4.7.2.stable.mono.official.ed1daf0bf - https://godotengine.org

C22TEST n13 reabrir pasos=0 desafios=False saldo=1398 esperado=1398 misiones=1 partida=False perdido=True conservado=True ok=True
C22TEST reabrir OK
`
Efecto final de la secuencia: `carrera.json`, 194 bytes, SHA256 `C9EEEFA527B18ED6A2834B0194D3D668CD4D4F66152CA16C7170F3D24FB98450`, además de los dos registros de Godot.

## No medido

- `--hud-test`: **NO_MEDIDO**. La prueba de píxeles exige framebuffer y ventana (`PRUEBAS.md:575-576`); no se abrió una ventana y no se lo cuenta como verde.
- `--fps-instrument`: **NO_MEDIDO**. `SelfTest.cs:120-126` declara que mide tiempos entre cuadros de una ventana real; no corresponde a esta ejecución headless.
- Para los nueve identificadores con escena explícita, el resultado del autotest dentro del export queda **NO_MEDIDO**: el motor aborta antes de despacharlo. La salida 1 y su causa sí están medidas y son un hallazgo, no un pase.

## Veredicto y límites

**DIFERENCIAS MEDIDAS: no se acredita regresión exacta.** De los 27 identificadores headless documentados, 19 reproducen exactamente código, stdout, stderr y archivos finales; `--perf-test` pasa en ambos con el mismo digest y varía solo en tiempos. Quedan siete diferencias en ese conjunto: `--save-test` se interrumpe en el export y seis pruebas con escena explícita no pueden iniciar por la falta de soporte para path overrides. Las tres C22 adicionales tampoco pueden iniciar en el export por esa misma causa.

No se observó ninguna diferencia en los 19 casos exactos. Tampoco se convirtió el código 0 de `--save-test` en un pase: faltan sus casos 3 a 10e y el cierre `SAVETEST OK`. La causa de las escenas explícitas es anterior al despacho de las banderas; afirmar que fueron recortadas del ensamblado excedería la evidencia.

Después de las ejecuciones, el artefacto conserva 191 archivos y 190.576.543 bytes; el ejecutable y el PCK conservan los SHA256 de la sección de integridad. `Get-Process Godot*` dio `NO_GODOT_PROCESSES` antes y `AFTER_GODOT_PROCESSES=0` después. No aparecieron `game/.godot`, `game/bin`, `game/obj`, `src/Ors.Core/bin` ni `src/Ors.Core/obj` en el worktree.

El temporal de esta unidad queda declarado para revisión y limpieza posterior: `%LOCALAPPDATA%\Temp\opencode\ors-c24c-731`. Contiene la copia de fuentes, el build, los perfiles y las salidas crudas. El artefacto del ítem 730 no se modificó ni se borró.

## Key Learnings

- Un export puede ejecutar correctamente la escena principal y aun así no aceptar overrides de escena: el motor oficial usado aquí aborta antes de cargar el autotest solicitado.
- Código 0 no equivale a autotest completado: tras una excepción administrada, `--quit-after` puede cerrar el proceso sin línea `OK`; hay que exigir el veredicto y revisar stderr.
- `ProjectSettings.GlobalizePath("res://")` no es una ruta utilizable por este `--save-test` dentro del export; la comprobación de “fuera del worktree” debe tener una estrategia válida para ese runtime.
- Los perfiles nuevos por bandera son necesarios para aislar al jugador, pero una prueba diseñada como secuencia, como C22 cierre/reapertura, debe compartir explícitamente el perfil de su paso anterior.
- Los checksums de documentos PDB permiten comprobar identidad de las fuentes C# sin Git; no prueban por sí solos la identidad de recursos ni de archivos generados.
