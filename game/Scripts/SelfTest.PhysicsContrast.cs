using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.Text;
using Ors.Core.World;

namespace Ors.Game;

// Escenarios controlados del videojuego. No representan una maniobra externa,
// una misión ganada ni una comparación ejecutada contra otro programa.
public partial class Main
{
    internal static async void StartPhysicsContrastSelfTest()
    {
        try
        {
            Editor.C22ValidateProfile(fresh: true);
            var tree = (SceneTree)Engine.GetMainLoop();
            await C22Wait(tree, 3);
            var scene = tree.CurrentScene as Main ?? throw new InvalidOperationException("Falta escena de vuelo.");
            scene.SetProcess(false);
            await scene.RunPhysicsContrasts(tree);
            GD.Print("PHYSICSCONTRAST OK");
            tree.Quit();
        }
        catch (Exception error)
        {
            GD.PrintErr("PHYSICSCONTRAST FAIL " + error);
            SelfTest.Quit(1);
        }
    }

    private async Task RunPhysicsContrasts(SceneTree tree)
    {
        var earth = _system.Require("Earth");
        var moon = _system.Require("Moon");
        string profile = System.Environment.GetEnvironmentVariable("ORS_CI_C22_PROFILE")!;
        try
        {
            CheckAirless(moon, earth);
            CheckShieldPair(earth);
            await CheckMatchedContacts(tree, profile, earth);
        }
        finally
        {
            GameFlow.ResetUserDataDir();
        }
    }

    private void CheckAirless(CelestialBody moon, CelestialBody earth)
    {
        var moonCase = ChuteDrop(moon, C22DryAngle(_system, moon), 900, 45);
        var earthCase = ChuteDrop(earth, C22DryAngle(_system, earth), 900, 45);
        Publish(moonCase);
        C22RequireFlight(moon.Atmosphere is null && moonCase.AirDensity == 0.0 && !moon.HasWater,
            "El control lunar no es un cuerpo sin atmósfera ni agua.");
        C22TapFlightKey(Key.F);
        C22RequireFlight(_hud.MessageText.Contains("no tiene atmósfera", StringComparison.Ordinal)
            && moonCase.Vessel.DeployedParachuteArea == 0, "F no rechazó el paracaídas en vacío con el aviso real.");
        double lunarBefore = moonCase.VerticalSpeed;
        moonCase.AdvancePhysics(0.50);
        C22RequireFlight(moonCase.Mode == FlightMode.Physics && moonCase.VerticalSpeed < lunarBefore
            && moonCase.PeakTemperature == 0 && moonCase.AirDensity == 0,
            "La caída lunar no mostró la aceleración con aire y calentamiento nulos.");

        Publish(earthCase);
        C22TapFlightKey(Key.F);
        C22RequireFlight(earthCase.AirDensity > 0 && earthCase.Vessel.DeployedParachuteArea > 0
            && _hud.MessageText.Contains("Paracaidas desplegados", StringComparison.Ordinal),
            "El control terrestre con la misma nave y mando no abrió el paracaídas.");
        GD.Print(FormattableString.Invariant(
            $"PHYSICSCONTRAST MOON OK density={moonCase.AirDensity:F3} v_before={lunarBefore:F3} v_after={moonCase.VerticalSpeed:F3} heat={moonCase.PeakTemperature:F3} warning=true earth_chute=true"));
    }

    private void CheckShieldPair(CelestialBody earth)
    {
        // Mismo banco de entrada que ThermalTests; la pieza adicional altera
        // inevitablemente la masa/geometría. No aísla sólo el material.
        var bare = ThermalFixture(earth, false);
        var guarded = ThermalFixture(earth, true);
        C22RequireFlight(bare.RigidBody.Position == guarded.RigidBody.Position
            && bare.RigidBody.Velocity == guarded.RigidBody.Velocity
            && bare.AirDensity == guarded.AirDensity && bare.AirDensity > 0,
            "La pareja térmica no comparte el estado de entrada.");
        var bareCapsule = bare.Vessel.Parts.Single(p => p.Definition.Id == "capsule_small");
        var guardedCapsule = guarded.Vessel.Parts.Single(p => p.Definition.Id == "capsule_small");
        double barePeak = 0, guardedPeak = 0;
        bool partial = false;
        int n = 0;
        for (; n < 2000 && bare.Mode != FlightMode.Destroyed; n++)
        {
            bare.AdvancePhysics(0.02);
            guarded.AdvancePhysics(0.02);
            partial |= bare.Vessel.BurnedOffCount > 0 && bare.Mode != FlightMode.Destroyed;
            barePeak = Math.Max(barePeak, bareCapsule.Temperature);
            guardedPeak = Math.Max(guardedPeak, guardedCapsule.Temperature);
        }
        C22RequireFlight(partial && bare.Mode == FlightMode.Destroyed && bare.OverheatedPart is not null
            && guarded.Mode == FlightMode.Physics && guardedCapsule.Attached
            && barePeak > guardedPeak && guarded.PeakTemperature > 200,
            $"La comparación térmica no discriminó: {bare.Mode}/{guarded.Mode} cápsula={barePeak:F1}/{guardedPeak:F1}, t={n*.02:F2}.");
        Publish(bare);
        string telemetry = _hud.MeasureTelemetry().Text;
        C22RequireFlight(telemetry.Contains(bare.OverheatedPart!.Definition.DisplayName, StringComparison.Ordinal),
            "El HUD no publicó qué pieza térmica se perdió.");
        GD.Print(FormattableString.Invariant(
            $"PHYSICSCONTRAST SHIELD OK t={n*.02:F2} bare={bare.Mode} protected={guarded.Mode} capsule_bare={barePeak:F1} capsule_protected={guardedPeak:F1} shielded_peak={guarded.PeakTemperature:F1} bare_partial={partial} hud=true"));
    }

    private async Task CheckMatchedContacts(SceneTree tree, string profile, CelestialBody earth)
    {
        double wet = C22WaterAngle(_system, earth);
        // El mar es plano. Selecciona también en tierra un intervalo local
        // casi plano antes de soltar la nave, no un impacto a posteriori.
        double dry = double.NaN, dryRelief = double.PositiveInfinity;
        for (int i = 0; i < 2048; i++)
        {
            double angle = i * Math.Tau / 2048;
            double low = double.PositiveInfinity, high = double.NegativeInfinity;
            bool dryWindow = true;
            for (int j = -4; j <= 4; j++)
            {
                double point = angle + j * 0.00005;
                dryWindow &= !_system.IsWaterAt(earth, point);
                double height = _system.SurfaceRadiusAt(earth, point);
                low = Math.Min(low, height);
                high = Math.Max(high, height);
            }
            if (dryWindow && high - low < dryRelief)
            {
                dry = angle;
                dryRelief = high - low;
            }
        }
        C22RequireFlight(double.IsFinite(dry) && dryRelief < 0.03 && double.IsFinite(wet)
            && !_system.IsWaterAt(earth, dry) && _system.IsWaterAt(earth, wet),
            $"No se aislaron tierra casi plana y agua (variación seca={dryRelief:F3}).");
        GD.Print(FormattableString.Invariant($"PHYSICSCONTRAST SURFACE dry_relief={dryRelief:F5}"));
        double dryImpact = await Contact(dry, "dry", FlightMode.Landed, "hud.telemetry.mode.landed");
        double wetImpact = await Contact(wet, "water", FlightMode.Splashed, "hud.telemetry.mode.splashed");
        C22RequireFlight(Math.Abs(dryImpact - wetImpact) < 0.15,
            $"Los dos contactos no son comparables: seco={dryImpact:F3} agua={wetImpact:F3}.");

        async Task<double> Contact(double angle, string subfolder, FlightMode mode, string modeKey)
        {
            string path = Directory.CreateDirectory(Path.Combine(profile, subfolder)).FullName;
            GameFlow.UseUserDataDir(path);
            var sample = ChuteDrop(earth, angle, 0.75, 1.50);
            // Igual entrada respecto de cada superficie. Una velocidad
            // puramente radial en el marco inercial no cumple ese control.
            sample.RigidBody.Velocity += CoRotation.VelocityAt(earth, sample.RigidBody.Position);
            Publish(sample);
            for (int step = 0; step < 100 && sample.Mode == FlightMode.Physics; step++)
                sample.AdvancePhysics(0.02);
            double impact = sample.LastImpactSpeed;
            AnnounceFlightEvents();
            bool distinctMotion = mode == FlightMode.Landed
                ? sample.RigidBody.Velocity == Vec2d.Zero
                : (sample.RigidBody.Velocity - CoRotation.VelocityAt(earth, sample.RigidBody.Position)).Magnitude > 0;
            C22RequireFlight(distinctMotion && sample.Mode == mode && impact > 0 && impact <= 5 && sample.Vessel.Parts.All(p => p.Attached)
                && _hud.MeasureTelemetry().Text.Contains(Localization.Get(modeKey), StringComparison.Ordinal),
                $"Contacto {subfolder} inesperado: {sample.Mode}, impacto={impact:F3}.");
            C22RequireFlight(!File.Exists(GameFlow.SavePath) && !File.Exists(GameFlow.CareerPath)
                && !sample.LandingPaid, "Se escribió un premio o una partida antes de F5.");

            C22TapFlightKey(Key.F5);
            await C22Wait(tree, 1);
            C22RequireFlight(File.Exists(GameFlow.SavePath) && !File.Exists(GameFlow.CareerPath),
                $"F5 no persistió el contacto de {subfolder} o tocó la carrera.");
            var saved = FleetSaveService.LoadFile(GameFlow.SavePath, _system, out bool backup, out _).Single();
            C22RequireFlight(!backup && saved.Mode == mode && !saved.LandingPaid
                && saved.Vessel.Parts.Count(p => p.Attached) == sample.Vessel.Parts.Count(p => p.Attached),
                $"La recarga no conserva el estado exacto de {subfolder}: {saved.Mode}.");
            GD.Print(FormattableString.Invariant(
                $"PHYSICSCONTRAST CONTACT {subfolder} OK mode={mode} impact={impact:F3} saved={saved.Mode} paid=false hud=true"));
            return impact;
        }
    }

    private FlightSimulator ChuteDrop(CelestialBody body, double angle, double agl, double descending)
    {
        var vessel = new Vessel("Banco de contacto");
        vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
        vessel.AddPart(PartCatalog.Require("parachute_2x1"), 0, 2);
        double surface = _system.SurfaceRadiusAt(body, angle);
        var sim = new FlightSimulator(_system, vessel, body, new OrbitalState(0,
            Vec2d.FromAngle(angle, surface + agl), Vec2d.FromAngle(angle, -descending)));
        sim.RigidBody.Angle = angle - Math.PI / 2;
        return sim;
    }

    private FlightSimulator ThermalFixture(CelestialBody body, bool withShield)
    {
        var vessel = new Vessel(withShield ? "Banco protegido" : "Banco abierto");
        int front = withShield ? 1 : 0;
        if (withShield)
            vessel.AddPart(PartCatalog.Require("heat_shield_2x1"), 0, 0);
        vessel.AddPart(PartCatalog.Require("tank_2x4"), 0, front);
        vessel.AddPart(PartCatalog.Require("capsule_small"), 0, front + 4);
        var sim = new FlightSimulator(_system, vessel, body, new OrbitalState(0,
            new Vec2d(body.Radius + 20_000, 0), new Vec2d(0, -1200)));
        sim.RigidBody.Angle = 0.0;
        return sim;
    }

    private void Publish(FlightSimulator sim)
        => ApplyLoadedFlight(new LoadedSave(new List<FlightSimulator> { sim },
            _system, _world, null, 0, GameFlow.Tutorials));
}
