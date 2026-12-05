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
                if (turn is Key released) C22Press(released, false);
                if (next is Key pressed) C22Press(pressed, true);
                turn = next;
            }
            return error;
        }
        void ReleaseTurn()
        {
            if (turn is Key held) C22Press(held, false);
            turn = null;
        }
        async Task CoastHigh()
        {
            ReleaseTurn();
            for (int i = 0; i < 7; i++) C22TapFlightKey(Key.T);
            for (int frames = 0; frames < 60000; frames++)
            {
                Guard(2, capsule);
                if (flight.VerticalSpeed < 0 && flight.AltitudeAboveSeaLevel <= 120_000) break;
                await C22Wait(tree, 1);
            }
            C22TapFlightKey(Key.R);
            await C22Wait(tree, 2);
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
            // El centro de masa cambia al desacoplar y una nave aún girando
            // transmite una velocidad tangencial al nuevo centro. No basta
            // atravesar la actitud correcta durante una maniobra de giro.
            double error = Steer(flight.RigidBody.Position.Normalized);
            bool Settled() => Math.Abs(error) <= 0.015 && Math.Abs(flight.RigidBody.AngularVelocity) <= 0.02;
            for (int frames = 0; frames < 3000 && !Settled(); frames++)
            {
                Guard(1, crewStack);
                await C22Wait(tree, 1);
                error = Steer(flight.RigidBody.Position.Normalized);
            }
            C22RequireFlight(Settled(),
                $"A/D no estabilizo el desacople radial: error={error:F5} giro={flight.RigidBody.AngularVelocity:F5}");
            ReleaseTurn();
            var preview = ship.PreviewStageSeparation();
            GD.Print(FormattableString.Invariant(
                $"MOONROUNDTRIPTST SEPARATION BEFORE peri={(flight.CurrentOrbit?.Periapsis ?? double.NaN) - earth.Radius:F3} error={error:F5} giro={flight.RigidBody.AngularVelocity:F5} dv={preview.DeltaV:F5}"));
            C22TapFlightKey(Key.Space);
            await C22Wait(tree, 2);
            Guard(2, capsule);
            double peri = (flight.CurrentOrbit?.Periapsis ?? double.NaN) - earth.Radius;
            var shadow = ThermalModel.ExposureFractions(ship, -Vec2d.Up);
            C22RequireFlight(discarded.All(part => !part.Attached) && !ship.HasReachableFuel && ship.FuelMass == 0
                && flight.Throttle == 0 && peri is >= 9_000 and < 26_000
                && Math.Abs(C22Shadow(shield, shadow) - 1) < 1e-8 && C22Shadow(command, shadow) < 1e-8
                && chutes.All(part => C22Shadow(part, shadow) < 1e-8),
                FormattableString.Invariant($"Separacion: peri={peri:F3} descartadas={discarded.All(part => !part.Attached)} combustible={ship.FuelMass:F6} alcanzable={ship.HasReachableFuel} potencia={flight.Throttle:F6} escudo={C22Shadow(shield, shadow):F6} mando={C22Shadow(command, shadow):F6} campanas={string.Join(",", chutes.Select(part => C22Shadow(part, shadow)))}"));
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

                    C22TapFlightKey(Key.F);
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
                    await C22Wait(tree, 1);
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
            await C22Wait(tree, 2);
            string modeText = Localization.Get(water ? "hud.telemetry.mode.splashed" : "hud.telemetry.mode.landed");
            Guard(2, capsule);
            C22RequireFlight(flight.Mode == (water ? FlightMode.Splashed : FlightMode.Landed)
                && _hud.FindChildren("*", "Label", true, false).OfType<Label>().Any(label =>
                    label.IsVisibleInTree() && label.Text.Contains(modeText, StringComparison.Ordinal)),
                "El HUD no identificó el contacto terrestre real");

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
