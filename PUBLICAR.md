# PUBLICAR.md — Guía de publicación

Cómo pasar el repositorio a un remoto público. Los pasos 1 a 5 corren en local; 6 y 7 exponen el
proyecto y **los ejecuta el mantenedor**. La guía explica el efecto de cada opción; no la elige.

Cifras y su comando: 694 casos y 95 suites (`dotnet test --list-tests`), 1452 líneas
(`(Get-Content PROGRESO.md).Count`), 419 (`TODO.md`), 61 archivos y 893334 bytes en `analisis/`
(`(Get-ChildItem analisis -Recurse -File | Measure-Object Length -Sum).Sum`).

## 1. Verificar antes
`powershell
pwsh -File tools/cerrar.ps1              # build + suite + cifras + índice + escenas
pwsh -File tools/cerrar.ps1 -SinEscenas  # ídem, sin las escenas; el resumen informa escenas=N
`

Compila `Ors.slnx`, corre la suite, recalcula el índice y **reescribe cifras en once documentos**
(`tools/cerrar.ps1:75-111`); el `git diff` posterior es parte del paso. Verde son estas dos líneas:

`text
  casos=644 suites=92 documentos tocados=N avisos=0
[verde] tanda cerrada: build, suite, cifras e indice al dia.
`

`casos` y `suites` son lo que da `dotnet test --list-tests` hoy; si cambian, cambió el inventario. Un
`avisos` mayor que cero, o un `[rojo]`, detiene la publicación. Sin Godot 4.7.2 mono el script falla
en las escenas: `-SinEscenas` avisa `[nucleo] escenas no ejecutadas`, que no es verde completo
(`ESTADO.md:103-105`).

Desajuste detectado: `ESTADO.md:36` declara 640 casos y el runner devuelve 644; esa fila no coincide
con el patrón que reescribe el script. Corregirla a mano.

## 2. Decidir la rama
`PROGRESO.md:9` registra el repositorio en la rama `master`. Nada está publicado, así que renombrar
no reescribe historia: solo mueve el puntero local.

| opción | comando (lo ejecuta usted) | efecto |
| --- | --- | --- |
| publicar `master` | `git push -u origin master` | cero trabajo; la rama principal se llamará `master` y quien siga guías que asumen `main` la buscará a mano |
| renombrar a `main` | `git branch -M main` + `git push -u origin main` | nombre convencional hoy; el puntero local cambia y `master` desaparece del clon |

Un remoto vacío no tiene rama principal: la primera que se suba queda como principal.

## 3. Decidir la licencia
`Test-Path LICENSE` devuelve `False`. Sin `LICENSE` rige el derecho de autor por defecto: se puede
leer y clonar, pero nadie puede copiar, modificar ni redistribuir sin permiso.

| opción | qué permite | qué exige |
| --- | --- | --- |
| MIT | usar, copiar, modificar y vender | conservar el aviso de copyright |
| Apache-2.0 | lo mismo, con concesión explícita de patentes | aviso, `NOTICE` y marcar los archivos modificados |
| propietaria | solo mirar; el código sigue visible | un `LICENSE` propio, o ninguno |

La licencia cubre todo lo versionado, `analisis/*` incluido; como ahí hay textos del juego de
referencia, el paso 4 conviene resolverlo antes, o declarar la excepción en el `LICENSE`.

## 4. Decidir qué documentos suben

| archivo | qué expone | qué se pierde si no sube |
| --- | --- | --- |
| `PROGRESO.md` (1452 líneas) | bitácora: correo personal, carpeta local, recuentos del material de referencia (`PROGRESO.md:20-21`) y el motivo de cada decisión | el porqué; `README.md`, `ARQUITECTURA.md` y `ESTADO.md` conservan el resumen |
| `TODO.md` (419 líneas) | deuda interna con `archivo:línea`, ítems abiertos y auditorías | la lista viva; `ESTADO.md:62` la declara fuente única y quedaría apuntando al vacío |
| `AGENTS.md` | reglas para agentes, unidades, convenciones y carpeta del repositorio | las convenciones para contribuir |
| `analisis/` | notas de ingenieria: mediciones, protocolos, auditorias por mutacion y procedencia | la evidencia que respalda cada cifra |

Excluir antes del primer push no deja rastro: `git rm --cached PROGRESO.md` y una línea en
`.gitignore`; el archivo sigue en el disco.

## 5. Revisar privacidad
`powershell
Get-ChildItem -Recurse -File -Include *.md,*.cs,*.ps1,*.json,*.slnx |
  Where-Object { $_.FullName -notmatch '\\(bin|obj|\.git|\.godot)\\' } |
  Select-String -Pattern '[\w.+-]+@[\w-]+\.[\w.]{2,}' | Select-Object Filename,LineNumber
`

Hoy devuelve una coincidencia: `PROGRESO.md:9`. Reemplazarla por un alias o borrar la línea, y
repetir hasta que no devuelva nada.

El mismo pipeline con `-Pattern '[A-Za-z]:\\'` da 26 coincidencias (sin contar esta guía). Tres
nombran la carpeta real (`AGENTS.md:9`, `PLAN.md:12`, `PROGRESO.md:449`); el resto son marcadores
`C:\ruta\a\...` o regex de `tools/*.ps1`. `%LOCALAPPDATA%` y `%TEMP%` son variables, no rutas.

## 6. Crear el remoto y el primer push
**Los ejecuta usted.** Repositorio vacío, sin README, sin `LICENSE` y sin `.gitignore`, para no
fusionar nada. Después:

`powershell
git status --short        # nada sin seguimiento que no deba subir
git clean -n              # simula el barrido; no borra nada
git remote add origin <url-del-repositorio>
git branch -M main        # solo si eligió renombrar en el paso 2
git push -u origin main
`

`.gitignore` ya cubre `bin/`, `obj/`, `.godot/`, `TestResults/`, `artefactos/`, `agentes.txt` y
`opencode.json`. Lo que `git clean -n` liste de más va a `.gitignore`, no al historial.

## 7. Después del push
- **Descripción y temas**: el eslogan y las palabras clave están en `README.md:3`; cargarlos como
  descripción y temas del repositorio.
- **Release**: `git tag -a v0.1.0 -m "0.1.0"` y `git push origin v0.1.0`. Las notas honestas son
  `README.md:106-144`: qué está verificado y qué es aproximación.
- **`ESTADO.md`**: no hay generador. `tools/cerrar.ps1:90-111` reescribe las cifras en prosa de su
  lista; la tabla del punto 3 y la fecha de `ESTADO.md:3` se editan a mano.

## Decisiones que quedan en manos del usuario
1. Rama principal: `master` o renombrada a `main`.
2. Licencia: MIT, Apache-2.0 o propietaria.
3. Qué documentos suben: `PROGRESO.md`, `TODO.md`, `AGENTS.md`, `analisis/`.
4. El correo de `PROGRESO.md:9`: alias, borrado o aceptarlo.
5. Remoto, visibilidad y nombre del repositorio.

## Key Learnings
- Verificar antes de publicar ya encontró una cifra vieja: `ESTADO.md:36` dice 640 casos y el runner
  da 644.
- `tools/cerrar.ps1` no solo verifica: reescribe once documentos, así que el `git diff` posterior
  forma parte de la verificación.
- La licencia cubre también `analisis/`, con textos dla referencia medida: primero se deciden los
  documentos, después la licencia.
