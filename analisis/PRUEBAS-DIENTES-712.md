# Dientes de `LandingPaidTests` (ítem 720)

`LandingPaidTests` era la única suite del runner sin fila de auditoría: la puerta
estaba en `181 / 182` y `sin auditoria: 1` según
`pwsh tools/cobertura-mutacion.ps1`.

El `712` no dejó el rojo de la mutación de unidad escrito en ningún archivo:
`analisis/cambios/712-f9-no-recobra.md:23-43` sólo registra el rojo de escena
(`C22TEST... vuelve_a_cobrar=True ok=False`, código 1), que no demuestra que el
`[Fact]` muerda. Por eso la mutación se reprodujo en esta unidad, una sola vez,
sobre `src/Ors.Core/Persistence/SaveGame.cs:732`
(`LandingPaid = simulator.LandingPaid` → `LandingPaid = false`), y se restituyó
antes de escribir este informe.

Corrida filtrada, con el `.csproj` absoluto:

`text
dotnet test <repo>-worktrees\ors-fila-landing\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~LandingPaidTests"
`

## Tabla

| suite | prueba | mutación | rojo | restitución | veredicto |
|---|---|---|---|---|---|
| `LandingPaidTests` | `UnVueloConElAterrizajeCobrado_LoSigueDiciendoDespuesDeGuardarYCargar` | `SaveGame.cs:732`: `Capture` deja de copiar la marca (`LandingPaid = simulator.LandingPaid` → `LandingPaid = false`), así que el campo no viaja en la partida | `Assert.Contains Failure: Sub-string not found` / `String: "{\r\n  "Version": 6,\r\n  "Time": 0,\r\n  "Body"···` / `Not found: ""LandingPaid": true"` / `LandingPaidTests.cs:line 38` / `Con error: 1, Superado: 3, Omitido: 0, Total: 4` | `dotnet build Ors.slnx -t:Rebuild`; SHA-256 de `SaveGame.cs` `5A0C83EA713AF241358E270118B92E8A09550721AFEEA0C341B510F8AC3DDBC6` idéntico al de partida; los cuatro casos vuelven a `Con error: 0, Superado: 4` | muerde |

Una de una. El rojo cae en la primera aserción del caso
(`LandingPaidTests.cs:38`), no en la lectura posterior: la mutación borra el
campo del JSON y el caso lo exige literal.

## Lo que no se transcribió y por qué

Estas tres pruebas del archivo no tienen rojo observado en ningún informe ni se
mutaron en esta unidad, así que no llevan fila. Inventarles una habría sido
publicar una auditoría que no existe.

- `UnVueloSinCobrar_NoEscribeLaMarcaYVuelveSinElla`
- `UnaPartidaAnteriorAlCampo_AbreSinLaMarca`
- `LaFotoDeLaCarrera_ViajaEnLaPartidaYNoSeInventaEnLaVieja`

Las tres fijan la mitad complementaria de la regla: una partida sin la marca no
escribe el campo, una v5 anterior al campo abre sin la marca y la foto de
misiones viaja sólo cuando la compilación la escribe. Ninguna quedó observada en
rojo, ni en el `712` ni acá.

## Evidencia literal

Rojo de la corrida filtrada, transcrito sin cambios (código de salida 1):

`text
[xUnit.net 00:00:01.38]     Ors.Core.Tests.LandingPaidTests.UnVueloConElAterrizajeCobrado_LoSigueDiciendoDespuesDeGuardarYCargar [FAIL]
  Con error Ors.Core.Tests.LandingPaidTests.UnVueloConElAterrizajeCobrado_LoSigueDiciendoDespuesDeGuardarYCargar [218 ms]
  Mensaje de error:
   Assert.Contains Failure: Sub-string not found
String:    "{\r\n  "Version": 6,\r\n  "Time": 0,\r\n  "Body"···
Not found: ""LandingPaid": true"
  Seguimiento de la pila:
     at Ors.Core.Tests.LandingPaidTests.UnVueloConElAterrizajeCobrado_LoSigueDiciendoDespuesDeGuardarYCargar in <repo>-worktrees\ors-fila-landing\tests\Ors.Core.Tests\LandingPaidTests.cs:line 38
   at System.RuntimeMethodHandle.InvokeMethod(Object target, Void** arguments, Signature sig, Boolean isConstructor)
   at System.Reflection.MethodBaseInvoker.InvokeWithNoArgs(Object obj, BindingFlags invokeAttr)

Con error! - Con error:     1, Superado:     3, Omitido:     0, Total:     4, Duración: 308 ms - Ors.Core.Tests.dll (net8.0)
`

Restitución: `dotnet build <repo>-worktrees\ors-fila-landing\Ors.slnx -t:Rebuild`
termina con `0 Errores`, y el hash de la fuente vuelve al de partida:

`text
5A0C83EA713AF241358E270118B92E8A09550721AFEEA0C341B510F8AC3DDBC6
`

Verde después de restituir, mismo filtro y mismo `.csproj`:

`text
Correctas! - Con error:     0, Superado:     4, Omitido:     0, Total:     4, Duración: 310 ms - Ors.Core.Tests.dll (net8.0)
`
