# Manual contra código: verificación de afirmaciones de comportamiento (ítem 341)

Alcance: **sólo comportamiento**. Las cifras y las tablas de piezas no se
auditan acá (están congeladas en otro ítem); cuando una fila las repite, se
verifica la parte conductual.

Método: se recorrió `docs/MANUAL.md` por secciones y cada afirmación de
comportamiento se contrastó con el código de este worktree
(`game/Scripts/Main.cs`, `Hud*.cs`, `Editor.cs`, `PauseMenu.cs`,
`src/Ors.Core/**`). El manual **no se edita**: las falsas se corrigen en su
propio ítem.

Convención de citas: `archivo:línea` del worktree actual, tal como se leyó.

Revalidación del ítem 361 (2026-11-29): se resolvió **cada cita** contra el árbol
integrado (`master`), buscando el **texto citado** y no el número, porque los
números se corren con cada unidad. Se corrigieron las citas que ya apuntaban a
otro código y el veredicto de una fila cuyo código cambió (el anillo). Recuento
actualizado: 172 ciertas, 3 falsas, 6 dudosas.

---

## 1.1 Construir en el editor

| Afirmación | manual | código | veredicto |
| --- | --- | --- | --- |
| La paleta agrupa 30 piezas en nueve categorías (mando, tanque, motor, estructura, aerodinámica, utilidad, separador, atraque, RCS) | 19-21 | `PartDefinition.cs:9-20` (nueve valores); el catálogo tiene 30 entradas | cierta |
| Clic izquierdo coloca, clic derecho borra | 25-26 | `Editor.cs:1591-1598` | cierta |
| `R` rota en cuatro pasos de 90° | 27 | `Editor.cs:1541-1544` (`(_rotation + 1) % 4`) | cierta |
| `X` activa o desactiva la simetría | 28 | `Editor.cs:1547-1550` | cierta |
| `Supr` borra toda la nave | 29 | `Editor.cs:1553-1557` | cierta |
| `Enter` lanza | 30 | `Editor.cs:1560-1562` | cierta |
| `F5` guarda el diseño y `F9` lo carga | 31-32 | `Editor.cs:1564-1570`; `SaveDesign` en 1709 | cierta |
| `F7` abre la tienda de mejoras | 33 | `Editor.cs:1518-1524` | cierta |
| `Esc` vuelve al menú | 34 | `Editor.cs:1572-1576` | cierta |
| Con simetría cada colocación agrega dos instancias reflejadas | 36-37 | `Editor.cs:1629-1632` (`AddMirrored`) | cierta |
| La pieza elegida aparece en la línea de estado con su rotación | 38 | `Editor.cs:1454` (`rotacion {_rotation * 90}°`) | cierta |
| `Enter` sólo lanza si la estructura es válida; se muestra «ESTRUCTURA VALIDA» o la lista de errores | 40-42 | `Editor.cs:1666-1673` (corta si inválida) y `1441-1442` (`ESTRUCTURA VALIDA` / errores) | cierta |
| Al lanzar se guarda el diseño | 42-43 | `Editor.cs:1687-1691` | cierta |
| Sólo se coloca una pieza desbloqueada; las bloqueadas se compran desde la paleta | 45-48 | `Editor.cs:1615-1627` | cierta |
| Los créditos entran por un solo camino: llegar a 1 km y volver a posarse | 50-54 | `FlightIncome.cs:74-94` (despegue ≥1 km y salto a apoyada/amerizada) | cierta |
| Seis mejoras en tres ramas, con requisito en las de segundo nivel | 56-59 | `UpgradeTree.cs:83-142` (seis entradas, `Requires` en `118` y `129` y `139`) | cierta |
| Sólo «Aterrizaje de precisión» cambia la física del vuelo; las otras cinco sólo desbloquean piezas | 70-75 | `PrecisionLandingRules.cs:38` es el único consumidor de una mejora en vuelo (`UpgradeFeature` sólo se lee ahí) | cierta |
| La dificultad se aplica al colocar la pieza y no reescala lo ya construido | 77-79 | `Editor.cs:1607-1608` (`Scaled`) y `1631-1635` (se guarda la definición escalada) | cierta |
| Cada mejora de la tabla tiene su fuente en `UpgradeTree.cs:65-73`… `115-124` | 63-68 | `UpgradeTree.cs:83-142`: `65-73` cae en `Require`/`IsRequirementMet`, no en las mejoras | **falsa (cita)** |

## 1.2 Lanzar

| Afirmación | manual | código | veredicto |
| --- | --- | --- | --- |
| `Enter` en el editor abre el vuelo con la nave apoyada | 83-84 | `Main.cs:144-151` (arranca en el suelo y endereza el morro) | cierta |
| En vuelo `Enter` enciende la etapa activa y, si está «apoyada», además despega | 84-86 | `Main.cs:568-580`; `FlightSimulator.cs:1292-1304` (`Launch` sólo sale de `Landed`) | cierta |
| En ese momento se toma la foto que usa `F4` | 86-87 | `Main.cs:573-576` (sólo si `Landed`) y `154-156` (foto al abrir la escena) | cierta |
| En vuelo libre `Enter` reenciende motores tras un corte o una separación | 86-87 | `Main.cs:568-580`; `Vessel.cs:1445-1465` | cierta |
| `Espacio` separa la etapa activa | 89 | `Main.cs:548-551`; `Vessel.cs:1360-1385` | cierta |
| El HUD muestra la etapa como «Etapa n/total» | 89-90 | `Hud.Telemetry.cs:160` | cierta |

## 1.3 Volar

| Afirmación | manual | código | veredicto |
| --- | --- | --- | --- |
| `W`/`S` mueven el acelerador a 0,8 por segundo | 94-95 | `Main.cs:336-344` (`delta * 0.8`) | cierta |
| `A` y `D` giran la nave | 95 | `Main.cs:347-355`; el par llega por RCS (`Vessel.cs:648-660`), por cardán con motor encendido (`Vessel.cs:607-628`) o por aletas con aire (`ControlSurfaceRules.cs:185-206`) | dudosa (no dice que haga falta una fuente de par; el cohete de la partida rápida no lleva RCS) |
| El giro y el empuje dependen de que la nave tenga control | 95-97 | `Vessel.cs:568-575` (`ApplyThrust` sin control no empuja) y `648-654` | cierta |
| Una cápsula sin tripulante no responde; un núcleo de sonda vuela solo | 96-97 | `CrewControl.cs:26-48` | cierta |
| `P` hace toda la inserción: vertical, giro gradual, corte al apoapsis de 100 km, costa y quema prógrada | 99-102 | `Main.cs:801-811`; `AscentGuidance.cs:36-52`, `101-138`, `159-167` | cierta |
| Otra pulsación de `P` apaga el piloto y devuelve el mando | 102 | `Main.cs:803` (`_guidance = null`) | cierta |
| Modos de vuelo: vuelo, rieles, apoyada, amerizada y destruida | 104-107 | `Hud.Telemetry.cs:23-31` | cierta |
| `T` sube, `,` baja un escalón y `R` vuelve a tiempo real | 109-110 | `Main.cs:1487-1508`; `TimeWarpController.cs:54-78` | cierta |
| Cuatro escalones de física y diez de rieles, limitados por el ajuste | 110-111 | `TimeWarpController.cs:16`, `89-96`; `Main.cs:246` | cierta |
| Bajar conserva el camino (×5→×3→×2) y `R` vuelve a ×1 | 112-114 | `TimeWarpController.cs:66-78` | cierta |
| `Esc` pausa y reanuda | 116 | `Main.cs:490-502`; `Main.cs:780-790` | cierta |
| `F5` guarda la partida y `F9` la carga | 116 | `Main.cs:1603-1655` | cierta |
| `F2` silencia o reactiva el audio | 117 | `Main.cs:560-562` | cierta |
| `F4` vuelve a la foto del lanzamiento, que es única y se reemplaza al lanzar | 119-125 | `RevertStack.cs:57`, `72-79`, `109-124`; `Main.cs:1531-1555` | cierta |
| Los dos cortes del núcleo (30 s y 3 min) devuelven esa misma foto y no tienen tecla | 120-125 | `RevertStack.cs:34-40`, `89-102` (`RevertTo` termina en `RevertToLaunch`) | cierta |
| `F6` deja la nave en una órbita circular de 100 km prógrada | 129-130 | `Main.cs:2169-2192`; `Teleport.cs:82-130` | cierta |
| `F7` deja la nave apoyada en la superficie, en la longitud actual; sobre el mar ameriza; no elige cuerpo | 131-134 | `Main.cs:2206-2235`; `Teleport.cs:37-72` (`Splashed` si es agua) | cierta |
| `E` abre el editor y abandona el vuelo | 135 | `Main.cs:664-666` | cierta |

## 1.4 Mapa y vista del sistema

| Afirmación | manual | código | veredicto |
| --- | --- | --- | --- |
| `M` alterna el mapa y `V` la vista del sistema | 139-140 | `Main.cs:586-598` | cierta |
| `+`/`-` hacen zoom entre 0,02 y 64 | 141 | `Main.cs:676-682` | cierta |
| `Tab` recorre los cuerpos que orbitan el actual y al final deja la selección vacía | 143-145 | `Main.cs:1996-2032` (`Parent == CurrentBody`; índice fuera de rango → `null`) | cierta |
| El destino elegido queda fijado y el HUD muestra su plan | 145-146 | `Main.cs:2021-2031`; `Hud.Telemetry.cs:90-99` | cierta |

## 1.5 Nodos de maniobra

| Afirmación | manual | código | veredicto |
| --- | --- | --- | --- |
| `N` crea el nodo en el próximo apoapsis (60 s si la órbita es abierta) | 152 | `Main.cs:837-859` | cierta |
| `J`/`L` suman o restan 50 m/s prógrado; `I`/`K` 25 m/s radial | 153-154 | `Main.cs:605-619` | cierta |
| `B` borra el nodo | 155 | `Main.cs:621-623`, `877-885` | cierta |
| `X` pone al piloto a ejecutar el nodo | 156 | `Main.cs:652-654`, `891-915` | cierta |
| Crear un nodo exige estar en órbita y la órbita de referencia se congela | 158-159 | `Main.cs:839-846` | cierta |
| `X` vuelve a tiempo real, enciende la etapa y quema; sin motor no hay quema; al terminar el nodo se borra | 159-162 | `Main.cs:899-915` (`Warp.Reset`, `SetEngines(true)`, rechazo si `burn` infinito) y `917-936` | cierta |

## 1.6 Transferencias

| Afirmación | manual | código | veredicto |
| --- | --- | --- | --- |
| `Tab` elige destino y `G` inicia; hacen falta destino y órbita, y el HUD explica cuál falta | 166-168 | `Main.cs:942-955`; `Hud.Telemetry.cs:107-118` | cierta |
| El plan trae ventana, delta-v de salida y llegada, tiempo de viaje y captura | 168-169 | `Hud.Telemetry.cs:90-99`; `TransferAutopilot` (fase `Capture`) | cierta |
| El piloto de transferencia ajusta la escala por su cuenta y devuelve el control al terminar | 169-171 | `Main.cs:395-404` | cierta |

## 1.7 Aterrizar y amerizar

| Afirmación | manual | código | veredicto |
| --- | --- | --- | --- |
| Al tocar el terreno la nave pasa a «apoyada» y su velocidad se anula | 175-176 | `FlightSimulator.cs:643-649` | cierta |
| La tolerancia que manda es la de la pieza más frágil unida; con más de 4× la nave se destruye | 176-178 | `FlightSimulator.cs:1076-1086` (`CrashSpeed` = mínimo) y `614` (`CatastrophicImpactFactor`) | cierta |
| «Aterrizaje de precisión» multiplica ×1,5 sólo la tolerancia de las patas | 182-185 | `LandingRules.cs:45-52`; `FlightSimulator.cs:945-951` | cierta |
| El agua multiplica por 3 la tolerancia y deja la nave en «amerizada», donde decide la flotabilidad | 187-188 | `FlightSimulator.cs:610`, `633-641`, `686-693` | cierta |
| Al desplegar sin motor el HUD informa «sin motor encendido» | 242 | `Hud.Telemetry.cs:81` | cierta |
| El HUD informa la causa de la destrucción: sobrecalentamiento o impacto con su velocidad | 189-190 | `Hud.Telemetry.cs:48-52` | cierta |
| `F` exige aire con densidad, 3-250 m/s relativos, un paracaídas cerrado y nave ni destruida ni apoyada; no hay altura mínima | 192-195 | `ParachuteRules.cs:189-239`; `53`, `64`, `72` | cierta |
| El despliegue tiene dos fases: 10 % del área y apertura total bajo el 20 % de la altura máxima (500 m escalados por el cuerpo) | 195-198 | `ParachuteRules.cs:98`, `114-138` | cierta |
| `Alt + clic` despliega una pieza concreta | 199 | `ActivationZone.cs:251-254` | cierta |

## 1.8 Qué te dice el HUD

| Afirmación | manual | código | veredicto |
| --- | --- | --- | --- |
| El HUD es sólo texto: no intercepta el clic sobre las piezas | 203-204 | `Hud.cs:307` (`MouseFilter = Ignore`) | cierta |
| Telemetría arriba a la izquierda, avisos debajo, ayuda en el borde inferior | 204-206 | `Hud.cs:120-123`, `159-164` | cierta |
| Los avisos se borran solos a los 5 s | 206 | `Hud.cs:373-379` | cierta |
| Cada línea aparece sólo si tiene algo que informar | 208-212 | `Hud.Telemetry.cs:147-179` (todas las líneas de pieza son condicionales) | cierta |
| `Altura` cuenta la superficie del agua | 216 | `FlightSimulator.cs:259-268` | cierta |
| `Velocidad` trae total, vertical (positiva al ascender) y horizontal | 217 | `Hud.Telemetry.cs:149`; `FlightSimulator.cs:274-288` | cierta |
| `Descenso` sólo con aire y sólo si no está apoyada, amerizada ni destruida | 218 | `Hud.Marks.cs:225-236` | cierta |
| apoapsis/periapsis se miden sobre el radio del cuerpo | 219 | `Hud.Telemetry.cs:37-38` | cierta |
| `sin orbita` cubre nave quieta, caída vertical, geometría degenerada o energía no finita | 220 | `ConicOrbit.cs:129-193` (también rechaza la banda de la parábola, `168-171`, que el manual no nombra) | dudosa (lista incompleta: la banda parabólica también muestra `sin orbita`) |
| `Combustible`, `masa` y `delta-v` siempre | 221 | `Hud.Telemetry.cs:152-153` | cierta |
| `Etapa` publica el empuje máximo de los motores encendidos y la relación empuje-peso con la gravedad de superficie | 222 | `Hud.Telemetry.cs:160-162`; `Vessel.cs:127`, `161-166`, `216-217` | cierta |
| Los dos números no bajan al bajar el acelerador | 222 | `Vessel.cs:127` (`SumThrust(1.0)`) | cierta |
| `Modo` no repite si está en física o en rieles | 223 | `Hud.Telemetry.cs:163-167` | cierta |
| `[piloto automatico]` sale de la fase real del piloto | 224, 304-309 | `Hud.Marks.cs:22-23` (`guidance.OrbitReached`) | cierta |
| `[anclada]` mientras la nave siga anclada | 225 | `Hud.Marks.cs:33-34` | cierta |
| `[dano: …]` cuando alguna pieza unida baja del 90 % | 226 | `Hud.Marks.cs:48`, `63-77` | cierta |
| El nombre de la pieza dañada va sin acentos, «como el resto del HUD» | 226 | `Hud.Marks.cs:77` (usa `AccentFree`), pero `Hud.Telemetry.cs:51` imprime `DisplayName` sin filtrar | dudosa (la línea de SOBRECALENTAMIENTO sí lleva tildes) |
| `Temperatura` muestra la pieza más caliente y la tolerancia más frágil; avisa sobre el 70 % | 227 | `Hud.Telemetry.cs:56-67` | cierta |
| `Booster` informa quema restante, total y los tres estados | 228 | `Hud.Telemetry.cs:238-249` | cierta |
| `Globo` informa la reserva y distingue sustentar / «sin sustentacion (hace falta atmosfera)» / `desinflado` | 229, 296-298 | `Hud.Telemetry.cs:269-281`: el texto depende sólo de `sustains` y de `gas > 0`, no de si la bolsa está inflada; un globo desinflado con gas en plena atmósfera informa «hace falta atmosfera» | **falsa** |
| `Energia` aparece con batería unida | 230 | `Hud.Telemetry.cs:291-295` (`PowerCapacity > 0`, sólo la batería la aporta: `PartCatalog.cs:578`) | cierta |
| `Ruedas` informa tracción y estado; la batería no se repite ahí | 231 | `Hud.Telemetry.cs:329-345` | cierta |
| `Aletas` en valor absoluto, con `sin aire` bajo 1e-5 y `neutras` sin par | 232 | `Hud.Telemetry.cs:366-378`; `ControlSurfaceRules.cs:79`, `150-172` | cierta |
| `Paracaidas` plegado informa área y ventana; desplegado, área efectiva, fase y cuántos siguen plegados | 233 | `Hud.Telemetry.cs:408-436` | cierta |
| `Torre` informa `armada`, `armada, sin poder abortar` con motivo, o `usada o desprendida`, y cuenta las unidas o el total | 234 | `Hud.Telemetry.cs:467-488` | cierta |
| `Carenado` informa `puesto` con su velocidad o `separado` con la que tuvo; el verbo acompaña la cuenta | 235 | `Hud.Telemetry.cs:514-529` | cierta |
| `Sonda` informa masa seca y generación | 236 | `Hud.Telemetry.cs:551-554` | cierta |
| `RCS` informa cantidad, empuje sumado, autoridad, combustible de la etapa y estado | 237 | `Hud.Telemetry.cs:575-592` | cierta |
| `Anillo` informa giro, gravedad en el borde y `girando`/`detenido` | 238 | `Hud.Telemetry.cs:605-615` | cierta |
| `EVA` informa propelente y rumbo, sin repetir el oxígeno | 239 | `Hud.Telemetry.cs:619-624` | cierta |
| `Acople` exige puerto propio y una vecina no destruida en el mismo cuerpo con puertos a 50 m o menos; gana la más cercana; sin puerto en la vecina no hay línea | 240 | `Hud.Marks.cs:176-211` | cierta |
| `Acople` prioriza distancia, después velocidad y después ángulo | 240 | `Hud.Marks.cs:127-149` | cierta |
| El aviso `Acople con …` es un mensaje temporal y la señal se apaga en ese mismo paso | 241 | `Main.cs:1899-1937`; `Hud.Marks.cs:164-165` | cierta |
| `Nodo` informa tiempo, delta-v por eje, total y duración; sin motor dice `sin motor encendido` | 242 | `Hud.Telemetry.cs:77-86` | cierta |
| `Destino` informa salida, llegada, viaje y ventana, o `sin ventana proxima` | 243 | `Hud.Telemetry.cs:90-99` | cierta |
| `Destino … sin plan (motivo)` publica la causa del planificador y no una frase fija | 244-250 | `Hud.Telemetry.cs:100-119`; `TransferPlanner.cs:229-262` (las seis cadenas coinciden textualmente) | cierta |
| `Mision` sale del historial, no del instante | 251 | `Hud.Telemetry.cs:139-145` | cierta |
| `Piloto` traduce la fase al español y muestra el error de puntería | 252, 311-320 | `Hud.Telemetry.cs:122-128`; `Hud.Marks.cs:304-312` | cierta |
| `Transferencia` traduce la fase al español | 253, 311-320 | `Hud.Telemetry.cs:131-135`; `Hud.Marks.cs:319-329` | cierta |
| `Tripulacion` informa cuántos adentro sobre el total y el oxígeno del que salió | 254 | `Main.cs:1159-1162` | cierta |
| `Desafio` rota al siguiente en el mismo vuelo, avisa `completado`/`fallido` y se juega el primero no cumplido (altura, órbita, regreso); con los tres queda el regreso | 255 | `Main.cs:1234-1293`; `ChallengeCatalog.cs:33-34`, `62-70` | cierta |
| `Fondos` aparece mientras haya una carrera cargada | 256 | `Hud.Telemetry.cs:187-188`; en vuelo la carrera siempre existe (`Main.cs:2301-2313` crea una nueva si no hay archivo), así que la línea aparece siempre | dudosa (la condición real es «siempre en vuelo») |
| `Tutorial` muestra paso, título y pista, y desaparece al completarse | 257 | `Main.cs:1300-1319` | cierta |
| `SOBRECALENTAMIENTO` sólo en modo destruida y sólo si hubo calor | 258 | `Hud.Telemetry.cs:48-52` | cierta |
| `IMPACTO A n m/s` sólo en modo destruida sin sobrecalentamiento | 259 | `Hud.Telemetry.cs:52` | cierta |
| Descenso: `ascendiendo` con caída 0; `superando la terminal` a más del 5 %; `casi terminal` en la banda; `frenando` por debajo | 261-277 | `Hud.Marks.cs:256-291` | cierta |
| El margen del 5 % existe para que el texto no parpadee | 273-276 | `Hud.Marks.cs:272-291` | cierta |
| Ruedas: el estado se decide en el orden sin contacto / sin mando / sin energía / detenidas / traccionando | 279-283 | `Hud.Telemetry.cs:331-339` | cierta |
| La tracción es fricción (1,0) por carga, repartida por igual entre las ruedas unidas | 285-292 | `TractionRules.cs:71`, `185-195` | cierta |
| Las líneas de pieza sobreviven a la pieza agotada; torre y carenado informan después de irse | 294-302 | `Hud.Telemetry.cs:238-249`, `452-488`, `499-529` | cierta |

## 2. Controles

| Afirmación | manual | código | veredicto |
| --- | --- | --- | --- |
| La tabla del manual es la que genera `ControlsText` en `Hud.cs:217` | 324-325 | `ControlsText` está en `Hud.cs:255-275`; `217` cae en su comentario | dudosa (cita imprecisa) |
| Las 39 filas de teclas de la tabla existen con esa acción | 327-365 | `Hud.cs:257-274`; `Main.cs:546-683` (discretas) y `336-376` (continuas) | cierta |
| Flechas arriba/abajo trasladan con RCS gastando el mismo propelente de la etapa y la misma batería que el giro, y sólo con propulsor, combustible y energía | 349 | `Main.cs:363-367`; `Vessel.cs:685-715` (`DrainReactionControl`) | cierta |
| Con `Shift` las flechas laterales pasan al RCS y la rueda no las recibe | 350 | `Main.cs:1454-1459` (`ManualDrive` devuelve 0 con `shiftHeld`) | cierta |
| `C` recorre las naves en vuelo | 352 | `Main.cs:1806-1821` | cierta |
| `Y` crea a 25 m otra nave con sonda, puerto y tanque | 353 | `Main.cs:1824-1844` | cierta |
| `U` trasvasa 0,5 t desde otra nave atracada a la activa | 354 | `Main.cs:1850-1880` | cierta |
| `O` pasa a la etapa de arriba lo que quepa de la activa y sólo si hay hueco | 355, 376-384 | `Main.cs:1766-1803` (`PumpActiveStageUp`) | cierta |
| `Alt + clic` ejecuta la acción disponible de la pieza | 356 | `Main.cs:475-483`; `ActivationZone.cs:405-441` | cierta |
| Las acciones de `Alt + clic` son: paracaídas, motor, carenado, anillo, anclar/soltar base, reabastecer o reparar | 367-369 | `ActivationZone.cs:14-52` y `251-285`: además infla y desinfla el globo (`276-278`), que la lista no nombra | dudosa (enumeración incompleta) |
| Con `Shift` apretado la misma pulsación no pide las dos cosas | 350 | `Main.cs:373-376` | cierta |
| `O` no tiene trasvase hacia abajo a propósito y no sirve para reencender un motor seco | 386-396 | `Main.cs:1754-1764`; `Vessel.cs:1108-1124` (el motor drena todos los tanques unidos) | cierta |
| Con `H` el tripulante sale, aparece una línea extra y la nave deja de responder; `W`/`S` empujan y `A`/`D` giran al tripulante | 400-410 | `Main.cs:564-566`, `325-333`, `1044-1095` | cierta |
| Si además hay núcleo de sonda, la nave sigue respondiendo | 403-404 | `CrewControl.cs:31-48` | cierta |
| La tabla del editor (§2) coincide con las teclas reales | 414-424 | `Editor.cs:1512-1598`; `1441-1465` | cierta |

## 3. Piezas (sólo comportamiento)

| Afirmación | manual | código | veredicto |
| --- | --- | --- | --- |
| La cápsula sin tripulante no responde; el núcleo de sonda vuela solo | 434-435 | `CrewControl.cs:26-48` | cierta |
| El booster tiene ignición única, empuje fijo y no se apaga | 446 | `BoosterRules.cs:35-79` | cierta |
| El anillo se activa con `Alt + clic` y tarda 2 s en llegar a régimen; otro `Alt + clic` lo detiene | 454 | `ArtificialGravity.cs:42` fija `SpinUpSeconds = 2.0`; la rampa avanza con el tiempo de vuelo (`ArtificialGravity.cs:350-355`) y la llama el paso de física (`FlightSimulator.cs:466`) | cierta |
| La tubería sólo reordena el drenaje y no agrega alcance | 450 | `Vessel.cs:1026-1033`, `1069-1077` | cierta |
| La rueda tracciona sólo con contacto, control y batería; gasta 1 u/s y no pasa de 20 m/s | 451 | `Vessel.cs:761-835`; `TractionRules.cs:93`, `105`; `FlightSimulator.cs:890` | cierta |
| La torre aborta con `Retroceso` y se gasta en un solo uso | 452 | `AbortRules.cs:211-237`, `264-324` | cierta |
| El separador corta la pila y aplica el impulso de separación | 453 | `Vessel.cs:1360-1385`; `FlightSimulator.cs:1354-1382` | cierta |
| El carenado tapa lo de abajo (una pieza tapada no enciende) y se separa con `Alt + clic` | 454 | `CoverageRules.cs:38-59`, `129-130`; `FlightSimulator.cs:1403-1421` | cierta |
| El cono no cambia el arrastre porque el área la fija la pieza más ancha | 455 | `Vessel.cs:240-257` | cierta |
| La aleta sólo genera par con aire | 456 | `ControlSurfaceRules.cs:150-172` | cierta |
| El paracaídas se despliega con `F` con aire entre 3 y 250 m/s y abre entero bajo 500 m | 457 | `ParachuteRules.cs:53-72`, `114-123` | cierta |
| El globo sustenta sólo con atmósfera y tiene 90 s de gas | 458 | `BalloonRules.cs:96-107`, `278-284` | cierta |
| La pata sólo aporta su tolerancia, sin muelle ni amortiguación | 460 | `LandingRules.cs:45-52` es el único efecto de la pieza en el choque | cierta |
| La batería almacena y no genera | 461 | `PartCatalog.cs:576-578` | cierta |
| El módulo de base se ancla con `Alt + clic`, ofrece soltar si no hay visita atendible y servicio si la hay; tapa lo de abajo | 462 | `ActivationZone.cs:280-285`, `329-352`; `CoverageRules.cs:129-130` | cierta |
| El puerto atraca a 2 m, 2 m/s y 10° o menos | 463 | `DockingRules.cs:49-55`, `91-126` | cierta |

## 3.1 El módulo de base ofrece una acción por vez

| Afirmación | manual | código | veredicto |
| --- | --- | --- | --- |
| Sin anclar ofrece «Anclar base»; anclado con visita atendible ofrece servicio; anclado sin visita ofrece «Soltar base» | 467-473 | `ActivationZone.cs:329-352` | cierta |
| Reparar gana si la visitante tiene piezas dañadas; si está sana, reabastecer | 469-472 | `ActivationZone.cs:344-348` | cierta |
| Cada toque de reparación devuelve hasta 0,2 de integridad y cuesta hasta 2 unidades de batería | 470-471 | `BaseRules.cs:337`, `346`; `ActivationZone.cs:175` | cierta |
| Una visita es atendible si está en el mismo cuerpo, apoyada y a 5 m o menos | 475-476 | `BaseRules.cs:249-290` | cierta |
| En esos casos no aparece el motivo: el toque suelta el anclaje | 477-480 | `ActivationZone.cs:318-322`, `351` | cierta |
| Con la visitante sana y el tanque lleno sigue ofreciendo reabastecer y devuelve el motivo sin soltar | 481-482 | `ActivationZone.cs:302-309` | cierta |

## 4. Mecánicas

| Afirmación | manual | código | veredicto |
| --- | --- | --- | --- |
| El booster entrega su empuje sin mirar el acelerador, quema a ritmo constante y se agota a los 30 s | 491-493 | `BoosterRules.cs:78-79`, `159-181` | cierta |
| El booster no alimenta motores líquidos ni recibe combustible de ellos | 493-494 | `Vessel.cs:119-124` (`HasReachableFuel` excluye sólido) | cierta |
| La ignición se rechaza si no está unida, ya encendió, no tiene carga o está tapada | 496-497 | `BoosterRules.cs:91-129`; `Vessel.cs:1454-1459` | cierta |
| `Enter` enciende la etapa incluido su booster; `Alt + clic` enciende una pieza concreta de cualquier etapa | 498-499 | `Vessel.cs:1445-1465`; `ActivationZone.cs:255-258` | cierta |
| El HUD del booster muestra los tres estados | 500-501 | `Hud.Telemetry.cs:241-245` | cierta |
| La rueda empuja sólo apoyada, con mando y con batería | 505-506 | `Vessel.cs:772-827` | cierta |
| La tracción es fricción por carga, repartida por igual, y escala con la gravedad local | 506-512 | `TractionRules.cs:185-212` | cierta |
| La pendiente resta por la componente tangencial y subir cuesta más | 514-517 | `FlightSimulator.cs:869-876`; `TractionRules.cs:149-154` | cierta |
| Sin tracción el freno de 2 m/s² sostiene la cuesta hasta 2/g (~11,5° a 1 g) | 516-519 | `TractionRules.cs:126`; `FlightSimulator.cs:882-888` | cierta |
| Cada rueda gasta 1 unidad por segundo y la rodadura no pasa de 20 m/s | 524-525 | `TractionRules.cs:93`, `105`; `Vessel.cs:823`; `FlightSimulator.cs:890` | cierta |
| La fuerza se aplica en el centro de masa: traslada y no hace girar | 525-526 | `Vessel.cs:829-832` | cierta |
| El globo empuja por Arquímedes con el volumen inflado, recortado al 40 % | 535-540 | `BalloonRules.cs:77`, `90`, `96`, `156-163` | cierta |
| La reserva de 90 s se gasta sólo mientras sustenta | 542-544 | `BalloonRules.cs:369-376` | cierta |
| El aborto exige torre unida, cápsula y control; apaga motores, desprende la torre y lo de abajo, y entrega el impulso una sola vez | 548-552 | `AbortRules.cs:211-237`, `264-324` | cierta |
| El uso es único y esa condición sobrevive a guardar y cargar; las piezas desprendidas son escombros con cuerpo propio | 554-557 | `AbortRules.cs:288-294` (`Detach(tower, lost)`), `333` (`Attached = false`); `FlightSimulator.cs:994-1001` (`AddDebris`), `1376` | cierta |
| La aleta exige aire, mando y eje distinto de cero; el par crece con la densidad y con v² | 561-564 | `ControlSurfaceRules.cs:150-172`, `185-192` | cierta |
| El coeficiente es el de placa plana y el brazo es de 2 m; el par no se recorta por masa; `P` no es estabilizador | 566-569 | `ControlSurfaceRules.cs:95`, `105`, `136` | cierta |
| Para salir al EVA hace falta estar apoyada o a menos de 1 m/s, tripulación, mando tripulado y nadie afuera | 573-577 | `EvaRules.cs:27`, `97-151` | cierta |
| La mochila da 2 m/s² con 5 u/s y 1 rad/s² con 3 u/s; 100 unidades dan 20 s de empuje | 579-584 | `EvaRules.cs:38`, `45`, `56`, `66`; `CrewMember.cs` (`DefaultPropellant` 100) | cierta |
| La velocidad angular se recorta a 2 rad/s y decae sola | 583-584 | `EvaRules.cs:77`, `87`, `418-420` | cierta |
| El oxígeno dura 600 s y al agotarse el tripulante queda perdido | 586-587 | `CrewMember.cs:43`; `Main.cs:1153-1156` | cierta |
| Para volver hay que estar a 3 m y con la nave a menos de 1 m/s; la mochila se llena sin costo | 587-589 | `EvaRules.cs:30`, `234-251`, `270-278` | cierta |
| La tubería sólo reordena el drenaje; el motor ya drena todos los tanques unidos | 593-597 | `Vessel.cs:1018-1077`, `1108-1124` | cierta |
| El RCS se alimenta sólo de la etapa activa | 596-597 | `Vessel.cs:1012-1016` (`activeStageOnly: true`) | cierta |

## 5. Dificultades (sólo comportamiento)

| Afirmación | manual | código | veredicto |
| --- | --- | --- | --- |
| El menú ofrece cuatro presets con esos nombres | 605-607 | `DifficultySelector.cs:158-165` | cierta |
| La dificultad escala las piezas al colocarlas y el sistema al construirlo | 620-625 | `Editor.cs:1607-1608`; `Main.cs:229`; `DifficultySelector.cs:64` | cierta |

## 6. Qué es de la referencia y qué es propio

| Afirmación | manual | código | veredicto |
| --- | --- | --- | --- |
| La interfaz está en español y ningún menú ofrece cambiarla | 694-696 | `Localization.cs:17-22`; no hay opción de idioma en `game/Scripts` | cierta |
| La tabla inglesa no llega a ninguna pantalla porque `SetLanguage` no tiene llamador | 696-700 | `Localization.cs:91`, sin llamadores en `game/` | cierta |
| `pause.*` no se usa «porque no hay menú de pausa que las pida» | 698-701 | `PauseMenu.cs:8-10` y `57-67`: el menú de pausa existe y escribe esas cinco etiquetas a mano (`PAUSA`, `Continuar`, `Guardar partida  (F5)`, `Cargar partida  (F9)`, `Volver al editor`, `Menu principal`); lo que no consume es la tabla | **falsa** |

---

## Recuento

| Veredicto | Filas |
| --- | ---: |
| ciertas | 172 |
| falsas | 3 |
| dudosas | 6 |
| **total** | **181** |

### Las tres falsas, ordenadas por cuánto afectan al jugador

1. **El estado del globo miente sobre la causa** (`docs/MANUAL.md:229`, repetido en
   `:296-298`). El manual dice que `sin sustentacion (hace falta atmosfera)`
   significa «tiene reserva pero no hay atmósfera». El HUD no consulta si la bolsa
   está inflada: mira sólo `sustains` y `gas > 0`
   (`game/Scripts/Hud.Telemetry.cs:269-281`). Desinflar un globo con `Alt + clic`
   dentro de la atmósfera deja gas, así que el jugador lee «hace falta atmósfera»
   estando en ella y con el globo purgado.
2. **Sí hay menú de pausa** (`docs/MANUAL.md:698-701`). El manual afirma que no hay
   menú de pausa que pida las claves `pause.*`; `game/Scripts/PauseMenu.cs:8-10` y
   `57-67` muestran el menú que abre `Esc`, con título y cinco botones. Lo correcto
   es que el menú no consume la tabla de traducción, no que no exista (y contradice
   al propio §1.3, línea 116).
3. **Las seis fuentes de la tabla de mejoras están corridas**
   (`docs/MANUAL.md:63-68`). Las citas apuntan a `UpgradeTree.cs:65-73`,
   `74-81`, `82-89`, `95-104`, `105-114` y `115-124`; las mejoras están en
   `src/Ors.Core/Career/UpgradeTree.cs:83-142` (`83-91`, `92-99`, `100-107`,
   `113-122`, `123-132`, `133-142`). No afecta al jugador; afecta a quien audita.

**Corregidas desde la auditoría:** el anillo de gravedad ya no es falsa — la rampa
pasó a avanzar con el tiempo de vuelo, `SpinUpSeconds` vale 2 s
(`src/Ors.Core/Physics/ArtificialGravity.cs:42`, `350-355`, llamado por
`src/Ors.Core/Physics/FlightSimulator.cs:466`), y `docs/MANUAL.md:454` dice 2 s. La fila
correspondiente pasó a «cierta» en la revalidación del ítem 361.

### Las seis dudosas y por qué

1. `docs/MANUAL.md:95` — «`A` y `D` giran la nave». Es cierto sólo con una fuente de
   par: RCS (`Vessel.cs:648-660`), cardán con el motor encendido (`Vessel.cs:607-628`)
   o aletas con aire (`ControlSurfaceRules.cs:185-206`). El cohete de la partida
   rápida (`SampleVessel.Demo`) no lleva RCS, así que en el vacío y con el motor
   apagado no gira. El manual nunca dice que el giro dependa de esas piezas.
2. `docs/MANUAL.md:367-369` — la lista de acciones de `Alt + clic` omite inflar y
   desinflar el globo, que son acciones de zona
   (`src/Ors.Core/Parts/ActivationZone.cs:270-279`). La enumeración se lee como
   completa y el globo no tiene otra tecla.
3. `docs/MANUAL.md:220` — la lista de causas de `sin orbita` omite la banda de la
   parábola, que también devuelve nulo (`ConicOrbit.cs:168-171`). Las causas
   enumeradas son verdaderas; la enumeración no es completa.
4. `docs/MANUAL.md:226` — «El nombre va sin acentos, como el resto del HUD». La marca
   `[dano: …]` sí los quita (`Hud.Marks.cs:77`), pero la línea de
   `SOBRECALENTAMIENTO` imprime `DisplayName` sin filtrar
   (`Hud.Telemetry.cs:51`): con la cápsula se lee «Cápsula pequeña».
5. `docs/MANUAL.md:256` — «`Fondos` … mientras haya una carrera cargada». En vuelo la
   carrera siempre existe: `LoadCareer` crea una nueva si no hay archivo
   (`Main.cs:2301-2313`), así que la condición real es «siempre».
6. `docs/MANUAL.md:325` — la cita `game/Scripts/Hud.cs:217` para `ControlsText` cae
   en el comentario del método; el método está en `Hud.cs:255-275`.

### Nota de alcance

No se auditaron cifras ni la tabla de piezas (§3, columnas de masa, empuje e ISP;
§5, multiplicadores; §6, inventarios y recuentos), por indicación del ítem. Las
filas de §3 y §5 incluidas arriba verifican sólo la conducta que el texto afirma.
