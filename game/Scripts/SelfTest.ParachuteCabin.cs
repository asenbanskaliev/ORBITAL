using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.Settings;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Main
{
    internal static async void StartParachuteCabinAudit()
    {
        if (Engine.GetMainLoop() is not SceneTree tree)
            return;
        try
        {
            await C22Wait(tree, 3);
            var main = tree.CurrentScene as Main ?? throw new InvalidOperationException("No se abrió el vuelo normal.");
            await main.ProbeParachuteCabin(tree);
            tree.Quit();
        }
        catch (Exception ex)
        {
            GD.Print($"PARACAIDASCABINA ERROR: {ex}");
            tree.Quit(1);
        }
    }

    private async Task ProbeParachuteCabin(SceneTree tree)
    {
        string? output = System.Environment.GetEnvironmentVariable("ORS_PARACHUTE_CABIN_OUT");
        C22RequireFlight(!string.IsNullOrEmpty(output) && Directory.Exists(output), "Falta la carpeta de evidencias.");
        bool en = System.Environment.GetEnvironmentVariable("ORS_PARACHUTE_CABIN_EN") == "1";
        var size = en ? new Vector2I(1920, 1080) : new Vector2I(1280, 720);
        Localization.SetLanguage(en ? Language.English : Language.Spanish);
        tree.Root.ContentScaleSize = size;
        tree.Root.Size = size;
        tree.Root.GrabFocus();
        var button = FindButton("FlightParachutes");
        var map = FindButton("FlightOpenMap");
        var close = FindButton("MapClose");
        var status = FindChild("FlightParachuteStatus", true, false) as Label
            ?? throw new InvalidOperationException("Falta el estado de paracaídas.");
        var pane = FindChild("FlightReadings", true, false) as Control
            ?? throw new InvalidOperationException("Falta el panel de cabina.");

        // Cada caso es un estado inicial de laboratorio independiente. Las
        // entradas sí son las de un jugador; no acredita una reentrada real.
        FlightSimulator moon = await Prepare("Moon", 70, 2);
        NeedBlocked(moon, en ? "has no atmosphere" : "no tiene atmósfera");
        await Capture("luna-vacio");
        await Press(button, allowDisabled: true);
        C22RequireFlight(moon.Vessel.DeployedParachuteArea == 0 && !Piloting, "Hubo despliegue en vacío.");

        FlightSimulator fast = await Prepare("Earth", 600, 2);
        NeedBlocked(fast, en ? "exceeds the maximum" : "supera el máximo");
        await Capture("tierra-muy-rapido");
        await Press(button, allowDisabled: true);
        await KeyInput(KeyMap.KeyFor(KeyAction.Parachute));
        C22RequireFlight(fast.Vessel.DeployedParachuteArea == 0 && !Piloting
            && _hud.MeasureMessage().Text.Contains(en ? "maximum" : "máximo", StringComparison.Ordinal),
            "Ratón o F ignoraron la velocidad límite.");

        FlightSimulator earth = await Prepare("Earth", 65, 2);
        var chutes = earth.Vessel.Parts.Where(p => p.Definition.HasParachute).ToArray();
        C22RequireFlight(chutes.Length == 2 && chutes.All(p => !p.ParachuteDeployed)
            && !Piloting && button.IsVisibleInTree() && !button.Disabled
            && button.Text == (en ? "Deploy parachutes" : "Desplegar paracaídas"),
            "Falta el mando disponible o la cabina abrió por su cuenta.");
        C22RequireFlight(pane.GetGlobalRect().Encloses(button.GetGlobalRect())
            && !button.GetGlobalRect().Intersects(map.GetGlobalRect()), "El nuevo mando tapa Mapa.");
        await Capture("tierra-listo");

        await Press(map);
        C22RequireFlight(_renderer.MapMode && !button.IsVisibleInTree() && chutes.All(p => !p.ParachuteDeployed),
            "Abrir mapa mostró o desplegó paracaídas de cabina.");
        await Press(close);
        C22RequireFlight(!_renderer.MapMode && button.IsVisibleInTree() && chutes.All(p => !p.ParachuteDeployed)
            && ReferenceEquals(earth, _sim), "Cerrar mapa abrió paracaídas o cambió la nave.");

        // Pausa es una verificación de interfaz separada. No es una acción del vuelo.
        PauseGame();
        await C22Wait(tree, 3);
        C22RequireFlight(!button.IsVisibleInTree() && !status.IsVisibleInTree(), "El mando sigue visible en pausa.");
        await KeyInput(KeyMap.KeyFor(KeyAction.Parachute));
        C22RequireFlight(chutes.All(p => !p.ParachuteDeployed) && _paused, "F abrió los paracaídas en pausa.");
        ResumeGame();
        await C22Wait(tree, 6);
        await Press(button);
        C22RequireFlight(ReferenceEquals(earth, _sim) && earth.Vessel.DeployedParachuteArea > 0
            && chutes.All(p => p.ParachuteDeployed) && _guidance is null && !Piloting
            && !button.IsVisibleInTree() && status.Text == (en ? "Parachutes deployed" : "Paracaídas desplegados"),
            "El clic no desplegó todos los paracaídas válidos de la misma nave.");
        await Capture("tierra-desplegados");

        FlightSimulator keyboard = await Prepare("Earth", 65, 2);
        await KeyInput(KeyMap.KeyFor(KeyAction.Parachute));
        C22RequireFlight(keyboard.Vessel.Parts.Where(p => p.Definition.HasParachute).All(p => p.ParachuteDeployed)
            && !Piloting, "F dejó de desplegar los paracaídas.");

        FlightSimulator piece = await Prepare("Earth", 65, 1);
        Vector2 center = GetViewport().GetVisibleRect().Size * .5f;
        C22RequireFlight(_renderer.TryToWorld(center, out Vec2d hit) && (hit - piece.RigidBody.Position).Magnitude < 3,
            "No se pudo verificar el marco del clic por pieza.");
        ClickCanvas(center, alt: false);
        C22RequireFlight(piece.Vessel.DeployedParachuteArea == 0, "Clic normal sobre la pieza abrió el paracaídas.");
        ClickCanvas(center, alt: true);
        C22RequireFlight(piece.Vessel.DeployedParachuteArea > 0 && !Piloting && _guidance is null,
            "Alt+clic dejó de desplegar por pieza.");
        GD.Print($"PARACAIDASCABINA OK size={size.X}x{size.Y} vacioBloqueado=True velocidadBloqueada=True tierraClic=True "
            + "teclaF=True altClic=True cercaDelMapa=True pausa=True sinPiloto=True escenaSembrada=True");

        Button FindButton(string name) => FindChild(name, true, false) as Button
            ?? throw new InvalidOperationException($"Falta el mando {name}.");

        async Task<FlightSimulator> Prepare(string code, double speed, int chuteCount)
        {
            var body = _system.Require(code);
            const double angle = 0;
            Vec2d radial = Vec2d.FromAngle(angle);
            Vec2d position = radial * (body.Radius + _system.TerrainHeightAt(body, angle) + 1_100);
            var vessel = new Vessel("Banco de paracaídas");
            vessel.AddPart(PartCatalog.Require("parachute_2x1"), 0, 0);
            if (chuteCount > 1)
                vessel.AddPart(PartCatalog.Require("parachute_2x1"), 0, 1);
            var flight = new FlightSimulator(_system, vessel, body,
                new OrbitalState(0, position, CoRotation.VelocityAt(body, position) - radial * speed));
            _fleet!.Clear();
            _fleet.Adopt(flight);
            ActivateFlight(flight);
            Warp.Reset();
            await C22Wait(tree, 7);
            C22RequireFlight(ReferenceEquals(_sim, flight) && flight.Mode == FlightMode.Physics
                && flight.VerticalSpeed < 0 && !Piloting && vessel.DeployedParachuteArea == 0,
                $"No empezó el caso de descenso de {code}.");
            return flight;
        }

        void NeedBlocked(FlightSimulator flight, string reason)
        {
            C22RequireFlight(ReferenceEquals(flight, _sim) && button.Disabled && button.IsVisibleInTree()
                && status.IsVisibleInTree() && status.Text.Contains(reason, StringComparison.Ordinal)
                && pane.GetGlobalRect().Encloses(status.GetGlobalRect()) && flight.Vessel.DeployedParachuteArea == 0,
                $"No se ve el motivo '{reason}': {status.Text}.");
        }

        async Task Press(Button control, bool allowDisabled = false)
        {
            Rect2 bounds = control.GetGlobalRect();
            C22RequireFlight(control.IsVisibleInTree() && (allowDisabled || !control.Disabled)
                && GetViewport().GetVisibleRect().Encloses(bounds), $"No se puede pulsar {control.Name}.");
            ClickCanvas(bounds.GetCenter(), alt: false);
            await C22Wait(tree, 6);
        }

        async Task KeyInput(Key key)
        {
            foreach (bool pressed in new[] { true, false })
                Input.ParseInputEvent(new InputEventKey { Pressed = pressed, Keycode = key });
            Input.FlushBufferedEvents();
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
