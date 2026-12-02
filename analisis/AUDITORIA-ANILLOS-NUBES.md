# Ítem 320 — anillos y nubes: física o dibujo

Cierra la pregunta de
`FrontCloudsModule` de la referencia tienen física o son decorado.

**En ORS no hay física de anillos ni de nubes.** `World/PlanetFeatures.cs` guarda
solo números —radios, opacidad, color, altura y cobertura— y tiene un único
consumidor fuera de `tests/`: `WorldRenderer.cs:63`, que los dibuja en la vista
de sistema (`:554` y `:578`). Ningún módulo de `src/Ors.Core/Physics/` los
consulta: la densidad sale de la atmósfera (`FlightSimulator.cs:291`) y el suelo
del generador analítico (`:738`, `:1220`).

**En la referencia tampoco.** `RingsModule` y `FrontCloudsModule` son clases
`[Serializable]` de cinco y seis campos, sin métodos. Los componentes que los
consumen instancian un prefab, le ponen material y una malla de disco generada
(`Rings.cs:12-18`, `FrontClouds.cs:11-20`). No hay
`MeshCollider` ni `PolygonCollider2D` en ninguno: colisionan las piezas
(`PolygonCollider.cs:53`) y el terreno; sus dos
llamadores son de vista (`WorldEnvironment.cs:252-259`, `MapEnvironment.cs:60-69`).

**Decisión: límite aceptado, sin ítem de implementación.** Lo que no se modela
son cuatro cosas —colisión, arrastre, oclusión y sombra— y la referencia tampoco:
la paridad es de dibujo. Su único efecto numérico en la referencia es escalar con
el planeta, y ahí sí hay consecuencia en ORS: ver
«Riesgo».

## Evidencia

`text
game/Scripts/WorldRenderer.cs:63            private static readonly PlanetFeatures Features = PlanetFeatures.Create;
game/Scripts/WorldRenderer.cs:554           if (Features.HasRing(body.CodeName))
game/Scripts/WorldRenderer.cs:578           if (Features.HasClouds(body.CodeName))
Select-String -Path "src\Ors.Core\**\*.cs","game\Scripts\*.cs" -Pattern "PlanetFeatures"
  -> 3 coincidencias en src/Ors.Core/World/PlanetFeatures.cs (declaracion y fabrica) y 1 en WorldRenderer.cs:63.
  Ninguna en src/Ors.Core/Physics/.
(Select-String -Path "tests\Ors.Core.Tests\PlanetFeaturesTests.cs" -Pattern "\[Fact\]").Count
  -> 4
\el mundo.PlanetModules\RingsModule.cs:9-17
                                            public string ringsTexture; public double startRadius; public double endRadius; public float positionZ; public Color mapColor;
\el mundo.PlanetModules\FrontCloudsModule.cs:8-18
                                            public string cloudsTexture; public float cloudTextureCutout = 1f; public float fadeZoneHeight = 10000f; public float height = 10000f; public float positionZ = -5000f; public bool sharpenAlpha;
\el mundo\Rings.cs:16-17
                                            obj.GetComponent<MeshRenderer>.material = material;
                                            obj.GetComponent<MeshFilter>.sharedMesh = CreateMesh(planet);
\el mundo\FrontClouds.cs:17-19
                                            component.sortingLayerName = "Default";
                                            component.sortingOrder = 200;
                                            obj.GetComponent<MeshFilter>.sharedMesh = CreateMesh(planet);
\el mundo\WorldEnvironment.cs:76-80
                                            if (value3.data.hasFrontClouds) { float num = Mathf.Abs(value3.data.frontClouds.positionZ) + 1f;... value3.frontCloudsMaterial.SetFloat("_Alpha", value2); }
\el mundo\WorldEnvironment.cs:256-258
                                            if (planet.HasRings) { environment.rings = Rings.Create(planet, environment.holder, atmospherePrefab, planet.ringsMaterial); }
\la base del mundo\
                                            rings.startRadius *= num; rings.endRadius *= num; rings.positionZ *= (float)num;
\*.cs, *\*.cs  -Pattern "Rings\b|FrontClouds"
  -> consumidores: Environment.cs:19,21; WorldEnvironment.cs:57-58,76-80,252-259; MapEnvironment.cs:60-69.
     El resto de las coincidencias son "Fairings" y "strings", ajenas al tema.
`

## Riesgo

`PlanetFeatures.Create` arma los datos con el sistema **sin preset**
(`PlanetFeatures.cs:161`, `DefaultSolarSystem.cs:50`) y con literales, mientras
el vuelo puede usar otro preset (`Main.cs:229`) o un sistema del jugador. Los
radios del anillo no rompen la proporción bajo escala, porque el renderer los
recalcula como razón del cuerpo dibujado (`WorldRenderer.cs:560-561` divide por
`body.Radius`); lo que no sigue al cuerpo es la altura de la nube —3000 m fijos
en `PlanetFeatures.cs:173`— aunque el preset escala la atmósfera
(`DefaultSolarSystem.cs:101`), y el color y la opacidad del anillo, que un
sistema propio con otro Saturno hereda del de fábrica. Es cosmético: ninguna
magnitud física los consume. No se corrige en esta unidad porque el arreglo es
de render.

## Key Learnings

- Los dos módulos de la referencia son datos serializados sin una sola línea de
  física: el decorado y el colisionador viven en objetos distintos.
- En ORS `PlanetFeatures` tiene un único consumidor, el renderer; cualquier
  afirmación de «física de anillos» sería falsa por los dos lados.
- El único acoplamiento numérico real es la escala por dificultad, y lo que no
  escala (la altura de la nube) es cosmético, no defecto de física.
