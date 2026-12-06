using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.Text;
using Ors.Core.World;

namespace Ors.Game;

// Escena exportada de evidencia; no se enlaza al juego ni modifica el simulador.
public partial class WaterVisualAudit : Node
{
    private static void Need(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }

    public override async void _Ready()
    {
        try
        {
            await Run(GetTree());
            GetTree().Quit();
        }
        catch (Exception error)
        {
            GD.PrintErr("AGUA ERROR " + error);
            GetTree().Quit(1);
        }
    }

    private async Task Run(SceneTree tree)
    {
        Need(DisplayServer.GetName() != "headless", "Hace falta framebuffer nativo.");
        string folder = System.Environment.GetEnvironmentVariable("ORS_WATER_QA_DIR") ?? "";
        Need(Path.IsPathFullyQualified(folder), "La evidencia necesita una ruta absoluta.");
        Directory.CreateDirectory(folder);
        string mode = System.Environment.GetEnvironmentVariable("ORS_WATER_QA_MODE") ?? "720es";
        Vector2I size = mode switch
        {
            "720es" => new(1280, 720),
            "1080en" => new(1920, 1080),
            _ => throw new InvalidOperationException("Tamaño desconocido"),
        };
        Localization.SetLanguage(mode == "1080en" ? Language.English : Language.Spanish);
        tree.Root.ContentScaleSize = size;
        tree.Root.Size = size;
        DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
        Engine.MaxFps = 120;

        var world = DefaultSolarSystem.Create();
        var earth = world.Require("Earth");
        Vec2d sun = (world.Root.SolarSystemPosition(0) - earth.SolarSystemPosition(0)).Normalized;
        double sea = WorldRenderer.WaterRadius(earth) ?? throw new InvalidOperationException("Tierra no tiene mar.");
        const double half = 0.0007;

        float Light(double site) => (float)Vec2d.Dot(Vec2d.FromAngle(site), sun);
        bool Water(double a) => world.IsWaterAt(earth, a);
        bool IsOpen(double a, bool wet) => Enumerable.Range(-4, 9).All(i => Water(a + half * i / 4) == wet);
        var sites = Enumerable.Range(0, 2048).Select(i => i * Math.Tau / 2048).ToArray();
        double day = sites.Where(a => Light(a) > .70f && IsOpen(a, true)).First();
        double dusk = sites.Where(a => Light(a) > -.10f && Light(a) < .16f && IsOpen(a, true))
            .OrderBy(a => Math.Abs(Light(a) - .025f)).First();
        double night = sites.Where(a => Light(a) < -.68f && IsOpen(a, true)).First();
        double land = sites.Where(a => IsOpen(a, false)).First();

        double aCoast = 0, bCoast = 0;
        for (int i = 1; i < sites.Length; i++)
        {
            if (Water(sites[i - 1]) == Water(sites[i]))
                continue;
            aCoast = sites[i - 1]; bCoast = sites[i];
            break;
        }
        Need(bCoast != 0, "No se encontró costa.");
        for (int i = 0; i < 17; i++)
        {
            double mid = (aCoast + bCoast) / 2;
            if (Water(mid) == Water(aCoast)) aCoast = mid; else bCoast = mid;
        }
        double coast = (aCoast + bCoast) / 2;

        FlightSimulator Seed(double phase, bool wet, double height, double speed, bool central = false)
        {
            var vessel = new Vessel("Cápsula de recuperación");
            vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
            if (central)
            {
                vessel.AddPart(PartCatalog.Require("heat_shield_2x1"), 0, -1);
                vessel.AddPart(PartCatalog.Require(CentralRecoveryModule.Id), 0, 2);
                Need(vessel.Validate().IsValid, "El montaje central de recuperación no es válido.");
            }
            double radius = wet ? sea : world.SurfaceRadiusAt(earth, phase);
            var position = Vec2d.FromAngle(phase, radius + height);
            var velocity = position.Perpendicular * (Math.Tau / earth.RotationPeriod) -
                           Vec2d.FromAngle(phase, speed);
            var flight = new FlightSimulator(world, vessel, earth, new OrbitalState(0, position, velocity));
            flight.RigidBody.Angle = phase - Math.PI / 2;
            return flight;
        }

        var viewport = new SubViewport { Size = size, RenderTargetUpdateMode = SubViewport.UpdateMode.Always };
        AddChild(viewport);
        var renderer = new WorldRenderer { Sim = Seed(day, true, 2.8, 4.5) };
        viewport.AddChild(renderer);

        // Comprobar la geometría realmente pintada, no una bandera de diagnóstico.
        bool PoseMatchesPhysics()
        {
            var body = renderer.Sim.RigidBody;
            var parts = renderer.Sim.Vessel.Parts.Where(p => p.Attached).ToArray();
            if (parts.Length != 1 || renderer.PartMarks.Count != 1) return false;
            var part = parts[0];
            var mark = renderer.PartMarks[0];
            if (mark.PartId != part.Id || mark.Corners.Length != 4) return false;
            double w = part.Definition.Width, h = part.Definition.Height;
            if (part.Rotation % 2 == 1) (w, h) = (h, w);
            var local = new[] { new Vec2d(part.GridX, part.GridY), new Vec2d(part.GridX + w, part.GridY),
                new Vec2d(part.GridX + w, part.GridY + h), new Vec2d(part.GridX, part.GridY + h) };
            for (int i = 0; i < 4; i++)
            {
                var expected = body.Position + (local[i] - body.LocalCenterOfMass).Rotate(body.Angle);
                if (!renderer.TryToWorld(mark.Corners[i], out var actual) || (actual - expected).Magnitude > .01)
                    return false;
            }
            return true;
        }

        async Task Draw(int frames = 3)
        {
            for (int i = 0; i < frames; i++)
            {
                renderer.QueueRedraw();
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            }
            await tree.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        }

        async Task<byte[]> Capture(string name, bool save = true)
        {
            await Draw();
            using var image = viewport.GetTexture().GetImage();
            Need(image is not null && image.GetSize() == size && tree.Root.Size == size, "Ventana o raster incorrectos.");
            image!.Convert(Image.Format.Rgba8);
            if (save)
                Need(image.SavePng(Path.Combine(folder, mode + "-" + name + ".png")) == Error.Ok, "No se guardó PNG.");
            return image.GetData();
        }

        (double, Vec2d, Vec2d, FlightMode, double, double, double) ReadState()
            => (renderer.Sim.Time, renderer.Sim.RigidBody.Position, renderer.Sim.RigidBody.Velocity,
                renderer.Sim.Mode, renderer.Sim.Vessel.FuelMass, renderer.Sim.RigidBody.Angle, renderer.Sim.LastImpactSpeed);

        static int Changes(byte[] a, byte[] b)
        {
            Need(a.Length == b.Length, "Rasters incompatibles.");
            int n = 0;
            for (int i = 0; i < a.Length; i += 4)
                if (a[i] != b[i] || a[i + 1] != b[i + 1] || a[i + 2] != b[i + 2])
                    n++;
            return n;
        }

        double WaterMean(byte[] data)
        {
            long sum = 0, count = 0;
            for (int y = size.Y * 63 / 100; y < size.Y * 85 / 100; y++)
            for (int x = size.X / 4; x < size.X * 3 / 4; x++)
            {
                int i = (y * size.X + x) * 4;
                sum += 3 * data[i] + 6 * data[i + 1] + data[i + 2];
                count++;
            }
            return sum / (10.0 * count);
        }

        double LocalWaterRelief(byte[] data)
        {
            long sum = 0, count = 0;
            int step = size.X / 50;
            for (int y = size.Y * 66 / 100; y < size.Y * 93 / 100; y += 3)
            for (int x = size.X / 9; x < size.X * 8 / 9; x += 3)
            {
                int i = (y * size.X + x) * 4, j = i + step * 4;
                sum += Math.Abs(3 * (data[i] - data[j]) + 6 * (data[i + 1] - data[j + 1]) + data[i + 2] - data[j + 2]);
                count++;
            }
            return sum / (10.0 * count);
        }

        (int Crests, double Horizontal, double Vertical) ReadCrests(byte[] data)
        {
            long sumX = 0, sumY = 0, count = 0;
            int peaks = 0, gap = Math.Max(2, size.Y / 240);
            for (int y = size.Y * 63 / 100; y < size.Y * 93 / 100; y++)
            for (int x = size.X / 10; x < size.X * 9 / 10; x++)
            {
                int i = (y * size.X + x) * 4;
                int a = data[i + 1], b = data[i + 5], c = data[i + size.X * 4 + 1];
                int yBefore = data[i - gap * size.X * 4 + 1], yAfter = data[i + gap * size.X * 4 + 1];
                if (a - Math.Max(yBefore, yAfter) >= 8) peaks++;
                sumX += Math.Abs(a - b); sumY += Math.Abs(a - c); count++;
            }
            return (peaks, (double)sumX / count, (double)sumY / count);
        }

        bool SameSky(byte[] a, byte[] b)
            => a.AsSpan(0, size.X * (size.Y / 3) * 4).SequenceEqual(b.AsSpan(0, size.X * (size.Y / 3) * 4));

        async Task<(int Changed, byte[] Detailed)> AB(string name)
        {
            var state = ReadState();
            renderer.DetailedWaterEnabled = false;
            var baseline = await Capture(name + "-A");
            Need(renderer.WaterDrawCalls == 0, "La rama A no desactivó el efecto.");
            renderer.DetailedWaterEnabled = true;
            var detailed = await Capture(name + "-B");
            Need(state == ReadState(), "El efecto alteró el simulador.");
            Need(renderer.WaterDrawCalls <= 95 && renderer.WaterTextureBuilds == 1, "Órdenes o texturas fuera de presupuesto.");
            return (Changes(baseline, detailed), detailed);
        }

        // Día, atardecer y noche: la altura del Sol sale del mundo del juego.
        var bright = await AB("mar-dia");
        Need(bright.Changed > size.X * size.Y * .035 && renderer.LastWaterSunHeight > .7 && renderer.WaterContactEvents == 0,
            "No se dibujó mar diurno o hubo contacto sin tocar.");
        var comparisonState = ReadState();
        renderer.UseWaveWater = false;
        var legacySea = await Capture("mar-franjas-anterior");
        renderer.UseWaveWater = true;
        renderer.UseOceanCrestOptics = false;
        var rejectedSea = await Capture("mar-difuso-control");
        renderer.UseOceanCrestOptics = true;
        var layeredSea = await Capture("mar-oleaje-revisado");
        var directional = ReadCrests(layeredSea);
        var rejectedDirectional = ReadCrests(rejectedSea);
        Need(directional.Crests > Math.Max(size.X * size.Y * .001, rejectedDirectional.Crests)
            && directional.Vertical > directional.Horizontal * 1.35,
            $"Crestas sin dirección/contraste: {directional} ante {rejectedDirectional}.");
        Need(SameSky(rejectedSea, layeredSea), "Se cambió el cielo para simular el agua.");
        double localRelief = LocalWaterRelief(layeredSea);
        GD.Print(FormattableString.Invariant($"CRESTAS OK picos={directional.Crests}/{rejectedDirectional.Crests} gradiente={directional.Vertical:F2}/{directional.Horizontal:F2} cielo=igual"));
        Need(Changes(legacySea, layeredSea) > size.X * size.Y * .035 && comparisonState == ReadState()
             && PoseMatchesPhysics(), "El oleaje no se distingue o movió la nave antes del contacto.");
        renderer.Sim = Seed(dusk, true, 2.8, 4.5);
        renderer.UseOceanCrestOptics = false;
        var rejectedDusk = await Capture("ocaso-difuso-control");
        renderer.UseOceanCrestOptics = true;
        var sunset = await AB("mar-ocaso");
        Need(SameSky(rejectedDusk, sunset.Detailed), "El reflejo se salió del agua.");
        Need(renderer.LastWaterSunHeight is > -.10 and < .16, "Ocaso no coincide con altura solar.");
        renderer.Sim = Seed(night, true, 2.8, 4.5);
        var dark = await AB("mar-noche");
        Need(renderer.LastWaterSunHeight < -.68 && dark.Changed > 100 && sunset.Changed > 100,
            "La iluminación nocturna no corresponde al Sol.");
        double sunMean = WaterMean(bright.Detailed), nightMean = WaterMean(dark.Detailed);
        Need(nightMean > 8 && sunMean > nightMean * 1.17,
            $"El mar nocturno se perdió o quedó tan claro como el día: {sunMean:F1}/{nightMean:F1}.");

        // La orilla deja una parte de mar y una parte byte a byte idéntica.
        renderer.Sim = Seed(coast, true, 18, 0);
        renderer.Zoom = .45;
        var shoreline = await AB("costa");
        Need(shoreline.Changed > 100 && shoreline.Changed < size.X * size.Y * .68,
            "La orilla no mostró agua y terreno en capas separadas.");
        renderer.Zoom = 1;

        int initialContacts = renderer.WaterContactEvents;
        renderer.Sim = Seed(day, true, 1.2, 2.8);
        await Draw();
        Need(renderer.WaterContactEvents == initialContacts, "Hubo salpicadura antes de llegar al agua.");
        for (int i = 0; i < 140 && renderer.Sim.Mode == FlightMode.Physics; i++)
            renderer.Sim.AdvancePhysics(.02);
        Need(renderer.Sim.Mode == FlightMode.Splashed && renderer.Sim.LastImpactSpeed > 0, "No se produjo un amerizaje real.");
        await Draw();
        Need(renderer.WaterContactEvents == initialContacts + 1 && renderer.Sim.OceanContactTime is double contact
            && Math.Abs(renderer.WaterContactAge - (renderer.Sim.Time - contact)) < 1e-8
            && renderer.WaterContactAge >= 0 && renderer.WaterContactAge <= .021,
            "El contacto debe sembrar exactamente un pulso.");
        float entryStrength = renderer.WaterContactStrength;
        renderer.Sim.AdvancePhysics(.12);
        var splash = await AB("capsula-agua");
        double warmContactAge = renderer.WaterContactAge;
        var originalState = ReadState();
        var afloat = (renderer.Sim.RigidBody.Position, renderer.Sim.RigidBody.Angle);
        double radial = renderer.Sim.RigidBody.Position.AngleRadians;
        double probe = .65 / sea;
        foreach (double angle in new[] { radial - probe, radial, radial + probe })
            Need(WorldRenderer.WaterWaveLift(earth, sea, angle, renderer.Sim.Time)
                == OceanSurface.HeightOffset(earth, sea, angle, renderer.Sim.Time),
                "El dibujo no muestrea el mismo campo de altura que la física.");
        double displacedVolume = renderer.WaterContactDisplacedVolume;
        Need(PoseMatchesPhysics() && renderer.Sim.OceanImmersion is { SubmergedVolume: > 0 }
            && renderer.Sim.OceanImpactPeakVolume > 0
            && displacedVolume == renderer.Sim.OceanImpactPeakVolume
            && renderer.WaterContactStrength > entryStrength,
            "No se lee el volumen físico desplazado o hay una segunda pose artificial.");
        renderer.DetailedWaterEnabled = false;
        await Capture("capsula-calidad-reducida");
        Need(PoseMatchesPhysics() && ReadState() == originalState && renderer.WaterDrawCalls == 0,
            "La calidad reducida no restauró el agua anterior sin tocar el estado.");
        renderer.DetailedWaterEnabled = true;
        var still = await Capture("capsula-pausa");
        Need(Changes(splash.Detailed, still) == 0 && renderer.WaterContactAge == warmContactAge
            && PoseMatchesPhysics() && ReadState() == originalState,
            "El pulso o el mar cambiaron con el reloj de simulación detenido.");
        renderer.Sim.AdvancePhysics(.58);
        var moving = await Capture("capsula-onda");
        Need(Changes(still, moving) > 160 && renderer.WaterContactEvents == initialContacts + 1
            && PoseMatchesPhysics()
            && (renderer.Sim.RigidBody.Position, renderer.Sim.RigidBody.Angle) != afloat,
            "No avanzó el aspecto o se duplicó el contacto.");
        renderer.Sim.AdvancePhysics(2.40);
        await Capture("capsula-disipada");
        Need(renderer.WaterContactAge > 2.45 && renderer.WaterContactEvents == initialContacts + 1,
            "No caducó el pulso de agua.");

        // Control negativo con contacto físico real en tierra firme.
        renderer.Sim = Seed(land, false, .65, .9);
        await Draw();
        for (int i = 0; i < 100 && renderer.Sim.Mode == FlightMode.Physics; i++)
            renderer.Sim.AdvancePhysics(.02);
        Need(renderer.Sim.Mode == FlightMode.Landed && renderer.WaterContactEvents == initialContacts + 1,
            "El control no aterrizó en suelo o disparó espuma.");
        var dry = await AB("suelo");
        Need(dry.Changed == 0 && PoseMatchesPhysics(),
            "El acabado estiró color de agua o el balanceo sobre suelo firme.");
        var moon = world.Require("Moon");
        var moonShip = new Vessel("Control lunar");
        moonShip.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
        renderer.Sim = new FlightSimulator(world, moonShip, moon,
            new OrbitalState(0, Vec2d.FromAngle(0, moon.Radius + 5), Vec2d.Zero));
        var empty = await AB("vacio-lunar");
        Need(empty.Changed == 0 && PoseMatchesPhysics()
            && renderer.WaterContactEvents == initialContacts + 1, "Apareció oleaje en un cuerpo sin mar.");

        // Medida pareada de cuadro, incluye GPU/host, no se vende como tiempo de shader.
        renderer.Sim = Seed(day, true, 2.8, 4.5);
        async Task<double> Measure(bool detailed)
        {
            renderer.DetailedWaterEnabled = detailed;
            await Draw(3);
            var sw = Stopwatch.StartNew();
            await Draw(10);
            return sw.Elapsed.TotalMilliseconds / 10;
        }
        double a1 = await Measure(false), b1 = await Measure(true), b2 = await Measure(true), a2 = await Measure(false);
        double msA = (a1 + a2) / 2, msB = (b1 + b2) / 2;
        Need(msB < msA * 1.50 + 4.0, $"Coste nativo fuera de margen: {msA:F2} / {msB:F2} ms.");
        GD.Print($"AGUA OK modo={mode} raster={size.X}x{size.Y} contacto={renderer.WaterContactEvents} seco={dry.Changed} " +
                 $"lumaDia={sunMean:F1} lumaNoche={nightMean:F1} cuadroABBA={msA:F2}/{msB:F2} cargaTexturas={renderer.WaterTextureBuilds}");
        GD.Print(FormattableString.Invariant(
            $"OLEAJE OK reducido=True pausa=True movimiento=True seco={dry.Changed} vacio={empty.Changed} ondaCompartida=True poseFisica=True volumen={displacedVolume:F4} relieve={localRelief:F2}"));
        if (mode == "720es")
        {
            // Segundo perfil independiente, 36 cuadros sin interpolar a 12 fps
            // desde antes del contacto hasta la disipación de espuma.
            viewport.RemoveChild(renderer);
            renderer.QueueFree();
            renderer = new WorldRenderer { Sim = Seed(day, true, 1.2, 2.8) };
            viewport.AddChild(renderer);
            string clip = Path.Combine(folder, "amerizaje-secuencia");
            Directory.CreateDirectory(clip);
            using var sync = new StreamWriter(Path.Combine(clip, "tiempos.csv"));
            sync.WriteLine("cuadro,tiempo_s");
            bool before = false, after = false;
            for (int i = 0; i < 36; i++)
            {
                if (i > 0) renderer.Sim.AdvancePhysics(1.0 / 12);
                await Draw();
                before |= renderer.Sim.Mode == FlightMode.Physics && PoseMatchesPhysics();
                after |= renderer.Sim.Mode == FlightMode.Splashed && PoseMatchesPhysics()
                    && renderer.Sim.OceanImpactPeakVolume > 0;
                using var frame = viewport.GetTexture().GetImage();
                Need(frame.SavePng(Path.Combine(clip, $"cuadro-{i:D3}.png")) == Error.Ok, "No se guardó un cuadro.");
                sync.WriteLine(FormattableString.Invariant($"{i},{renderer.Sim.Time:F6}"));
            }
            Need(before && after && renderer.WaterContactEvents == 1 && renderer.WaterContactAge > 2.45,
                "La secuencia no conservó la transición antes/después y la disipación real.");
            GD.Print("OLEAJE CLIP OK cuadros=36 fps=12 sinInterpolar=True");
        }

        // Banco independiente de flotadores. El último tramo ABBA deja
        // desactivado el agua detallada; restaurarla también en 1080p.
        renderer.DetailedWaterEnabled = true;
        renderer.Sim = Seed(day, true, 1.2, 2.8);
        await Capture("flotadores-aire");
        Need(renderer.RecoveryBagMarks.Count == 0 && renderer.WaterDrawCalls > 0,
            "Flotadores desplegados antes del agua o mar detallado desactivado.");
        for (int i = 0; i < 140 && renderer.Sim.Mode == FlightMode.Physics; i++)
            renderer.Sim.AdvancePhysics(.02);
        Need(renderer.Sim.Mode == FlightMode.Splashed, "No se alcanzó el agua.");
        await Draw();
        Need(renderer.RecoveryBagMarks.Count == 0, "No se respetó la demora de inflado.");
        for (int i = 0; i < 16; i++) renderer.Sim.AdvancePhysics(.05);
        var inflating = await Capture("flotadores-inflando");
        Need(renderer.RecoveryBagMarks.Any(m => m.Inflation is > 0 and < 1)
            && PoseMatchesPhysics(), "No se ve la apertura gradual sobre la pose real.");
        await Draw();
        using var frozenBags = viewport.GetTexture().GetImage();
        frozenBags.Convert(Image.Format.Rgba8);
        var inflatingAgain = frozenBags.GetData();
        Need(Changes(inflating, inflatingAgain) == 0, "El inflado avanzó sin reloj de simulación.");

        // Guardado ya amerizado: pose de diagnóstico en tres orientaciones.
        var floating = renderer.Sim;
        var state = floating.RigidBody;
        double theta = state.Position.AngleRadians;
        int contacts = renderer.WaterContactEvents;
        foreach (var (label, offset) in new[] { ("vertical", 0d), ("lateral", Math.PI / 2), ("invertida", Math.PI) })
        {
            floating.RestoreState(floating.Time, state.Position, state.Velocity, theta - Math.PI / 2 + offset,
                FlightMode.Splashed, 0);
            var snapshot = ReadState();
            await Capture("flotadores-" + label);
            Need(renderer.RecoveryBagMarks.Count == 5 && renderer.RecoveryBagMarks.All(m => m.Inflation == 1)
                && PoseMatchesPhysics() && snapshot == ReadState() && renderer.WaterContactEvents == contacts
                && renderer.WaterDrawCalls > 0,
                "No se conservan cinco bolsas sin alterar la pose o se recreó el contacto.");
            CheckBase(floating, label);
        }
        GD.Print("FLOTADORES OK cinco=True demora=True pausa=True vertical=True lateral=True invertida=True carga=True poseFisica=True");

        renderer.Sim = Seed(day, true, 1.2, 2.8, central: true);
        await Draw();
        Need(renderer.RecoveryBagMarks.Count == 0, "El montaje central muestra las bolsas antes del agua.");
        for (int i = 0; i < 140 && renderer.Sim.Mode == FlightMode.Physics; i++)
            renderer.Sim.AdvancePhysics(.02);
        var centralShip = renderer.Sim;
        Need(centralShip.Mode == FlightMode.Splashed && centralShip.OceanContactTime.HasValue,
            "No se alcanzó el agua con el conjunto de recuperación.");
        await Draw();
        Need(renderer.RecoveryBagMarks.Count == 0, "Se omitió la demora de contacto en el montaje central.");
        var cs = centralShip.RigidBody;
        double site = cs.Position.AngleRadians;
        foreach (var (label, offset) in new[] { ("vertical", 0d), ("lateral", Math.PI / 2), ("invertida", Math.PI) })
        {
            centralShip.RestoreState(centralShip.Time, cs.Position, cs.Velocity, site - Math.PI / 2 + offset,
                FlightMode.Splashed, 0);
            var snapshot = ReadState();
            if (label == "vertical")
            {
                renderer.UsePriorBagMouthForAudit = true;
                var before = await Capture("flotadores-central-antes-base");
                var older = renderer.RecoveryBagMarks.ToArray();
                var projected = CapsuleFrame(centralShip);
                Vector2 nose = Vector2.Up.Rotated(projected.Angle);
                Need(older.Length == 5 && older.All(m => (m.Anchor - projected.Center).Dot(nose) > projected.Size.Y * .40f),
                    "El A/B no ha reproducido la salida anterior junto al morro.");
                renderer.UsePriorBagMouthForAudit = false;
                renderer.UseRoundBagsForAudit = true;
                var round = await Capture("flotadores-central-antes-perfil-bajo");
                renderer.UseRoundBagsForAudit = false;
                var after = await Capture("flotadores-central-" + label);
                Need(Changes(round, after) > 100 && snapshot == ReadState(),
                    "El A/B de perfil bajo no aisló el efecto visual.");
                Need(Changes(before, after) > 100 && snapshot == ReadState(), "El A/B no aisló el dibujo en la misma pose.");
            }
            else
                await Capture("flotadores-central-" + label);
            CheckBase(centralShip, label);
            Need(snapshot == ReadState() && renderer.PartMarks.Count == 3 && centralShip.Vessel.Parts.All(p => p.Attached),
                "La variante visual cambia la pose, el módulo o el escudo del montaje.");
        }
        GD.Print("FLOTADORESBASE OK capsula=True moduloCentral=True vertical=True lateral=True invertida=True tapaVacia=True escudoLibre=True contacto=True mismoEstado=True");

        GD.Print("FLOTADORESPERFILBAJO OK aplanados=True pegados=True encuadre=True mismoEstado=True");

        (Vector2 Center, Vector2 Size, float Angle) CapsuleFrame(FlightSimulator flight)
        {
            var capsule = flight.Vessel.Parts.Single(p => p.Definition.Id == "capsule_small");
            return WorldRenderer.RecoveryFlightFrame(capsule.Rotation,
                renderer.PartMarks.Single(m => m.PartId == capsule.Id).Corners);
        }

        void CheckBase(FlightSimulator flight, string label)
        {
            var frame = CapsuleFrame(flight);
            Vector2 nose = Vector2.Up.Rotated(frame.Angle);
            Vector2 right = Vector2.Right.Rotated(frame.Angle);
            Need(renderer.RecoveryBagMarks.Count == 5 && renderer.RecoveryBagMarks.All(m => m.Inflation == 1
                && (m.Center - m.Anchor).Dot(nose) > 0
                && (m.Anchor - frame.Center).Dot(nose) / frame.Size.Y is >= -.43f and <= -.41f
                && m.LowestLocalY / frame.Size.Y > -.47f
                && m.HalfHeight / frame.Size.Y <= .061f
                && m.HalfHeight < m.HalfWidth * .45f
                && (m.Center - m.Anchor).Length() <= frame.Size.Y * .080f + frame.Size.X * .04f
                && Mathf.Abs((m.Center - frame.Center).Dot(right)) + m.HalfWidth <= frame.Size.X * .575f),
                "El flotador no sale del faldón de la base o invade el escudo: " + label);
        }
    }
}
