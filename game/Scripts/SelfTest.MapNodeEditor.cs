using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Orbital;
using Ors.Core.Physics;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Main
{
    internal static async void StartMapNodeEditorAudit()
    {
        if (Engine.GetMainLoop() is not SceneTree tree)
            return;
        try
        {
            await C22Wait(tree, 3);
            var main = tree.CurrentScene as Main ?? throw new InvalidOperationException("No se abrió el vuelo normal.");
            await main.ProbeMapNodeEditor(tree);
            tree.Quit();
        }
        catch (Exception ex)
        {
            GD.Print($"MAPANODO ERROR: {ex}");
            tree.Quit(1);
        }
    }

    private async Task ProbeMapNodeEditor(SceneTree tree)
    {
        string? output = System.Environment.GetEnvironmentVariable("ORS_MAP_NODE_OUT");
        C22RequireFlight(!string.IsNullOrEmpty(output) && Directory.Exists(output), "Falta la carpeta de evidencias.");
        string bodyCode = System.Environment.GetEnvironmentVariable("ORS_MAP_NODE_BODY") == "Moon" ? "Moon" : "Earth";
        bool en = System.Environment.GetEnvironmentVariable("ORS_MAP_NODE_EN") == "1";
        bool small = System.Environment.GetEnvironmentVariable("ORS_MAP_NODE_SMALL") == "1";
        var size = small ? new Vector2I(960, 540) : en ? new Vector2I(1920, 1080) : new Vector2I(1280, 720);
        Localization.SetLanguage(en ? Language.English : Language.Spanish);
        tree.Root.ContentScaleSize = size;
        tree.Root.Size = size;
        tree.Root.GrabFocus();
        var open = FindButton("FlightOpenMap");
        var close = FindButton("MapClose");
        var options = FindButton("MapOptions");
        var switchView = FindButton("MapSwitchView");
        var create = FindButton("MapNodeCreate");

        // Caso real de entrada desde cabina apoyada. Nunca se muestra Crear
        // nodo para una nave en suelo aunque el jugador abra el mapa.
        for (int i = 0; i < 180 && _sim.Mode != FlightMode.Landed; i++)
            await C22Wait(tree, 1);
        C22RequireFlight(_sim.Mode == FlightMode.Landed, "La prueba no comenzó en plataforma.");
        await Click(open);
        await Click(options);
        C22RequireFlight(!create.IsVisibleInTree() && _node is null, "Apareció un nodo sin órbita utilizable.");
        await Click(close);

        // Órbitas de laboratorio separadas, no un lanzamiento ni un viaje.
        var body = _system.Require(bodyCode);
        var vessel = _vessel;
        var seed = ConicOrbit.Circular(body.Radius + 110_000, body.Mass, phase: .2);
        var start = seed.StateAt(0);
        var flight = new FlightSimulator(_system, vessel, body, start);
        _fleet!.Clear();
        _fleet.Adopt(flight);
        ActivateFlight(flight);
        Warp.Reset();
        await C22Wait(tree, 7);
        C22RequireFlight(flight.CurrentOrbit is { IsClosed: true } closed && closed.Periapsis > body.Radius
            && ReferenceEquals(_sim, flight) && _node is null && !Piloting,
            "No se preparó la órbita real de la escena.");
        await Click(open);
        await Click(options);
        await Click(switchView);
        C22RequireFlight(_renderer.SystemView && !create.IsVisibleInTree() && _node is null,
            "Inspeccionar la vista Sistema creó o admitió un nodo.");
        await Click(switchView);
        if (!create.IsVisibleInTree()) await Click(options);
        C22RequireFlight(_renderer.MapMode && create.IsVisibleInTree() && _node is null,
            "No se encontró Crear nodo en una órbita utilizable.");
        if (bodyCode == "Earth")
        {
            await Click(FindButton("MapNextTarget"));
            C22RequireFlight(_target?.CodeName == "Moon" && _node is null && !Piloting,
                "Fijar destino creó o inició una maniobra.");
        }
        var target = _target;
        var engines = vessel.Parts.Select(p => p.EngineOn).ToArray();
        double fuel = vessel.FuelMass;
        int warp = Warp.Index;
        await Click(create);
        var card = FindChild("MapManeuverPreview", true, false) as PanelContainer
            ?? throw new InvalidOperationException("Falta la ficha contextual.");
        var node = _node;
        C22RequireFlight(node is not null && node.TotalDeltaV == 0 && node.Time > flight.Time
            && card.IsVisibleInTree() && FindButton("MapNodeTangentialUp").IsVisibleInTree(),
            "Crear nodo no abrió su ficha vacía de edición.");
        double planTime = node!.Time;
        await Capture("nodo-vacio");
        await Click(FindButton("MapNodeTangentialUp"));
        await Click(FindButton("MapNodeRadialDown"));
        var result = FindChild("MapManeuverResult", true, false) as Label
            ?? throw new InvalidOperationException("Falta el resultado de trayectoria.");
        var heading = FindChild("MapNodeHeading", true, false) as Label
            ?? throw new InvalidOperationException("Falta la orientación.");
        C22RequireFlight(_nodePrograde == 50 && _nodeRadial == -25 && _node is { ResultingOrbit: not null }
            && _node.Time == planTime && _node.TotalDeltaV > 0 && result.IsVisibleInTree()
            && heading.Text.Contains("°", StringComparison.Ordinal)
            && heading.Text.Contains(en ? "Plan only" : "Solo planificación", StringComparison.Ordinal),
            "Los ejes, la orientación o el resultado no reflejan el plan.");
        C22RequireFlight(GetViewport().GetVisibleRect().Encloses(card.GetGlobalRect())
            && card.GetGlobalRect().Encloses(heading.GetGlobalRect())
            && !card.GetGlobalRect().Intersects(close.GetGlobalRect()),
            "La ficha de edición se recorta o tapa Cerrar mapa.");
        await Capture("nodo-editado");

        await Click(FindButton("MapNodeTangentialDown"));
        await Click(FindButton("MapNodeRadialUp"));
        C22RequireFlight(_node is { TotalDeltaV: 0 } && _nodePrograde == 0 && _nodeRadial == 0,
            "Los signos no devolvieron el plan a cero.");
        await Click(FindButton("MapNodeEdit"));
        C22RequireFlight(card.IsVisibleInTree() && !FindButton("MapNodeTangentialUp").IsVisibleInTree() && _node is not null,
            "Cerrar edición ejecutó o borró el plan.");
        await Click(FindButton("MapNodeEdit"));
        await Click(FindButton("MapNodeRemove"));
        C22RequireFlight(_node is null && !card.IsVisibleInTree() && ReferenceEquals(_sim, flight)
            && ReferenceEquals(_target, target) && !Piloting && Warp.Index == warp && vessel.FuelMass == fuel
            && engines.SequenceEqual(vessel.Parts.Select(p => p.EngineOn)),
            "Editar o quitar un plan alteró reloj, nave, combustible o destino.");
        GD.Print($"MAPANODO OK body={bodyCode} size={size.X}x{size.Y} noEnSuelo=True noEnSistema=True "
            + "crea=True edita=True quita=True motorIntacto=True destinoIntacto=True simulacionSembrada=True");

        Button FindButton(string name) => FindChild(name, true, false) as Button
            ?? throw new InvalidOperationException($"Falta el mando {name}.");

        async Task Click(Button button)
        {
            Rect2 bounds = button.GetGlobalRect();
            C22RequireFlight(button.IsVisibleInTree() && !button.Disabled && GetViewport().GetVisibleRect().Encloses(bounds),
                $"No se puede pulsar {button.Name}: {bounds}.");
            ClickCanvas(bounds.GetCenter(), alt: false);
            await C22Wait(tree, 6);
        }

        async Task Capture(string name)
        {
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            using var png = GetViewport().GetTexture().GetImage();
            C22RequireFlight(png.GetSize() == size && tree.Root.Size == size
                && png.SavePng(Path.Combine(output!, name + ".png")) == Error.Ok,
                $"Falta una captura nativa de {size.X}×{size.Y}.");
        }
    }
}
