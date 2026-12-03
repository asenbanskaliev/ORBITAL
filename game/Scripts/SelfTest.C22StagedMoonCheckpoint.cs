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

public partial class Editor
{
    private async Task C22BuildStagedMoonCheckpoint(SceneTree tree)
    {
        const double earnedFunds = 1398;
        CareerState earned = CareerState.FromJson(File.ReadAllText(GameFlow.CareerPath));
        C22Assert(_career.Funds == earnedFunds && earned.Funds == earnedFunds
            && _career.CompletedMissions == 1 && earned.CompletedMissions == 1
            && !File.Exists(GameFlow.UpgradePath) && !File.Exists(GameFlow.SavePath),
            "No se recuperaron los creditos ganados por un vuelo legitimo");
        Vessel oldDesign = VesselDesignStore.LoadFile(GameFlow.DesignPath);
        C22Assert(_vessel.Parts.Count == 15 && C22DesignSignature(_vessel).SequenceEqual(C22DesignSignature(oldDesign)),
            "No se abrio el diseno inicial de la salida que pago");
        GD.Print($"MOONSTAGETST FUNDS REOPEN OK funds={earnedFunds:F0} missions=1 pid={System.Environment.ProcessId}");

        if (_symmetry) C22Key(Key.X);
        C22Assert(!_symmetry && _rotation == 0, "Editor no apto para la simetria del diseno de prueba");
        foreach (PartInstance piece in _vessel.Parts.ToArray().Reverse())
        {
            Vector2 point = ToScreen(piece.GridX + 0.5, piece.GridY + 0.5);
            C22Assert(GetViewportRect().HasPoint(point), "La pieza anterior quedo fuera del editor");
            MoveMouse(point);
            Vector2 screen = GetViewport().GetFinalTransform() * point;
            foreach (bool pressed in new[] { true, false })
                Input.ParseInputEvent(new InputEventMouseButton
                {
                    Position = screen, GlobalPosition = screen, ButtonIndex = MouseButton.Right, Pressed = pressed,
                });
            Input.FlushBufferedEvents();
        }
        C22Assert(_vessel.Parts.Count == 0, "Los clics derechos no retiraron el diseno anterior");

        foreach (string upgradeId in new[] { "upgrade_thermal", "upgrade_staging" })
        {
            var upgrade = UpgradeTree.Find(upgradeId) ?? throw new InvalidOperationException(upgradeId);
            double prior = _career.Funds;
            C22Key(Key.F7);
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            string label = string.Format(Localization.Get("shop.offer"), UpgradeText.Name(upgrade), upgrade.Cost);
            Button button = _shop.FindChildren("*", "Button", true, false).OfType<Button>()
                .Single(item => item.IsVisibleInTree() && item.Text == label);
            _shop.FindChildren("*", "ScrollContainer", true, false).OfType<ScrollContainer>()
                .Single().EnsureControlVisible(button);
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            C22Assert(_shop.IsOpen && GetViewportRect().HasPoint(button.GetGlobalRect().GetCenter()),
                "La oferta no quedo en la vista real");
            Click(button.GetGlobalRect().GetCenter());
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            C22Assert(CareerUpgrades.IsPurchased(_career, upgradeId) && _career.Funds == prior - upgrade.Cost,
                "No se compro la mejora mediante la tienda real");
            C22Key(Key.F7);
            C22Assert(!_shop.IsOpen, "No se cerro la tienda");
        }

        bool thirdChute = System.Environment.GetEnvironmentVariable("ORS_CI_MOON_EARTH_THIRD_CHUTE") == "1";
        int shift = thirdChute ? -1 : 0;
        int targetCount = thirdChute ? 20 : 19;
        int targetCapsule = thirdChute ? 5 : 4;
        int count = 0;
        foreach (int x in new[] { -6, -4, -2, 0, 2, 4 })
            await C22PlaceByInput(tree, "engine_frontier", x, -2 + shift, ++count);
        foreach (int x in new[] { -6, -2, 2 })
            await C22PlaceByInput(tree, "tank_4x8", x, 1 + shift, ++count);
        await C22PlaceByInput(tree, "decoupler_2x1", -1, 9 + shift, ++count);
        foreach (int x in new[] { -1, 0 })
            await C22PlaceByInput(tree, "engine_kolibri", x, 10 + shift, ++count);
        foreach (int x in new[] { -1, 0 })
            await C22PlaceByInput(tree, "tank_1x2", x, 11 + shift, ++count);
        await C22PlaceByInput(tree, "decoupler_2x1", -1, 13 + shift, ++count);
        await C22PlaceByInput(tree, "heat_shield_2x1", -1, 14 + shift, ++count);
        await C22PlaceByInput(tree, "capsule_small", -1, 15 + shift, ++count);
        bool protectedChutes = System.Environment.GetEnvironmentVariable("ORS_CI_MOON_EARTH_TOUCHDOWN") == "1";
        if (protectedChutes)
        {
            // R real en editor: las dos campanas de 2×1 pasan a 1×2 y se
            // colocan dentro del ancho de 2 m del escudo ya comprado.
            if (thirdChute)
                await C22PlaceByInput(tree, "parachute_2x1", -1, 16, ++count);
            C22Key(Key.R);
            C22Assert(_rotation == 1, "R no giro la pieza noventa grados");
            foreach (int x in new[] { -1, 0 })
                await C22PlaceByInput(tree, "parachute_2x1", x, 17, ++count, expectedRotation: 1);
            GD.Print(thirdChute
                ? "MOONROUNDTRIPTST CHUTE GEOMETRY OK count=3 orientation=mixed span=2"
                : "MOONROUNDTRIPTST CHUTE GEOMETRY OK count=2 orientation=90 span=2");
        }
        else
        {
            foreach (int x in new[] { -2, 0 })
                await C22PlaceByInput(tree, "parachute_2x1", x, 17, ++count);
        }
        CareerState after = CareerState.FromJson(File.ReadAllText(GameFlow.CareerPath));
        CareerUpgrades.FromJson(File.ReadAllText(GameFlow.UpgradePath), after);
        C22Assert(count == targetCount && _vessel.Validate().IsValid && _career.Funds == 78 && after.Funds == 78
            && after.CompletedMissions == 1 && CareerUpgrades.IsPurchased(after, "upgrade_staging")
            && CareerUpgrades.IsPurchased(after, "upgrade_thermal")
            && _vessel.Stages.Select(stage => stage.Parts.Count).SequenceEqual(new[] { 10, 5, targetCapsule }),
            "El montaje no conserva la compra real y las tres etapas");
        var expected = C22DesignSignature(_vessel);
        C22Key(Key.Enter);
        for (int frames = 0; frames < 180 && tree.CurrentScene is not Main; frames++)
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        C22Assert(tree.CurrentScene is Main, "Enter no lanzo el montaje en etapas");
        var scene = (Main)tree.CurrentScene!;
        C22Assert(C22DesignSignature(scene.C22ActiveVessel).SequenceEqual(expected)
            && C22DesignSignature(VesselDesignStore.LoadFile(GameFlow.DesignPath)).SequenceEqual(expected),
            "Los planos y la nave lanzada no coinciden con el editor");
        GD.Print($"MOONSTAGETST DESIGN OK parts={targetCount} stages=10/5/{targetCapsule} funds=78");
        await scene.C22FlyStagedMoonCheckpoint(tree);
    }
}

public partial class Main
{
    internal async Task C22FlyStagedMoonCheckpoint(SceneTree tree)
    {
        FlightSimulator flight = _sim;
        for (int frames = 0; frames < 180 && flight.Mode == FlightMode.Physics; frames++) await C22Wait(tree, 1);
        C22RequireFlight(flight.Mode == FlightMode.Landed && flight.CurrentBody.CodeName == "Earth"
            && flight.Vessel.ActiveStageIndex == 0 && !flight.Sandbox.Any
            && C22Near(flight.Vessel.FuelMass, 225), "Salida en plataforma invalida");
        await C22Hold(this, tree, Key.W, 53);
        C22TapFlightKey(Key.Enter);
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
                await C22Wait(tree, 1);
            }
        }
        finally
        {
            if (turn is Key pressed) C22Press(pressed, false);
        }
        C22RequireFlight(_sim == flight && flight.Mode == FlightMode.Physics && flight.Altitude >= 10_000,
            $"No se alcanzo la altura para el piloto: {C22RepeatState(flight)}");
        await C22Hold(this, tree, Key.S, 80);
        C22TapFlightKey(Key.P);
        for (int frames = 0; frames < 40000 && flight.Mode == FlightMode.Physics && _guidance is not null; frames++)
            await C22Wait(tree, 1);
        double upperFuel = flight.Vessel.Parts.Where(p => p.Attached && p.StageIndex == 1).Sum(p => p.Fuel);
        C22RequireFlight(_sim == flight && !Piloting && flight.Vessel.ActiveStageIndex == 0
            && flight.CurrentBody.CodeName == "Earth" && flight.CurrentOrbit is { IsClosed: true } orbit
            && orbit.Periapsis >= flight.CurrentBody.Radius + flight.CurrentBody.AtmosphereHeight
            && C22Near(upperFuel, 9), $"No hubo orbita terrestre y reserva separada: {C22RepeatState(flight)}");
        GD.Print(FormattableString.Invariant(
            $"MOONSTAGETST EARTH ORBIT OK boosterFuel={flight.Vessel.FuelMass - upperFuel:F3} isolatedFuel={upperFuel:F3}"));
        C22PracticeJourneyHint("EarthOrbit", "M: abre mapa. Tab: elige la Luna.", "M: map. Tab: select the Moon.");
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
        C22PracticeJourneyHint("MoonCapture", "Espacio: separa la etapa de traslado", "Space: separate the transfer stage");
        C22TapFlightKey(Key.R);
        await C22Wait(tree, 2);
        C22RequireFlight(flight.Mode == FlightMode.Physics && Warp.Index == 0 && flight.Throttle == 0,
            "No se permite separar fuera de vuelo fisico a tiempo real");
        C22TapFlightKey(Key.Space);
        await C22Wait(tree, 2);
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
