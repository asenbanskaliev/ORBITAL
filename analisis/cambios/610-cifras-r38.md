# 610 — las cifras vivas que su propio comando refuta (R38)

Unidad C18-ter, 01/12/2026. Hallazgo §6.1 de `analisis/C18TER-VALIDACION.md`: los bloques que el
script regenera están bien; los **párrafos escritos a mano** quedaron viejos cuando el 608 auditó las
seis suites nuevas y el 609 subió el total a 1174. Los fragmentos van para la pasada única del padre:
esta unidad no edita documentos.

Medido en el árbol auditado (`6d3e190`):

`text
dotnet test … --list-tests   1174 casos · 155 suites
dotnet test …                 Correctas! - Con error: 0, Superado: 1174, Omitido: 0, Total: 1174
cobertura-mutacion.ps1       suites con auditoria: 155 / 155
                             suites sin auditoria: 0
                             pruebas auditadas: 470 de 1174 (40,0 %)
                             470 auditadas + 704 en suites auditadas sin auditar + 0 en suites sin auditar = 1174   [OK]
                             797 filas de auditoria sobre las 470 pruebas auditadas
`

## ESTADO.md

`text
archivo: ESTADO.md
donde: línea 44, fila «Suites con auditoría por mutación» de la tabla «Cifras al día»
antes: | Suites con auditoría por mutación | **155 de 155** (amplitud: 149 suites tienen al menos una fila); **470 de 1174** pruebas auditadas, 38,5 % (profundidad) | `pwsh -File tools/cobertura-mutacion.ps1`; el recuento queda en `analisis/AUDITORIAS-POR-MUTACION.md:108-160` |
despues: | Suites con auditoría por mutación | **155 de 155** (amplitud: las 155 suites tienen al menos una fila); **470 de 1174** pruebas auditadas, 40,0 % (profundidad) | `pwsh -File tools/cobertura-mutacion.ps1`; el recuento queda en `analisis/AUDITORIAS-POR-MUTACION.md:108-160` |
comando: pwsh -File tools/cobertura-mutacion.ps1
`

`text
archivo: ESTADO.md
donde: líneas 86-103, bloque entre los marcadores «cifras de auditoria»
antes: **155 de 155 suites** tienen al menos una mutación observada. Esa cifra mide
**amplitud**: dice que 149 clases de prueba tienen alguna fila de auditoría, y
nada más. La **profundidad** es otra medida: **470 de 1174 pruebas** (38,5 %)
tienen un mutante propio que las pone en rojo. Por eso **704 pruebas siguen sin
fila propia**: viven en una suite ya auditada y ninguna mutación las tocó, así
que `155 / 155` **no** significa «todo auditado»: mide amplitud, no profundidad.
Las **seis suites que siguen sin ninguna fila** son `FuzzSolarSystemTests` (7
casos), `FuzzStructureTests` (2), `PropertyActivationZoneTests` (3),
`PropertyCollisionTests` (2), `PropertyCareerFundsTests` (2) y
`ClavesUsadasEnElJuegoTests` (2): 18 pruebas que el índice cuenta del lado de
«pruebas en suites sin ninguna auditoría». El índice registra 775 filas de
auditoría sobre esas 452 pruebas y **0 huecos abiertos**: las 41 filas de
veredicto flojo tienen corrección posterior en su informe o un ítem `[x]` de
`TODO.md` que las cierra. El recuento, los dos bloques de huecos y el comando
que los regenera están en `analisis/AUDITORIAS-POR-MUTACION.md:108-160`; el
script informa «suites con auditoria: 155 / 155», «suites sin auditoria: 6» y
cierra en «470 auditadas + 704 en suites auditadas sin auditar + 18 en suites
sin auditar = 1174 [OK]».
despues: **155 de 155 suites** tienen al menos una mutación observada. Esa cifra mide
**amplitud**: dice que las 155 clases de prueba tienen alguna fila de auditoría, y
nada más. La **profundidad** es otra medida: **470 de 1174 pruebas** (40,0 %)
tienen un mutante propio que las pone en rojo. Por eso **704 pruebas siguen sin
fila propia**: viven en una suite ya auditada y ninguna mutación las tocó, así
que `155 / 155` **no** significa «todo auditado»: mide amplitud, no profundidad.
Las seis suites que el ítem 608 sumó a la auditoría (`FuzzSolarSystemTests`,
`FuzzStructureTests`, `PropertyActivationZoneTests`, `PropertyCollisionTests`,
`PropertyCareerFundsTests` y `ClavesUsadasEnElJuegoTests`, 18 pruebas) ya tienen
su fila: hoy no queda ninguna suite sin auditoría. El índice registra 797 filas de
auditoría sobre esas 470 pruebas y **0 huecos abiertos**: las 41 filas de
veredicto flojo tienen corrección posterior en su informe o un ítem `[x]` de
`TODO.md` que las cierra. El recuento, los dos bloques de huecos y el comando
que los regenera están en `analisis/AUDITORIAS-POR-MUTACION.md:108-160`; el
script informa «suites con auditoria: 155 / 155», «suites sin auditoria: 0» y
cierra en «470 auditadas + 704 en suites auditadas sin auditar + 0 en suites
sin auditar = 1174 [OK]».
comando: pwsh -File tools/cobertura-mutacion.ps1
`

## PRUEBAS.md

`text
archivo: PRUEBAS.md
donde: líneas 646-652, cierre del bloque «Casos aplazados con `Skip`»
antes: Las diez viven en las siete suites `Fuzz*`, que el índice ya cuenta con
auditoría: `pwsh tools/cobertura-mutacion.ps1` informa `suites con auditoria:
155 / 155` y `suites sin auditoria: 6`, y ninguna de las seis es `Fuzz*` (son
`FuzzSolarSystemTests`, `FuzzStructureTests`, `PropertyActivationZoneTests`,
`PropertyCollisionTests`, `PropertyCareerFundsTests` y
`ClavesUsadasEnElJuegoTests`), así que las siete tienen al menos una fila en
`analisis/PRUEBAS-DIENTES*.md` (ítem 587, C16).
despues: Las diez viven en las siete suites `Fuzz*`, que el índice ya cuenta con
auditoría: `pwsh tools/cobertura-mutacion.ps1` informa `suites con auditoria:
155 / 155` y `suites sin auditoria: 0`, así que las siete tienen al menos una fila
en `analisis/PRUEBAS-DIENTES*.md` (ítem 587, C16). Las seis suites que el ítem 608
sumó a la auditoría —`FuzzSolarSystemTests`, `FuzzStructureTests`,
`PropertyActivationZoneTests`, `PropertyCollisionTests`, `PropertyCareerFundsTests`
y `ClavesUsadasEnElJuegoTests`— tienen su fila en
`analisis/PRUEBAS-DIENTES-155.md`.
comando: pwsh tools/cobertura-mutacion.ps1
`

## Lo que este fragmento NO toca

`analisis/AUDITORIAS-POR-MUTACION.md:108-160` no se transcribe a mano: lo regenera
`pwsh tools/cobertura-mutacion.ps1 -Actualizar` y hoy ya dice `155 de 155`,
`470 de 1174 (40,0 %)` y `0` suites sin auditar.
