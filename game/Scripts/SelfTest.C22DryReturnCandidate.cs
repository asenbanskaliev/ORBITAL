using System;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Physics;

namespace Ors.Game;

public partial class Main
{
    private static bool C22DryReturnCandidateEnabled =>
        System.Environment.GetEnvironmentVariable("ORS_CI_C22_DRY_CANDIDATE") == "1";

    private async Task<double> C22PreflightOneDryCandidate(SceneTree tree, FlightSimulator flight)
    {
        // Fixed before the run from the two real #30 trajectories, not a search.
        const double delay = 892.0;
        const double target = -6_900.0;
        const double minimumEmpiricalDrift = 0.790;
        const double maximumEmpiricalDrift = 0.875;
        var body = flight.CurrentBody;
        ConicOrbit? live = flight.CurrentOrbit;
        C22RequireFlight(live is { IsClosed: true } && body.CodeName == "Earth"
            && _system.Settings.TerrainSeed == 0
            && Vec2d.Cross(flight.RigidBody.Position, flight.RigidBody.Velocity) > 0
            && flight.Vessel.FuelMass >= 3.95 && C22Near(flight.Throttle, 0),
            "No coincide el vuelo real calibrado (tierra/semilla/sentido/reserva)");
        double burnTime = flight.Time + delay;
        OrbitalState projectedBurn = live!.StateAt(burnTime);
        double minRetro = 0;
        double maxRetro = 0.28 * projectedBurn.Velocity.Magnitude;
        ConicOrbit? projected = null;
        for (int i = 0; i < 22; i++)
        {
            double retro = (minRetro + maxRetro) * 0.5;
            Vec2d v = projectedBurn.Velocity - projectedBurn.Velocity.Normalized * retro;
            ConicOrbit? trial = ConicOrbit.TryCreate(
                new OrbitalState(projectedBurn.Time, projectedBurn.Position, v), body.Mass);
            if (trial is null || !trial.IsClosed || trial.Periapsis > body.Radius + target)
                minRetro = retro;
            else
            {
                maxRetro = retro;
                projected = trial;
            }
        }
        C22RequireFlight(projected is { IsClosed: true }, "La proyección de sólo lectura no alcanza el periapsis candidato");
        double entry = double.NaN;
        for (double dt = 2; dt < projected!.Period && dt < 2_000; dt += 4)
        {
            Vec2d p = projected.PositionAt(burnTime + dt);
            if (p.Magnitude < body.Radius + body.AtmosphereHeight - 1_000)
            {
                entry = p.AngleRadians;
                break;
            }
        }
        C22RequireFlight(double.IsFinite(entry), "Sin entrada atmosférica prevista; no se intenta otro vuelo");
        double left = entry + minimumEmpiricalDrift;
        double right = entry + maximumEmpiricalDrift;
        // IsWaterAt es el mismo oráculo del contacto y recibe ángulo firmado
        // del cuerpo, no PositiveAngle. Se inspecciona todo el corredor, no
        // sólo el centro. El corredor es empírico, no un modelo atmosférico.
        int wetSamples = 0;
        for (int i = 0; i <= 170; i++)
        {
            double sample = MathUtil.NormalizeAngle(left + (right - left) * i / 170.0);
            if (_system.IsWaterAt(body, sample))
                wetSamples++;
        }
        GD.Print(FormattableString.Invariant(
            $"C22DRYONETST PREFLIGHT delay={delay:F1} periTarget={target:F0} entryForecast={entry:F6} corridor={left:F6}..{right:F6} samples=171 wet={wetSamples} fuel={flight.Vessel.FuelMass:F3}"));
        C22RequireFlight(wetSamples == 0, "El corredor calibrado no es tierra continua: detener sin maniobrar");
        for (int i = 0; i < Math.Min(3, Warp.MaxPhysicsIndex); i++)
            C22TapFlightKey(Key.T);
        C22RequireFlight(Warp.IsPhysicsMode && Warp.Speed > 1, "T no activó costa con física");
        for (int frames = 0; frames < 35_000 && flight.Mode == FlightMode.Physics
            && flight.Time < burnTime; frames++)
            await C22Wait(tree, 1);
        C22TapFlightKey(Key.R);
        await C22Wait(tree, 1);
        double longitude = flight.RigidBody.Position.AngleRadians;
        C22RequireFlight(_sim == flight && flight.Mode == FlightMode.Physics && Warp.Index == 0
            && flight.Time >= burnTime && flight.Time - burnTime < 1.0
            && flight.AltitudeAboveSeaLevel > 37_800 && flight.AltitudeAboveSeaLevel < 38_600
            && Math.Abs(MathUtil.NormalizeAngle(longitude + 0.511846)) < 0.015
            && flight.CurrentOrbit is { IsClosed: true },
            "La costa real se desvió de la ventana calibrada: detener sin sustituir ruta");
        GD.Print(FormattableString.Invariant(
            $"C22DRYONETST BURN WINDOW OK longitude={longitude:F6} height={flight.AltitudeAboveSeaLevel:F3}"));
        return target;
    }
}
