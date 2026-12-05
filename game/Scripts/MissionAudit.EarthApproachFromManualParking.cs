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

    private async Task C22ProbeEarthApproachFromManualParking(SceneTree tree, FlightSimulator flight,
        PartInstance[] crewStack, ConicOrbit parked, double available)
    {
        CelestialBody moon = flight.CurrentBody;
        CelestialBody earth = _system.Find("Earth") ?? throw new InvalidOperationException("No se encontro la Tierra");
        double startingFuel = flight.Vessel.FuelMass;
        int expectedAttached = System.Environment.GetEnvironmentVariable("ORS_CI_MOON_EARTH_THIRD_CHUTE") == "1" ? 10 : 9;
        void RequireSameStack()
        {
            C22RequireFlight(_sim == flight && _hud.Sim == flight && !flight.Sandbox.Any
                && flight.Mode != FlightMode.Destroyed && flight.Vessel.ActiveStageIndex == 1
                && flight.Vessel.Parts.Count(part => part.Attached) == crewStack.Length && crewStack.Length == expectedAttached
                && crewStack.All(part => part.Attached && part.Integrity > 0),
                $"Cambió la nave, se desprendieron piezas o se perdio el mando: {C22RepeatState(flight)}");
        }
        RequireSameStack();
        C22RequireFlight(moon.CodeName == "Moon" && moon.Parent == earth && flight.Mode == FlightMode.Physics
            && Warp.Index == 0 && flight.Throttle == 0 && parked.IsClosed
            && parked.Periapsis > moon.Radius + 8_000 && parked.Apoapsis < moon.SphereOfInfluence
            && available >= 450 && double.IsFinite(available),
            "La salida no parte de la orbita manual lunar acreditada");
        // Sólo se pasan estados hipoteticos al mismo predictor que dibuja el mapa.
        // No se aplican esos estados a la nave; las quemas usan los mandos normales.
        C22ReturnWindow? window = C22FindReturnWindow(parked, flight.Time, moon, earth, available);
        C22RequireFlight(window is not null, "El mapa no ofrecio una salida hacia la Tierra con la reserva disponible");
        C22ReturnWindow plan = window!;
        GD.Print(FormattableString.Invariant(
            $"MOONRETURNTST PLAN delay={plan.Time - flight.Time:F3} dv={plan.Burn.Magnitude:F3} earthPeri={plan.EarthPeriapsis:F3}"));
        for (int i = 0; i < 6; i++) await C22MissionTap(tree, Key.T);
        for (int frames = 0; frames < 16000 && flight.Time < plan.Time - 24; frames++)
        {
            RequireSameStack();
            await C22MissionWait(tree, 1);
        }
        await C22MissionTap(tree, Key.R);
        await C22MissionWait(tree, 2);
        C22RequireFlight(flight.CurrentBody == moon && Warp.Index == 0 && flight.Mode == FlightMode.Physics
            && Math.Abs(flight.Time - plan.Time) < 30, "No se alcanzó la fase de salida por el reloj normal");

        await C22BurnReturnByInput(tree, flight, plan.Burn, plan.Time, RequireSameStack);
        async Task CheckVisibleReturn()
        {
            if (!_renderer.MapMode) await C22MissionTap(tree, Key.M);
            for (int i = 0; i < 240 && !VisibleReturn(); i++)
                await C22MissionWait(tree, 1);
        }
        bool VisibleReturn() => _renderer.MapMode && flight.CurrentBody == moon
            && flight.CurrentOrbit is { IsEscaping: true }
            && (_prediction?.Any(segment => segment.Body == moon && segment.NextBody == earth) ?? false)
            && _prediction?.FirstOrDefault(segment => segment.Body == earth) is { Orbit.IsClosed: true } arrival
            && arrival.Orbit.Periapsis < earth.Radius + 650_000;

        await CheckVisibleReturn();
        for (int attempt = 1; _missionMouse is not null && !VisibleReturn() && attempt <= 2; attempt++)
        {
            await _missionMouse.Capture($"07-{attempt}-retorno-sin-trazo-{attempt}");
            RequireSameStack();
            C22RequireFlight(flight.CurrentBody == moon && flight.CurrentOrbit is not null
                && flight.Mode == FlightMode.Physics && Warp.Index == 0 && flight.Throttle == 0,
                $"No se puede corregir la salida con ratón: {C22RepeatState(flight)}");
            var orbitNow = flight.CurrentOrbit!;
            C22ReturnWindow? correction = C22FindReturnCorrection(orbitNow, flight.Time, moon, earth,
                C22RemainingDv(flight.Vessel));
            GD.Print(FormattableString.Invariant(
                $"MOONRETURNTST AJUSTE intento={attempt} escape={orbitNow.IsEscaping} orbitE={orbitNow.Eccentricity:F6} prediccion={_prediction?.Count() ?? 0} fuel={flight.Vessel.FuelMass:F3} disponible={C22RemainingDv(flight.Vessel):F3}"));
            C22RequireFlight(correction is not null,
                $"Sin corrección certificada hacia la Tierra con la reserva disponible: {C22RepeatState(flight)}");
            GD.Print(FormattableString.Invariant(
                $"MOONRETURNTST AJUSTE PLAN dv={correction!.Burn.Magnitude:F3} espera={correction.Time - flight.Time:F3} objetivoPeriTierra={correction.EarthPeriapsis:F3}"));
            await C22BurnReturnByInput(tree, flight, correction.Burn, correction.Time, RequireSameStack);
            await CheckVisibleReturn();
        }
        C22RequireFlight(VisibleReturn(),
            $"La quema normal no dejo una salida hacia la Tierra en el mapa: {C22RepeatState(flight)}");
        double fuelAfterDeparture = flight.Vessel.FuelMass;
        double departureTime = flight.Time;
        var mapEarth = _prediction!.First(segment => segment.Body == earth);
        GD.Print(FormattableString.Invariant(
            $"MOONRETURNTST MAP DEPARTURE OK next=Earth predictedPeri={mapEarth.Orbit.Periapsis - earth.Radius:F3} fuel={fuelAfterDeparture:F3}"));
        if (_missionMouse is not null) await _missionMouse.Capture("07-salida-tierra");
        // Ya se comprobo el trazo visible: se cierra durante la costa para no
        // lanzar miles de pronosticos redundantes de la misma trayectoria.
        await C22MissionTap(tree, Key.M);
        for (int i = 0; i < 9; i++) await C22MissionTap(tree, Key.T);
        for (int frames = 0; frames < 20000 && flight.CurrentBody == moon; frames++)
        {
            RequireSameStack();
            await C22MissionWait(tree, 1);
        }
        await C22MissionTap(tree, Key.R);
        await C22MissionWait(tree, 2);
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
        await C22MissionWait(tree, 60);
        RequireSameStack();
        double actualPeri = PeriAltitude();
        C22RequireFlight(flight.CurrentBody == earth && flight.CurrentOrbit is { IsClosed: true }
            && flight.AltitudeAboveSeaLevel > earth.AtmosphereHeight && flight.VerticalSpeed < 0
            && actualPeri is >= 10_000 and <= 25_000 && actualPeri < earth.AtmosphereHeight
            && flight.Vessel.FuelMass > 0 && flight.Vessel.FuelMass < startingFuel,
            $"No se fijo un periapsis seguro de aproximacion atmosferica (aun sin entrada): peri={actualPeri:F3}; {C22RepeatState(flight)}");
        GD.Print(FormattableString.Invariant(
            $"MOONRETURNTST EARTH APPROACH OK body=Earth peri={actualPeri:F3} atmosphere={earth.AtmosphereHeight:F3} height={flight.AltitudeAboveSeaLevel:F3} parts={expectedAttached} fuel={flight.Vessel.FuelMass:F3}"));

        if (System.Environment.GetEnvironmentVariable("ORS_CI_MOON_EARTH_TOUCHDOWN") == "1")
            await C22ProbeEarthTouchdown(tree, flight, earth, crewStack);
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

    private static double C22RemainingDv(Vessel vessel)
    {
        double fuel = vessel.FuelMass;
        double dry = vessel.TotalMass - fuel;
        var engine = vessel.Parts.FirstOrDefault(p => p.Attached && p.EngineOn && p.Definition.IsEngine);
        return engine is not null && dry > 0 && fuel > 0
            ? engine.Definition.Isp * MathUtil.G0 * Math.Log(vessel.TotalMass / dry) : 0;
    }

    // Sólo planificación de QA: estados copiados y telemetría de lectura.
    // No se ejecuta una hipótesis hasta volver a comprobar el trazo en el mapa.
    private C22ReturnWindow? C22FindReturnCorrection(
        ConicOrbit orbit, double now, CelestialBody moon, CelestialBody earth, double available)
    {
        C22ReturnWindow? best = null;
        foreach (double lead in new[] { 12d, 25d, 45d })
        foreach (double delta in new[] { .75, 1.5, 3, 6, 10, 15, 20, 30, 40 })
        {
            if (delta + 95 >= available) continue;
            OrbitalState state = orbit.StateAt(now + lead);
            if (state.Position.Magnitude < moon.Radius + 1_000) continue;
            for (int angle = -180; angle < 180; angle += 20)
            {
                Vec2d burn = state.Velocity.Normalized.Rotate(angle * MathUtil.Deg2Rad) * delta;
                OrbitalState projected = state.WithVelocity(state.Velocity + burn);
                var escape = ConicOrbit.TryCreate(projected, moon.Mass);
                if (escape is not { IsEscaping: true } || escape.Periapsis < moon.Radius + 1_000) continue;
                var route = TrajectoryPredictor.Predict(_system, moon, projected, maxSegments: 2);
                if (route.Count != 2 || route[0].NextBody != earth || route[1].Body != earth
                    || !route[1].Orbit.IsClosed || Vec2d.Dot(route[1].Orbit.Origin.Position, route[1].Orbit.Origin.Velocity) >= 0)
                    continue;
                double height = route[1].Orbit.Periapsis - earth.Radius;
                if (height is < 30_000 or > 450_000) continue;
                double score = Math.Abs(height - 130_000) / 3500 + delta * 0.30 + lead / 50;
                if (best is null || score < best.Score) best = new C22ReturnWindow(now + lead, burn, height, score);
            }
        }
        return best;
    }

    private async Task C22BurnReturnByInput(SceneTree tree, FlightSimulator flight, Vec2d impulse,
        double earliestTime, Action requireSameStack)
    {
        Key? turn = null, throttle = null;
        void Set(ref Key? held, Key? next)
        {
            if (held == next) return;
            if (held is Key released) C22MissionPress(released, false);
            if (next is Key pressed) C22MissionPress(pressed, true);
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
                await C22MissionWait(tree, 1);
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
                double gravity = Vec2d.Dot(flight.EffectiveGravityAt(flight.RigidBody.Position), direction);
                await C22MissionWait(tree, 1);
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
