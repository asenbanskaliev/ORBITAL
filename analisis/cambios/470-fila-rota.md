# Unidad 470 — una fila rota no borra las demás teclas

Fragmentos para aplicar en una sola pasada al cerrar la tanda.

Cifras observadas en este worktree con `dotnet test`: **981** casos, de los cuales
**4** son de esta unidad:

- `UnArchivoConUnaAccionDesconocida_ConservaLasFilasValidas`
- `UnArchivoConUnaTeclaQueNoEsTexto_ConservaLasFilasValidas`
- `UnArchivoConUnaFilaDesconocidaYUnaRepeticion_VuelveALaFabrica`
- `UnArchivoIntegramenteValido_SeCargaLasTreintaFilas`

El encargo fijaba **977** para la base de la tanda. Los documentos siguen en
**916**, cifra ya atrasada por unidades anteriores. Las suites no cambian (114):
los cuatro casos entran en `KeyBindingsTests`. Si otra unidad de la tanda agrega
casos, la cifra final es la de `dotnet test` al cerrar la tanda.

`text
archivo: PRUEBAS.md
donde: resumen de conteo, linea "Total: 916 casos en 114 suites"
antes: Total: 916 casos en 114 suites
despues: Total: 981 casos en 114 suites
comando: dotnet test
`

`text
archivo: ESTADO.md
donde: tabla "Cifras al dia", fila "Casos de prueba"
antes: | Casos de prueba | 916 | `dotnet test --list-tests` |
despues: | Casos de prueba | 981 | `dotnet test --list-tests` |
comando: dotnet test
`

`text
archivo: ESTADO.md
donde: tabla "Cifras al dia", fila "Suite en verde"
antes: | Suite en verde | 916/916, 0 omitidas | `dotnet test` |
despues: | Suite en verde | 981/981, 0 omitidas | `dotnet test` |
comando: dotnet test
`

`ARQUITECTURA.md:292` lleva la misma cifra vieja («916 casos en 114 suites») y un
paréntesis con «793 líneas de caso; 106 clases de prueba» que esta unidad no
puede re-medir sin inventar: queda para la pasada de cierre.

## Regla nueva

La garantía «una fila rota no borra las demás» ahora cubre la **lectura**, no
solo el recorte. `KeyBindingsStore.BindingsConverter`
(`src/Ors.Core/Settings/KeyBindingsStore.cs:65-131`) lee el diccionario fila por
fila: el nombre que `Enum.TryParse` no resuelve —o que resuelve a un valor fuera
de `KeyAction`— y el valor que no es un texto **no entran al mapa**, y esa acción
vuelve a `Factory[action]` en `KeyBindings.Clamped`, como si la fila faltara. El
resto del archivo se conserva.

Antes, `JsonSerializer.Deserialize<KeyBindings>` fallaba con `JsonException` en
cualquiera de esas filas, `FromJson` la envolvía en `KeyBindingsException` y
`Load` devolvía `KeyBindings.Default` completo sin aviso
(`KeyBindingsStore.cs:56-62`, `:100-104` antes de esta unidad).

El nombre se compara **sin distinguir mayúsculas**, que es como se comportaba ya
`System.Text.Json` con una clave de enumeración (medido: `{"timewarpup": "Z"}`
cargaba), para que ningún archivo que antes se leía deje de leerse.

Lo que **no** se repara, y se mantiene:

- **JSON inválido, documento vacío, versión desconocida o `Bindings` que no es un
  objeto**: rechazo del archivo entero, con la tabla de fábrica en `Load`. Es
  estructural: no hay fila que rescatar.
- **Dos acciones en la misma tecla**: rechazo total. `KeyBindings.Clamped`
  (`src/Ors.Core/Settings/KeyBindings.cs:255-258`) devuelve `Default` porque
  «media tabla repartida no es un estado jugable» (`:231`). La declaración de
  `PERSISTENCIA-434.md:239-240` queda vigente y la prueba que la fija
  (`UnArchivoConDosAccionesEnLaMismaTecla_VuelveALaFabrica`,
  `tests/Ors.Core.Tests/KeyBindingsTests.cs:348-359`) sigue **intacta y en
  verde**; la unidad agrega una prueba más del mismo caso combinado con una fila
  desconocida (`:411-425`), para que el arreglo de filas no pueda debilitarla.

## Notas que no se editan

- `PERSISTENCIA-434.md:239-240` describe la repetición como deuda declarada, no
  como decisión de seguridad: se conserva el rechazo total porque la alternativa
  (elegir qué acción gana la tecla) no está definida en ninguna parte.
- `analisis/REVISION-466.md:28` cita `KeyBindingsStore.cs:56-62` y `:100-104`,
  que eran `Deserialize` y el `catch` de `Load`; el código vivo los conserva,
  con el lector nuevo delante.
- La escritura no cambia: `ToJson` sigue serializando con las opciones sin el
  lector (`KeyBindingsStore.cs:133-137`), así que un archivo íntegramente válido
  se guarda byte por byte como antes. La prueba 4 lo recorre por `Save`/`Load`.
