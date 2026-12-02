# Decisiones aprobadas por el propietario — 02/12/2026

Registro de la autorización del propietario sobre `analisis/PLAN-DECISIONES.md`.
Este documento es la fuente de verdad de lo aprobado; el dossier
(`analisis/DECISIONES-PENDIENTES.md`) conserva el detalle de cada fila.

## 1. Aprobado con condiciones

| bloque | aprobado | condición del propietario |
| --- | --- | --- |
| **B. Resistencia** | campañas de **120, 600 y 1.800 s reales** | **verificar también el tiempo simulado efectivo**. **Ampliar las campañas si las mediciones justifican una mayor duración.** |
| **C. Misiones** | **se mantiene `D-10`**: 10 pantallas + 3 desafíos + 2 tutoriales + 13 controles negativos, sin flota ni bases | ninguna adicional |
| **D. Plataforma** | **Windows x64** (`windows_x86_64`) | **una sola plataforma**: un preset, una plantilla, una corrida limpia |
| **D. Exportación** | **autorizado configurar el preset y obtener las plantillas oficiales** compatibles con la versión exacta instalada | **la versión es `4.7.2.stable.mono`** y las plantillas deben ser de esa misma versión |
| **Renderer** | **se mantiene `GL Compatibility`** | **`D-12`/`641` queda cerrada**: `project.godot:17` ya lo declara y el motor corre OpenGL 3.3.0 |
| **E. Jugabilidad** | validar en **1280×720** y **1920×1080** | **diferenciar la validación automatizada de la humana** (`c23_humana` separado) |

## 2. Valores sin fundamento: se fijan por medición, no por firma

El propietario **no firma un número sin fuente**: **ordena medirlo**. Y **fija el
valor antes de correr las pruebas calificantes**, sin ajustarlo después.

| ID | lo que se fija | cómo | regla |
| --- | --- | --- | --- |
| **`D-8`** | **60 FPS como objetivo inicial** | **medir el rendimiento real** con el instrumento que exista | el número queda **fijado antes** de C20-B; si la medición no lo alcanza, **se reporta el fallo, no se baja el objetivo** |
| **`D-13`** | **los tres umbrales de atraque** (`2 m`, `2 m/s`, `10°`) | **calibrar con pruebas independientes** | la calibración **se escribe antes** de la tabla de bordes de `C-13` |
| **`D6`** | **el límite de tamaño de archivo** | **mediciones representativas** | igual: el límite se fija con la medición, no se elige |
| **Bloque B** | **120 / 600 / 1.800 s** | se amplían **si la medición lo justifica** | la ampliación necesita su propia medición, no una opinión |

## 3. Delegación

**Las decisiones estrictamente técnicas que no alteren el alcance funcional se
delegan en los subagentes** con su evidencia. **No se delega** nada que cambie
qué hace el juego, qué se publica, qué plataforma se entrega o qué se declara
aprobado.

## 4. Los 39 criterios

**Se revisan y se proponen valores justificados, y se fijan ANTES de ejecutar las
pruebas calificantes.** **No se ajustan después para conseguir una aprobación
artificial**: si una prueba calificante falla contra el criterio fijado, **el
resultado es FALLO y se reporta**, no se mueve el criterio.

## 5. Lo que sigue necesitando una decisión real del propietario

**No se marcan las 66 como resueltas.** Siguen abiertas las que **no son
técnicas ni medibles**:

- **`C23-H`**: **la validación humana real o su excepción con deuda** (el
  propietario eligió las dos resoluciones y las dos franjas, pero **no ha dicho
  si habrá una persona jugando** o si se registra excepción).
- **`173`**: **publicación**, aplazada el 29/11/2026, sigue aplazada.
- **Cualquier excepción de deuda heredada** (`R34`, `R35`, `R44` si su
  calibración no alcanza) que exija **autorización explícita**.

## 6. Efecto sobre las tareas del paquete

| tarea | estado tras esta autorización |
| --- | --- |
| **`C20-B`** | **desbloqueada**: objetivo de 60 FPS fijado; medir baseline y candidato |
| **`C21-C`** | **desbloqueada**: campañas de 120 / 600 / 1.800 s reales |
| **`C23-B`** | **desbloqueada en su parte automatizada**: dos resoluciones |
| **`C24-A`** | **desbloqueada**: preset y plantillas de `4.7.2.stable.mono`, Windows x64 |
| **`C24-B`**, **`C24-C`** | **tras `C24-A`**: entorno limpio y regresión exacta |
| **`C22-B`** | **ejecutada**; sus 7 `NO_MEDIDO` se cierran con instrumentación (ítem 702) |
| **`C23-H`** | **sigue necesitando al propietario** |

## 7. Regla de método que queda escrita

**Un criterio fijado antes de medir y no movido después es la única forma de que
un PASS signifique algo.** Si al correr `C20-B` el objetivo de 60 FPS no se
alcanza, **el resultado es que no se alcanza**, y eso es el dato.

## Localizacion: todo texto visible es traducible (aprobado por el propietario, 02/12/2026)

**Criterio general**: **todo texto VISIBLE PARA EL JUGADOR es traducible.** Se mantienen **intactos** los **identificadores internos** (ids, claves de guardado, nombres de campo), los **datos persistentes** y la **logica del nucleo**. **Cuando haga falta, la presentacion se separa de los datos internos**, respetando la arquitectura existente.

**Que incluye**: los nombres y descripciones que el jugador lee en pantalla aunque vivan en el nucleo (UpgradeTree.cs:86, el motivo de UpgradeRules.CanBuy). **Que no incluye**: lo que el jugador nunca ve.
**Limite duro**: **si traducir un texto obligara a cambiar el formato de un archivo del jugador o el valor de un dato persistido, eso vuelve a ser decision del propietario.** La clave estable es el identificador, no la cadena visible.
**Reglas escritas**: la excepcion de Localization.cs:67-70 (datos del nucleo fuera de la tabla) **sigue valiendo solo para lo que no es texto visible**; donde contradiga esta decision, gana la decision y la regla se actualiza con su motivo.
**Cobertura**: una tarea de localizacion no cierra con cadenas visibles sin mencionar; las que queden fuera se declaran con la razon de por que son imposibles.

**Que desbloquea**: 727 (cuerpo del hub y de la tienda) pasa de parcial a completa por criterio, no por alcance nuevo; y toda tarea futura de localizacion hereda el criterio.

**Orden de trabajo tras esta decision**: terminadas las unidades en vuelo, **priorizan las mediciones que exigen exclusividad del equipo** (729 con el instrumento de FPS, 730/731 con entorno limpio), **sin lanzar procesos que impidan medirlas**.

## Politica dinamica de modelos para subagentes (aprobada por el propietario, 02/12/2026)

Seleccion por **disponibilidad y cuota medidas, complejidad de la tarea, velocidad, coste y fiabilidad demostrada**. Ante agotamiento o saturacion: **alternativa autorizada, trabajo parcial conservado, sin sesiones duplicadas**. **Las auditorias independientes corren en un proveedor distinto al del implementador; OpenAI es el preferente para auditar.** Texto completo y tabla de salud de proveedores: nalisis/COLA-UNIDADES.md regla 17.

### Exclusion de NVIDIA y prioridad OpenAI/GitHub Copilot (02/12/2026)

**NVIDIA queda EXCLUIDO de todos los lanzamientos y reintentos nuevos**: dos sesiones colgadas sin avisar en una hora (727, 731). **OpenCode Go sigue desactivado hasta renovar cuota; Alibaba sigue excluido por credencial invalida.** Prioridad: **OpenAI y GitHub Copilot**, por complejidad, disponibilidad y fiabilidad medida. Las sesiones activas que progresan NO se interrumpen (el 743 termina en nvidia porque ya esta escribiendo); el trabajo parcial de las migradas se conserva en su worktree y la continuacion lo lee de ahi.

### Modelo preferente: DeepSeek V4.1 Flash Free (02/12/2026, decision del propietario)

**`opencode/deepseek-v4.1-flash-free` es el modelo preferente del coordinador y de todos los subagentes.** Identificador, proveedor y disponibilidad verificados con una sonda real que ejecuto comandos y devolvio salida literal; coste 0. Se usa como valor por defecto de los lanzamientos y solo se especifica otro modelo cuando haya una razon medida.

**Motivo**: OpenAI agoto cuota (`gpt-6.1-sol`, dos lanzamientos) y GitHub Copilot excedio su cuota mensual (`gpt-6.1-terra`, `claude-sonnet-5.5`) en la misma pasada; NVIDIA esta excluido, Go desactivado y Alibaba invalido. Un fallo por cuota no pierde trabajo: se comprueba el worktree antes de relanzar y se migra el mismo alcance.

**Auditoria cruzada**: la revision independiente sigue exigiendose, pero cuando solo queda un proveedor sano la independencia se garantiza por **contexto fresco y superficie de solo lectura**, no por proveedor distinto. Se declara asi en cada dictamen.

### NVIDIA reautorizado y MiniMax M3.1 Flash como modelo preferido (02/12/2026, decision del propietario)

**NVIDIA vuelve a estar autorizado y `nvidia/minimaxai/minimax-m3.1-flash` (NVIDIA MiniMax M3.1 Flash) es el modelo preferido del coordinador y de todos los subagentes.** Esta decision **sustituye** la exclusion de NVIDIA y la preferencia por `opencode/deepseek-v4.1-flash-free` de las secciones anteriores: esas quedan como historia, no como politica vigente. Identificador y disponibilidad verificados con sonda real: `status: active`, variantes `none`/`thinking`, coste 0.

**Reglas de uso**: comprobar la disponibilidad real antes de lanzar; ante saturacion o cuota agotada, **no relanzar en bucle**: un solo reintento por proveedor y luego migrar el mismo alcance a la alternativa autorizada, conservando worktree y trabajo parcial. La exclusion anterior (727, 731) correspondia a otro modelo de NVIDIA y no aplica a este.

**Politica vigente**: `analisis/COLA-UNIDADES.md` regla 17.

### Commits por unidad de trabajo (02/12/2026, decision del propietario)

**Cada desarrollo validado se guarda en un commit independiente**, con mensaje en español y sin mezclar tareas. Se excluyen temporales, scratch y copias accidentales; el SHA de cada commit queda registrado en `analisis/REGISTRO-COMMITS.md`. **Publicar (push, PR, merge) sigue siendo decision del propietario.** Regla completa: `analisis/COLA-UNIDADES.md` seccion 20.