using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;

namespace Ors.Game;

public partial class Main
{
    private sealed record C22ReturnWindow(double Time, Vec2d Burn, double EarthPeriapsis, double Score);

    private async Task C22ProbeMoonEarthApproach(SceneTree tree, FlightSimulator flight, PartInstance[] crewStack)
    {
        CelestialBody moon = flight.CurrentBody;
        CelestialBody earth = _system.Find("Earth") ?? throw new InvalidOperationException("No se encontro la Tierra");
        double landedFuel = flight.Vessel.FuelMass;
        void RequireSameStack()
        {
            C22RequireFlight(_sim == flight && _hud.Sim == flight && !flight.Sandbox.Any
                && flight.Mode != FlightMode.Destroyed && flight.Vessel.ActiveStageIndex == 1
                && flight.Vessel.Parts.Count(part => part.Attached) == crewStack.Length && crewStack.Length == 9
                && crewStack.All(part => part.Attached && part.Integrity > 0),
                $"Cambió la nave, se desprendieron piezas o se perdio el mando: {C22RepeatState(flight)}");
        }
        RequireSameStack();
        C22RequireFlight(moon.CodeName == "Moon" && moon.Parent == earth && flight.Mode == FlightMode.Landed,
            "El regreso no partio del alunizaje acreditado");
        await C22Hold(this, tree, Key.S, 80);
        double lunarLiftoff = flight.Time;
        C22TapFlightKey(Key.P);
        C22RequireFlight(flight.Mode == FlightMode.Physics && _guidance is not null,
            "P no activo el piloto normal desde la superficie lunar");
        for (int frames = 0; frames < 95000 && _guidance is not null; frames++)
        {
            RequireSameStack();
            if (frames % 6000 == 0)
                GD.Print(FormattableString.Invariant(
                    $"MOONRETURNTST ASCENT phase={_guidance?.Phase} t={flight.Time:F3} {C22RepeatState(flight)}"));
            await C22Wait(tree, 1);
            C22RequireFlight(flight.CurrentBody == moon, "El ascenso abandonó la Luna sin acreditar orbita de estacionamiento");
        }
        ConicOrbit? parked = flight.CurrentOrbit;
        C22RequireFlight(_guidance is null && flight.Mode == FlightMode.Physics && parked is { IsClosed: true }
            && parked.Periapsis > moon.Radius + 1_000 && parked.Apoapsis < moon.SphereOfInfluence
            && flight.Vessel.FuelMass < landedFuel && flight.Time > lunarLiftoff,
            $"No se confirmo una orbita lunar cerrada desde la superficie: {C22RepeatState(flight)}");
        double isp = crewStack.First(part => part.StageIndex == 1 && part.Definition.IsEngine).Definition.Isp;
        double dry = flight.Vessel.TotalMass - flight.Vessel.FuelMass;
        double available = isp * MathUtil.G0 * Math.Log(flight.Vessel.TotalMass / dry);
        GD.Print(FormattableString.Invariant(
            $"MOONRETURNTST LUNAR PARKING OK peri={parked!.Periapsis - moon.Radius:F3} apo={parked.Apoapsis - moon.Radius:F3} t={flight.Time:F3} fuel={flight.Vessel.FuelMass:F3} dv={available:F3}"));

        // Sólo se pasan estados hipoteticos al mismo predictor que dibuja el mapa.
        // No se aplican esos estados a la nave; las dos quemas usan el teclado.
        C22ReturnWindow? window = C22FindReturnWindow(parked, flight.Time, moon, earth, available);
        C22RequireFlight(window is not null, "El mapa no ofrecio una salida hacia la Tierra con la reserva disponible");
        C22ReturnWindow plan = window!;
        GD.Print(FormattableString.Invariant(
            $"MOONRETURNTST PLAN delay={plan.Time - flight.Time:F3} dv={plan.Burn.Magnitude:F3} earthPeri={plan.EarthPeriapsis:F3}"));
        for (int i = 0; i < 6; i++) C22TapFlightKey(Key.T);
        for (int frames = 0; frames < 16000 && flight.Time < plan.Time - 24; frames++)
        {
            RequireSameStack();
            await C22Wait(tree, 1);
        }
        C22TapFlightKey(Key.R);
        await C22Wait(tree, 2);
        C22RequireFlight(flight.CurrentBody == moon && Warp.Index == 0 && flight.Mode == FlightMode.Physics
            && Math.Abs(flight.Time - plan.Time) < 30, "No se alcanzó la fase de salida por el reloj normal");

        await C22BurnReturnByInput(tree, flight, plan.Burn, plan.Time, RequireSameStack);
        double fuelAfterDeparture = flight.Vessel.FuelMass;
        double departureTime = flight.Time;
        if (!_renderer.MapMode) C22TapFlightKey(Key.M);
        for (int i = 0; i < 240 && !(_prediction?.Any(segment =>
            segment.Body == moon && segment.NextBody == earth) ?? false); i++)
            await C22Wait(tree, 1);
        var mapEarth = _prediction?.FirstOrDefault(segment => segment.Body == earth);
        C22RequireFlight(_renderer.MapMode && flight.CurrentBody == moon && flight.CurrentOrbit is { IsEscaping: true }
            && (_prediction?.Any(segment => segment.Body == moon && segment.NextBody == earth) ?? false)
            && mapEarth is not null && mapEarth.Orbit.IsClosed
            && mapEarth.Orbit.Periapsis < earth.Radius + 650_000,
            $"La quema normal no dejo una salida hacia la Tierra en el mapa: {C22RepeatState(flight)}");
        GD.Print(FormattableString.Invariant(
            $"MOONRETURNTST MAP DEPARTURE OK next=Earth predictedPeri={mapEarth!.Orbit.Periapsis - earth.Radius:F3} fuel={fuelAfterDeparture:F3}"));
        // Ya se comprobo el trazo visible: se cierra durante la costa para no
        // lanzar miles de pronosticos redundantes de la misma trayectoria.
        C22TapFlightKey(Key.M);
        for (int i = 0; i < 9; i++) C22TapFlightKey(Key.T);
        for (int frames = 0; frames < 20000 && flight.CurrentBody == moon; frames++)
        {
            RequireSameStack();
            await C22Wait(tree, 1);
        }
        C22TapFlightKey(Key.R);
        await C22Wait(tree, 2);
        RequireSameStack();
        C22RequireFlight(flight.CurrentBody == earth && flight.Time > departureTime
            && flight.RigidBody.Position.Magnitude < earth.SphereOfInfluence
            && flight.AltitudeAboveSeaLevel > earth.AtmosphereHeight && flight.VerticalSpeed < 0
            && flight.CurrentOrbit is { IsClosed: true },
            $"No hubo transicion fisica Luna→Tierra en descenso: body={flight.CurrentBody.CodeName}; {C22RepeatState(flight)}");
        GD.Print(FormattableString.Invariant(
            $"MOONRETURNTST EARTH SOI OK body=Earth radius={flight.RigidBody.Position.Magnitude:F3} soi={earth.SphereOfInfluence:F3} t={flight.Time:F3}"));

        const double goalAltitude = 18_000;
        double PeriAltitude() => (flight.CurrentOrbit?.Periapsis ?? double.NaN) - earth.Radius;
        if (PeriAltitude() is not (>= 13_000 and <= 23_000))
        {
            // Una sola correccion transversal (otra entrada normal W/S/A/D).
            // Para ese radio/velocidad radial, ajusta la componente tangencial
            // hasta que el indicador de periapsis marque la ventana seleccionada.
            Vec2d p = flight.RigidBody.Position;
            Vec2d v = flight.RigidBody.Velocity;
            Vec2d up = p.Normalized;
            Vec2d sideways = up.Perpendicular;
            double radial = Vec2d.Dot(v, up);
            double cross = Vec2d.Dot(v, sideways);
            double sign = Math.Sign(cross);
            double lo = 1, hi = Math.Abs(cross) + 100;
            for (int i = 0; i < 48; i++)
            {
                double trial = (lo + hi) / 2;
                var fit = ConicOrbit.TryCreate(new OrbitalState(flight.Time, p, up * radial + sideways * (sign * trial)), earth.Mass);
                if (fit is not null && fit.Periapsis > earth.Radius + goalAltitude) hi = trial;
                else lo = trial;
            }
            Vec2d trim = sideways * (sign * (lo + hi) * 0.5 - cross);
            C22RequireFlight(trim.Magnitude is > 0.1 and < 95, "La correccion necesaria no es una maniobra pequena");
            GD.Print(FormattableString.Invariant($"MOONRETURNTST TRIM before={PeriAltitude():F3} dv={trim.Magnitude:F3}"));
            await C22BurnReturnByInput(tree, flight, trim, flight.Time, RequireSameStack);
        }
        await C22Wait(tree, 60);
        RequireSameStack();
        double actualPeri = PeriAltitude();
        C22RequireFlight(flight.CurrentBody == earth && flight.CurrentOrbit is { IsClosed: true }
            && flight.AltitudeAboveSeaLevel > earth.AtmosphereHeight && flight.VerticalSpeed < 0
            && actualPeri is >= 10_000 and <= 25_000 && actualPeri < earth.AtmosphereHeight
            && flight.Vessel.FuelMass > 0 && flight.Vessel.FuelMass < landedFuel,
            $"No se fijo un periapsis seguro de aproximacion atmosferica (aun sin entrada): peri={actualPeri:F3}; {C22RepeatState(flight)}");
        GD.Print(FormattableString.Invariant(
            $"MOONRETURNTST EARTH APPROACH OK body=Earth peri={actualPeri:F3} atmosphere={earth.AtmosphereHeight:F3} height={flight.AltitudeAboveSeaLevel:F3} parts=9 fuel={flight.Vessel.FuelMass:F3}"));
    }

    private C22ReturnWindow? C22FindReturnWindow(
        ConicOrbit orbit, double now, CelestialBody moon, CelestialBody earth, double available)
    {
        C22ReturnWindow? best = null;
        for (int slot = 0; slot < 24; slot++)
        {
            double time = now + 34 + slot * orbit.Period / 24;
            OrbitalState state = orbit.StateAt(time);
            for (int delta = 115; delta <= 345 && delta + 95 < available; delta += 12)
            {
                for (int tilt = -40; tilt <= 40; tilt += 10)
                {
                    Vec2d burn = state.Velocity.Normalized.Rotate(tilt * MathUtil.Deg2Rad) * delta;
                    OrbitalState hypothetical = state.WithVelocity(state.Velocity + burn);
                    var escape = ConicOrbit.TryCreate(hypothetical, moon.Mass);
                    if (escape is not { IsEscaping: true } || escape.Periapsis < moon.Radius + 1_000) continue;
                    var route = TrajectoryPredictor.Predict(_system, moon, hypothetical, maxSegments: 2);
                    if (route.Count != 2 || route[0].NextBody != earth || route[1].Body != earth
                        || !route[1].Orbit.IsClosed || Vec2d.Dot(route[1].Orbit.Origin.Position, route[1].Orbit.Origin.Velocity) >= 0)
                        continue;
                    double target = route[1].Orbit.Periapsis - earth.Radius;
                    if (target is < 30_000 or > 450_000) continue;
                    double score = Math.Abs(target - 130_000) / 3500 + delta * 0.10 + (time - now) / 2300;
                    if (best is null || score < best.Score) best = new C22ReturnWindow(time, burn, target, score);
                }
            }
        }
        return best;
    }

    private async Task C22BurnReturnByInput(SceneTree tree, FlightSimulator flight, Vec2d impulse,
        double earliestTime, Action requireSameStack)
    {
        Key? turn = null, throttle = null;
        static void Set(ref Key? held, Key? next)
        {
            if (held == next) return;
            if (held is Key released) C22Press(released, false);
            if (next is Key pressed) C22Press(pressed, true);
            held = next;
        }
        Vec2d direction = impulse.Normalized;
        double Turn()
        {
            var rigid = flight.RigidBody;
            double error = MathUtil.NormalizeAngle(direction.AngleRadians - Math.PI / 2 - rigid.Angle);
            double anticipate = error - 0.45 * rigid.AngularVelocity;
            Set(ref turn, anticipate > 0.018 ? Key.A : anticipate < -0.018 ? Key.D : null);
            return error;
        }
        try
        {
            for (int frames = 0; frames < 3600 && (flight.Time < earliestTime || Math.Abs(Turn()) > 0.04); frames++)
            {
                requireSameStack();
                Turn();
                await C22Wait(tree, 1);
            }
            C22RequireFlight(Math.Abs(Turn()) < 0.06 && flight.Time >= earliestTime
                && flight.Mode == FlightMode.Physics && flight.Throttle == 0,
                "No se alineo la quema a tiempo real con los mandos normales");
            double gravityAlong = 0, delivered = 0;
            Vec2d velocityBefore = flight.RigidBody.Velocity;
            for (int frames = 0; frames < 4800; frames++)
            {
                requireSameStack();
                double remaining = impulse.Magnitude - delivered;
                double target = Math.Abs(Turn()) < 0.13 && remaining > 0.45
                    ? Math.Clamp(remaining / 35, 0.025, 0.65) : 0;
                Set(ref throttle, flight.Throttle < target - 0.008 ? Key.W
                    : flight.Throttle > target + 0.008 || target == 0 && flight.Throttle > 0 ? Key.S : null);
                if (remaining <= 0.45 && flight.Throttle == 0) break;
                double time = flight.Time;
                double gravity = Vec2d.Dot(flight.CurrentBody.GravityAt(flight.RigidBody.Position), direction);
                await C22Wait(tree, 1);
                gravityAlong += gravity * (flight.Time - time);
                delivered = Vec2d.Dot(flight.RigidBody.Velocity - velocityBefore, direction) - gravityAlong;
            }
            GD.Print(FormattableString.Invariant(
                $"MOONRETURNTST BURN target={impulse.Magnitude:F3} delivered={delivered:F3} fuel={flight.Vessel.FuelMass:F3}"));
            C22RequireFlight(Math.Abs(delivered - impulse.Magnitude) < 3.0 && flight.Throttle == 0,
                "W/S no entregaron la quema objetivo dentro de la tolerancia");
        }
        finally
        {
            Set(ref turn, null);
            Set(ref throttle, null);
        }
    }
}
