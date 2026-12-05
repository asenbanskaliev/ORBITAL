using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Main
{
    private async Task RunFairingVisualAudit()
    {
        bool english = System.Environment.GetEnvironmentVariable("ORS_STAGE_ENGLISH") == "1";
        string evidence = System.Environment.GetEnvironmentVariable("ORS_STAGE_EVIDENCE")
            ?? throw new InvalidOperationException("Falta directorio para capturas.");
        var root = GetTree().Root;
        var size = english ? new Vector2I(1920, 1080) : new Vector2I(1280, 720);
        root.ContentScaleSize = size;
        root.Size = size;
        root.GrabFocus();
        Localization.SetLanguage(english ? Language.English : Language.Spanish);

        foreach (bool conjunto in new[] { false, true })
        {
            string nombre = conjunto ? "conjunto" : "aislado";
            var vessel = new Vessel("Banco de carenado");
            void Add(string id, int x, int y) => vessel.AddPart(PartCatalog.Require(id), x, y);
            Add("capsule_small", 0, 6);
            Add("fairing_2x2", 2, 6);
            if (conjunto)
            {
                Add("engine_hawk", 0, 0);
                Add("tank_2x4", 0, 2);
                Add("fin_small", 2, 4);
                Add("nose_cone_2x2", 1, 8);
            }

            var moon = _system.Require("Moon");
            double terrain = _system.TerrainHeightAt(moon, 0);
            var state = new OrbitalState(0, new Vec2d(moon.Radius + terrain + 22, 0), Vec2d.Zero);
            var flight = new FlightSimulator(_system, vessel, moon, state);
            flight.RigidBody.Angle = -Math.PI / 2;
            _fleet!.Clear();
            _fleet.Adopt(flight);
            ActivateFlight(flight);
            Warp.Reset();
            _renderer.Zoom = 3.0;
            await StageFrames(8);

            PartInstance fairing = vessel.Parts.Single(p => p.Definition.IsFairing);
            var neighbours = vessel.Parts.Where(p => !p.Definition.IsFairing).ToArray();
            NeedStage(!_renderer.MapMode && !_renderer.SystemView && !_paused
                && fairing.Attached && flight.Debris.Count == 0, "estado inicial incorrecto del carenado");
            await StageCapture(nombre + "-antes", evidence);

            Vec2d center = flight.RigidBody.LocalPointToWorld(fairing.LocalCenter - flight.RigidBody.LocalCenterOfMass);
            Vector2 point = ScreenForFairingAudit(center);
            NeedStage(GetViewport().GetVisibleRect().HasPoint(point), "carenado fuera de pantalla");
            Vector2 mouse = GetViewport().GetFinalTransform() * point;
            foreach (bool pressed in new[] { true, false })
            {
                Input.ParseInputEvent(new InputEventMouseButton
                {
                    ButtonIndex = MouseButton.Left, Pressed = pressed, AltPressed = true,
                    Position = mouse, GlobalPosition = mouse,
                });
            }
            Input.FlushBufferedEvents();
            await StageFrames(6);

            NeedStage(ReferenceEquals(_sim, flight) && !fairing.Attached && neighbours.All(p => p.Attached)
                && flight.Debris.Count == 1 && ReferenceEquals(fairing, flight.Debris.Single().Part),
                "el clic no soltó solo el carenado");
            var debris = flight.Debris.Single().Body;
            double initialDistance = (debris.Position - flight.RigidBody.Position).Magnitude;
            await StageFrames(65);
            NeedStage((debris.Position - flight.RigidBody.Position).Magnitude > initialDistance + 0.5
                && GetViewport().GetVisibleRect().HasPoint(ScreenForFairingAudit(debris.Position)),
                "el resto no se alejó dentro de la vista");
            await StageCapture(nombre + "-despues", evidence);
        }

        GD.Print($"CARENADO VISUAL OK size={size.X}x{size.Y} lang={(english ? "en" : "es")} aislado=True conjunto=True vecinos=True restos=True");
    }

    private Vector2 ScreenForFairingAudit(Vec2d world)
    {
        if (!_renderer.TryToWorld(Vector2.Zero, out Vec2d origin)
            || !_renderer.TryToWorld(new Vector2(100, 0), out Vec2d x)
            || !_renderer.TryToWorld(new Vector2(0, 100), out Vec2d y))
            throw new InvalidOperationException("Falta el marco dibujado de vuelo.");
        var vx = x - origin;
        var vy = y - origin;
        var offset = world - origin;
        return new Vector2((float)(100 * Vec2d.Dot(offset, vx) / vx.SqrMagnitude),
            (float)(100 * Vec2d.Dot(offset, vy) / vy.SqrMagnitude));
    }
}
