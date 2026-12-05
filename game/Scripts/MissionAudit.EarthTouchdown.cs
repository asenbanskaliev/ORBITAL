using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Numerics;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.Text;
using Ors.Core.World;

namespace Ors.Game;

public partial class Main
{
    private async Task C22ProbeEarthTouchdown(SceneTree tree, FlightSimulator flight, CelestialBody earth, PartInstance[] crewStack)
    {
        int expectedChutes = System.Environment.GetEnvironmentVariable("ORS_CI_MOON_EARTH_THIRD_CHUTE") == "1" ? 3 : 2;
        int expectedCapsule = expectedChutes + 2;
        double expectedArea = 6 * expectedChutes;
        Vessel ship = flight.Vessel;
        var discarded = crewStack.Where(part => part.StageIndex == 1).ToArray();
        var capsule = crewStack.Where(part => part.StageIndex == 2).ToArray();
        var shield = capsule.Single(part => part.Definition.Id == "heat_shield_2x1");
        var chutes = capsule.Where(part => part.Definition.HasParachute).ToArray();
        var command = capsule.Single(part => part.Definition.Id == "capsule_small");
        Key? turn = null;
        var routeClock = System.Diagnostics.Stopwatch.StartNew();
        double lastProgress = double.NegativeInfinity;
        void Progress(string phase, int frames, bool force = false)
        {
            if (_missionMouse is null || (!force && routeClock.Elapsed.TotalSeconds - lastProgress < 8))
                return;
            lastProgress = routeClock.Elapsed.TotalSeconds;
            GD.Print(FormattableString.Invariant(
                $"MOONROUNDTRIPTST PROGRESS fase={phase} fotograma={frames} relojReal={lastProgress:F1}s tSim={flight.Time:F3} h={flight.AltitudeAboveSeaLevel:F3} vs={flight.VerticalSpeed:F3} warp={Warp.Index} modo={flight.Mode} etapa={ship.ActiveStageIndex} mapa={_renderer.MapMode}"));
        }

        void Guard(int currentStage, PartInstance[] retained)
        {
            C22RequireFlight(_sim == flight && _hud.Sim == flight && ReferenceEquals(flight.Vessel, ship)
                && flight.CurrentBody == earth && !flight.Sandbox.Any && !Piloting
                && ship.ActiveStageIndex == currentStage && flight.Mode != FlightMode.Destroyed
                && ship.Parts.Count(part => part.Attached) == retained.Length
                && retained.All(part => part.Attached && part.Integrity > 0),
                $"Cambió la nave, se desprendieron piezas o se perdio el mando: {C22RepeatState(flight)} destr={flight.LastDestruction}");
        }
        double Steer(Vec2d localNose)
        {
            var body = flight.RigidBody;
            double error = MathUtil.NormalizeAngle(localNose.AngleRadians - Math.PI / 2 - body.Angle);
            double predict = error - 0.45 * body.AngularVelocity;
            Key? next = predict > 0.007 ? Key.A : predict < -0.007 ? Key.D : null;
            if (next != turn)
            {
                if (turn is Key released) C22MissionPress(released, false);
                if (next is Key pressed) C22MissionPress(pressed, true);
                turn = next;
            }
            return error;
        }
        void ReleaseTurn()
        {
            if (turn is Key held) C22MissionPress(held, false);
            turn = null;
        }
        async Task CoastHigh()
        {
            ReleaseTurn();
            Progress("costa-inicio", 0, force: true);
            int initialWarp = Warp.Index;
            // Los siete escalones pasan por el botón + real del mapa. El
            // juego decide cuáles están disponibles y limita el salto cerca de Tierra.
            for (int i = 0; i < 7; i++) await C22MissionTap(tree, Key.T);
            Progress("costa-reloj-aplicado", 0, force: true);
            if (_missionMouse is not null && Warp.Index == initialWarp)
                GD.Print("MOONROUNDTRIPTST PROGRESS fase=costa-sin-aumento el-juego-conserva-el-limite");
            for (int frames = 0; frames < 60000; frames++)
            {
                Guard(2, capsule);
                Progress("costa-hacia-tierra", frames);
                if (flight.VerticalSpeed < 0 && flight.AltitudeAboveSeaLevel <= 120_000) break;
                await C22MissionWait(tree, 1);
            }
            await C22MissionTap(tree, Key.R);
            await C22MissionWait(tree, 2);
            Progress("costa-tiempo-real", 0, force: true);
            C22RequireFlight(Warp.Index == 0 && flight.Mode == FlightMode.Physics && flight.AltitudeAboveSeaLevel
                is > 60_000 and <= 120_000 && flight.VerticalSpeed < 0,
                $"La costa no termino en vuelo fisico por encima de la atmosfera: {C22RepeatState(flight)}");
        }

        Guard(1, crewStack);
        C22RequireFlight(capsule.Length == expectedCapsule && discarded.Length == 5 && chutes.Length == expectedChutes
            && chutes.Count(chute => chute.Rotation == 1) == 2
            && chutes.Count(chute => chute.Rotation == 0) == expectedChutes - 2
            && chutes.All(chute => !chute.ParachuteDeployed)
            && flight.Mode == FlightMode.Physics && Warp.Index == 0 && flight.Throttle == 0
            && flight.AltitudeAboveSeaLevel > 150_000,
            "No se recibio una aproximacion limpia con la capsula original");
        try
        {
            Progress("alinear-antes-de-separar", 0, force: true);
            double error = Steer(flight.RigidBody.Position.Normalized);
            for (int frames = 0; frames < 3000 && Math.Abs(error) > 0.015; frames++)
            {
                Guard(1, crewStack);
                Progress("alineacion-capsula", frames);
                await C22MissionWait(tree, 1);
                error = Steer(flight.RigidBody.Position.Normalized);
            }
            C22RequireFlight(Math.Abs(error) <= 0.015, "A/D no alineo la separacion radial lejos de la atmosfera");
            ReleaseTurn();
            Progress("separar-capsula", 0, force: true);
            await C22MissionTap(tree, Key.Space);
            await C22MissionWait(tree, 2);
            Guard(2, capsule);
            double peri = (flight.CurrentOrbit?.Periapsis ?? double.NaN) - earth.Radius;
            var shadow = ThermalModel.ExposureFractions(ship, -Vec2d.Up);
            C22RequireFlight(discarded.All(part => !part.Attached) && !ship.HasReachableFuel && ship.FuelMass == 0
                && flight.Throttle == 0 && peri is >= 9_000 and < 26_000
                && Math.Abs(C22Shadow(shield, shadow) - 1) < 1e-8 && C22Shadow(command, shadow) < 1e-8
                && chutes.All(part => C22Shadow(part, shadow) < 1e-8),
                "Espacio no dejo la capsula seca con todas las campanas geometricamente protegidas");
            GD.Print(FormattableString.Invariant(
                $"MOONROUNDTRIPTST CAPSULE SEPARATION OK sameFlight=True retained={expectedCapsule} detached=5 peri={peri:F3} fuel=0 shieldedChutes={expectedChutes}"));
            await CoastHigh();

            int entries = 0;
            bool within = false;
            bool opened = false;
            bool fullChutes = false;
            bool shieldSeen = false;
            double[] thermalPeak = new double[capsule.Length];
            for (int frames = 0; frames < 245000 && flight.Mode == FlightMode.Physics; frames++)
            {
                Guard(2, capsule);
                Progress("entrada-o-paso", frames);
                var rigid = flight.RigidBody;
                Vec2d air = CoRotation.AirRelativeVelocity(earth, rigid.Position, rigid.Velocity);
                double speed = air.Magnitude;
                double tilt = Steer(speed > 0.2 ? -air : rigid.Position.Normalized);
                double height = flight.AltitudeAboveSeaLevel;
                bool inAir = earth.IsInsideAtmosphere(rigid.Position) && flight.AirDensity > 0;
                for (int i = 0; i < capsule.Length; i++)
                    thermalPeak[i] = Math.Max(thermalPeak[i], capsule[i].Temperature);
                if (inAir && !within)
                {
                    entries++;
                    C22RequireFlight(entries <= 10 && flight.VerticalSpeed < 0,
                        "Traza de entrada atmosferica inesperada o fuera del limite de diez");

                    string mark = entries == 1 ? "ATMOSPHERE OK" : "ATMOSPHERE PASS";
                    GD.Print(FormattableString.Invariant(
                        $"MOONROUNDTRIPTST {mark} pass={entries} height={height:F3} density={flight.AirDensity:E6} airspeed={speed:F3} tilt={tilt:F4}"));
                }
                if (inAir && speed > 1_000 && shield.Temperature > 200 && Math.Abs(tilt) < 0.035)
                {
                    double[] liveShadow = ThermalModel.ExposureFractions(ship, air.Normalized.Rotate(-rigid.Angle));
                    shieldSeen |= C22Shadow(shield, liveShadow) > 0.95
                        && chutes.All(part => C22Shadow(part, liveShadow) < 0.17);
                }
                within = inAir;
                if (!opened && inAir && flight.VerticalSpeed < 0 && flight.Altitude <= 2_250
                    && ParachuteRules.CanDeploy(flight).CanDeploy)
                {
                    C22RequireFlight(entries > 0 && shieldSeen, "No se vio reentrada con el escudo al frente antes de F");

                    await C22MissionTap(tree, Key.F);
                    opened = chutes.All(part => part.ParachuteDeployed);
                    C22RequireFlight(opened && C22Near(ship.DeployedParachuteArea, expectedArea),
                        "F no abrio las todas las campanas reales");
                    string chuteMark = expectedChutes == 3 ? "THREE CHUTES OK" : "TWO CHUTES OK";
                    GD.Print(FormattableString.Invariant(
                        $"MOONROUNDTRIPTST {chuteMark} height={flight.Altitude:F3} airspeed={speed:F3} area={ship.DeployedParachuteArea:F1}"));
                }
                if (!fullChutes && opened && ParachuteRules.PhaseOf(flight) == ParachutePhase.Full
                    && C22Near(ParachuteRules.EffectiveDeployedArea(flight), expectedArea))
                {
                    fullChutes = true;
                    GD.Print(FormattableString.Invariant(
                        $"MOONROUNDTRIPTST FULL CHUTES OK count={expectedChutes} area={expectedArea:F1}"));
                }
                if (frames % 2400 == 0 || flight.Altitude < 35 && frames % 60 == 0)
                    GD.Print(FormattableString.Invariant(
                        $"MOONROUNDTRIPTST DESCENT pass={entries} h={height:F3} vs={flight.VerticalSpeed:F3} speed={speed:F3} tilt={tilt:F4} heat={flight.PeakTemperature:F1}"));
                if (!inAir && entries > 0 && !opened && height > 80_000 && flight.VerticalSpeed > 0
                    && flight.CurrentOrbit is { IsClosed: true } projected
                    && projected.Apoapsis > earth.Radius + 145_000)
                    await CoastHigh();
                else
                    await C22MissionWait(tree, 1);
            }
            ReleaseTurn();
            Guard(2, capsule);
            double longitude = MathUtil.PositiveAngle(flight.RigidBody.Position.AngleRadians);
            bool water = _system.IsWaterAt(earth, longitude);
            double impact = flight.LastImpactSpeed;
            double surfaceError = Math.Abs(flight.RigidBody.Position.Magnitude - _system.SurfaceRadiusAt(earth, longitude));
            bool thermalSafe = thermalPeak.Select((peak, i) => peak <= capsule[i].Definition.HeatTolerance
                * Vessel.HeatDetachmentMargin).All(pass => pass);
            string thermal = string.Join(";", capsule.Select((part, i) => FormattableString.Invariant(
                $"{part.Definition.Id}:{thermalPeak[i]:F1}/{part.Definition.HeatTolerance:F0}")));
            GD.Print(FormattableString.Invariant(
                $"MOONROUNDTRIPTST CONTACT CANDIDATE mode={flight.Mode} impact={impact:F3} surfaceError={surfaceError:F6} water={water} passes={entries} opened={opened} full={fullChutes} shieldSeen={shieldSeen} thermal={thermal}"));
            C22RequireFlight(entries > 0 && shieldSeen && thermalSafe && opened && fullChutes
                && flight.Mode == (water ? FlightMode.Splashed : FlightMode.Landed)
                && surfaceError < 0.15 && impact is > 0 and <= 5.2,
                $"No hubo contacto terrestre seguro con todas las campanas: {C22RepeatState(flight)}");
            if (_missionMouse is not null)
                await _missionMouse.View(false);
            await C22MissionWait(tree, 2);
            string modeText = Localization.Get(water ? "hud.telemetry.mode.splashed" : "hud.telemetry.mode.landed");
            Guard(2, capsule);
            C22RequireFlight(flight.Mode == (water ? FlightMode.Splashed : FlightMode.Landed)
                && _hud.FindChildren("*", "Label", true, false).OfType<Label>().Any(label =>
                    label.IsVisibleInTree() && label.Text.Contains(modeText, StringComparison.Ordinal)),
                "El HUD no identificó el contacto terrestre real");
            if (_missionMouse is not null)
                await _missionMouse.Capture("09-amerizaje");

            GD.Print(FormattableString.Invariant(
                $"MOONROUNDTRIPTST EARTH CONTACT OK body=Earth contact={(water ? "water" : "dry")} mode={flight.Mode} impact={impact:F3} parts={expectedCapsule} passes={entries} hud={modeText}"));
        }
        finally
        {
            ReleaseTurn();
        }

        double C22Shadow(PartInstance part, double[] fractions)
        {
            for (int i = 0; i < ship.Parts.Count; i++)
                if (ReferenceEquals(ship.Parts[i], part)) return fractions[i];
            throw new InvalidOperationException("La pieza de la capsula no existe");
        }
    }
}
