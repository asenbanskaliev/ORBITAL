# Traspaso a GitHub

Este documento describe como se publico el proyecto, que se publico, que se
quedo fuera y que queda pendiente. Se escribe antes del primer push, asi que
el identificador del propio commit de este documento se obtiene con
`git log -1` en el repositorio remoto.

## 1. Destino

| Dato | Valor |
| --- | --- |
| Repositorio | `https://github.com/asenbanskaliev/ORBITAL` |
| Visibilidad | **Publica**, por decision expresa del propietario |
| Rama publicada | `main` |
| Origen local del contenido | el archivo local del proyecto, rama `master`, commit `dd420dd` |
| Identidad del producto | ORBITAL ROCKET SIMULATOR (ORS), lema `Build. Launch. Explore.` |

El repositorio remoto se publico con un **historial nuevo**: un commit por
desarrollo validado, sobre el contenido revisado. El historial original, con
sus 2743 commits, **no se publica** y permanece integro en el archivo local
del proyecto, con sus siete ramas de trabajo.

## 2. Que se publico

- `src/Ors.Core/`: nucleo de simulacion en .NET 8, sin dependencias de motor.
- `tests/Ors.Core.Tests/`: suite completa de pruebas en xUnit.
- `game/`: capa de presentacion en Godot 4.7.2 mono (escenas, HUD, editor de
  naves, hub de carrera, sandbox, internacionalizacion y avisos de terceros).
- `tools/`: verificacion integral, cobertura por mutacion, copias aisladas y
  cierre de ciclos.
- `docs/`, `analisis/` y la documentacion de raiz: arquitectura, estado, plan,
  pruebas, protocolo de publicacion, requisitos, bitacora y las evidencias de
  medicion que respaldan cada cifra.
- `.github/workflows/`: compilacion, pruebas, escenas de Godot, exportacion para
  Windows x64 y campana de instrumentacion.

Los objetivos de la linea V3.2 y su estado real se conservan en `TODO.md`,
`ESTADO.md` y `analisis/`. **Ningun ciclo declara PASS global**: el paquete
vigente (PRE19 y C19-C24) no tiene criterios firmados.

## 3. Que quedo fuera y por que

Se excluyeron del remoto los **informes comparativos y los volcados de
analisis de otras obras**: no son material del producto y su inclusion exigiria
unificar la procedencia de datos que no es del proyecto. Los originales
permanecen intactos en el archivo local.

La lista exacta esta en la seccion de exclusiones de `.gitignore` y en
`analisis/PROCEDENCIA.md`, que declara la regla de procedencia vigente: solo
material propio o material cuya licencia verifique la distribucion.

Las **atribuciones legales obligatorias se conservan**:
`game/THIRD-PARTY-NOTICES.txt` declara el runtime .NET 8 y Godot 4.7.2 mono
(MIT), y `analisis/PROCEDENCIA.md` declara la regla de procedencia y las
dependencias de terceros.

## 4. Verificaciones ejecutadas antes de publicar

| Comprobacion | Resultado |
| --- | --- |
| Codigo ejecutable frente al archivo local (comparacion linea a linea ignorando comentarios) | 339 ficheros comparados, **0 diferencias de codigo**; la redaccion solo toco comentarios |
| Compilacion de `src/Ors.Core` en la copia limpia | correcta, 0 advertencias, 0 errores |
| Compilacion de `game/Ors.Game` en la copia limpia | correcta, 0 advertencias, 0 errores |
| Suite completa en el archivo local | 1289 superadas, 0 fallidas, 0 omitidas (`dotnet test --no-build`) |
| Credenciales, tokens y claves | 0 coincidencias |
| Datos personales (correo, telefono) | 0 coincidencias |
| Nombres de archivo y carpetas con el nombre de otra obra | 0 coincidencias |
| Referencias a otra obra en codigo, comentarios y documentacion | 0 coincidencias |
| Rutas locales de la maquina | 0 coincidencias |

El build completo desde cero con la cache NuGet local incompleta sigue
bloqueado por el entorno (MSB3030: faltan assets de `build/` de
`microsoft.testplatform.testhost` y `xunit.runner.visualstudio`). No es un
defecto del proyecto: en GitHub Actions hay red y el restore resuelve las
dependencias.

## 5. Que corre en GitHub Actions

| Workflow | Jobs | Que decide |
| --- | --- | --- |
| `.github/workflows/ci-nucleo.yml` | compilacion del nucleo, seis grupos de pruebas en paralelo, auditoria de mutacion (informe) | puerta de regresion del nucleo |
| `.github/workflows/ci-godot.yml` | compilacion de la solucion completa, verificacion propia del proyecto, escenas de Godot, exportacion Windows x64, campana de instrumentacion (informe) | puerta del juego y artefacto publicable |

El job de la auditoria por mutacion y el de la campana son **informes**: su
salida se publica como artefacto y no bloquean el push.

## 6. Que exige una maquina local

- **Mediciones de rendimiento reales**: el presupuesto de la escena de perfil
  depende de la maquina y exige exclusividad del equipo.
- **Aceptacion visual humana**: la familia de HUD necesita framebuffer real y
  la revision de la interfaz es del ojo del jugador.
- **Campanas largas de instrumentacion**: 120, 600 y 1800 s, en regimen de vuelo
  continuo; en CI solo corre una senal corta.
- **Build desde cero sin red**: bloqueado por la cache NuGet local incompleta.

## 7. Estado y siguientes pasos

1. Publicar `main` y comprobar que los workflows arrancan.
2. Resolver la procedencia de las dos referencias de assets que siguen
   pendientes en `game/THIRD-PARTY-NOTICES.txt` (avisos completos del runtime
   .NET 8.0.28 y de Godot).
3. Cerrar los objetivos V3.2 abiertos, que se listan en `TODO.md`.
4. Decidir si el supervisor automatico se reactiva con la politica de modelos
   vigente: sigue **pausado** y su prompt conservaba una regla anterior.
