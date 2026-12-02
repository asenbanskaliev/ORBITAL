# Ítem 173 — análisis del aplazamiento

Fecha: 01/12/2026. Unidad 579. Este documento **no cierra ni modifica** el ítem 173:
solo reconstruye qué pide, por qué está aplazado, qué falta y qué decide el
propietario.

Método: lectura de `TODO.md`, `PUBLICAR.md`, `ESTADO.md`, `CHANGELOG.md`,
`README.md`, `PROGRESO.md`, `analisis/C12-ACEPTACION.md`,
`analisis/COLA-UNIDADES.md`, y `git log/show/diff` en modo lectura. No se ejecutó
`dotnet test`, ni escenas, ni comandos de red.

---

## 1. Qué es el 173

En una frase: **la lista de decisiones de publicación que nadie tomó**, con el
repositorio íntegramente local.

Texto literal con el que se abrió (commit `7d9c58b`, 29/11/2026 14:33):

> `- [ ] 173. Decision de publicacion pendiente: `PROGRESO.md:9` expone un correo personal, no hay `LICENSE` (sin licencia el repositorio publico queda con todos los derechos reservados) y hay documentos internos (`PROGRESO.md`, `PLAN.md`, `TODO.md`, `AGENTS.md`, `analisis/`) que hay que decidir si suben. ARCHIVOS: `LICENSE`, `PROGRESO.md` y lo que se excluya. PRUEBAS: ninguna.`

Texto literal con el que quedó (commit `b153694`, 29/11/2026 19:06 —
`TODO.md:307`):

> `- [~] 173. **APLAZADO POR DECISION DEL PROPIETARIO (29/11/2026).** No se publica nada (codigo, versiones ni archivos), no se toca la licencia ni la rama principal, y no se vuelven a pedir las cinco decisiones. `PUBLICAR.md` se conserva tal cual para cuando el propietario lo indique. Fuera de la cola activa y del recuento de pendientes.`

Las «cinco decisiones» son las de `PUBLICAR.md:105-110`: rama principal,
licencia, qué documentos suben, el correo de `PROGRESO.md:9`, y
remoto/visibilidad/nombre.

## 2. Por qué sigue aplazado

No falta información: **falta la autorización del propietario**. `b153694` lo
dice en su propio mensaje de commit:

> `No se publica nada y no se vuelven a pedir las cinco decisiones. Sale de la cola activa y del recuento; PUBLICAR.md se conserva.`

Es una decisión ya ejercida una vez (aplazar), no una pregunta abierta. El
motivo de esa decisión **no quedó registrado** en ningún documento:
`PROGRESO.md` no menciona «173» ni «publicación» en ninguna de sus 1512 líneas
(`Select-String -Path PROGRESO.md -Pattern '173|publicac'` → sin resultados), y
`TODO.md:307` solo fecha el aplazamiento.

Quién la tiene: el **propietario/mantenedor** del repositorio. `PUBLICAR.md:3-4`
ya separa los pasos locales (1 a 5) de los que «expone el proyecto y **los
ejecuta el mantenedor**» (6 y 7). Ninguna de las cinco preguntas se puede
responder desde el código: son elecciones de derechos, privacidad y alcance.

## 3. Qué haría falta para cerrarlo

### 3.1 Lo que ya está hecho (no hace falta rehacerlo)

| unidad | qué aportó | evidencia |
| --- | --- | --- |
| 166 | auditoría de publicación: clon limpio, README con compilación, `.gitignore` | cerrado en `7d9c58b`; `README.md:12-35`, `.gitignore:1-34` |
| 172 | `verify.ps1` busca Godot y falla fuerte si no lo encuentra | `tools/verify.ps1:40-42` (orden de búsqueda), `:92` (imprime el orden cuando no aparece) |
| 200 | rutas absolutas retiradas salvo tres deliberadas | `PUBLICAR.md:78-80` nombra `AGENTS.md:9`, `PLAN.md:12`, `PROGRESO.md:449` |
| 216 | `PUBLICAR.md` con los pasos y las cinco preguntas | existe, 118 líneas |
| 224 | `CHANGELOG.md` | existe; `:5` abre `## [Sin publicar]` |
| 198 | `ESTADO.md` con la sección de decisiones pendientes | `ESTADO.md:92-100` |
| 562-577 | cifras al día | `ESTADO.md:36` = 1080 casos; `C12-ACEPTACION.md:42` = 1080/129 |

Es decir: **la parte mecánica y de verificación está terminada; las decisiones
están 0 de 5.**

### 3.2 Lo que falta, en orden

1. **Reabrir el 173** (propietario). Sin esto, cualquier paso siguiente
   contradice `TODO.md:307`.
2. **Alcance de documentos** (`PUBLICAR.md:56-66`): decidir si suben
   `PROGRESO.md`, `TODO.md`, `AGENTS.md` y `analisis/`. La vía de exclusión es
   `git rm --cached` + una línea de `.gitignore` (`PUBLICAR.md:65-66`), que se
   aplica a `analisis/` (230 archivos, 2.580.391 bytes medidos hoy).
   Entra acá un archivo que no existía cuando se abrió el ítem:
   `ORBITAL_AUDITORIA_OPENCODE_V2.zip`, **versionado**, 22.470 bytes, agregado en
   `6c9e4c8` (01/12/2026 09:38).
3. **Licencia** (`LICENSE`, `PUBLICAR.md:43-54`). Debe resolverse **después** del
   paso 2: «La licencia cubre todo lo versionado, `analisis/*` incluido; como ahí
   hay textos dla referencia medida, el paso 4 conviene resolverlo antes»
   (`PUBLICAR.md:53-54`).
4. **Privacidad** (`PUBLICAR.md:68-80`): el correo de `PROGRESO.md:9` y las tres
   rutas absolutas que se conservaron a propósito. Aviso medido: editar la línea
   **no borra el correo de la historia**, porque entró en el commit inicial
   `c8e5780` y `PROGRESO.md` aparece en 45 commits
   (`git log -S '<correo del autor>' -- PROGRESO.md` → `c8e5780`;
   `git log --oneline -- PROGRESO.md` → 45 líneas).
5. **Rama** (`PUBLICAR.md:32-41`): `master` o renombrar a `main`. Hoy hay **9
   ramas locales** y `master` apunta a `5baedec`.
6. **Remoto y push** (`PUBLICAR.md:82-96`): lo ejecuta el propietario. Un remoto
   ya está configurado —`remote.origin.url` = `https://github.com/asenbanskaliev/ORBITAL.git`—
   pero **no hay ninguna referencia remota** (`git for-each-ref refs/remotes` →
   vacío).
7. **Etiqueta y release** (`PUBLICAR.md:97-101`): decidir si `fase-c01-c12` cuenta
   como «versión» bajo `TODO.md:307` y si se publica `v0.1.0`.

### 3.3 Lo que se movió por debajo del ítem aplazado

Ninguna unidad posterior cerró el 173; varias lo **desactualizaron**:

| hecho | cita |
| --- | --- |
| Se creó una etiqueta local `fase-c01-c12` (anotada, 01/12/2026 14:45:12, commit `6c07618`, mensaje que termina en `Sin publicar.`) | `git for-each-ref refs/tags` |
| `C12-ACEPTACION.md:47` fijó como evidencia `0` etiquetas y `677605c`; hoy `git tag -l` devuelve `fase-c01-c12` y `git rev-parse --short master` da `5baedec` | `analisis/C12-ACEPTACION.md:47` |
| Se versionó un `.zip` de 22.470 bytes, después del cierre del 166 | `6c9e4c8`; `git ls-files ORBITAL_AUDITORIA_OPENCODE_V2.zip` |
| `PUBLICAR.md` envejeció en sus propias cifras | ver §4.2 |

## 4. Riesgos de cada camino

### 4.1 Cerrarlo ahora (publicar)

| riesgo | consecuencia concreta |
| --- | --- |
| Licencia sobre texto ajeno | `LICENSE` cubre «todo lo versionado» e `analisis/` contiene textos decodificados dla referencia medida (`PUBLICAR.md:53-54`): MIT o Apache afirmarían derechos sobre material que el proyecto no escribió. Hoy, sin `LICENSE`, la posición es inequívoca —todos los derechos reservados— (`PUBLICAR.md:44`). |
| Correo en la historia | Borrar `PROGRESO.md:9` no lo saca del commit `c8e5780`; sacarlo exige reescribir historia sobre 45 commits y 9 ramas, y eso invalida los hashes de commit que citan los 230 archivos de `analisis/`. |
| Superficie que se expone | Se publican la bitácora completa (1512 líneas), `TODO.md` (708), `AGENTS.md` con `<repo>` (`:9`), `PLAN.md:12`, y el `.zip` versionado. |
| Etiqueta ambigua | `fase-c01-c12` ya existe; si «no se publica nada (versiones)» incluye etiquetas, publicar la arrastra sin que nadie lo haya decidido. |
| Verificación no reproducible fuera de esta máquina | El 172 arregló la búsqueda de Godot (`tools/verify.ps1:40-42`), pero las 27 escenas se midieron solo acá; `PUBLICAR.md:25-27` obliga a declarar `escenas=N` cuando no corren. |

### 4.2 Mantenerlo aplazado

| riesgo | consecuencia concreta |
| --- | --- |
| La guía de publicación se pudre | `PUBLICAR.md:6` dice «694 casos y 95 suites» y hoy son 1080 y 129 (`ESTADO.md:36`); `PUBLICAR.md:20` imprime `casos=644 suites=92` como salida esperada; `PUBLICAR.md:29-30` avisa un desajuste en `ESTADO.md:36` («640 casos») que hoy ya dice 1080; `PUBLICAR.md:7` cuenta 1452/419/61 archivos/893.334 bytes y hoy son 1512/708/230/2.580.391. Quien siga el paso 1 creerá que la verificación falló. |
| Evidencia de aceptación que ya no reproduce | `C12-ACEPTACION.md:47` verifica el 173 con `0` etiquetas y `677605c`; ninguna de las dos cosas es cierta hoy. |
| Deriva sin control | El `.zip` (`6c9e4c8`) y la etiqueta (`01/12` 14:45) entraron **después** del aplazamiento y nadie revisó el 173 para decidirlos. |
| Contradicción en los documentos | `ESTADO.md:92-100` sigue listando la publicación como abierta y `TODO.md:307` prohíbe volver a preguntar; cada cierre de tanda vuelve a leer las dos cosas. |
| Costo bajo, si nadie publica | Nada se filtra y la línea base sigue siendo reproducible en local: es el único camino con riesgo de exposición cero. |

### 4.3 Partirlo

| corte | riesgo | consecuencia concreta |
| --- | --- | --- |
| Local (documentos + privacidad + licencia) sin remoto | Licencia antes que alcance | Si `LICENSE` se escribe antes de decidir `analisis/`, el estado intermedio es **peor que hoy**: una concesión de derechos sobre texto ajeno, en vez de una ausencia inequívoca (`PUBLICAR.md:44,53-54`). |
| Privacidad sin reescritura de historia | Confianza falsa | `PUBLICAR.md:75` propone «reemplazar por un alias o borrar la línea»; eso limpia el árbol de trabajo, no `c8e5780`. El ítem quedaría marcado como cerrado con el correo todavía en la historia. |
| Documentos sin remoto | Falso alivio | Excluir con `git rm --cached` solo es eficaz **antes** del primer push: después, la historia ya viajó. |
| Remoto/push separado del resto | Orden invertido | Publicar primero y ordenar después deja el correo, el `.zip` y `analisis/` en el remoto para siempre. |

Regla que se desprende de los cuatro cortes: **cualquier partición es segura
solo mientras no haya habido un push**; la condición de orden es alcance de
documentos → licencia → privacidad (con o sin reescritura) → rama → remoto.

## 5. Qué NO se puede afirmar

- **No se puede afirmar qué hay en el remoto.** El remoto está configurado pero
  `git for-each-ref refs/remotes` sale vacío, y eso no distingue «nunca se
  empujó» de «nunca se hizo fetch». No se corrió `git ls-remote` (red, fuera de
  la superficie de esta unidad). Existe, es público o privado, está vacío: **no
  medido**.
- **No se puede afirmar que el correo no esté publicado.** Depende de lo
  anterior.
- **No se puede afirmar que `analisis/` sea publicable.** `PROCEDENCIA.md`
  documenta *procedencia*, no *permiso*: no hay ninguna medición de la licencia
  dla referencia medida.
- **No se puede afirmar que las 27 escenas pasen en otro equipo.** El 172 arregló
  el descubrimiento del binario, no se midió fuera de esta máquina.
- **No se puede afirmar si `fase-c01-c12` viola el aplazamiento.** `TODO.md:307`
  dice «ni versiones»; si una etiqueta local cuenta como versión es una lectura
  que le corresponde al propietario, no al código.
- **No se puede afirmar el motivo del aplazamiento.** No está escrito en ningún
  documento; solo existe el mensaje de `b153694`.

## 6. Veredicto: la decisión que le corresponde al propietario

El 173 **no es un ítem técnico pendiente**: es una autorización que el
propietario ya negó una vez y puede volver a negar. Le corresponde elegir una de
tres posturas cerradas:

1. **Confirmar el aplazamiento como definitivo.** Efecto: el 173 pasa a límite
   declarado con fecha y motivo, se retira de `ESTADO.md:92-100`, y hay que
   arreglar igual dos cosas que ya no dependen de publicar: la etiqueta
   `fase-c01-c12` y el `.zip` versionado.
2. **Reabrir solo la parte local** (documentos, privacidad, licencia), sin
   remoto ni push. Efecto: se puede avanzar y verificar en local; el correo sigue
   en la historia salvo que se autorice reescribirla, y la licencia debe esperar
   al alcance de `analisis/`.
3. **Reabrir la publicación completa.** Efecto: hay que responder las cinco de
   `PUBLICAR.md:105-110`, actualizar antes `PUBLICAR.md` (cifras de `:6-8`,
   `:20`, `:29-30`), decidir el `.zip` y la etiqueta, y aceptar que la historia
   se publica tal como está o se reescribe.

Recomendación (no vinculante): la postura 2. Es la única que produce avance
verificable sin exposición y sin exigir una reescritura de historia que todavía
no está autorizada.

## Key Learnings

- El 173 no está bloqueado por falta de datos: está bloqueado por una decisión ya
  tomada («aplazar»), y su motivo no quedó escrito en ningún documento.
- Todo lo verificable del 173 ya está hecho por 166, 172, 200, 216 y 224; lo que
  falta son 5 de 5 decisiones del propietario.
- Un ítem aplazado se desactualiza solo: en dos días recibió una etiqueta, un
  `.zip` versionado y cuatro cifras vencidas en su propia guía.
## Decision del padre (01/12/2026, 14:55)

El 173 dice, literal: «No se publica nada (codigo, versiones ni archivos)». La fase 2
abrio con un tag anotado `fase-c01-c12` sobre `6c07618`: **aunque era local y no se
empujo, era una version**, y el texto no admite esa lectura. **El tag se borro.**

La referencia estable queda como **SHA anotado**: **`6c07618`** es el estado con
C01-C12 cerrados (1080 casos, 27 escenas, 129 de 129 suites auditadas, cero
huecos). Se cita por SHA en `analisis/COLA-UNIDADES.md`, que no crea version.

El `.zip` del paquete de auditoria sigue versionado desde `6c9e4c8`, **antes de
esta fase y como evidencia de entrada**: no se publica ni se regenera. **Si el
propietario prefiere que salga del arbol, es una decision suya y esta medida.**
