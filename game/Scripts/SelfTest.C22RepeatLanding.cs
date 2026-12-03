using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Career;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Editor
{
    private async Task C22RunSymmetricDesign(SceneTree tree, bool tenKilometres)
    {
        C22Assert(_vessel.Parts.Count == 0 && _rotation == 0,
            "El editor no inicio vacio para construir la nave recuperable");
        if (_symmetry)
            C22Key(Key.X);
        C22Assert(!_symmetry, "La simetria debe quedar desactivada");
        int count = 0;
        if (tenKilometres)
        {
            // Comprar y alinear en la paleta real: consumir combustible de un
            // tanque centrado no desplaza la masa hacia un lateral del motor.
            bool lunarReserve = System.Environment.GetEnvironmentVariable("ORS_CI_MOON_RESERVE_DESIGN") == "1";
            bool lunarLanding = System.Environment.GetEnvironmentVariable("ORS_CI_MOON_LANDING") == "1";
            string[] purchased = lunarLanding ? new[] { "engine_frontier", "tank_4x8", "tank_2x4" }
                : new[] { "engine_hawk", "tank_2x8" };
            if (lunarLanding)
            {
                foreach (int x in new[] { -6, -4, -2, 0, 2, 4 })
                    await C22PlaceByInput(tree, "engine_frontier", x, 0, ++count);
                foreach (int x in new[] { -6, -2, 2 })
                    await C22PlaceByInput(tree, "tank_4x8", x, 3, ++count);
                foreach (int x in new[] { -3, 1 })
                    await C22PlaceByInput(tree, "tank_2x4", x, 11, ++count);
            }
            else if (lunarReserve)
            {
                // Piezas de la paleta compradas normalmente; dos pares
                // simétricos dejan la cápsula centrada entre ambos tanques.
                foreach (int x in new[] { -2, 0 })
                    await C22PlaceByInput(tree, "engine_hawk", x, 0, ++count);
                foreach (int x in new[] { -2, 0 })
                    await C22PlaceByInput(tree, "tank_2x8", x, 2, ++count);
            }
            else
            {
                await C22PlaceByInput(tree, "engine_hawk", -1, 0, ++count);
                await C22PlaceByInput(tree, "tank_2x8", -1, 2, ++count);
            }
            await C22PlaceByInput(tree, "capsule_small", -1, lunarLanding ? 11 : 10, ++count);
            await C22PlaceByInput(tree, "parachute_2x1", -1, lunarLanding ? 13 : 12, ++count);
            double expectedFunds = 1200 - purchased.Sum(CareerRules.PriceOf);
            C22Assert(_career.Funds == expectedFunds && purchased.All(id => CareerRules.IsUnlocked(_career, id)),
                "La nave de 10 km no se compro por la paleta con sus precios reales");
            if (System.Environment.GetEnvironmentVariable("ORS_CI_C22_SOFT_RETURN") == "1")
            {
                var thermal = UpgradeTree.Find("upgrade_thermal")
                    ?? throw new InvalidOperationException("Falta la mejora termica del juego");
                C22Key(Key.F7);
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                string offer = string.Format(Localization.Get("shop.offer"), UpgradeText.Name(thermal), thermal.Cost);
                Button button = _shop.FindChildren("*", "Button", true, false).OfType<Button>()
                    .Single(item => item.IsVisibleInTree() && item.Text == offer);
                C22Assert(_shop.IsOpen, "F7 no abrio la tienda termica");
                Click(button.GetGlobalRect().GetCenter());
                C22Assert(CareerRules.IsUnlocked(_career, "heat_shield_2x1")
                    && _career.Funds == expectedFunds - thermal.Cost,
                    "La tienda no compro y desbloqueo el escudo real");
                C22Key(Key.F7);
                C22Assert(!_shop.IsOpen, "F7 no cerro la tienda termica");
                // Todo el cuerpo mantiene el centro en el eje del escudo.
                await C22PlaceByInput(tree, "heat_shield_2x1", -1, 13, ++count);
            }
        }
        else
        {
            for (int x = -1; x <= 0; x++)
                await C22PlaceByInput(tree, "engine_kolibri", x, 0, ++count);
            for (int x = -1; x <= 0; x++)
                await C22PlaceByInput(tree, "tank_1x2", x, 1, ++count);
            await C22PlaceByInput(tree, "capsule_small", -1, 3, ++count);
            for (int i = 0; i < 10; i++)
                await C22PlaceByInput(tree, "parachute_2x1", -1, 5 + i, ++count);
        }

        C22Assert(_vessel.Validate().IsValid && _vessel.Parts.Count == count,
            "El montaje recuperable no quedo unido");
        var expected = C22DesignSignature(_vessel);
        C22Key(Key.Enter);
        for (int frames = 0; frames < 180 && tree.CurrentScene is not Main; frames++)
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);

        C22Assert(tree.CurrentScene is Main, "Enter no lanzo la nave simetrica");
        var flight = (Main)tree.CurrentScene!;
        C22Assert(C22DesignSignature(flight.C22ActiveVessel).SequenceEqual(expected)
            && C22DesignSignature(VesselDesignStore.LoadFile(GameFlow.DesignPath)).SequenceEqual(expected),
            "La nave activa no coincide con lo construido por el jugador");
        if (System.Environment.GetEnvironmentVariable("ORS_CI_MOON_LANDING") == "1")
        {
            C22Assert(count == 13 && System.Math.Abs(flight.C22ActiveVessel.FuelMass - 252) < 0.001,
                "Faltan piezas o combustible del nuevo montaje en la plataforma");
            GD.Print(FormattableString.Invariant($"MOONLANDTST DESIGN OK parts={count} fuel={flight.C22ActiveVessel.FuelMass:F3}"));
        }
        else if (System.Environment.GetEnvironmentVariable("ORS_CI_MOON_RESERVE_DESIGN") == "1")
            GD.Print($"MOONRESERVETST DESIGN OK parts={count} fuel={flight.C22ActiveVessel.FuelMass:F3}");
        if (System.Environment.GetEnvironmentVariable("ORS_CI_C22_N5_QUALIFIED") == "1")
            await flight.C22MeasureTwoQualifiedLandings(tree);
        else if (tenKilometres)
            await flight.C22CheckTenKilometreChallenge(tree);
        else
            await flight.C22CheckRepeatLanding(tree);
    }
}

public partial class Main
{
    internal async Task C22CheckRepeatLanding(SceneTree tree)
    {
        FlightSimulator flight = _sim;
        FlightIncome income = _income ?? throw new InvalidOperationException("No se cargo la carrera para N5");
        for (int frames = 0; frames < 180 && flight.Mode == FlightMode.Physics; frames++)
            await C22Wait(tree, 1);
        C22RequireFlight(flight.Mode == FlightMode.Landed && income.Career.Funds == 1200
            && income.Career.CompletedMissions == 0 && !income.HasArmedLanding,
            "La nave recuperable no quedo en plataforma sin cobro");

        double firstPeak = await C22RepeatLandingSortie(tree, flight, 1_000.0, deploy: true);
        C22RequireFlight(firstPeak >= 1_000.0 && flight.Mode == FlightMode.Landed
            && flight.LandingPaid && C22CareerRestored(),
            $"El primer vuelo no termino en pago: {C22RepeatState(flight)}");
        double firstImpact = flight.LastImpactSpeed;
        string paid = File.ReadAllText(GameFlow.CareerPath);
        C22RequireFlight(flight.Vessel.Parts.Count(part => part.Attached && part.Definition.IsEngine) == 2
            && flight.Vessel.HasReachableFuel && flight.Vessel.DeployedParachuteArea > 0,
            $"El primer aterrizaje no dejo motores/paracaidas operables: {C22RepeatState(flight)}");
        string paidNotice = Hud.LandedPaidNotice(198, 1398);
        C22RequireFlight(_hud.MessageText == paidNotice, "El primer aterrizaje no anuncio el premio");
        await C22Wait(tree, 320);
        C22RequireFlight(_hud.MessageText != paidNotice, "No se separaron los avisos de ambos contactos");
        GD.Print(FormattableString.Invariant(
            $"C22N5TST FIRST OK peak={firstPeak:F3} impact={firstImpact:F3} funds={income.Career.Funds:F0} missions={income.Career.CompletedMissions} area={flight.Vessel.DeployedParachuteArea:F1}"));

        // Conserva incluso los paracaidas abiertos: es la misma nave, sin F9,
        // reversion, reposicionamiento, recarga de combustible ni otros atajos.
        double secondPeak = await C22RepeatLandingSortie(tree, flight, 25.0, deploy: false);
        C22RequireFlight(_sim == flight && flight.Mode == FlightMode.Landed && flight.LastImpactSpeed > 0
            && secondPeak >= 25.0 && secondPeak < 1_000.0 && !income.HasArmedLanding && C22CareerRestored()
            && _hud.MessageText != paidNotice && File.ReadAllText(GameFlow.CareerPath) == paid
            && !File.Exists(GameFlow.CareerPath + PlayerFile.BackupSuffix)
            && !File.Exists(GameFlow.SavePath) && !File.Exists(GameFlow.ChallengePath),
            $"El segundo contacto recobro, escribio datos o no llego a tierra: {C22RepeatState(flight)}");
        GD.Print(FormattableString.Invariant(
            $"C22N5TST REPEAT OK sameFlight=True peak={secondPeak:F3} impact={flight.LastImpactSpeed:F3} funds={income.Career.Funds:F0} missions={income.Career.CompletedMissions}"));
    }

    private async Task<double> C22RepeatLandingSortie(
        SceneTree tree, FlightSimulator flight, double targetAltitude, bool deploy)
    {
        C22RequireFlight(_sim == flight && flight.Mode == FlightMode.Landed && flight.Vessel.HasReachableFuel,
            $"No se puede despegar de la plataforma: {C22RepeatState(flight)}");
        await C22Hold(this, tree, Key.W, 80);
        C22RequireFlight(C22Near(flight.Throttle, 1), "W no preparo el acelerador del despegue");
        C22TapFlightKey(Key.Enter);
        C22RequireFlight(flight.Mode == FlightMode.Physics
            && flight.Vessel.Parts.Count(p => p.Attached && p.Definition.IsEngine && p.EngineOn) == 2,
            $"Enter no encendio ambos motores: {C22RepeatState(flight)}");

        double peak = flight.Altitude;
        Key? steer = null;
        async Task Advance()
        {
            C22SteerForAscent(flight, ref steer);
            await C22Wait(tree, 1);
            peak = System.Math.Max(peak, flight.Altitude);
            C22RequireFlight(_sim == flight && (deploy || (peak < 1_000.0 && _income?.HasArmedLanding == false)),
                "La segunda salida cambio de nave o califico como una nueva mision");
        }

        try
        {
            for (int frames = 0; frames < 4800 && flight.Mode == FlightMode.Physics
                && flight.Altitude < targetAltitude; frames++)
                await Advance();
            C22RequireFlight(flight.Mode == FlightMode.Physics && flight.Altitude >= targetAltitude
                && flight.VerticalSpeed > 0 && (!deploy || _income?.HasArmedLanding == true),
                $"No hubo ascenso hasta {targetAltitude}; {C22RepeatState(flight)}");

            C22Press(Key.S, true);
            for (int frames = 0; frames < 80; frames++)
                await Advance();
            C22Press(Key.S, false);
            C22RequireFlight(C22Near(flight.Throttle, 0), "No se corto el acelerador");

            if (deploy)
            {
                for (int frames = 0; frames < 6000 && flight.Mode == FlightMode.Physics
                    && !(flight.Altitude < 250 && flight.VerticalSpeed < -10
                        && ParachuteRules.CanDeploy(flight).CanDeploy); frames++)
                    await Advance();
                C22RequireFlight(flight.Altitude < 250 && flight.VerticalSpeed < -10
                    && ParachuteRules.CanDeploy(flight).CanDeploy,
                    $"No hubo descenso apto para abrir F bajo 250 m: {C22RepeatState(flight)}");
                C22TapFlightKey(Key.F);
                C22RequireFlight(flight.Vessel.DeployedParachuteArea >= 60,
                    "F no abrio el conjunto de paracaidas");
            }

            for (int frames = 0; frames < 7500 && flight.Mode == FlightMode.Physics; frames++)
                await Advance();
            C22RequireFlight(flight.Mode == FlightMode.Landed && flight.LastImpactSpeed > 0,
                $"El vuelo no toco tierra de nuevo: {C22RepeatState(flight)}");
            return peak;
        }
        finally
        {
            if (steer is Key held)
                C22Press(held, false);
            C22Press(Key.S, false);
        }
    }

    private static string C22RepeatState(FlightSimulator flight) => FormattableString.Invariant(
        $"mode={flight.Mode} height={flight.Altitude:F3} speed={flight.VerticalSpeed:F3} impact={flight.LastImpactSpeed:F3} fuel={flight.Vessel.FuelMass:F3} area={flight.Vessel.DeployedParachuteArea:F1} parts={flight.Vessel.Parts.Count(part => part.Attached)}");
}
