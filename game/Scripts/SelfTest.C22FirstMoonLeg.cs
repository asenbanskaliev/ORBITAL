using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Physics;

namespace Ors.Game;

public partial class Main
{
    private async Task C22ProbeFirstMoonLeg(SceneTree tree, FlightSimulator flight)
    {
        for (int frames = 0; frames < 4800 && _guidance is not null && flight.Mode == FlightMode.Physics; frames++)
            await C22Wait(tree, 1);
        C22RequireFlight(_sim == flight && flight.CurrentBody.CodeName == "Earth" && !Piloting
            && flight.CurrentOrbit is { IsClosed: true }, "La primera pierna lunar no empezó en órbita terrestre auténtica.");

        for (int i = 0; i <= _system.Bodies.Count && _target?.CodeName != "Moon"; i++)
        {
            C22TapFlightKey(Key.Tab);
            await C22Wait(tree, 1);
        }
        C22RequireFlight(_target?.CodeName == "Moon" && _plan is { HasWindow: true },
            "Tab no eligió la Luna con una ventana transferible desde esta órbita.");
        var moon = _target!;
        TransferPlan plan = _plan!;
        double fuelStart = flight.Vessel.FuelMass;
        bool lunarLanding = System.Environment.GetEnvironmentVariable("ORS_CI_MOON_LANDING") == "1";
        var engine = flight.Vessel.Parts.First(part => part.Attached && part.Definition.IsEngine);
        double nominalDry = flight.Vessel.TotalMass - fuelStart;
        double upperDeltaV = nominalDry > 0
            ? engine.Definition.Isp * MathUtil.G0 * Math.Log(flight.Vessel.TotalMass / nominalDry)
            : double.NaN;
        double start = flight.Time;
        GD.Print(FormattableString.Invariant(
            $"MOONLEGTST PLAN target={moon.CodeName} departure={plan.DepartureDeltaV:F3} totalPlan={plan.TotalDeltaV:F3} nominalReserve={upperDeltaV:F3} fuel={fuelStart:F3} wait={plan.NextWindowTime - start:F3} coast={plan.TransferTime:F3}"));

        // G entra por el piloto normal del juego. No se pulsa Shift+G: la
        // ventana y la costa avanzan con su aceleración normal, de la misma
        // nave que salió de la plataforma, sin reposicionarla ni repostarla.
        C22PracticeJourneyHint("MoonTarget", "G: inicia la transferencia lunar.", "G: start the lunar transfer.");
        C22TapFlightKey(Key.G);
        TransferAutopilot? activePilot = _transferPilot;
        C22RequireFlight(activePilot is not null && activePilot.Target == moon, "G no puso al piloto lunar al mando.");
        TransferAutopilot pilot = activePilot!;
        bool moonEncounter = false;
        int maximumWarpIndex = 0;
        TransferPhase? previous = null;
        for (int frames = 0; frames < 65_000 && flight.Mode != FlightMode.Destroyed; frames++)
        {
            C22RequireFlight(_sim == flight, "El piloto sustituyó la nave en vez de continuar el viaje.");
            maximumWarpIndex = Math.Max(maximumWarpIndex, Warp.Index);
            if (previous != pilot.Phase)
            {
                GD.Print(FormattableString.Invariant(
                    $"MOONLEGTST PHASE {pilot.Phase} body={flight.CurrentBody.CodeName} t={flight.Time:F3} fuel={flight.Vessel.FuelMass:F3}"));
                previous = pilot.Phase;
            }

            if (!moonEncounter && flight.CurrentBody == moon)
            {
                moonEncounter = flight.RigidBody.Position.Magnitude <= moon.SphereOfInfluence
                    && flight.Time > start && flight.Vessel.FuelMass < fuelStart;
                C22RequireFlight(moonEncounter, "El cambio de cuerpo no acredita una entrada física en la esfera lunar.");
                GD.Print(FormattableString.Invariant(
                    $"MOONLEGTST ENCOUNTER OK body=Moon t={flight.Time:F3} radius={flight.RigidBody.Position.Magnitude:F3} soi={moon.SphereOfInfluence:F3} remainingFuel={flight.Vessel.FuelMass:F3}"));
            }

            if (pilot.IsFinished)
                break;
            await C22Wait(tree, 1);
        }

        bool captured = false;
        if (moonEncounter && pilot.Phase == TransferPhase.Done && flight.CurrentBody == moon
            && flight.CurrentOrbit is { IsClosed: true } closed && closed.Periapsis > moon.Radius + 1_000
            && closed.Apoapsis < moon.SphereOfInfluence)
        {
            double before = flight.Time;
            await C22Wait(tree, 60);
            captured = _sim == flight && flight.CurrentBody == moon && flight.Time > before
                && flight.Mode != FlightMode.Destroyed && flight.CurrentOrbit is { IsClosed: true } current
                && current.Periapsis > moon.Radius + 1_000 && current.Apoapsis < moon.SphereOfInfluence;
            if (captured)
                GD.Print(FormattableString.Invariant(
                    $"MOONLEGTST CAPTURE OK peri={closed.Periapsis - moon.Radius:F3} apo={closed.Apoapsis - moon.Radius:F3} fuel={flight.Vessel.FuelMass:F3}"));
        }

        GD.Print(FormattableString.Invariant(
            $"MOONLEGTST OUTCOME encounter={moonEncounter} capture={captured} phase={pilot.Phase} body={flight.CurrentBody.CodeName} elapsed={flight.Time - start:F3} fuel={flight.Vessel.FuelMass:F3} warpIndex={maximumWarpIndex} hud={_hud.MessageText}"));
        C22RequireFlight(moonEncounter, "No se alcanzó la esfera lunar. El registro conserva la fase y la reserva reales.");
        if (lunarLanding)
        {
            C22RequireFlight(captured && _hud.MessageText == $"Llegada a {moon.DisplayName} en orbita.",
                "No se acredito captura y aviso lunar reales; no se ordeno descender.");
            if (System.Environment.GetEnvironmentVariable("ORS_CI_MOON_STAGE_CHECKPOINT") == "fly")
                await C22StageAfterLunarCapture(tree, flight);
            else
                await C22ProbeLunarLanding(tree, flight, engine.Definition.Isp);
        }
        else if (System.Environment.GetEnvironmentVariable("ORS_CI_MOON_RESERVE_DESIGN") == "1")
            C22RequireFlight(captured, "No se acreditó una captura lunar sostenida; ver fase, cuerpo y reserva del intento.");
    }
}
