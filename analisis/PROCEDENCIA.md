# Procedencia de recursos

Este documento declara de donde sale cada tipo de material que se distribuye
con el proyecto. Es la referencia para decidir si un recurso puede versionarse.

## 1. Regla general

El repositorio contiene **material propio** del proyecto ORBITAL ROCKET
SIMULATOR: codigo, documentacion, escenas y datos de simulacion generados para
este proyecto. **No se incluye codigo, arte, audio, texturas, modelos, datos
binarios ni recursos de ninguna obra ajena.** Cuando un recurso no tiene una
procedencia o una licencia que verifique su distribucion, **no se versiona**:
queda fuera del repositorio y su ausencia se declara aqui.

## 2. Material propio

| Ruta | Que contiene |
| --- | --- |
| `src/Ors.Core/` | Nucleo de simulacion: mecanica orbital, fisica de vuelo, piezas, persistencia, carrera, desafio y reglas de arquitectura. Biblioteca.NET 8 pura, sin dependencias de motor. |
| `game/` | Capa de presentacion en Godot: escenas, HUD, editor de naves, hub de carrera, sandbox, internacionalizacion y avisos de terceros. |
| `tests/Ors.Core.Tests/` | Suite de pruebas del nucleo en xUnit. |
| `tools/` | Herramientas de trabajo del proyecto: verificacion, cobertura por mutacion, copias aisladas y cierre de ciclos. |
| `docs/`, `analisis/` | Documentacion tecnica, protocolos, mediciones y evidencias de ingenieria. |
| `.github/workflows/` | Definiciones de integracion continua. |

## 3. Dependencias de terceros

Se usan como dependencia, no se redistribuyen dentro del repositorio. Sus
licencias y avisos completos estan en `game/THIRD-PARTY-NOTICES.txt`.

| Componente | Version | Licencia |
| --- | --- | --- |
|.NET Runtime y SDK | 8.0 | MIT |
| Godot Engine (build mono) | 4.7.2-stable | MIT |
| xUnit | 2.9.2 | Apache-2.0 |
| Microsoft.NET.Test.Sdk | 17.11.1 | MIT |
| xunit.runner.visualstudio | 2.8.2 | MIT |

`NuGet.config` no contiene credenciales: solo fuentes publicas.

## 4. Calibracion numerica del modelo

Las constantes fisicas y de balance del modelo (arrastre, calentamiento de
reingreso, tolerancias termicas y de impacto, presets de dificultad, sistema
solar) estan calibradas con hechos fisicos documentados y con mediciones de
comportamiento publico. Los valores viven en el codigo
(`src/Ors.Core`) y cada uno esta fijado por una prueba o por un protocolo de
medicion. **No se distribuye ningun material de terceros**: solo los numeros,
las formulas y el criterio de calibracion, que son parte del trabajo propio de
este proyecto.

## 5. Recursos sin procedencia verificable

Regla operativa: si no se puede identificar el origen de un recurso o su
licencia no permite distribuirlo, el recurso **no entra** al repositorio. Se
anota aqui el motivo y, si aplica, la decision de producto asociada.

Los informes de contraste y los volcados de analisis que no forman parte del
producto se conservan **solo en el archivo local del proyecto**: no se suben al
repositorio remoto.

## 6. Historial

El historial remoto es nuevo: se construyo sobre el contenido revisado de este
proyecto, con un commit por desarrollo validado. El historial original, con su
traza completa, permanece en el archivo local y no se publica.
