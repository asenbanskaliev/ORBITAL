# 448 — Un solo reconocimiento de carenado

Fragmentos pendientes para que el padre aplique en una sola pasada.

`text
archivo: PRUEBAS.md
donde: línea 23 (`Total: 916 casos en 114 suites`) y la fila «Casos y suites» de la tabla
antes: Total: 916 casos en 114 suites
despues: Total: 922 casos en 115 suites
comando: dotnet test   (922 al cerrar la unidad 448; la tanda arrancó en 919 casos y 114 suites: esta unidad suma 3 casos y la suite `FairingIdentityTests`)
`

`text
archivo: PRUEBAS.md
donde: fila «Casos y suites» de la tabla
antes: | Casos y suites | 916 casos en 114 suites |
despues: | Casos y suites | 922 casos en 115 suites |
comando: dotnet test
`

`text
archivo: analisis/ARQUITECTURA-431.md
donde: hallazgo 10 («El HUD copia el predicado de carenado y ya no coincide con el núcleo») y la fila 10 de «Unidades propuestas»
antes: `Hud.IsFairingPart` (`Hud.Telemetry.cs:766-768`) exige `Category == Aerodynamic` **y** `Id.StartsWith("fairing")`; la regla privada del núcleo (`ActivationZone.cs:743-744`) sólo mira el prefijo
despues: cerrado. El reconocimiento único es `PartDefinition.IsFairing` (`PartDefinition.cs:159-160`) y lo leen `ActivationZone.cs:240` y `Hud.Telemetry.cs:566`. La regla quedó con las dos condiciones —prefijo y categoría aerodinámica— porque `FairingSplit.Split` (`FairingSplit.cs:55`) sólo separa una pieza aerodinámica: con el prefijo solo, la zona ofrecía una acción que la regla rechazaba. La unidad propuesta pedía `internal static`; se publicó como propiedad derivada porque `game/` es otro ensamblado y no hay `InternalsVisibleTo`.
comando: ninguno (fragmento documental)
`

## Por qué se eligió la categoría y no sólo el prefijo

- El catálogo tiene un solo id con el prefijo: `fairing_2x2`, `Category = Aerodynamic`
  (`PartCatalog.cs:468-470`). La prueba `EnElCatalogo_ElPrefijoYLaCategoriaDanElMismoVeredicto`
  fija que hoy el prefijo sólo aparece en Aerodinámica, así que la decisión no mueve
  ninguna pieza de fábrica.
- La referencia monta la separación del carenado en el módulo aerodinámico, y aquí
  `FairingSplit.Split` rechaza toda pieza que no sea aerodinámica
  (`FairingSplit.cs:55`). El prefijo solo reconocía como carenado una pieza que la
  regla de separación nunca separaría.
- `FairingSplit.Split` sigue aceptando cualquier pieza aerodinámica —el cono
  aerodinámico también se parte—, por eso su guarda no se reemplazó por el
  predicado: responde otra pregunta (qué pieza puede partirse, no cuál es un
  carenado). Queda dicho en su docstring.
