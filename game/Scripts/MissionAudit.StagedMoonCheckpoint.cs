using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Career;
using Ors.Core.Numerics;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Main
{
    internal async Task C22FlyStagedMoonCheckpoint(SceneTree tree)
    {
        FlightSimulator flight = _sim;
        for (int frames = 0; frames < 180 && flight.Mode == FlightMode.Physics; frames++) await C22MissionWait(tree, 1);
        C22RequireFlight(flight.Mode == FlightMode.Landed && flight.CurrentBody.CodeName == "Earth"
            && flight.Vessel.ActiveStageIndex == 0 && !flight.Sandbox.Any
            && C22Near(flight.Vessel.FuelMass, 225), "Salida en plataforma invalida");
        if (_missionMouse is null)
            await C22MissionHold(tree, Key.W, 53);
        await C22MissionTap(tree, Key.Enter);
        // Despegar por ratón arranca al 100 %. La corrección usa los
        // botones reales del acelerador en vuelo, no escribe la potencia.
        if (_missionMouse is not null)
            await _missionMouse.MatchPower(.70);
        C22RequireFlight(flight.Mode == FlightMode.Physics && flight.Vessel.Parts.Count(part =>
            part.Attached && part.EngineOn && part.StageIndex == 0 && part.Definition.Id == "engine_frontier") == 6,
            "Enter no encendio los seis motores de salida");
        Key? turn = null;
        try
        {
            for (int frames = 0; frames < 9000 && flight.Mode == FlightMode.Physics
                && flight.Altitude < 10_000; frames++)
            {
                C22SteerForAscent(flight, ref turn);
                await C22MissionWait(tree, 1);
            }
        }
        finally
        {
            if (turn is Key pressed) C22MissionPress(pressed, false);
        }
        C22RequireFlight(_sim == flight && flight.Mode == FlightMode.Physics && flight.Altitude >= 10_000,
            $"No se alcanzo la altura para el piloto: {C22RepeatState(flight)}");
        await C22MissionHold(tree, Key.S, 80);
        await C22MissionTap(tree, Key.P);
        for (int frames = 0; frames < 40000 && flight.Mode == FlightMode.Physics && _guidance is not null; frames++)
            await C22MissionWait(tree, 1);
        double upperFuel = flight.Vessel.Parts.Where(p => p.Attached && p.StageIndex == 1).Sum(p => p.Fuel);
        C22RequireFlight(_sim == flight && !Piloting && flight.Vessel.ActiveStageIndex == 0
            && flight.CurrentBody.CodeName == "Earth" && flight.CurrentOrbit is { IsClosed: true } orbit
            && orbit.Periapsis >= flight.CurrentBody.Radius + flight.CurrentBody.AtmosphereHeight
            && C22Near(upperFuel, 9), $"No hubo orbita terrestre y reserva separada: {C22RepeatState(flight)}");
        GD.Print(FormattableString.Invariant(
            $"MOONSTAGETST EARTH ORBIT OK boosterFuel={flight.Vessel.FuelMass - upperFuel:F3} isolatedFuel={upperFuel:F3}"));

        await C22ProbeFirstMoonLeg(tree, flight);
    }

    private async Task C22StageAfterLunarCapture(SceneTree tree, FlightSimulator flight)
    {
        Vessel ship = flight.Vessel;
        int expectedAttached = System.Environment.GetEnvironmentVariable("ORS_CI_MOON_EARTH_THIRD_CHUTE") == "1" ? 10 : 9;
        var retained = ship.Parts.Where(p => p.StageIndex is 1 or 2 && p.Attached).ToArray();
        var booster = ship.Parts.Where(p => p.StageIndex == 0 && p.Attached).ToArray();
        C22RequireFlight(_sim == flight && flight.CurrentBody.CodeName == "Moon" && ship.ActiveStageIndex == 0
            && retained.Length == expectedAttached && booster.Length == 10 && C22Near(retained.Sum(p => p.Fuel), 9),
            "La etapa superior no llego intacta y aislada a la orbita lunar");

        await C22MissionTap(tree, Key.R);
        await C22MissionWait(tree, 2);
        C22RequireFlight(flight.Mode == FlightMode.Physics && Warp.Index == 0 && flight.Throttle == 0,
            "No se permite separar fuera de vuelo fisico a tiempo real");
        await C22MissionTap(tree, Key.Space);
        await C22MissionWait(tree, 2);
        C22RequireFlight(_sim == flight && ReferenceEquals(flight.Vessel, ship) && flight.CurrentBody.CodeName == "Moon"
            && flight.CurrentOrbit is { IsClosed: true } orbit && orbit.Periapsis > flight.CurrentBody.Radius
            && ship.ActiveStageIndex == 1 && booster.All(p => !p.Attached) && retained.All(p => p.Attached && p.Integrity > 0)
            && ship.Parts.Count(p => p.Attached) == expectedAttached && C22Near(ship.FuelMass, 9)
            && retained.Count(p => p.StageIndex == 1 && p.EngineOn && p.Definition.Id == "engine_kolibri") == 2,
            "Espacio no activo la etapa superior conservando la misma nave y su reserva");
        GD.Print($"MOONSTAGETST SEPARATION OK sameFlight=True retained={expectedAttached} detached=10 active=1 isolatedFuel=9");
        double isp = retained.Single(p => p.StageIndex == 1 && p.Definition.IsEngine && p.GridX == -1).Definition.Isp;
        await C22ProbeLunarLanding(tree, flight, isp, expectedAttached: expectedAttached, reserveMinimum: 1500, reserveAtTouchdown: 750);
        if (System.Environment.GetEnvironmentVariable("ORS_CI_MOON_MANUAL_PARKING") == "1")
            await C22ProbeManualMoonParking(tree, flight, retained, isp);
    }
}
