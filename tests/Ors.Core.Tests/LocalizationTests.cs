using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Challenges;
using Ors.Core.Settings;
using Ors.Core.Text;
using Ors.Core.Tutorials;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica la localización: paridad entre idiomas, cambio en caliente y que una
/// clave faltante se vea como la clave y no como una cadena vacía.
/// </summary>
/// <remarks>
/// Item 721: el idioma activo es un estático del proceso y esta clase lo cambia
/// una vez por caso. Corre en la colección de textos localizados, que está
/// marcada para correr sola: en paralelo, la escritura de otra clase caía en
/// medio de una lectura y la corrida salía roja por azar.
/// </remarks>
[Collection("TextosLocalizados")]
public class LocalizationTests
{

    [Fact]
    public void UnaPartidaV2ConUnMotor_ConservaElIdAlMostrarElNombreNuevo()
    {
        const string fixture = """
            {
              "Version": 2, "BodyCodeName": "Earth",
              "PositionX": 7000000, "PositionY": 0, "Mode": "Physics",
              "Vessel": {
                "Name": "Vuelo anterior",
                "Parts": [
                  { "DefinitionId": "capsule_small" },
                  { "DefinitionId": "engine_hawk", "GridY": -2 }
                ]
              }
            }
            """;
        var before = Localization.Current;
        try
        {
            Localization.SetLanguage(Language.Spanish);
            var flight = SaveGameService.Load(fixture, Ors.Core.World.DefaultSolarSystem.Create());
            var engine = flight.Vessel.Parts.Single(p => p.Definition.Id == "engine_hawk");
            Assert.Equal("Motor ORB-A120 · Ascenso", engine.Definition.DisplayName);
            string capture = SaveGameService.ToJson(SaveGameService.Capture(flight));
            Localization.SetLanguage(Language.English);
            Assert.Equal("Engine ORB-A120 · Ascent", engine.Definition.DisplayName);
            Assert.Equal(capture, SaveGameService.ToJson(SaveGameService.Capture(flight)));
        }
        finally
        {
            Localization.SetLanguage(before);
        }
    }


    [Theory]
    [InlineData("engine_kolibri", "Motor ORB-M15 · Ligero", "Engine ORB-M15 · Light", 15.0, 0.5, 260.0, 0.0)]
    [InlineData("engine_hawk", "Motor ORB-A120 · Ascenso", "Engine ORB-A120 · Ascent", 120.0, 3.5, 240.0, 0.0)]
    [InlineData("engine_valiant", "Motor ORB-I40 · Inserción", "Engine ORB-I40 · Insertion", 40.0, 2.0, 280.0, 0.0)]
    [InlineData("engine_frontier", "Motor ORB-V100 · Crucero", "Engine ORB-V100 · Transfer", 100.0, 6.0, 290.0, 0.0)]
    [InlineData("engine_titan", "Motor ORB-D400 · Pesado", "Engine ORB-D400 · Heavy", 400.0, 12.0, 240.0, 0.0)]
    [InlineData("booster_solid_1x2", "Impulsor ORB-S60 · Sólido", "Booster ORB-S60 · Solid", 60.0, 2.0, 225.0, 8.0)]
    public void RotulosDeMotor_TraducenAlCambiarIdiomaSinAlterarLaDefinicion(
        string id, string spanish, string english, double thrust, double mass, double isp, double fuel)
    {
        var before = Localization.Current;
        try
        {
            Localization.SetLanguage(Language.Spanish);
            var part = PartCatalog.Require(id);
            Assert.Equal(spanish, part.DisplayName);
            Assert.Equal(id, part.Id);
            Assert.Equal(thrust, part.Thrust);
            Assert.Equal(mass, part.DryMass);
            Assert.Equal(isp, part.Isp);
            Assert.Equal(fuel, part.FuelCapacity);
            Localization.SetLanguage(Language.English);
            Assert.Equal(english, part.DisplayName);
            Assert.Equal(english, (part with { Isp = isp * 0.9 }).DisplayName);
            Assert.Equal("Experimental", (part with { DisplayName = "Experimental" }).DisplayName);
            Localization.SetLanguage(Language.Spanish);
            Assert.Equal(spanish, part.DisplayName);
        }
        finally
        {
            Localization.SetLanguage(before);
        }
    }

    [Fact]
    public void UnPlanoAnteriorConSeisMotores_ConservaIdsFormaYFormatoEnDosIdiomas()
    {
        const string fixture = """
            {"Version":1,"Name":"Plano anterior","Parts":[
                {"DefinitionId":"engine_kolibri","GridX":0,"GridY":0,"Rotation":0},
                {"DefinitionId":"engine_hawk","GridX":7,"GridY":0,"Rotation":0},
                {"DefinitionId":"engine_valiant","GridX":14,"GridY":0,"Rotation":0},
                {"DefinitionId":"engine_frontier","GridX":21,"GridY":0,"Rotation":0},
                {"DefinitionId":"engine_titan","GridX":28,"GridY":0,"Rotation":0},
                {"DefinitionId":"booster_solid_1x2","GridX":35,"GridY":0,"Rotation":0}
            ]}
            """;
        var before = Localization.Current;
        try
        {
            Localization.SetLanguage(Language.Spanish);
            var vessel = VesselDesignStore.FromJson(fixture);
            string design = VesselDesignStore.ToJson(vessel);
            string library = PartLibraryLoader.ToJson(PartLibraryLoader.FromLibrary(PartCatalog.Default));

            Assert.Equal(6, vessel.Parts.Count);
            Assert.All(vessel.Parts, p => Assert.Contains("ORB-", p.Definition.DisplayName));
            Assert.DoesNotContain("ORB-", design);

            Localization.SetLanguage(Language.English);
            var reopened = VesselDesignStore.FromJson(fixture);
            Assert.Equal(vessel.Parts.Select(p => p.Definition.Id), reopened.Parts.Select(p => p.Definition.Id));
            Assert.All(reopened.Parts, p => Assert.Contains("ORB-", p.Definition.DisplayName));
            Assert.Equal(design, VesselDesignStore.ToJson(reopened));
            Assert.Equal(library, PartLibraryLoader.ToJson(PartLibraryLoader.FromLibrary(PartCatalog.Default)));
        }
        finally
        {
            Localization.SetLanguage(before);
        }
    }

    [Fact]
    public void LosDosIdiomas_TienenExactamenteLasMismasClaves()
    {
        Assert.Empty(Localization.MissingKeys());
    }

    [Fact]
    public void NingunaTraduccion_EstaVacia()
    {
        Localization.SetLanguage(Language.Spanish);
        foreach (string key in Localization.Keys)
        {
            Assert.False(string.IsNullOrWhiteSpace(Localization.Get(key)), key);
        }

        Localization.SetLanguage(Language.English);
        foreach (string key in Localization.Keys)
        {
            Assert.False(string.IsNullOrWhiteSpace(Localization.Get(key)), key);
        }

        Localization.SetLanguage(Language.Spanish);
    }

    [Fact]
    public void ElEslgan_CambiaConElIdioma()
    {
        Localization.SetLanguage(Language.Spanish);
        string spanish = Localization.Get("app.slogan");

        Localization.SetLanguage(Language.English);
        string english = Localization.Get("app.slogan");

        Assert.NotEqual(spanish, english);
        Assert.Equal("Build. Launch. Explore.", english);

        Localization.SetLanguage(Language.Spanish);
        Assert.Equal("Construye. Despega. Explora.", spanish);
    }

    [Fact]
    public void UnaClaveInexistente_DevuelveLaClave()
    {
        Assert.Equal("clave.inexistente", Localization.Get("clave.inexistente"));
        Assert.False(Localization.Has("clave.inexistente"));
    }

    [Fact]
    public void UnaClaveVacia_DevuelveCadenaVacia()
    {
        Assert.Equal(string.Empty, Localization.Get(string.Empty));
    }

    /// <summary>
    /// Las seis claves `pause.*` alimentan el menu de pausa, que hasta el item 345
    /// escribia sus etiquetas a mano. Fija el texto que el jugador ya veia en
    /// espanol, para que cablear la tabla no cambie ni una letra.
    ///
    /// Las dos filas con tecla guardan el hueco `{0}` y no la tecla: `F5` y `F9`
    /// son las teclas de fabrica de `Save` y `Load`, que el jugador reasigna, y
    /// la tecla la pone la accion vigente del mapa. Con las teclas de fabrica el
    /// texto que ve el jugador es el mismo de antes.
    /// </summary>
    [Fact]
    public void LasEtiquetasDePausa_ConservanElTextoQueYaMostrabaElMenu()
    {
        Localization.SetLanguage(Language.Spanish);

        Assert.Equal("PAUSA", Localization.Get("pause.title"));
        Assert.Equal("Continuar", Localization.Get("pause.resume"));
        Assert.Equal("Guardar partida  (F5)", string.Format(Localization.Get("pause.save"), "F5"));
        Assert.Equal("Cargar partida  (F9)", string.Format(Localization.Get("pause.load"), "F9"));
        Assert.Equal("Volver al editor", Localization.Get("pause.editor"));
        Assert.Equal("Menu principal", Localization.Get("pause.menu"));
    }

    /// <summary>
    /// El menu de pausa vive en `game/`, que este proyecto no referencia (es
    /// Godot), asi que no se puede instanciar. Lo que si se puede fijar es su
    /// fuente: cada etiqueta tiene que salir de la tabla y ninguna puede quedar
    /// escrita a mano. Si el archivo no aparece subiendo desde el binario, la
    /// prueba falla: un salteo silencioso dejaria la vigilancia apagada.
    /// </summary>
    [Fact]
    public void ElMenuDePausa_TomaSusEtiquetasDeLaTablaYNoLasEscribeAMano()
    {
        string ruta = LocalizarPauseMenu();
        string fuente = File.ReadAllText(ruta);

        Localization.SetLanguage(Language.Spanish);

        foreach (string clave in new[]
                 {
                     "pause.title",
                     "pause.resume",
                     "pause.save",
                     "pause.load",
                     "pause.sandbox",
                     "pause.editor",
                     "pause.menu",
                 })
        {
            Assert.Contains($"Localization.Get(\"{clave}\")", fuente);
            Assert.DoesNotContain($"\"{Localization.Get(clave)}\"", fuente);
        }
    }

    /// <summary>
    /// La pantalla de trucos (item 536) pide sus etiquetas a la tabla y no las
    /// escribe a mano. Las cinco casillas viven en <see cref="SandboxFlags"/>, que
    /// comparte con el indicador del HUD, asi que ahi la clave aparece como dato
    /// y no dentro de un `Localization.Get`: lo que se exige es que el archivo
    /// nombre cada clave y que ninguna traduccion quede copiada como literal.
    /// </summary>
    [Fact]
    public void LaPantallaDeTrucos_TomaSusEtiquetasDeLaTablaYNoLasEscribeAMano()
    {
        string fuente = File.ReadAllText(
            LocalizarFuente("game", "Scripts", "SandboxPanel.cs"));

        string[] claves = new[]
            {
                "sandbox.title",
                "sandbox.hint",
                "sandbox.refill",
                "sandbox.back",
            }
            .Concat(new[]
            {
                "sandbox.infiniteFuel",
                "sandbox.noGravity",
                "sandbox.noAtmosphericDrag",
                "sandbox.unbreakableParts",
                "sandbox.noHeatDamage",
            })
            .ToArray();

        foreach (Language idioma in new[] { Language.Spanish, Language.English })
        {
            Localization.SetLanguage(idioma);

            foreach (string clave in claves)
            {
                Assert.Contains($"\"{clave}\"", fuente, System.StringComparison.Ordinal);
                Assert.DoesNotContain($"\"{Localization.Get(clave)}\"", fuente, System.StringComparison.Ordinal);
            }
        }

        Localization.SetLanguage(Language.Spanish);
    }

    /// <summary>Ruta de un archivo del repositorio, subiendo desde el binario.</summary>
    private static string LocalizarFuente(params string[] partes)
    {
        DirectoryInfo? carpeta = new(AppContext.BaseDirectory);

        while (carpeta is not null)
        {
            string candidato = Path.Combine(new[] { carpeta.FullName }.Concat(partes).ToArray());
            if (File.Exists(candidato))
            {
                return candidato;
            }

            carpeta = carpeta.Parent;
        }

        throw new InvalidOperationException(
            $"no se encontro {Path.Combine(partes)} subiendo desde {AppContext.BaseDirectory}");
    }

    /// <summary>Sube desde el binario hasta la raiz del repositorio.</summary>
    private static string LocalizarPauseMenu()
    {
        DirectoryInfo? carpeta = new(AppContext.BaseDirectory);

        while (carpeta is not null)
        {
            string candidato = Path.Combine(carpeta.FullName, "game", "Scripts", "PauseMenu.cs");
            if (File.Exists(candidato))
            {
                return candidato;
            }

            carpeta = carpeta.Parent;
        }

        throw new InvalidOperationException(
            $"no se encontro game/Scripts/PauseMenu.cs subiendo desde {AppContext.BaseDirectory}");
    }

    [Fact]
    public void ElNombreDelJuego_EsElMismoEnAmbosIdiomas()
    {
        Localization.SetLanguage(Language.English);
        string english = Localization.Get("app.title");

        Localization.SetLanguage(Language.Spanish);
        string spanish = Localization.Get("app.title");

        Assert.Equal(english, spanish);
        Assert.Equal("ORBITAL ROCKET SIMULATOR", spanish);
    }

    /// <summary>
    /// Las claves que el item 417 paso a la tabla: los 29 nombres de accion y
    /// las 9 etiquetas de tecla del mapa, los nombres de las naves de ejemplo y
    /// el selector de dificultad completo.
    ///
    /// Cada una tiene que existir en las dos tablas y cambiar de un idioma al
    /// otro: una clave traducida igual en los dos idiomas es un olvido, no una
    /// traduccion. Las que se muestran igual estan en
    /// <see cref="IgualesAMProposito"/> con su motivo, y ahi la prueba exige que
    /// de verdad coincidan: la excepcion no puede tapar un texto distinto.
    /// </summary>
    [Fact]
    public void LasClavesDeLosCuatroBloques_ExistenEnLosDosIdiomasYCambian()
    {
        Localization.SetLanguage(Language.Spanish);

        var enEspanol = new List<(string Clave, string Texto)>();
        foreach (string clave in ClavesDeLosCuatroBloques())
        {
            Assert.True(Localization.Has(clave), $"falta {clave} en alguna de las dos tablas");
            enEspanol.Add((clave, Localization.Get(clave)));
        }

        Localization.SetLanguage(Language.English);

        foreach ((string clave, string textoEspanol) in enEspanol)
        {
            string enIngles = Localization.Get(clave);

            // Una clave ausente devuelve la clave: eso no es una traduccion.
            Assert.NotEqual(clave, enIngles);

            if (IgualesAMProposito.ContainsKey(clave))
            {
                Assert.Equal(textoEspanol, enIngles);
            }
            else
            {
                Assert.NotEqual(textoEspanol, enIngles);
            }
        }

        Localization.SetLanguage(Language.Spanish);
    }

    /// <summary>
    /// El texto espanol que el jugador ya leia en la pantalla de ajustes: los 29
    /// nombres de accion y las 9 etiquetas de tecla. Cablear la tabla no puede
    /// cambiar ni una letra.
    /// </summary>
    [Fact]
    public void LosNombresDeAccionYDeTecla_ConservanElTextoEnEspanol()
    {
        Localization.SetLanguage(Language.Spanish);

        var acciones = new (KeyAction Accion, string Texto)[]
        {
            (KeyAction.TimeWarpUp, "Subir tiempo"),
            (KeyAction.TimeWarpDown, "Bajar tiempo"),
            (KeyAction.TimeWarpReset, "Tiempo real"),
            (KeyAction.Revert, "Revertir"),
            (KeyAction.Save, "Guardar partida"),
            (KeyAction.Load, "Cargar partida"),
            (KeyAction.Pause, "Pausa"),
            (KeyAction.Log, "Bitacora"),
            (KeyAction.Target, "Destino"),
            (KeyAction.Manoeuvre, "Ejecutar nodo"),
            (KeyAction.Transfer, "Transferir"),
            (KeyAction.Eva, "EVA"),
            (KeyAction.Separate, "Separar etapa"),
            (KeyAction.Launch, "Lanzar"),
            (KeyAction.Abort, "Abortar"),
            (KeyAction.Fleet, "Cambiar nave"),
            (KeyAction.Pump, "Trasvasar arriba"),
            (KeyAction.NodeCreate, "Crear nodo"),
            (KeyAction.NodeProgradeUp, "Nodo prograde +"),
            (KeyAction.NodeProgradeDown, "Nodo prograde -"),
            (KeyAction.NodeRadialUp, "Nodo radial +"),
            (KeyAction.NodeRadialDown, "Nodo radial -"),
            (KeyAction.NodeClear, "Borrar nodo"),
            (KeyAction.Probe, "Soltar sonda"),
            (KeyAction.Parachute, "Paracaidas"),
            (KeyAction.DockedTransfer, "Trasvasar acoplado"),
            (KeyAction.ZoomIn, "Acercar"),
            (KeyAction.ZoomOut, "Alejar"),
            (KeyAction.Editor, "Abrir editor"),
            (KeyAction.Gimbal, "Cardan"),
        };

        foreach ((KeyAction accion, string texto) in acciones)
        {
            Assert.Equal(texto, Localization.Get(ClaveDeAccion(accion)));
        }

        var teclas = new (string Clave, string Texto)[]
        {
            ("keys.key.comma", "Coma"),
            ("keys.key.space", "Espacio"),
            ("keys.key.backspace", "Retroceso"),
            ("keys.key.escape", "Esc"),
            ("keys.key.enter", "Enter"),
            ("keys.key.tab", "Tab"),
            ("keys.key.equal", "+"),
            ("keys.key.minus", "-"),
            ("keys.key.none", "?"),
        };

        foreach ((string clave, string texto) in teclas)
        {
            Assert.Equal(texto, Localization.Get(clave));
        }
    }

    /// <summary>
    /// El selector de dificultad: sus titulos, sus lineas de ayuda y sus cuatro
    /// niveles. En espanol se fija el texto que ya mostraba; en ingles se fija
    /// ademas que el nivel <c>Normal</c> se llame <c>Medium</c>, porque
    /// <c>Normal</c> es uno de los literales que la escena prohibe en ingles.
    /// </summary>
    [Fact]
    public void ElSelectorDeDificultad_ConservaElTextoEnEspanolYCambiaEnIngles()
    {
        Localization.SetLanguage(Language.Spanish);

        Assert.Equal("DIFICULTAD", Localization.Get("difficulty.title"));
        Assert.Equal(
            "La dificultad escala las piezas nuevas del editor y el sistema solar al construirlo.",
            Localization.Get("difficulty.help"));
        Assert.Equal("Cambios al construir; no modifica tus partidas guardadas.", Localization.Get("difficulty.status"));
        Assert.Equal("Fácil", Localization.Get("difficulty.easy"));
        Assert.Equal("Normal", Localization.Get("difficulty.normal"));
        Assert.Equal("Difícil", Localization.Get("difficulty.hard"));
        Assert.Equal("Realista", Localization.Get("difficulty.realistic"));
        Assert.Equal("  (elegida)", Localization.Get("difficulty.marked"));
        Assert.Equal("Dificultad elegida: {0}.", Localization.Get("difficulty.chosen"));
        Assert.Equal(
            "{0}: sin cambios, se usa la tabla de piezas tal cual.",
            Localization.Get("difficulty.noChanges"));
        Assert.Equal("masa seca de tanque ×{0:0.##}", Localization.Get("difficulty.dryMass"));
        Assert.Equal("masa de motor ×{0:0.##}", Localization.Get("difficulty.engineMass"));
        Assert.Equal("calor de reingreso ×{0:0.##}", Localization.Get("difficulty.reentryHeat"));
        Assert.Equal("paracaídas ×{0:0.##}", Localization.Get("difficulty.parachute"));
        Assert.Equal("sistema x{0:0.##}", Localization.Get("difficulty.system"));

        Localization.SetLanguage(Language.English);

        Assert.Equal("DIFFICULTY", Localization.Get("difficulty.title"));
        Assert.Equal("Easy", Localization.Get("difficulty.easy"));
        Assert.Equal("Medium", Localization.Get("difficulty.normal"));
        Assert.Equal("Hard", Localization.Get("difficulty.hard"));
        Assert.Equal("Realistic", Localization.Get("difficulty.realistic"));

        Localization.SetLanguage(Language.Spanish);
    }

    /// <summary>
    /// Los dos botones de nave de ejemplo del menu. El nombre en espanol es el
    /// mismo que ya mostraba el menu; en ingles tiene que ser otro texto y no
    /// una clave sin traducir.
    /// </summary>
    [Fact]
    public void LosNombresDeLasNavesDeEjemplo_TienenNombrePropioEnCadaIdioma()
    {
        Localization.SetLanguage(Language.Spanish);
        Assert.Equal("Nave de servicio", Localization.Get("ship.service"));
        Assert.Equal("Carga pesada", Localization.Get("ship.heavyLift"));

        Localization.SetLanguage(Language.English);
        Assert.Equal("Service ship", Localization.Get("ship.service"));
        Assert.Equal("Heavy lift", Localization.Get("ship.heavyLift"));

        Localization.SetLanguage(Language.Spanish);
    }

    /// <summary>
    /// Las lineas de vuelo que la ventana real mostro en castellano con la
    /// interfaz en ingles (item 543, fila V13 de C08): la tripulacion, el
    /// desafio, el tutorial, el aviso del paso cumplido, los dos avisos de audio,
    /// los dos de vista y la linea de estado de la pausa.
    ///
    /// En espanol se fija el texto que el jugador ya leia, para que cablear la
    /// tabla no cambie ni una letra; en ingles se exige otro texto. Las dos
    /// claves que se escriben igual en los dos idiomas estan en
    /// <see cref="IgualesEnLasLineasDeVuelo"/> con su motivo, y ahi se exige que
    /// de verdad coincidan.
    /// </summary>
    [Fact]
    public void LasLineasDeVuelo_ConservanElTextoEnEspanolYCambianEnIngles()
    {
        var claves = new (string Clave, string Texto)[]
        {
            ("hud.telemetry.crew", "\nTripulacion {0}/{1} a bordo"),
            ("hud.telemetry.crew.outside", "   {0} afuera, oxigeno {1:0} s"),
            ("hud.telemetry.crew.name", "Tripulante {0}"),
            ("hud.telemetry.challenge", "\nDesafio {0}: {1}"),
            ("hud.telemetry.challenge.done", "completado"),
            ("hud.telemetry.challenge.failed", "fallido"),
            ("hud.telemetry.tutorial", "\nTutorial {0}/{1}: {2} - {3}"),
            ("hud.pause.status", "Altura {0:0} m   velocidad {1:0} m/s   {2}"),
            ("hud.pause.status.orbit", "apoapsis {0} m"),
            ("hud.notice.stepDone", "{0} — listo."),
            ("hud.notice.audioOn", "Audio activado"),
            ("hud.notice.audioOff", "Audio silenciado"),
            ("hud.notice.systemView", "Vista del sistema"),
            ("hud.notice.flightView", "Vista de vuelo"),
        };

        Localization.SetLanguage(Language.Spanish);

        foreach ((string clave, string texto) in claves)
        {
            Assert.True(Localization.Has(clave), $"falta {clave} en alguna de las dos tablas");
            Assert.Equal(texto, Localization.Get(clave));
        }

        Localization.SetLanguage(Language.English);

        foreach ((string clave, string textoEspanol) in claves)
        {
            string enIngles = Localization.Get(clave);

            Assert.NotEqual(clave, enIngles);

            if (IgualesEnLasLineasDeVuelo.Contains(clave))
            {
                Assert.Equal(textoEspanol, enIngles);
            }
            else
            {
                Assert.NotEqual(textoEspanol, enIngles);
            }
        }

        Localization.SetLanguage(Language.Spanish);
    }

    /// <summary>
    /// Las siete lineas de vuelo tienen un solo autor: <c>Hud.Format.cs</c> pide
    /// su clave a la tabla y <c>Main.cs</c> no guarda ninguna copia del texto.
    /// Antes las siete estaban escritas a mano en <c>Main.cs</c> y con la interfaz
    /// en ingles el jugador las seguia leyendo en castellano (item 543).
    ///
    /// Se mira el archivo y no la escena porque <c>Main</c> es una escena de
    /// Godot y este proyecto no la referencia, igual que la prueba del menu de
    /// pausa. El texto que queda fuera de la tabla es el de los datos: el nombre
    /// y el paso del desafio salen de <c>ChallengeCatalog</c> y el titulo y la
    /// ayuda del tutorial salen de <c>FlightTutorial</c>; esos se declaran, no se
    /// fuerzan.
    /// </summary>
    [Fact]
    public void LasLineasDeVuelo_TienenUnSoloAutorEnLaTabla()
    {
        string main = File.ReadAllText(LocalizarFuente("game", "Scripts", "Main.cs"));
        string formato = File.ReadAllText(LocalizarFuente("game", "Scripts", "Hud.Format.cs"));

        string[] claves =
        {
            "hud.telemetry.crew",
            "hud.telemetry.crew.outside",
            "hud.telemetry.crew.name",
            "hud.telemetry.challenge",
            "hud.telemetry.challenge.done",
            "hud.telemetry.challenge.failed",
            "hud.telemetry.tutorial",
            "hud.pause.status",
            "hud.pause.status.orbit",
            "hud.notice.stepDone",
            "hud.notice.audioOn",
            "hud.notice.audioOff",
            "hud.notice.systemView",
            "hud.notice.flightView",
        };

        foreach (string clave in claves)
        {
            Assert.Contains($"\"{clave}\"", formato, System.StringComparison.Ordinal);
        }

        string[] escritosAMano =
        {
            "Tripulacion {",
            "Desafio {",
            "Tutorial {",
            "Altura {",
            "apoapsis {",
            "— listo.",
            "Audio activado",
            "Audio silenciado",
            "Vista del sistema",
            "Vista de vuelo",
        };

        foreach (string texto in escritosAMano)
        {
            Assert.DoesNotContain(texto, main, System.StringComparison.Ordinal);
        }

        foreach (string puerta in new[]
                 {
                     "Hud.CrewLine(",
                     "Hud.CrewName(",
                     "Hud.ChallengeLine(",
                     "Hud.TutorialLine(",
                     "Hud.StepDoneNotice(",
                     "Hud.AudioMessage(",
                     "Hud.ViewMessage(",
                     "Hud.PauseStatusLine(",
                 })
        {
            Assert.Contains(puerta, main, System.StringComparison.Ordinal);
        }
    }

    /// <summary>
    /// Los datos que el desafio y el tutorial muestran en pantalla (item 555): el
    /// nombre y el resumen de cada desafio, la condicion de cada paso, el titulo y
    /// la ayuda de los cuatro pasos del tutorial de vuelo y los cinco del de
    /// construccion.
    ///
    /// Hasta este item esos textos eran literales de <c>ChallengeCatalog</c>,
    /// <c>FlightTutorial</c> y <c>BuildTutorial</c>, asi que con la interfaz en
    /// ingles el jugador seguia leyendo "Desafio Alcanzar 10 km: Ascender a 5 km
    /// sobre el terreno." (fila V13 de <c>C08-VENTANA-RESULTADO.md</c>). En
    /// espanol se fija el texto que ya se veia con sus acentos: el editor muestra
    /// el titulo y la ayuda del tutorial sin el filtro de acentos del HUD, asi que
    /// cablear la tabla no puede cambiarle ni una letra.
    /// </summary>
    [Fact]
    public void LosDatosDelDesafioYDelTutorial_ConservanElTextoEnEspanolYCambianEnIngles()
    {
        var claves = new (string Clave, string Texto)[]
        {
            ("challenge.challenge_10km.name", "Alcanzar 10 km"),
            ("challenge.challenge_10km.step_5km", "Ascender a 5 km sobre el terreno."),
            ("challenge.challenge_10km.step_10km", "Ascender a 10 km sobre el terreno."),
            ("challenge.challenge_10km.description",
             "Despegar y subir en vertical hasta superar los 10 km de altura."),
            ("challenge.challenge_orbit.name", "Poner una nave en órbita"),
            ("challenge.challenge_orbit.step_40km", "Salir de la atmósfera: ascender a 40 km."),
            ("challenge.challenge_orbit.step_orbit",
             "Cerrar una órbita que no vuelva a entrar en la atmósfera."),
            ("challenge.challenge_orbit.description",
             "Subir por encima del aire y ganar velocidad horizontal hasta quedar en órbita."),
            ("challenge.challenge_return.name", "Volver a la superficie"),
            ("challenge.challenge_return.step_takeoff", "Despegar y ascender a 1 km."),
            ("challenge.challenge_return.step_downrange", "Recorrer 2 km sobre la superficie."),
            ("challenge.challenge_return.step_landing", "Aterrizar en la Tierra."),
            ("challenge.challenge_return.step_soft_touch", "Posarse a 5 m/s o menos."),
            ("challenge.challenge_return.description",
             "Despegar, desplazarse y volver a posarse entero y suave en el mismo cuerpo."),
            ("tutorial.flight.launch.title", "Despegue"),
            ("tutorial.flight.launch.help",
             "Mantén + para aumentar el empuje y pulsa Despegar."),
            ("tutorial.flight.altitude.title", "Ascenso"),
            ("tutorial.flight.altitude.help", "Asciende por encima de los 1000 m de altura."),
            ("tutorial.flight.stage.title", "Separación de etapa"),
            ("tutorial.flight.stage.help", "Separa la primera etapa para pasar a la siguiente."),
            ("tutorial.flight.landed.title", "Regreso"),
            ("tutorial.flight.landed.help", "Vuelve a aterrizar o amerizar sano y salvo."),
            ("tutorial.build.command.title", "Módulo de mando"),
            ("tutorial.build.command.help",
             "Coloca un módulo de mando: sin él la nave no se puede pilotar."),
            ("tutorial.build.tank.title", "Tanque de combustible"),
            ("tutorial.build.tank.help", "Agrega al menos un tanque de combustible unido a la nave."),
            ("tutorial.build.engine.title", "Motor"),
            ("tutorial.build.engine.help", "Agrega al menos un motor unido a la nave."),
            ("tutorial.build.parachute.title", "Paracaídas"),
            ("tutorial.build.parachute.help",
             "Agrega un paracaídas: es lo que hace que la nave vuelva entera."),
            ("tutorial.build.valid.title", "Nave válida"),
            ("tutorial.build.valid.help",
             "Cierra la nave para que la validación no reporte piezas sueltas ni superpuestas."),
        };

        Localization.SetLanguage(Language.Spanish);

        foreach ((string clave, string texto) in claves)
        {
            Assert.True(Localization.Has(clave), $"falta {clave} en alguna de las dos tablas");
            Assert.Equal(texto, Localization.Get(clave));
        }

        Localization.SetLanguage(Language.English);

        foreach ((string clave, string textoEspanol) in claves)
        {
            string enIngles = Localization.Get(clave);

            // Una clave ausente devuelve la clave: eso no es una traduccion. Y
            // una traduccion igual al espanol es el olvido que este item corrige.
            Assert.NotEqual(clave, enIngles);
            Assert.NotEqual(textoEspanol, enIngles);

            Assert.False(
                enIngles.Any(c => "áéíóúÁÉÍÓÚüÜñÑ".Contains(c)),
                $"{clave} lleva acentos en ingles: {enIngles}");
        }

        Localization.SetLanguage(Language.Spanish);
    }

    /// <summary>
    /// Las claves de esos datos no se escriben dos veces: el catalogo y los
    /// tutoriales las derivan de sus identificadores
    /// (<c>challenge.&lt;id&gt;.name</c>, <c>challenge.&lt;id&gt;.&lt;paso&gt;</c>,
    /// <c>tutorial.&lt;tutorial&gt;.&lt;paso&gt;.title</c> y <c>.help</c>) y esta
    /// prueba exige que cada una exista en las dos tablas. Un paso nuevo sin sus
    /// dos filas, o un identificador renombrado, cae aca y no en la pantalla.
    /// </summary>
    [Fact]
    public void CadaDesafioYCadaPasoDelTutorial_TieneSuClaveEnLasDosTablas()
    {
        var claves = new List<string>();

        foreach (Challenge challenge in ChallengeCatalog.Create())
        {
            claves.Add(challenge.NameKey);
            claves.Add(challenge.DescriptionKey);

            foreach (ChallengeStep step in challenge.Steps)
            {
                claves.Add(step.DescriptionKey);
            }
        }

        foreach (Tutorial tutorial in new[] { FlightTutorial.Create(), BuildTutorial.Create() })
        {
            foreach (TutorialStep step in tutorial.Steps)
            {
                claves.Add(step.TitleKey);
                claves.Add(step.HintKey);
            }
        }

        foreach (string clave in claves)
        {
            Assert.True(Localization.Has(clave), $"falta {clave} en alguna de las dos tablas");
        }

        // El esquema declarado: si alguien lo cambia, estas dos lineas lo dicen
        // antes que la pantalla.
        Assert.Contains("challenge.challenge_10km.step_5km", claves);
        Assert.Contains("tutorial.build.valid.help", claves);
    }

    /// <summary>
    /// Claves de las lineas de vuelo que se escriben igual en los dos idiomas. No
    /// son un olvido: "Tutorial" se escribe igual en castellano, y "apoapsis" es
    /// el nombre tecnico de la cima de la orbita en los dos idiomas.
    /// </summary>
    private static readonly HashSet<string> IgualesEnLasLineasDeVuelo = new(StringComparer.Ordinal)
    {
        "hud.telemetry.tutorial",
        "hud.pause.status.orbit",
    };

    /// <summary>
    /// Claves de tecla del mapa, escritas a mano: el nucleo no conoce el enum
    /// <c>Key</c> de Godot, asi que esta es la lista cerrada de lo que la
    /// pantalla puede mostrar.
    /// </summary>
    private static readonly string[] ClavesDeTecla =
    {
        "keys.key.comma",
        "keys.key.space",
        "keys.key.backspace",
        "keys.key.escape",
        "keys.key.enter",
        "keys.key.tab",
        "keys.key.equal",
        "keys.key.minus",
        "keys.key.none",
    };

    /// <summary>Claves del selector de dificultad y del listado de naves de ejemplo.</summary>
    private static readonly string[] ClavesDePantalla =
    {
        "difficulty.title",
        "difficulty.help",
        "difficulty.status",
        "difficulty.easy",
        "difficulty.normal",
        "difficulty.hard",
        "difficulty.realistic",
        "difficulty.marked",
        "difficulty.chosen",
        "difficulty.noChanges",
        "difficulty.dryMass",
        "difficulty.engineMass",
        "difficulty.reentryHeat",
        "difficulty.parachute",
        "difficulty.system",
        "difficulty.seed",
        "difficulty.seedRandom",
        "difficulty.seedChosen",
        "difficulty.seedInvalid",
        "ship.service",
        "ship.heavyLift",
    };

    /// <summary>
    /// Claves que se muestran igual en los dos idiomas. No son un olvido: una es
    /// una sigla y el resto son nombres de tecla o simbolos que no se traducen.
    /// </summary>
    private static readonly Dictionary<string, string> IgualesAMProposito = new()
    {
        ["keys.action.eva"] = "EVA es la sigla de la actividad extravehicular en los dos idiomas",
        ["keys.key.escape"] = "Esc es la abreviatura de la misma tecla en los dos",
        ["keys.key.enter"] = "Enter es el nombre de la tecla en los dos",
        ["keys.key.tab"] = "Tab es el nombre de la tecla en los dos",
        ["keys.key.equal"] = "es el simbolo de la tecla, no una palabra",
        ["keys.key.minus"] = "es el simbolo de la tecla, no una palabra",
        ["keys.key.none"] = "es el signo de tecla sin atar, no una palabra",
    };

    /// <summary>
    /// Arma la lista con las mismas claves que pide el codigo: el nombre de
    /// accion sale del enum, asi que una accion nueva queda exigida sin que
    /// nadie tenga que acordarse de agregarla aca.
    /// </summary>
    private static List<string> ClavesDeLosCuatroBloques()
    {
        var claves = new List<string>();

        foreach (KeyAction accion in Enum.GetValues<KeyAction>())
        {
            claves.Add(ClaveDeAccion(accion));
        }

        claves.AddRange(ClavesDeTecla);
        claves.AddRange(ClavesDePantalla);

        return claves;
    }

    /// <summary>
    /// Misma derivacion que `KeyMap.ActionKey`: `TimeWarpUp` pide
    /// `keys.action.timeWarpUp`. Si la derivacion del juego y esta se separan,
    /// `Has` falla.
    /// </summary>
    private static string ClaveDeAccion(KeyAction accion)
    {
        string nombre = accion.ToString();
        return $"keys.action.{char.ToLowerInvariant(nombre[0])}{nombre[1..]}";
    }
}
