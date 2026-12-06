using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Numerics;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.Settings;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Main
{
    internal static async void StartRecoverySessionAudit(SceneTree tree, string folder,
        Vessel reopened, string canonical, Vector2I size, bool english)
    {
        try
        {
            for (int i = 0; i < 30 && tree.CurrentScene is not Main; i++)
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            if (tree.CurrentScene is not Main main)
                throw new InvalidOperationException("El botón Lanzar no abrió la escena real de vuelo.");
            await main.RunRecoverySessionAudit(tree, folder, reopened, canonical, size, english);
            tree.Quit();
        }
        catch (Exception ex)
        {
            GD.PushError(ex.ToString());
            tree.Quit(1);
        }
    }

    private async Task RunRecoverySessionAudit(SceneTree tree, string folder, Vessel reopened,
        string canonical, Vector2I size, bool english)
    {
        // El banco avanza explícitamente la simulación durante el descenso para
        // evitar que un fotograma de captura afecte a las fases o al guardado.
        SetProcess(false);
        var flight = _sim;
        Need(DisplayServer.GetName() != "headless" && ReferenceEquals(flight.Vessel, reopened)
            && ReferenceEquals(_hud.Sim, flight) && ReferenceEquals(_renderer.Sim, flight)
            && flight.CurrentBody.CodeName == "Earth" && flight.Altitude < 10d
            && !flight.World.IsWaterAt(flight.CurrentBody, flight.RigidBody.Position.AngleRadians)
            && VesselDesignStore.ToJson(flight.Vessel) == canonical
            && VesselDesignStore.ToJson(VesselDesignStore.LoadFile(GameFlow.DesignPath)) == canonical
            && !File.Exists(GameFlow.SavePath), "El vuelo de plataforma no corresponde al plano reabierto.");
        GetWindow().ContentScaleSize = GetWindow().Size = size;
        Localization.SetLanguage(english ? Language.English : Language.Spanish);
        var capsule = reopened.Parts.Single(p => p.Definition.Id == "capsule_small");
        var pack = reopened.Parts.Single(p => p.Definition.Id == CentralRecoveryModule.Id);
        var body = flight.CurrentBody;
        double angle = Enumerable.Range(0, 720).Select(i => i * Math.Tau / 720)
            .First(a => flight.World.IsWaterAt(body, a - .005) && flight.World.IsWaterAt(body, a)
                     && flight.World.IsWaterAt(body, a + .005));
        var pos = Vec2d.FromAngle(angle, flight.World.SurfaceRadiusAt(body, angle) + 1_000);

        // Se prepara sólo la entrada del MISMO simulador activo; no es lanzamiento
        // desde superficie ni trayectoria hasta los 1.000 m.
        flight.RestoreState(0, pos, CoRotation.VelocityAt(body, pos) - pos.Normalized * 30,
            angle - Math.PI / 2, FlightMode.Physics, 0);
        await Capture("sesion-entrada");
        Tap(KeyAction.Parachute);
        Need(pack.ParachuteDeployed && ParachuteRules.PhaseOf(flight) == ParachutePhase.Partial,
            "El control del jugador no abrió el módulo en fase parcial.");
        await Capture("sesion-parcial");
        Need(ThreeCanopies(), "Faltan tres velas con un solo origen en la fase parcial.");

        bool full = false;
        for (int step = 0; step < 12_000 && flight.Mode == FlightMode.Physics; step++)
        {
            Need(RecoveryFloatBags.Inflation(flight, capsule, 0) == 0, "Inflado antes del agua.");
            if (!full && ParachuteRules.PhaseOf(flight) == ParachutePhase.Full)
            {
                await Capture("sesion-completa");
                Need(ThreeCanopies(), "Faltan tres velas con un solo origen en la fase completa.");
                full = true;
            }
            flight.AdvancePhysics(.05);
        }
        Need(full && flight.Mode == FlightMode.Splashed && flight.OceanContactTime.HasValue
            && ReferenceEquals(tree.CurrentScene, this) && ReferenceEquals(_sim, flight)
            && ReferenceEquals(flight.Vessel, reopened) && reopened.Parts.All(p => p.Attached)
            && RecoveryFloatBags.Inflation(flight, capsule, 0) == 0,
            "No llegó al agua el mismo vuelo o cambió el conjunto antes del contacto.");
        for (int i = 0; i < 86; i++) flight.AdvancePhysics(.05);
        Need(flight.Mode == FlightMode.Splashed && AllBags(flight, capsule), "No se completó el inflado.");
        await Capture("sesion-agua");
        Need(BagsVisible(capsule), "El render no mostró los cinco flotadores inflados.");

        Tap(KeyAction.Save);
        Need(File.Exists(GameFlow.SavePath), "El control Guardar no escribió el vuelo en disco.");
        double savedTime = flight.Time;
        Tap(KeyAction.Load);
        Need(!ReferenceEquals(_sim, flight) && _hud.Sim == _sim && _renderer.Sim == _sim
            && _sim.Mode == FlightMode.Splashed && Math.Abs(_sim.Time - savedTime) < 1e-8
            && _sim.Vessel.Parts.All(p => p.Attached) && VesselDesignStore.ToJson(_sim.Vessel) == canonical
            && _sim.OceanContactTime is null && AllBags(_sim, _sim.Vessel.Parts.Single(p => p.Definition.Id == "capsule_small")),
            "Cargar no reabrió el vuelo, perdió partes o reinició el inflado.");
        await Capture("sesion-reabierta");
        Need(BagsVisible(_sim.Vessel.Parts.Single(p => p.Definition.Id == "capsule_small")),
            "El render perdió los flotadores tras cargar.");
        GD.Print($"RECUPERACIONSESION OK size={size.X}x{size.Y} PID={System.Environment.ProcessId} mismoPlano=True mismoVuelo=True parcial=True completa=True amerizo=True reabierto=True entradaPreparada=True");

        bool ThreeCanopies()
        {
            var marks = _renderer.RecoveryClusterMarks;
            return marks.Count == 3 && marks.All(mark => mark.Anchor.DistanceTo(marks[0].Anchor) < .001f);
        }

        bool BagsVisible(PartInstance cabin)
            => _renderer.RecoveryBagMarks.Count == RecoveryFloatBags.Count
            && _renderer.RecoveryBagMarks.All(mark => mark.PartId == cabin.Id
                && mark.LowestLocalY < 0 && mark.Inflation == 1d);

        static bool AllBags(FlightSimulator current, PartInstance cabin) =>
            Enumerable.Range(0, RecoveryFloatBags.Count).All(i => RecoveryFloatBags.Inflation(current, cabin, i) == 1d);

        static void Tap(KeyAction action)
        {
            Key key = KeyMap.KeyFor(action);
            C22Press(key, true);
            C22Press(key, false);
        }

        async Task Capture(string name)
        {
            // Encuadre del banco visual de recuperación: la escala normal
            // oculta la tela a distancia. No se toca el zoom del jugador.
            _renderer.Zoom = (Math.Max(0, _sim.Altitude) + 14) / 14 * 1.65;
            _renderer.QueueRedraw();
            await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            using Image image = GetViewport().GetTexture().GetImage();
            Need(image.GetWidth() == size.X && image.GetHeight() == size.Y
                && image.SavePng(Path.Combine(folder, name + ".png")) == Error.Ok,
                "No se pudo guardar la captura nativa " + name);
        }

        static void Need(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
