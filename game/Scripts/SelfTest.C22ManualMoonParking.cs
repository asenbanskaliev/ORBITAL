using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Numerics;
using Ors.Core.Parts;
using Ors.Core.Physics;

namespace Ors.Game;

public partial class Main
{
    private async Task C22ProbeManualMoonParking(SceneTree tree, FlightSimulator flight, PartInstance[] crewStack, double isp)
    {
        const double targetAltitude = 16_000;
        const double minimumPeriapsis = 8_000;
        const double minimumReserve = 450;
        int expectedAttached = System.Environment.GetEnvironmentVariable("ORS_CI_MOON_EARTH_THIRD_CHUTE") == "1" ? 10 : 9;
        var moon = flight.CurrentBody;
        double launchFuel = flight.Vessel.FuelMass;
        Key? turn = null, throttle = null;

        static void SetKey(ref Key? held, Key? next)
        {
            if (held == next) return;
            if (held is Key released) C22Press(released, false);
            if (next is Key pressed) C22Press(pressed, true);
            held = next;
        }
        void CheckShip()
        {
            C22RequireFlight(_sim == flight && _hud.Sim == flight && flight.CurrentBody == moon
                && flight.Mode != FlightMode.Destroyed && !flight.Sandbox.Any && !Piloting
                && flight.Vessel.ActiveStageIndex == 1 && crewStack.Length == expectedAttached
                && flight.Vessel.Parts.Count(part => part.Attached) == crewStack.Length
                && crewStack.All(part => part.Attached && part.Integrity > 0),
                $"Cambió la nave, se desprendieron piezas o se perdio el mando: {C22RepeatState(flight)}");
        }
        double Steer(Vec2d vector)
        {
            var rigid = flight.RigidBody;
            double error = MathUtil.NormalizeAngle(vector.AngleRadians - Math.PI / 2.0 - rigid.Angle);
            double predict = error - 0.45 * rigid.AngularVelocity;
            SetKey(ref turn, predict > 0.016 ? Key.A : predict < -0.016 ? Key.D : null);
            return error;
        }
        void Request(double command)
        {
            SetKey(ref throttle, flight.Throttle < command - 0.009 ? Key.W
                : flight.Throttle > command + 0.009 || command == 0 && flight.Throttle > 0 ? Key.S : null);
        }
        double FullAcceleration()
            => flight.Vessel.ActiveThrust * MathUtil.G0 / flight.RigidBody.Mass;
        double ApoAltitude()
            => (flight.CurrentOrbit?.Apoapsis ?? double.NaN) - moon.Radius;
        bool GoodOrbit()
            => flight.CurrentOrbit is { IsClosed: true } orbit && orbit.Periapsis >= moon.Radius + minimumPeriapsis
                && orbit.Apoapsis <= moon.Radius + 40_000;

        CheckShip();
        C22RequireFlight(moon.CodeName == "Moon" && flight.Mode == FlightMode.Landed && Math.Abs(flight.Altitude) < 0.01 && Warp.Index == 0,
            "No se parte del alunizaje real y en tiempo normal");
        try
        {
            await C22Hold(this, tree, Key.S, 80);
            await C22Hold(this, tree, Key.W, 45);
            C22RequireFlight(flight.Mode == FlightMode.Landed && flight.Throttle is >= 0.50 and <= 0.72,
                "W no preparo el empuje del despegue lunar");
            double launchTime = flight.Time;
            C22TapFlightKey(Key.Enter);
            CheckShip();
            C22RequireFlight(flight.Mode == FlightMode.Physics && crewStack.Count(part => part.EngineOn
                && part.StageIndex == 1 && part.Definition.Id == "engine_kolibri") == 2,
                "Enter no despegó con los dos motores de la etapa real");
            GD.Print(FormattableString.Invariant($"MOONMANUALTST LIFTOFF OK body=Moon t={launchTime:F3} fuel={launchFuel:F3}"));

            if (System.Environment.GetEnvironmentVariable("ORS_CI_ATLAS_STOCK_CAPTURE") is string capturePath)
            {
                await CaptureAtlasAfterNaturalLiftoff(tree, flight, capturePath);
                return;
            }

            // Ascenso casi radial. Se estima el pequeño impulso aún por aplicar
            // mientras S baja el mando; no se escribe posición ni velocidad.
            bool cut = false;
            for (int frames = 0; frames < 4800 && flight.Mode == FlightMode.Physics; frames++)
            {
                CheckShip();
                var rigid = flight.RigidBody;
                double remainingThrust = FullAcceleration() * flight.Throttle * flight.Throttle / (2 * 0.8);
                double coastSpeed = Math.Max(0, flight.VerticalSpeed) + remainingThrust;
                double invRadius = 1.0 / rigid.Position.Magnitude - coastSpeed * coastSpeed / (2 * moon.Mass);
                double estimatedApo = invRadius > 0 ? 1.0 / invRadius - moon.Radius : double.PositiveInfinity;
                cut |= estimatedApo >= targetAltitude;
                double tilt = Steer(rigid.Position.Normalized);
                Request(!cut && Math.Abs(tilt) < 0.22 ? 0.64 : 0);
                if (cut && flight.Throttle == 0) break;
                await C22Wait(tree, 1);
            }
            SetKey(ref throttle, null);
            C22RequireFlight(flight.Mode == FlightMode.Physics && cut && flight.Throttle == 0
                && flight.VerticalSpeed > 0 && ApoAltitude() is >= 14_000 and <= 18_000,
                $"No hubo ascenso manual a un apoapsis lunar bajo: apo={ApoAltitude():F3}; {C22RepeatState(flight)}");
            GD.Print(FormattableString.Invariant(
                $"MOONMANUALTST COAST OK apo={ApoAltitude():F3} height={flight.AltitudeAboveSeaLevel:F3} fuel={flight.Vessel.FuelMass:F3}"));

            // Costa sin motor y giro al horizonte usando A/D antes del apoapsis.
            for (int frames = 0; frames < 18000 && flight.VerticalSpeed > 6 && flight.Mode == FlightMode.Physics; frames++)
            {
                CheckShip();
                Steer(flight.RigidBody.Position.Normalized.Perpendicular);
                await C22Wait(tree, 1);
            }
            C22RequireFlight(flight.Mode == FlightMode.Physics && flight.AltitudeAboveSeaLevel is >= 13_000 and <= 18_000
                && flight.VerticalSpeed is >= -6 and <= 6 && flight.Throttle == 0,
                $"No hubo giro y costa cerca del apoapsis sin empuje: {C22RepeatState(flight)}");

            bool orbitAcquired = false;
            for (int frames = 0; frames < 6000 && flight.Mode == FlightMode.Physics; frames++)
            {
                CheckShip();
                var rigid = flight.RigidBody;
                Vec2d up = rigid.Position.Normalized;
                Vec2d east = up.Perpendicular;
                double radius = rigid.Position.Magnitude;
                double cross = Vec2d.Dot(rigid.Velocity, east);
                double circular = Math.Sqrt(moon.Mass / radius);
                double radial = Math.Clamp(moon.GravityAtRadius(radius) - cross * cross / radius - 0.5 * flight.VerticalSpeed, -3, 3);
                double forward = Math.Clamp(0.55 * (circular - cross), 0, 0.80 * FullAcceleration());
                Vec2d demand = east * Math.Max(0.05, forward) + up * radial;
                double tilt = Steer(demand);
                orbitAcquired |= GoodOrbit();
                Request(!orbitAcquired && Math.Abs(tilt) < 0.17 && FullAcceleration() > 0
                    ? Math.Clamp(demand.Magnitude / FullAcceleration(), 0, 0.88) : 0);
                if (frames % 600 == 0)
                    GD.Print(FormattableString.Invariant(
                        $"MOONMANUALTST BURN h={flight.AltitudeAboveSeaLevel:F3} vr={flight.VerticalSpeed:F3} vt={cross:F3} vc={circular:F3} tilt={tilt:F3} fuel={flight.Vessel.FuelMass:F3}"));
                if (orbitAcquired && flight.Throttle == 0) break;
                await C22Wait(tree, 1);
            }
            SetKey(ref turn, null);
            SetKey(ref throttle, null);
            C22RequireFlight(orbitAcquired && GoodOrbit() && flight.Throttle == 0,
                $"No se cerró la órbita con los controles sin piloto: {C22RepeatState(flight)}");
            double priorTime = flight.Time;
            for (int frame = 0; frame < 60; frame++)
            {
                await C22Wait(tree, 1);
                CheckShip();
                C22RequireFlight(flight.Mode == FlightMode.Physics && GoodOrbit() && flight.Throttle == 0,
                    "La órbita manual no se sostuvo sin más empuje");
            }
            double fuel = flight.Vessel.FuelMass;
            double dry = flight.Vessel.TotalMass - fuel;
            double reserve = isp * MathUtil.G0 * Math.Log(flight.Vessel.TotalMass / dry);
            var orbit = flight.CurrentOrbit!;
            GD.Print(FormattableString.Invariant(
                $"MOONMANUALTST PARKING BUDGET peri={orbit.Periapsis - moon.Radius:F3} apo={orbit.Apoapsis - moon.Radius:F3} fuel={fuel:F3} dry={dry:F3} dv={reserve:F3} minimum={minimumReserve:F0}"));
            C22RequireFlight(double.IsFinite(reserve) && reserve >= minimumReserve && fuel < launchFuel
                && flight.Time > priorTime && GoodOrbit(),
                "La órbita no retuvo la reserva de salida solicitada");
            GD.Print(FormattableString.Invariant(
                $"MOONMANUALTST PARKING OK body=Moon peri={orbit.Periapsis - moon.Radius:F3} apo={orbit.Apoapsis - moon.Radius:F3} fuel={fuel:F3} dv={reserve:F3} parts={expectedAttached}"));
            C22PracticeJourneyHint("MoonParking", "M: verifica trayectoria a Tierra.", "M: check the path to Earth.");
            if (System.Environment.GetEnvironmentVariable("ORS_CI_MOON_EARTH_FROM_PARKING") == "1")
                await C22ProbeEarthApproachFromManualParking(tree, flight, crewStack, orbit, reserve);
        }
        finally
        {
            SetKey(ref turn, null);
            SetKey(ref throttle, null);
        }
    }
}
