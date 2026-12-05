using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Main
{
    internal static void PrepareLaunchPlatformAudit()
    {
        bool large = System.Environment.GetEnvironmentVariable("ORS_FX_LARGE") == "1";
        var settings = GameFlow.Settings.Clamped();
        settings.UiLanguage = large ? Language.English : Language.Spanish;
        GameFlow.SaveSettings(settings);
        var vessel = new Vessel("Banco de despegue");
        vessel.AddPart(PartCatalog.Require("engine_hawk"), -1, 0);
        vessel.AddPart(PartCatalog.Require("tank_2x4"), -1, 2);
        vessel.AddPart(PartCatalog.Require("decoupler_2x1"), -1, 6);
        vessel.AddPart(PartCatalog.Require("tank_2x4"), -1, 7);
        foreach (int x in new[] { -2, 1 })
        {
            vessel.AddPart(PartCatalog.Require("engine_kolibri"), x, 0);
            vessel.AddPart(PartCatalog.Require("tank_1x2"), x, 1);
            vessel.AddPart(PartCatalog.Require("tank_1x2"), x, 3);
        }
        vessel.AddPart(PartCatalog.Require("capsule_small"), -1, 11);
        GameFlow.PendingVessel = vessel;
    }

    private async void RunLaunchPlatformAudit()
    {
        SceneTree tree = GetTree();
        try
        {
            Need(DisplayServer.GetName() != "headless", "Hace falta una ventana real.");
            Need(ReferenceEquals(tree.CurrentScene, this) && _hud.IsInsideTree() && _vessel.Validate().IsValid,
                "No es el vuelo de producción con su HUD y un plano válido.");
            string folder = System.Environment.GetEnvironmentVariable("ORS_FX_EVIDENCE")
                ?? throw new InvalidOperationException("Falta la carpeta de evidencias.");
            bool large = System.Environment.GetEnvironmentVariable("ORS_FX_LARGE") == "1";
            var size = large ? new Vector2I(1920, 1080) : new Vector2I(1280, 720);
            tree.Root.ContentScaleSize = tree.Root.Size = size;
            for (int i = 0; i < 90 && _sim.Mode != FlightMode.Landed; i++)
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            Need(_sim.Mode == FlightMode.Landed && _sim.CurrentBody.CodeName == "Earth"
                && !_sim.World.IsWaterAt(_sim.CurrentBody, _sim.RigidBody.Position.AngleRadians),
                $"El vuelo no arrancó apoyado en tierra firme: {_sim.Mode}.");
            SetProcess(false);
            _renderer.Zoom = .72;
            _renderer.UseLaunchPlume = false;
            using Image landed = await Capture("plataforma-antes-encender");
            Need(_renderer.LaunchSiteVisible, "No se dibujó la plataforma al inicio.");
            double start = _sim.Altitude;
            double initialFuel = _vessel.FuelMass;
            double integrityBefore = _vessel.Parts.Min(p => p.Integrity);
            double visualLift = _renderer.LaunchDeckLift;
            Need(visualLift > .5, "El casco sigue atravesando la plataforma del arranque.");
            string clip = Path.Combine(folder, "plataforma-secuencia");
            if (!large) Directory.CreateDirectory(clip);
            using StreamWriter? timeline = large ? null : new StreamWriter(Path.Combine(folder, "plataforma-tiempos.csv"));
            timeline?.WriteLine("cuadro,tiempo_s");
            const double frameDt = 1.0 / 12;
            const int poweredFrames = 20, finalFrame = 62;
            Need(ApplyLaunchKey(Key.Enter, _sim, _vessel, _revert), "Falló el mando de lanzamiento de Main.");
            _sim.Throttle = 1;
            Need(_sim.Mode == FlightMode.Physics && Jets() == 3, "No arrancaron los tres motores de la escena.");
            using Image oldStart = await Capture("plataforma-encendido-anterior");
            _renderer.UseLaunchPlume = true;
            using Image newStart = await Capture("plataforma-encendido-nuevo");
            Need(Difference(oldStart, newStart) > 400, "El nuevo encendido no se distingue.");
            Record(0, newStart);
            for (int step = 1; step <= poweredFrames; step++)
            {
                _sim.AdvancePhysics(frameDt);
                await DrawFrame();
                Record(step);
            }
            double gained = _sim.Altitude - start;
            int samples = _renderer.LaunchPlumeSamples;
            Need(gained > 2 && _vessel.FuelMass < initialFuel && samples is >= 4 and <= 8 && _renderer.LaunchSiteVisible,
                $"Falta ascenso simulado, consumo, estela o plataforma: altura={gained:F3}, muestras={samples}.");
            using Image newRise = await Capture("plataforma-ascenso-nuevo");
            _renderer.UseLaunchPlume = false;
            using Image oldRise = await Capture("plataforma-ascenso-anterior");
            _renderer.UseLaunchPlume = true;
            Need(Difference(newRise, oldRise) > 1000, "El ascenso no presenta una diferencia visual.");
            await CheckVisualWind();
            _sim.Throttle = 0;
            using Image cut = await Capture("plataforma-corte-y-humo");
            _renderer.ShowGroundExhaustVapor = false;
            using Image cutControl = await Capture("plataforma-corte-control");
            int residual = Difference(cut, cutControl);
            Need(Jets() == 0 && residual > 700, "Al cortar quedó llama o se perdió el humo residual.");
            _renderer.ShowGroundExhaustVapor = true;
            for (int step = poweredFrames + 1; step <= finalFrame; step++)
            {
                _sim.AdvancePhysics(frameDt);
                await DrawFrame();
                Record(step);
            }
            timeline?.Flush();
            using Image clear = await Capture("plataforma-humo-disipado");
            _renderer.ShowGroundExhaustVapor = false;
            using Image clearControl = await Capture("plataforma-disipado-control");
            // Los tiempos del HUD no avanzan sin el simulador ni deben variar
            // entre estas dos capturas en el mismo estado.
            Need(Difference(clear, clearControl) == 0, "El humo no acabó de disiparse.");
            _sim.SetOrbit(200_000);
            _sim.Throttle = 1;
            _renderer.Zoom = 15_000;
            Need(_sim.AirDensity == 0, "Falta el control de vacío.");
            using Image vacuumControl = await Capture("plataforma-vacio-control");
            _renderer.ShowGroundExhaustVapor = true;
            using Image vacuum = await Capture("plataforma-vacio-sin-nube");
            Need(Difference(vacuumControl, vacuum) == 0,
                "No debe aparecer humo de plataforma en vacío.");
            if (!large) GD.Print("PLATAFORMACLIP OK cuadros=63 fps=12 sinInterpolar=True");
            GD.Print(FormattableString.Invariant(
                $"PLATAFORMANATIVA OK escena=Main HUD=True tierraFirme=True motores=3 ascenso={gained:F3} muestras={samples} residual={residual} size={size.X}x{size.Y} corte=True disipa=True vacio=True liftVisual={visualLift:F3} integridadPrevia={integrityBefore:F3}"));
            tree.Quit(0);

            async Task CheckVisualWind()
            {
                double time = _sim.Time, fuel = _vessel.FuelMass;
                var position = _sim.RigidBody.Position;
                var anchor = _renderer.LaunchPlumeAnchor;
                double beforeAngle = _sim.RigidBody.Angle;
                float ordinaryWind = _renderer.LaunchVisualWind;
                _renderer.ShowGroundExhaustVapor = false;
                using Image noSmoke = await Capture("humo-control-sin-capa");
                _renderer.ShowGroundExhaustVapor = true;
                _renderer.UseLaunchPlumeDetail = false;
                using Image oldSmoke = await Capture("humo-centro-borde-anterior");
                _renderer.UseLaunchPlumeDetail = true;
                _renderer.LaunchVisualWind = 0;
                using Image neutral = await Capture("humo-calma-vertical");
                _renderer.LaunchVisualWind = -1.2f;
                using Image left = await Capture("humo-viento-izquierda");
                _renderer.LaunchVisualWind = 1.2f;
                using Image right = await Capture("humo-viento-derecha");
                double xLeft = SmokeCenterX(noSmoke, left), xRight = SmokeCenterX(noSmoke, right);
                Need(Difference(oldSmoke, neutral) > 450 && xRight - xLeft > 2.0,
                    $"No se distingue el centro y el borde, o ambas derivas son iguales: {xLeft:F2}/{xRight:F2}.");

                _renderer.LaunchVisualWind = 0;
                double vertical = _sim.RigidBody.Position.AngleRadians - Math.PI / 2;
                _sim.RigidBody.Angle = vertical - Math.PI / 12;
                using Image tiltedLeft = await Capture("humo-nave-inclinada-izquierda");
                float biasLeft = _renderer.LaunchGroundTilt;
                _sim.RigidBody.Angle = vertical + Math.PI / 12;
                using Image tiltedRight = await Capture("humo-nave-inclinada-derecha");
                float biasRight = _renderer.LaunchGroundTilt;
                Need(biasLeft * biasRight < -.01f
                    && (_renderer.LaunchPlumeAnchor - anchor).Magnitude < 1e-8,
                    "La inclinación no refleja ambos costados o movió el ancla del suelo.");
                _sim.RigidBody.Angle = beforeAngle;
                _renderer.LaunchVisualWind = ordinaryWind;
                await DrawFrame();
                Need(_sim.Time == time && _vessel.FuelMass == fuel
                    && (_sim.RigidBody.Position - position).Magnitude == 0,
                    "La comparativa de arte alteró el tiempo, combustible o posición.");
                GD.Print(FormattableString.Invariant(
                    $"HUMOVISUAL OK calma=True lados=True inclinado=True ancla=True fisicaIgual=True derivaPx={xRight - xLeft:F2} sesgo={biasLeft:F3}/{biasRight:F3}"));
            }

            static double SmokeCenterX(Image control, Image image)
            {
                byte[] l = control.GetData(), r = image.GetData();
                int w = image.GetWidth(), h = image.GetHeight(), n = r.Length / (w * h);
                Need(n >= 3 && r.Length == l.Length, "Falta el control de color de humo.");
                double weight = 0, centerSum = 0;
                for (int y = h / 2; y < 5 * h / 6; y++)
                for (int x = w / 3; x < 2 * w / 3; x++)
                {
                    int i = (y * w + x) * n;
                    int delta = Math.Abs(l[i] - r[i]) + Math.Abs(l[i + 1] - r[i + 1]) + Math.Abs(l[i + 2] - r[i + 2]);
                    if (delta < 18) continue;
                    centerSum += x * delta;
                    weight += delta;
                }
                Need(weight > 100, "No se identificó el humo bajo la nave.");
                return centerSum / weight;
            }

            void Record(int number, Image? existing = null)
            {
                if (large) return;
                using Image? frame = existing is null ? tree.Root.GetTexture().GetImage() : null;
                Image image = existing ?? frame!;
                Need(image.SavePng(Path.Combine(clip, $"cuadro-{number:D3}.png")) == Error.Ok,
                    "No se pudo conservar un cuadro nativo.");
                timeline!.WriteLine(FormattableString.Invariant($"{number},{_sim.Time:F6}"));
            }

            int Jets() => _vessel.Parts.Count(p => WorldRenderer.VisiblePower(_sim, p, _vessel.HasReachableFuel) > 0);
            async Task DrawFrame()
            {
                _renderer.QueueRedraw();
                await tree.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            }
            async Task<Image> Capture(string name)
            {
                await DrawFrame();
                var image = tree.Root.GetTexture().GetImage();
                Need(image.GetSize() == size, "Resolución inesperada en Main.");
                Need(image.SavePng(Path.Combine(folder, name + ".png")) == Error.Ok, "No se pudo guardar una captura.");
                return image;
            }
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            tree.Quit(1);
        }

        static int Difference(Image a, Image b)
        {
            byte[] left = a.GetData(), right = b.GetData();
            Need(left.Length == right.Length && a.GetFormat() == b.GetFormat(), "Formato desigual en A/B.");
            int changes = 0;
            for (int i = 0; i < left.Length; i++)
                if (left[i] != right[i]) changes++;
            return changes;
        }
        static void Need(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
