using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Main
{
    private async Task TestNavigableSystem()
    {
        var tree = GetTree();
        string mode = System.Environment.GetEnvironmentVariable("ORS_QA_SYSTEM_RUN") ?? "720es";
        string output = System.Environment.GetEnvironmentVariable("ORS_QA_SYSTEM_OUT")
            ?? throw new InvalidOperationException("Falta directorio de capturas.");
        bool es = mode != "1080en";
        var size = mode switch
        {
            "1080en" => new Vector2I(1920, 1080),
            "960es" => new Vector2I(960, 540),
            _ => new Vector2I(1280, 720)
        };
        Localization.SetLanguage(es ? Language.Spanish : Language.English);
        tree.Root.ContentScaleSize = size;
        tree.Root.Size = size;
        tree.Root.GrabFocus();
        // Main avanza el vuelo en _Process; HUD y entrada de ratón siguen activos.
        SetProcess(false);
        var flight = _sim;
        var body = _sim.CurrentBody;
        var time = _sim.Time;
        var warp = _sim.Warp.Index;
        var throttle = _sim.Throttle;
        Need(body.CodeName == "Earth", "La nave debe partir de Tierra.");
        await Frames();

        await Click(FindButton("FlightOpenMap"));

        bool skyAB = System.Environment.GetEnvironmentVariable("ORS_QA_SYSTEM_SKY_AB") == "1";
        bool depthAB = System.Environment.GetEnvironmentVariable("ORS_QA_SYSTEM_DEPTH_AB") == "1";
        bool styledOrbits = System.Environment.GetEnvironmentVariable("ORS_QA_SYSTEM_ORBIT_STYLE") == "1";
        if (styledOrbits) _renderer.SystemChartOrbitStyleEnabled = false;
        if (skyAB || depthAB) _renderer.SystemChartDepthEnabled = false;
        if (skyAB)
        {
            _renderer.SystemBackdropEnabled = false;
            using var orbitalA = await ReadFrame();
            _renderer.SystemBackdropEnabled = true;
            using var orbitalB = await ReadFrame();
            Need(orbitalA.GetData().SequenceEqual(orbitalB.GetData()) && _renderer.SystemBackdropBuilds == 0,
                "El cielo de Sistema alteró el mapa orbital.");
            _renderer.SystemBackdropEnabled = false;
        }
        byte[]? systemSkyCorner = null;
        var options = FindButton("MapOptions");
        await Click(options);
        await Click(FindButton("MapSwitchView"));
        if (options.ButtonPressed) await Click(options);
        Need(_renderer.SystemView, "No se abrió el sistema.");
        Need(_renderer.SystemReferenceChartActive, "Sistema debe abrir la carta planetaria como primera vista.");
        await Click(FindButton("SystemReference"));
        Need(!_renderer.SystemReferenceChartActive, "No se pudo volver al mapa de vuelo antes de fijar destinos.");
        if (System.Environment.GetEnvironmentVariable("ORS_QA_DESTINATION_SEARCH") == "1")
        {
            var search = FindButton("SystemDestinationSearch");
            await Click(FindButton("SystemInner"));
            await Click(FindButton("ExploreMars"));
            Need(_renderer.SystemInnerPlanets && _systemSelection?.CodeName == "Mars",
                "No se preparó la selección anterior en el encuadre interior.");
            var oldTarget = _target;
            var oldFocus = _renderer.SystemFocus;
            await Click(search);
            var menu = _hud.FindChild("SystemDestinationMenu", true, false) as PopupMenu
                ?? throw new InvalidOperationException("No se encontró el buscador.");
            Need(menu.Visible && menu.SearchBarEnabled && menu.GuiGetFocusOwner() is LineEdit input
                && input.PlaceholderText == (es ? "Buscar destino" : "Find destination"),
                "No se abrió el buscador con foco de escritura.");
            Need(menu.Position.X >= 0 && menu.Position.Y >= 0
                && menu.Position.X + menu.Size.X <= size.X && menu.Position.Y + menu.Size.Y <= size.Y,
                $"El buscador se sale de la ventana: {menu.Position} + {menu.Size} en {size}.");
            Need(Enumerable.Range(0, menu.ItemCount).Any(i => menu.GetItemText(i) == (es ? "Titán" : "Titan"))
                && !Enumerable.Range(0, menu.ItemCount).Any(i => menu.GetItemText(i) == (es ? "Tierra" : "Earth")),
                "Falta Titán o se ofrece el cuerpo de origen.");
            // El teclado se comprueba con _Process activo: consumir eventos GUI
            // no impide que Input conserve las teclas mantenidas globalmente.
            SetProcess(true);
            foreach (Key key in new[] { Key.W, Key.A, Key.Left, Key.Up })
            {
                using var ev = new InputEventKey { Keycode = key, Pressed = true };
                Input.ParseInputEvent(ev);
            }
            Input.FlushBufferedEvents();
            await Frames();
            Need(Input.IsKeyPressed(Key.W) && Input.IsKeyPressed(Key.A) && _sim.Time > time,
                "El banco no mantuvo teclas con el reloj de simulación activo.");
            Need(_throttle == throttle && _turn == 0 && _drive == 0 && _translate == Ors.Core.Numerics.Vec2d.Zero,
                "El buscador dejó que las teclas actuasen sobre el vuelo.");
            await SendPopupKey(Key.Escape);
            Need(_throttle == throttle && _turn == 0 && _drive == 0 && _translate == Ors.Core.Numerics.Vec2d.Zero,
                "Se reactivó un mando mientras su tecla seguía pulsada tras cancelar.");
            foreach (Key key in new[] { Key.W, Key.A, Key.Left, Key.Up })
            {
                using var ev = new InputEventKey { Keycode = key, Pressed = false };
                Input.ParseInputEvent(ev);
            }
            Input.FlushBufferedEvents();
            await Frames();
            SetProcess(false);
            time = _sim.Time;
            Need(!menu.Visible && _target == oldTarget && GetViewport().GuiGetFocusOwner() == search,
                $"Escape: ventana={menu.Visible}, destino={_target?.CodeName}, foco={GetViewport().GuiGetFocusOwner()?.Name}.");
            await Click(search);
            foreach (char character in es ? "Titán" : "Titan")
                await SendPopupKey(Key.None, character);
            Need(menu.GuiGetFocusOwner() is LineEdit { Text: "Titán" or "Titan" }
                && _target == oldTarget, "Filtrar modificó la selección o el destino antes de confirmar.");
            await SendPopupKey(Key.Down);
            await SendPopupKey(Key.Enter);
            Need(!menu.Visible && _target?.CodeName == "Titan" && _renderer.SystemFocus == oldFocus
                && _renderer.SystemInnerPlanets && _systemSelection is null
                && _sim.Time == time && _sim.Warp.Index == warp,
                $"Teclado: destino={_target?.CodeName}, selección={_systemSelection?.CodeName}, visible={menu.Visible}, interior={_renderer.SystemInnerPlanets}, reloj={_sim.Time - time}.");
            await Click(search);
            foreach (char character in es ? "Marte" : "Mars") await SendPopupKey(Key.None, character);
            var results = Descendants(menu).OfType<ScrollContainer>().Single();
            Need(results.GetGlobalRect().Size.Y >= 16, "No hay espacio para seleccionar el resultado.");
            Need(menu.Size.Y <= 180 && menu.Size.X >= 216,
                $"La lista filtrada roba mapa o no tiene ancho de lectura: {menu.Size}.");
            if (DisplayServer.GetName() != "headless") await Capture("buscar-destino-filtrado");
            Vector2 point = (Vector2)menu.Position + results.GetGlobalRect().Position + new Vector2(32, 8);
            foreach (bool pressed in new[] { true, false })
            {
                using var ev = new InputEventMouseButton
                { ButtonIndex = MouseButton.Left, Pressed = pressed, Position = point, GlobalPosition = point };
                Input.ParseInputEvent(ev);
                Input.FlushBufferedEvents();
                await Frames();
            }
            Need(!menu.Visible && _target?.CodeName == "Mars" && _sim.Time == time && _sim.Warp.Index == warp,
                $"El clic del resultado no fijó Marte: visible={menu.Visible}, destino={_target?.CodeName}.");
            if (DisplayServer.GetName() != "headless") await Capture("buscar-destino-marte");
            await Click(FindButton("SystemReference"));
            Need(_renderer.SystemReferenceChartActive && !search.IsVisibleInTree(), "La carta de referencia expone el buscador.");

            static IEnumerable<Node> Descendants(Node node)
            {
                foreach (Node child in node.GetChildren(true))
                {
                    yield return child;
                    foreach (Node nested in Descendants(child)) yield return nested;
                }
            }
            GD.Print($"BUSCADESTINO OK tamaño={size.X}x{size.Y} idioma={Localization.Current} teclado=Titan raton=Mars cancelacion=True");
            tree.Quit();
            return;

            async Task SendPopupKey(Key key, uint unicode = 0)
            {
                foreach (bool pressed in new[] { true, false })
                {
                    using var ev = new InputEventKey { Keycode = key, Unicode = unicode, Pressed = pressed };
                    Input.ParseInputEvent(ev);
                    Input.FlushBufferedEvents();
                    await Frames();
                }
            }
        }

        var planets = new[] { "Mercury", "Venus", "Earth", "Mars", "Jupiter", "Saturn", "Uranus", "Neptune" };
        var markers = CheckLabelLayout("Sun");
        Need(planets.All(p => markers.Any(m => m.Body.CodeName == p)), "Falta un planeta del sistema.");
        var scale = _hud.FindChild("SystemScale", true, false) as Label;
        Need(scale?.Text == (es ? "Distancias y tamaños esquemáticos" : "Schematic distances and sizes"),
            "No se declara la proyección esquemática de distancias.");

        Need(_renderer.LastDrawnSystemFocus == "Sun" && planets.All(_renderer.LastDrawnSystemOrbits.Contains),
            "La vista raíz no dibujó al Sol y las ocho órbitas.");
        var sun = markers.Single(m => m.Body.CodeName == "Sun");
        float nearest = markers.Where(m => m.Body != sun.Body).Min(m => m.Point.DistanceTo(sun.Point));
        Need(nearest >= 28, $"Un cuerpo interior sigue montado encima del Sol: {nearest:F1}px.");
        CheckGeometry(markers, sun);
        await Capture("sistema");
        if (skyAB)
        {
            using var skyA = await ReadFrame();
            _renderer.SystemBackdropEnabled = true;
            using var skyB = await ReadFrame();
            var ship = markers.Single(m => m.Body.CodeName == "Earth").Point;
            Vector2I probe = (Vector2I)ship.Round();
            Need(skyA.GetPixelv(probe).IsEqualApprox(skyB.GetPixelv(probe)),
                "La banda cambió el marcador de navegación en el centro de Tierra.");
            double orbitA = OrbitCueContrast(skyA);
            double orbitB = OrbitCueContrast(skyB);
            Need(orbitB >= .010 && orbitB >= orbitA * .65,
                $"La órbita se pierde en el cielo nuevo: luma anterior={orbitA:F3}, nueva={orbitB:F3}.");
            Need(!skyA.GetData().SequenceEqual(skyB.GetData()), "La capa no hizo diferencia visual.");
            using var texture = _renderer.SystemBackdropTexture?.GetImage();
            Need(texture is not null && texture.GetSize() == new Vector2I(960, 540)
                && texture.GetData().Length == 960 * 540 * 3 && texture.GetData().Max() <= 75,
                "El cielo excede la resolución o el contraste permitido.");
            Color minText = new(.66f, .75f, .84f);
            Color maxSky = new(75 / 255f, 75 / 255f, 75 / 255f);
            double contrast = (Luminance(minText) + .05) / (Luminance(maxSky) + .05);
            Need(contrast >= 4.5 && _renderer.SystemBackdropBuilds == 1
                && _renderer.SystemBackdropBuildMs <= Math.Max(115, _renderer.MapBackdropBuildMs * 1.15),
                $"Banda o coste fuera de límite: contraste={contrast:F2}; nueva={_renderer.SystemBackdropBuildMs:F2}ms; base={_renderer.MapBackdropBuildMs:F2}ms.");
            systemSkyCorner = SkyCorner(skyB);
            await Capture("sistema-cielo-original");
            GD.Print($"SYSTEMSKY AB contrasteMin={contrast:F2} baseMs={_renderer.MapBackdropBuildMs:F2} nuevaMs={_renderer.SystemBackdropBuildMs:F2} orbitaAB={orbitA:F3}/{orbitB:F3} bytes=1555200 orbitalIgual=True");
        }
        Need(_renderer.LastDrawnSystemGuideSelection is null, "Se dibujó una guía seleccionada sin selección.");
        var target = _target;
        var inner = FindButton("SystemInner");
        var whole = FindButton("SystemWhole");
        Need(whole.ButtonPressed && !inner.ButtonPressed, "No se anuncia el encuadre completo inicial.");
        await Click(inner);
        Need(inner.ButtonPressed && !whole.ButtonPressed && _renderer.SystemFocus is null
            && _systemSelection is null && _target == target, "El encuadre interior cambió foco o destino.");
        var innerMarkers = CheckLabelLayout("Sun", 5);
        var innerSun = innerMarkers.Single(m => m.Body.CodeName == "Sun");
        var closeNames = planets.Take(4);
        Need(closeNames.All(p => innerMarkers.Any(m => m.Body.CodeName == p))
            && _renderer.LastDrawnSystemOrbits.SetEquals(closeNames)
            && _hud.FindChild("ExploreSaturn", true, false) is null,
            "El encuadre interior mezcla cuerpos exteriores, órbitas o zonas de clic.");
        CheckGeometry(innerMarkers, innerSun);
        Vector2 innerEarth = innerMarkers.Single(m => m.Body.CodeName == "Earth").Point;
        Vector2 wholeEarth = markers.Single(m => m.Body.CodeName == "Earth").Point;
        Need(innerEarth.DistanceTo(innerSun.Point) > 1.65f * wholeEarth.DistanceTo(sun.Point),
            "El atajo interior no amplió de verdad la órbita de la Tierra.");
        await Capture("planetas-interiores");
        if (systemSkyCorner is not null)
        {
            using var innerFrame = await ReadFrame();
            Need(systemSkyCorner.SequenceEqual(SkyCorner(innerFrame)) && _renderer.SystemBackdropBuilds == 1,
                "El cielo se desplazó o regeneró al pasar al encuadre interior.");
        }
        await Click(whole);
        var outer = _sim.World.Find("Saturn");
        await Click(FindButton("ExploreSaturn"));
        await Click(FindButton("SystemTarget"));
        Need(_target == outer, "No se preparó un destino exterior para probar el encuadre.");
        await Click(inner);
        Need(inner.ButtonPressed && !_renderer.LastDrawnSystemOrbits.Contains("Saturn")
            && _systemSelection is null && _target == outer, "El encuadre borró un destino exterior o dejó su selección activa.");
        await Click(FindButton("ExploreEarth"));
        Need(_systemSelection?.CodeName == "Earth", "No se selecciona la Tierra al acercarla.");
        await Click(whole);
        Need(whole.ButtonPressed && !inner.ButtonPressed && _target == outer && _systemSelection?.CodeName == "Earth"
            && _renderer.LastDrawnSystemOrbits.Contains("Saturn"), "Al volver se perdió selección, destino u órbita.");
        await Click(FindButton("ExploreSaturn"));
        await Click(FindButton("SystemTarget"));
        Need(_target == target, "La prueba de encuadre no restauró el destino inicial.");
        await Click(FindButton("ExploreSaturn"));
        Need(_target == target && _renderer.SystemFocus is null, "Seleccionar cambió foco o destino.");
        await Click(FindButton("SystemCenter"));
        Need(_renderer.SystemFocus?.CodeName == "Saturn" && _target == target, "Centrar cambió el destino.");
        await Click(FindButton("ExploreTitan"));
        Need(_systemSelection?.CodeName == "Titan" && _target == target, "Titán alteró el destino al solo inspeccionar.");
        Need(_renderer.LastDrawnSystemFocus == "Saturn" && _renderer.LastDrawnSystemOrbits.Contains("Titan"),
            "El foco Saturno no dibujó la órbita de Titán.");
        var saturnMarkers = CheckLabelLayout("Saturn");
        var saturn = saturnMarkers.Single(m => m.Body.CodeName == "Saturn");
        CheckGeometry(saturnMarkers, saturn);
        var pan = saturnMarkers.Single(m => m.Body.CodeName == "Pan");
        float moonClearance = saturn.Point.DistanceTo(pan.Point) - saturn.Radius - pan.Radius;
        Need(scale?.Text == (es ? "Distancias y tamaños esquemáticos" : "Schematic distances and sizes")
            && moonClearance >= 11f, $"No separa visualmente los satélites interiores: separación de Pan={moonClearance:F1}px.");
        if (!es)
            foreach (string moon in new[] { "Enceladus", "Tethys", "Rhea", "Iapetus" })
                Need(FindButton("Explore" + moon).Text == moon, "Nombre de luna no traducido: " + moon);
        await Capture("saturno-titan");
        if (systemSkyCorner is not null)
        {
            using var localFrame = await ReadFrame();
            Need(systemSkyCorner.SequenceEqual(SkyCorner(localFrame)) && _renderer.SystemBackdropBuilds == 1,
                "El cielo cambió con el foco Saturno.");
        }
        Need(_renderer.LastDrawnSystemGuideSelection == "Titan", "No se dibujó la guía de Titán al seleccionarlo.");
        if (depthAB) await AuditSystemDepth();
        foreach (var moon in new[] { "Titan", "Enceladus", "Tethys", "Rhea", "Iapetus" })
        {
            await Click(FindButton("Explore" + moon));
            Need(_systemSelection?.CodeName == moon && _target == target, "La etiqueta no seleccionó su satélite: " + moon);
        }
        await Click(FindButton("ExploreTitan"));
        await Click(FindButton("SystemTarget"));
        Need(_target?.CodeName == "Titan" && _plan is null && _renderer.SystemView,
            "No se distingue el destino remoto de una transferencia.");
        await Click(FindButton("SystemTarget"));
        Need(_target is null, "No se quitó el destino.");
        await Click(FindButton("SystemCenter"));
        Need(_renderer.SystemFocus?.CodeName == "Titan" && _target == target && !_renderer.UsesSystemOverviewScale(GetViewport().GetVisibleRect().Size),
            "No se centró Titán con distancias lineales y sin tocar destino.");
        await Capture("titan");
        await Click(FindButton("SystemParent"));
        Need(_renderer.SystemFocus?.CodeName == "Saturn" && _target == target, "Subir desde Titán no regresó a Saturno.");

        await Click(FindButton("SystemHome"));
        Need(_renderer.SystemFocus is null && ReferenceEquals(flight, _sim) && _sim.CurrentBody == body
            && _sim.Time == time && _sim.Warp.Index == warp && _sim.Throttle == throttle && _target is null, "La exploración cambió el vuelo.");
        var reference = FindButton("SystemReference");
        var savedPhysics = (_sim.Time, _sim.RigidBody.Position, _sim.RigidBody.Velocity, _sim.RigidBody.Angle, _sim.Mode, _sim.Warp.Index);
        await Click(reference);
        Need(_renderer.SystemReferenceChartActive && !FindButton("SystemTarget").IsVisibleInTree(),
            "La carta JPL permitió fijar un destino del vuelo.");
        var referenceStart = CheckLabelLayout("Sun");
        Need(planets.All(p => referenceStart.Any(m => m.Body.CodeName == p)), "Falta un planeta en la carta JPL.");
        var referenceSun = referenceStart.Single(m => m.Body.CodeName == "Sun");
        var referenceMars = referenceStart.Single(m => m.Body.CodeName == "Mars");
        var referenceEarth = referenceStart.Single(m => m.Body.CodeName == "Earth");
        Need(referenceMars.Point.Y > referenceSun.Point.Y && referenceEarth.Point.Y < referenceSun.Point.Y,
            "La carta JPL arranca alineada o invertida en la eclíptica.");
        var lightBefore = _renderer.SystemChartLightAngle(referenceEarth.Body);
        Need(new Vector2((float)Math.Cos(lightBefore), (float)Math.Sin(lightBefore))
            .Dot((referenceSun.Point - referenceEarth.Point).Normalized()) > .9999f,
            "La luz de la Tierra no apunta al Sol de la carta.");
        await Capture("carta-jpl-inicial");
        if (System.Environment.GetEnvironmentVariable("ORS_QA_SYSTEM_OBLIQUE") == "1") await AuditOblique();
        if (System.Environment.GetEnvironmentVariable("ORS_QA_SYSTEM_DOCK") == "1")
        {
            var bar = _hud.FindChild("SystemSelection", true, false) as Control;
            var help = _hud.FindChild("SystemInfoPanel", true, false) as Control;
            var copy = _hud.FindChild("SystemInfoBody", true, false) as Label;
            var modeLabel = _hud.FindChild("SystemContext", true, false) as Label;
            var info = FindButton("SystemInfo");
            var viewport = GetViewport().GetVisibleRect();
            Need(bar is not null && help is not null && copy is not null && modeLabel is not null,
                "Faltan elementos de la barra inferior de Sistema.");
            var bounds = bar!.GetGlobalRect();
            var controls = bar.FindChildren("*", "Button", true, false).OfType<Button>().Where(b => b.IsVisibleInTree()).ToArray();
            Need(bounds.Size.Y <= 44 && bounds.Size.X <= 650 && viewport.Encloses(bounds) && viewport.End.Y - bounds.End.Y <= 12
                && controls.Length >= 4 && controls.All(b => bounds.Encloses(b.GetGlobalRect()) && b.Icon is not null)
                && !help!.IsVisibleInTree() && !modeLabel!.IsVisibleInTree()
                && !string.IsNullOrWhiteSpace(info.AccessibilityName),
                "La barra no es compacta, falta un icono o la explicación no empieza plegada.");
            for (int i = 0; i < controls.Length; i++)
                Need(controls.Skip(i + 1).All(b => !controls[i].GetGlobalRect().Intersects(b.GetGlobalRect())),
                    "Se solaparon controles de Sistema.");
            await Click(info);
            Need(info.ButtonPressed && help!.IsVisibleInTree(), "El clic no abrió la información de Sistema.");
            Need(viewport.Encloses(help!.GetGlobalRect()) && !help.GetGlobalRect().Intersects(bounds)
                && bounds == bar.GetGlobalRect(), "La información se sale de pantalla o mueve la barra.");
            Need(modeLabel!.IsVisibleInTree()
                && modeLabel.Text == (es ? "Mapa de referencia · 2026-01-01" : "Reference map · 2026-01-01")
                && copy!.Text.Contains("JPL", StringComparison.Ordinal)
                && copy.Text.Contains(es ? "ocho planetas" : "eight planets", StringComparison.Ordinal)
                && copy.Text.Contains(es ? "modelo del juego" : "game model", StringComparison.Ordinal)
                && scale!.Text.Contains(es ? "esquemáticos" : "schematic", StringComparison.OrdinalIgnoreCase),
                "La información no explica el origen JPL, su alcance y la escala esquemática.");
            await Capture("barra-sistema-info");
            await Click(info);
            Need(!help!.IsVisibleInTree() && !info.ButtonPressed && bounds == bar.GetGlobalRect()
                && _sim.Time == time && _target == target && _renderer.SystemReferenceChartActive,
                "Cerrar información alteró la carta o el vuelo.");
            GD.Print($"SYSTEMDOCK OK size={size.X}x{size.Y} width={bounds.Size.X:F0} height={bounds.Size.Y:F0} buttons={controls.Length} helpMouse=True dateOnDemand=True flightUnchanged=True");
        }
        if (styledOrbits) await AuditOrbitStyle();
        var venus = referenceStart.Single(m => m.Body.CodeName == "Venus").Body;
        double spinEarth = _renderer.SystemChartSpinAngle(referenceEarth.Body);
        double spinVenus = _renderer.SystemChartSpinAngle(venus);
        _sim.RestoreState(savedPhysics.Item1 + 3600, savedPhysics.Item2, savedPhysics.Item3,
            savedPhysics.Item4, savedPhysics.Item5, _sim.Warp.Index);
        Need(Math.IEEERemainder(_renderer.SystemChartSpinAngle(referenceEarth.Body) - spinEarth, Math.Tau) < 0
            && Math.IEEERemainder(_renderer.SystemChartSpinAngle(venus) - spinVenus, Math.Tau) > 0,
            "No se conservan el giro directo y retrógrado del mundo simulado.");

        // Acelera el reloj de una órbita de prueba; las capturas mensuales
        // siguen tomando instantes fijos para ser comparables entre hosts.
        double circularRadius = body.Radius + 200_000;
        _sim.RestoreState(savedPhysics.Item1, new Ors.Core.Numerics.Vec2d(circularRadius, 0),
            new Ors.Core.Numerics.Vec2d(0, Math.Sqrt(body.Mass / circularRadius)),
            savedPhysics.Item4, Ors.Core.Physics.FlightMode.OnRails, _sim.Warp.MaxIndex);
        double speed = _sim.Warp.Speed;
        Need(speed > 1, "El banco no activó la aceleración.");
        _sim.Advance(172_800 / speed);
        _renderer.QueueRedraw();
        await Frames();
        var warped = CheckLabelLayout("Sun");
        Need(Math.Abs(_sim.Time - savedPhysics.Item1 - 172_800) < 1
            && warped.Single(m => m.Body.CodeName == "Mercury").Point.DistanceTo(
                referenceStart.Single(m => m.Body.CodeName == "Mercury").Point) > 1,
            "El reloj acelerado no movió Mercurio en el mapa.");
        _sim.RestoreState(savedPhysics.Item1 + 30 * Ors.Core.World.SolarChartEphemeris.SecondsPerDay,
            savedPhysics.Item2, savedPhysics.Item3, savedPhysics.Item4, savedPhysics.Item5, _sim.Warp.MaxIndex);
        _renderer.QueueRedraw();
        await Frames();
        var referenceEnd = CheckLabelLayout("Sun");
        var laterEarth = referenceEnd.Single(m => m.Body.CodeName == "Earth");
        Need(laterEarth.Point.DistanceTo(referenceEarth.Point) > 10
            && Math.Abs(_renderer.SystemChartLightAngle(laterEarth.Body) - lightBefore) > .25,
            "El reloj de la carta no desplazó planeta e iluminación.");
        Need(_renderer.SystemChartDateLabel == "2026-01-31", "La fecha de la carta no sigue el reloj simulado.");
        await Capture("carta-jpl-mes");
        GD.Print("SYSTEMJPL OK planetas=8 fechas=2026-01-01/2026-01-31 luz=solar vueloSeparado=True");
        await Click(reference);
        _sim.RestoreState(savedPhysics.Item1, savedPhysics.Item2, savedPhysics.Item3,
            savedPhysics.Item4, savedPhysics.Item5, savedPhysics.Item6);
        Need(!_renderer.SystemReferenceChartActive && _sim.Time == time && _target == target,
            "La carta no regresó al vuelo anterior.");
        if (System.Environment.GetEnvironmentVariable("ORS_QA_SYSTEM_LIVE") == "1")
            await AuditSystemFlightOverlay(Click, FindButton, Frames, Capture, mode);
        GD.Print($"SYSTEMNAV OK size={size.X}x{size.Y} mode={mode} planets=8 sameFlight=True esquematica=True cuerpoInteriorPx={nearest:F1} panAirePx={moonClearance:F1} interior=4 encuadresSinDestino=True");
        tree.Quit(0);

        WorldRenderer.SystemMarker[] CheckLabelLayout(string focusName, int? expectedCount = null)
        {
            var viewport = GetViewport().GetVisibleRect();
            var items = _renderer.GetSystemMarkers(viewport.Size).ToArray();
            var focus = _sim.World.Find(focusName);
            Need(focus is not null && items.Length == (expectedCount ?? (1 + _sim.World.Bodies.Count(body => body.Parent == focus))),
                "Hay cuerpos sin rótulo pulsable en " + focusName);
            var card = _hud.FindChild("SystemSelection", true, false) as Control;
            Need(card is not null, "Falta la ficha del cuerpo enfocado.");
            Rect2 cardRect = card!.GetGlobalRect();
            var labels = items.Select(m => FindButton("Explore" + m.Body.CodeName)).ToArray();
            for (int i = 0; i < labels.Length; i++)
            {
                Rect2 rect = labels[i].GetGlobalRect();
                Need(labels[i].IsVisibleInTree() && viewport.Encloses(rect), $"Invisible o fuera: {labels[i].Name} {rect}");
                Need(!cardRect.Intersects(rect), $"La ficha {cardRect} tapa {labels[i].Name} {rect}.");
                foreach (var other in labels.Skip(i + 1))
                    Need(!other.GetGlobalRect().Intersects(rect), $"Solape: {labels[i].Name} {rect} / {other.Name} {other.GetGlobalRect()}.");
            }
            return items;
        }

        void CheckGeometry(WorldRenderer.SystemMarker[] items, WorldRenderer.SystemMarker focus)
        {
            foreach (var marker in items.Where(m => m.Body != focus.Body))
            {
                var physical = marker.Body.SolarSystemPosition(time) - focus.Body.SolarSystemPosition(time);
                var expected = new Vector2((float)physical.X, -(float)physical.Y).Normalized();
                Need(expected.Dot((marker.Point - focus.Point).Normalized()) > .9999f,
                    "La proyección no conserva la dirección real de " + marker.Body.CodeName);
                Need(_renderer.LastSystemOrbitStart.TryGetValue(marker.Body.CodeName, out var drawn)
                    && drawn.DistanceTo(marker.Point) < .1f, "El marcador no cae en su órbita: " + marker.Body.CodeName);
            }
        }

        Button FindButton(string name) => _hud.FindChild(name, true, false) as Button
            ?? throw new InvalidOperationException("Mando no encontrado: " + name);

        async Task Frames()
        {
            for (int i = 0; i < 5; i++)
                await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        }

        async Task Click(Button button)
        {
            Need(button.IsVisibleInTree() && !button.Disabled, "Mando no disponible: " + button.Name);
            Vector2 point = GetViewport().GetFinalTransform() * button.GetGlobalRect().GetCenter();
            foreach (bool pressed in new[] { true, false })
            {
                Input.ParseInputEvent(new InputEventMouseButton
                { ButtonIndex = MouseButton.Left, Pressed = pressed, Position = point, GlobalPosition = point });
                Input.FlushBufferedEvents();
                await Frames();
            }
        }

        async Task<Image> ReadFrame()
        {
            _renderer.QueueRedraw();
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            return GetViewport().GetTexture().GetImage();
        }

        async Task AuditOblique()
        {
            _renderer.SystemChartInclinationEnabled = false;
            using (await ReadFrame()) { }
            var flat = CheckLabelLayout("Sun").ToDictionary(m => m.Body.CodeName);
            var flatOrbits = _renderer.LastSystemOrbitStart.ToDictionary(p => p.Key, p => p.Value);
            await Capture("carta-jpl-oblicua-antes");
            _renderer.SystemChartInclinationEnabled = true;
            using (await ReadFrame()) { }
            var slanted = CheckLabelLayout("Sun").ToDictionary(m => m.Body.CodeName);
            var slantedOrbits = _renderer.LastSystemOrbitStart;
            Vector2 center = flat["Sun"].Point;
            Vector2 Lens(Vector2 point) => center + (point - center) * new Vector2(1f, WorldRenderer.SystemChartInclinationY);
            Need(center == slanted["Sun"].Point && flat.Keys.All(code => slanted[code].Radius == flat[code].Radius
                && Lens(flat[code].Point).DistanceTo(slanted[code].Point) < .003f)
                && flatOrbits.Keys.All(code => Lens(flatOrbits[code]).DistanceTo(slantedOrbits[code]) < .003f),
                "La oblicua no aplica la misma proyección a órbitas, centros y discos.");
            await Capture("carta-jpl-oblicua-despues");

            Vector2 earthPoint = slanted["Earth"].Point;
            await InjectChartButton(MouseButton.Left, true, earthPoint);
            await InjectChartButton(MouseButton.Left, false, earthPoint);
            Need(_systemSelection?.CodeName == "Earth", "El clic directo no seleccionó el disco proyectado.");
            await InjectChartButton(MouseButton.WheelUp, true, earthPoint);
            Vector2 zoomedEarth = _renderer.GetSystemMarkers(size).Single(m => m.Body.CodeName == "Earth").Point;
            Need(_renderer.SystemChartCameraZoom > 1f && zoomedEarth.DistanceTo(earthPoint) < .01f,
                "La rueda no ancla el acercamiento al puntero.");
            Vector2 sky = new(size.X * .12f, size.Y * .42f);
            Vector2 shift = new(31f, -18f);
            await InjectChartButton(MouseButton.Middle, true, sky);
            Vector2 device = GetViewport().GetFinalTransform() * (sky + shift);
            Vector2 relative = device - GetViewport().GetFinalTransform() * sky;
            Input.ParseInputEvent(new InputEventMouseMotion
            {
                ButtonMask = MouseButtonMask.Middle, Position = device, GlobalPosition = device, Relative = relative
            });
            Input.FlushBufferedEvents();
            await Frames();
            await InjectChartButton(MouseButton.Middle, false, sky + shift);
            Vector2 pannedEarth = _renderer.GetSystemMarkers(size).Single(m => m.Body.CodeName == "Earth").Point;
            Need(pannedEarth.DistanceTo(zoomedEarth + shift) < .01f,
                "El arrastre no movió discos y trazas con la misma cámara.");
            await Click(FindButton("SystemCenter"));
            Need(_renderer.SystemFocus?.CodeName == "Earth" && _renderer.SystemChartCameraZoom == 1
                && _renderer.SystemChartCameraPan == Vector2.Zero, "El nuevo encuadre heredó la cámara manual.");
            await Click(FindButton("SystemHome"));
            await Click(FindButton("ExploreSaturn"));
            await Click(FindButton("SystemCenter"));
            await Click(FindButton("ExploreTitan"));
            Need(_renderer.SystemFocus?.CodeName == "Saturn" && _systemSelection?.CodeName == "Titan"
                && _renderer.LastDrawnSystemOrbits.Contains("Titan"), "La oblicua no conserva el acceso a Saturno y Titán.");
            CheckLabelLayout("Saturn");
            using var obliqueSaturn = await ReadFrame();
            double selectedCue = OrbitCueContrast(obliqueSaturn, "Titan");
            double quietCue = OrbitCueContrast(obliqueSaturn, "Iapetus");
            Need(selectedCue >= .035 && quietCue >= .009 && selectedCue >= quietCue * 1.65,
                $"La perspectiva perdió trazas finas (Titán={selectedCue:F3}, Jápeto={quietCue:F3}).");
            await Capture("carta-jpl-oblicua-saturno");
            await Click(FindButton("SystemHome"));

            await Click(FindButton("SystemReference"));
            // Volver desde Saturno también reencuadra el cielo del sistema.
            // La comparación de píxeles exige el mismo encuadre estabilizado
            // y un A/A exacto antes de evaluar el efecto aislado de la oblicua.
            for (int i = 0; i < 8; i++) await Frames();
            Need(!_renderer.SystemReferenceChartActive && _renderer.SystemBackdropCamera == Vector3.Zero,
                "No terminó el reencuadre del cielo antes de la comparación del mapa de vuelo.");
            using var flightA = await ReadFrame();
            using var flightAA = await ReadFrame();
            NeedFlightPixels(flightA, flightAA, "AA");
            _renderer.SystemChartInclinationEnabled = false;
            using var flightB = await ReadFrame();
            NeedFlightPixels(flightAA, flightB, "AB");
            _renderer.SystemChartInclinationEnabled = true;
            using var flightA2 = await ReadFrame();
            NeedFlightPixels(flightA, flightA2, "BA");
            GD.Print("SYSTEMOBLIQUE FLIGHT A/A=idéntico A/B=idéntico B/A=idéntico cielo=estático");
            await InjectChartButton(MouseButton.WheelUp, true, sky);
            Need(_renderer.SystemChartCameraZoom == 1 && _renderer.SystemChartCameraPan == Vector2.Zero,
                "La cámara de referencia respondió en el mapa de vuelo.");
            await Click(FindButton("SystemReference"));
            Need(_renderer.SystemReferenceChartActive && _renderer.SystemFocus is null
                && savedPhysics == (_sim.Time, _sim.RigidBody.Position, _sim.RigidBody.Velocity, _sim.RigidBody.Angle, _sim.Mode, _sim.Warp.Index)
                && _target == target, "La cámara alteró el reloj, destino o estado de vuelo.");
            GD.Print(FormattableString.Invariant(
                $"SYSTEMOBLIQUE OK orbitasY=.82 titan={selectedCue:F3} japeto={quietCue:F3} clicReal=True zoomAnclado=True pan=True encuadreLimpio=True vueloIdentico=True"));
        }

        async Task AuditOrbitStyle()
        {
            Need(WorldRenderer.SystemChartSelectedStroke >= WorldRenderer.SystemChartSecondaryStroke * 1.6f,
                "La selección dependería sólo del color.");
            await CaptureOrbitStylePair("general");

            await Click(FindButton("SystemInner"));
            var earthPoint = _renderer.GetSystemMarkers(size).Single(m => m.Body.CodeName == "Earth").Point;
            await InjectChartButton(MouseButton.WheelUp, true, earthPoint);
            await Click(FindButton("ExploreEarth"));
            Need(_renderer.SystemChartCameraZoom > 1f
                && _renderer.LastDrawnSystemOrbits.SetEquals(planets.Take(4)),
                "El acercamiento dejó de mostrar las cuatro órbitas interiores.");
            await CaptureOrbitStylePair("interior-zoom");

            await Click(FindButton("SystemWhole"));
            await Click(FindButton("ExploreSaturn"));
            await Click(FindButton("SystemCenter"));
            await Click(FindButton("ExploreTitan"));
            Need(_renderer.SystemFocus?.CodeName == "Saturn" && _systemSelection?.CodeName == "Titan",
                "No se alcanzó el caso Saturno–Titán.");
            for (int i = 0; i < 6; i++) await Frames();
            await CaptureOrbitStylePair("saturno-titan");
            using var styled = await ReadFrame();
            double selected = OrbitCueContrast(styled, "Titan");
            double near = OrbitCueContrast(styled, "Iapetus", half: 1);
            double far = OrbitCueContrast(styled, "Iapetus", half: -1);
            Need(near >= .013 && far >= .005 && near >= far * 1.12 && selected >= near * 1.6,
                $"Falta profundidad o jerarquía en luminosidad (Titán={selected:F3}; Jápeto cerca={near:F3}, lejos={far:F3}).");

            _renderer.SystemChartOrbitStyleEnabled = false;
            using (await ReadFrame()) { }
            double a1 = await MedianDrawFrame();
            _renderer.SystemChartOrbitStyleEnabled = true;
            using (await ReadFrame()) { }
            double b1 = await MedianDrawFrame(), b2 = await MedianDrawFrame();
            _renderer.SystemChartOrbitStyleEnabled = false;
            using (await ReadFrame()) { }
            double a2 = await MedianDrawFrame();
            double basis = (a1 + a2) * .5, variant = (b1 + b2) * .5;
            Need(variant <= Math.Max(basis * 1.45, basis + 8),
                $"Cadencia de trazas A/B fuera de límite: {basis:F2}→{variant:F2}ms.");

            await Click(FindButton("SystemHome"));
            await Click(FindButton("SystemReference"));
            for (int i = 0; i < 8; i++) await Frames();
            using var flightA = await ReadFrame();
            _renderer.SystemChartOrbitStyleEnabled = true;
            using var flightB = await ReadFrame();
            NeedFlightPixels(flightA, flightB, "trazas-AB");
            await Click(FindButton("SystemReference"));
            Need(_renderer.SystemReferenceChartActive && _renderer.SystemFocus is null
                && _sim.Time == time && _sim.Warp.Index == warp && _target == target,
                "El ensayo de trazas cambió reloj, destino o encuadre.");
            GD.Print(FormattableString.Invariant(
                $"SYSTEMORBITS STYLE titulo=Titán traza={selected:F3} cercana={near:F3} lejana={far:F3} cadenciaMs={basis:F2}/{variant:F2} geometriaIgual=True vueloIdentico=True grosorDiferente=True"));
        }

        async Task CaptureOrbitStylePair(string name)
        {
            _renderer.SystemChartOrbitStyleEnabled = false;
            using var before = await ReadFrame();
            var markers = _renderer.GetSystemMarkers(size).ToArray();
            var starts = _renderer.LastSystemOrbitStart.ToArray();
            await Capture($"trazas-{name}-antes");
            _renderer.SystemChartOrbitStyleEnabled = true;
            using var after = await ReadFrame();
            var viewport = GetViewport().GetVisibleRect();
            Need(starts.SequenceEqual(_renderer.LastSystemOrbitStart) && markers.SequenceEqual(_renderer.GetSystemMarkers(size))
                && markers.All(marker => viewport.Encloses(marker.Label)),
                "El estilo movió órbitas, cuerpos o rótulos: " + name);
            Need(!before.GetData().SequenceEqual(after.GetData()), "El estilo no hizo diferencia visual: " + name);
            await Capture($"trazas-{name}-despues");
        }

        void NeedFlightPixels(Image a, Image b, string comparison)
        {
            if (a.GetData().SequenceEqual(b.GetData())) return;
            a.SavePng(Path.Combine(output, $"{mode}-vuelo-{comparison}-izquierda.png"));
            b.SavePng(Path.Combine(output, $"{mode}-vuelo-{comparison}-derecha.png"));
            throw new InvalidOperationException($"Cambió el mapa de vuelo en {comparison}; se guardaron ambos fotogramas.");
        }

        async Task InjectChartButton(MouseButton button, bool pressed, Vector2 canvas)
        {
            Vector2 point = GetViewport().GetFinalTransform() * canvas;
            Input.ParseInputEvent(new InputEventMouseButton
            {
                ButtonIndex = button, Pressed = pressed, Position = point, GlobalPosition = point
            });
            Input.FlushBufferedEvents();
            await Frames();
        }

        async Task AuditSystemDepth()
        {
            var markersA = _renderer.GetSystemMarkers(size).ToArray();
            var orbitA = _renderer.LastSystemOrbitStart.ToArray();
            double light = _renderer.SystemChartLightAngle(markersA.Single(m => m.Body.CodeName == "Titan").Body);
            await Capture("saturno-profundidad-antes");
            using var before = await ReadFrame();
            double onA = OrbitCueContrast(before, "Titan");
            double offA = OrbitCueContrast(before, "Iapetus");
            double timeA = await MedianDrawFrame();
            _renderer.SystemChartDepthEnabled = true;
            using (await ReadFrame()) { }
            await Frames();
            var moving = _renderer.SystemBackdropCamera;
            Need(moving.Z is > 0 and < 8, "No arrancó una transición acotada.");
            _renderer.MapPlanetMotionPaused = true;
            await Frames();
            Need(_renderer.SystemBackdropCamera == moving, "El cielo se desplazó en pausa.");
            _renderer.MapPlanetMotionPaused = false;
            for (int i = 0; i < 6; i++) await Frames();
            var settled = _renderer.SystemBackdropCamera;
            Need(settled.Z == 8f && new Vector2(settled.X, settled.Y).Length() <= 5.01f
                && settled.Z > Math.Max(Math.Abs(settled.X), Math.Abs(settled.Y)),
                "El paralaje excede el margen que asegura cubrir la ventana.");
            using var after = await ReadFrame();
            double onB = OrbitCueContrast(after, "Titan");
            double offB = OrbitCueContrast(after, "Iapetus");
            Need(onB >= .035 && onB >= onA * .92 && onB >= offB * 1.65
                && offB >= .009 && offB <= offA * .98,
                $"Contraste insuficiente (Titán {onA:F3}→{onB:F3}; Jápeto {offA:F3}→{offB:F3}).");
            Need(markersA.SequenceEqual(_renderer.GetSystemMarkers(size)) && orbitA.SequenceEqual(_renderer.LastSystemOrbitStart)
                && light == _renderer.SystemChartLightAngle(markersA.Single(m => m.Body.CodeName == "Titan").Body),
                "El tratamiento alteró marcadores, órbitas o luz.");
            Need(!SkyCorner(before).SequenceEqual(SkyCorner(after)), "El plano de fondo no cambió.");
            await Capture("saturno-profundidad-despues");
            double timeB = await MedianDrawFrame();
            double timeB2 = await MedianDrawFrame();
            await Frames();
            Need(settled == _renderer.SystemBackdropCamera && _renderer.SystemBackdropBuilds == 1,
                "El cielo no se estabilizó o regeneró la textura.");

            _renderer.SystemBackdropMotionReduced = true;
            using var still = await ReadFrame();
            Need(_renderer.SystemBackdropCamera == Vector3.Zero
                && SkyCorner(still).SequenceEqual(SkyCorner(before)),
                "Movimiento reducido no recuperó el cielo estático.");
            _renderer.SystemChartDepthEnabled = false;
            using (await ReadFrame()) { }
            double timeA2 = await MedianDrawFrame();
            double baseline = (timeA + timeA2) * .5, variant = (timeB + timeB2) * .5;
            Need(variant <= Math.Max(baseline * 1.40, baseline + 7),
                $"Cadencia A/B fuera de límite: {baseline:F2}→{variant:F2}ms.");
            _renderer.SystemBackdropMotionReduced = false;
            // Tras medir A2 se reanuda con la variante de producción. Así
            // la navegación posterior y la ayuda no se comprueban sobre A.
            _renderer.SystemChartDepthEnabled = true;
            GD.Print(FormattableString.Invariant(
                $"SYSTEMDEPTH AB titan={onA:F3}/{onB:F3} japeto={offA:F3}/{offB:F3} tiempoMedioMs={baseline:F2}/{variant:F2} movimientoPx={new Vector2(settled.X, settled.Y).Length():F2} textura=1 geometriaIgual=True pausa=True reducido=True"));
        }

        async Task<double> MedianDrawFrame()
        {
            double[] samples = new double[12];
            for (int i = 0; i < samples.Length; i++)
            {
                long start = System.Diagnostics.Stopwatch.GetTimestamp();
                _renderer.QueueRedraw();
                await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                samples[i] = System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            }
            Array.Sort(samples);
            return (samples[5] + samples[6]) * .5;
        }

        double OrbitCueContrast(Image frame, string code = "Jupiter", int half = 0)
        {
            var samples = new List<double>();
            float centerY = (size.Y - 32) * .5f;
            for (int step = 4; step < 128; step += 8)
            {
                Vector2 trace = _renderer.ChartOrbitSampleForTest(code, step, size);
                if (trace.X < 6 || trace.Y < 6 || trace.X > size.X - 7 || trace.Y > size.Y - 7
                    || half != 0 && (trace.Y - centerY) * half <= 12f) continue;
                Vector2 normal = (trace - new Vector2(size.X * .5f, (size.Y - 32) * .5f)).Normalized();
                var point = (Vector2I)trace.Round();
                double peak = 0;
                for (int j = -1; j <= 1; j++)
                for (int i = -1; i <= 1; i++) peak = Math.Max(peak, Luminance(frame.GetPixelv(point + new Vector2I(i, j))));
                double inside = Luminance(frame.GetPixelv((Vector2I)(trace - normal * 4).Round()));
                double outside = Luminance(frame.GetPixelv((Vector2I)(trace + normal * 4).Round()));
                samples.Add(peak - (inside + outside) * .5);
            }
            samples.Sort();
            Need(samples.Count >= (half == 0 ? 8 : 5), "No hay muestras de contraste suficientes: " + code);
            return samples[samples.Count / 2];
        }

        static byte[] SkyCorner(Image frame)
        {
            // Fuera de órbitas, selectores y telemetría en los tres tamaños.
            using var patch = frame.GetRegion(new Rect2I(54, 138, 30, 30));
            return patch.GetData();
        }

        static double Luminance(Color color)
        {
            static double Linear(double channel) => channel <= .04045 ? channel / 12.92 : Math.Pow((channel + .055) / 1.055, 2.4);
            return .2126 * Linear(color.R) + .7152 * Linear(color.G) + .0722 * Linear(color.B);
        }

        async Task Capture(string name)
        {
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            using var image = GetViewport().GetTexture().GetImage();
            Need(image is not null && image.GetSize() == size, "La captura no tiene el tamaño real.");
            if (name == "sistema")
            {
                // Dos esquinas vacías descartan el cielo y suelo de la plataforma,
                // y el centro debe tener un disco cálido, no la nave de arranque.
                var sky = image!.GetPixel(24, size.Y / 3);
                var ground = image.GetPixel(24, size.Y * 4 / 5);
                var center = new Vector2I(size.X / 2, (size.Y - 32) / 2);
                int warm = 0;
                for (int dy = -9; dy <= 9; dy++)
                for (int dx = -9; dx <= 9; dx++)
                {
                    var sun = image.GetPixel(center.X + dx, center.Y + dy);
                    if (sun.R > .45f && sun.R - sun.B > .20f) warm++;
                }
                Need(sky.R < .08f && sky.G < .08f && sky.B < .12f
                    && ground.R < .08f && ground.G < .08f && ground.B < .12f && warm >= 32,
                    $"La captura no muestra fondo espacial y disco solar: {sky}/{ground}, píxeles cálidos={warm}");
            }
            Need(image!.SavePng(Path.Combine(output, $"{mode}-{name}.png")) == Error.Ok,
                "No se guardó el PNG nativo.");
        }

        static void Need(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
