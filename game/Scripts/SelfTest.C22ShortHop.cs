using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Physics;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Main
{
    private static bool C22ShortHopEnabled =>
        System.Environment.GetEnvironmentVariable("ORS_CI_C22_SHORT_HOP") == "1";

    private async Task C22CheckNoInitialPadReward(SceneTree tree, FlightSimulator flight)
    {
        FlightIncome income = _income ?? throw new InvalidOperationException("No se cargo la carrera para N6");
        for (int frames = 0; frames < 30; frames++)
        {
            C22RequireFlight(_sim == flight && flight.Mode == FlightMode.Landed && !flight.LandingPaid
                && C22UnpaidLandingState(income) && !File.Exists(GameFlow.CareerPath),
                $"El contacto inicial armo o pago una mision: saldo={income.Career.Funds}, aviso={_hud.MessageText}");
            await C22Wait(tree, 1);
        }

        GD.Print("C22HOPTST INITIAL CONTACT OK funds=1200 missions=0 rewardNotice=False");
    }

    private async Task C22CheckShortHopAndPause(
        SceneTree tree, FlightSimulator flight, FlightIncome income, string profile, string[] initialFiles)
    {
        // N4: la nave debe separarse por sus propios medios y regresar sin
        // alcanzar el umbral. Observar tambien el ascenso residual tras S.
        C22TapFlightKey(Key.Enter);
        C22RequireFlight(flight.Mode == FlightMode.Physics, "Enter no inicio el salto corto");
        double peak = flight.Altitude;
        void ObserveShortHop()
        {
            peak = System.Math.Max(peak, flight.Altitude);
            C22RequireFlight(_sim == flight && peak < 1_000.0 && !flight.LandingPaid
                && C22UnpaidLandingState(income),
                $"El salto corto alcanzo el umbral o pago: maxima={peak}, saldo={income.Career.Funds}, aviso={_hud.MessageText}");
        }

        Key? correction = null;
        try
        {
            C22Press(Key.W, true);
            for (int frames = 0; frames < 1200 && flight.Mode == FlightMode.Physics
                && flight.Altitude < 120.0; frames++)
            {
                C22SteerForAscent(flight, ref correction);
                await C22Wait(tree, 1);
                ObserveShortHop();
            }
        }
        finally
        {
            if (correction is Key held)
                C22Press(held, false);
            C22Press(Key.W, false);
        }

        C22RequireFlight(peak >= 120.0 && flight.Mode == FlightMode.Physics && flight.VerticalSpeed > 0,
            $"El salto no tuvo ascenso real de 120 m; {C22LiftState(flight)}");
        try
        {
            C22Press(Key.S, true);
            for (int frames = 0; frames < 80; frames++)
            {
                await C22Wait(tree, 1);
                ObserveShortHop();
            }
        }
        finally
        {
            C22Press(Key.S, false);
        }

        C22RequireFlight(C22Near(flight.Throttle, 0), "No se corto el acelerador");
        for (int frames = 0; frames < 2400 && flight.Mode == FlightMode.Physics
            && !(flight.VerticalSpeed <= -10 && ParachuteRules.CanDeploy(flight).CanDeploy); frames++)
        {
            await C22Wait(tree, 1);
            ObserveShortHop();
        }

        C22RequireFlight(flight.Mode == FlightMode.Physics && flight.VerticalSpeed <= -10
            && ParachuteRules.CanDeploy(flight).CanDeploy, "El salto no alcanzo descenso valido");
        C22TapFlightKey(Key.F);
        C22RequireFlight(flight.Vessel.DeployedParachuteArea > 0, "F no abrio el paracaidas del salto corto");
        for (int frames = 0; frames < 4800 && flight.Mode == FlightMode.Physics; frames++)
        {
            await C22Wait(tree, 1);
            ObserveShortHop();
        }

        C22RequireFlight(flight.Mode == FlightMode.Landed && flight.LastImpactSpeed > 0
            && initialFiles.SequenceEqual(C22ProfileSnapshot(profile)),
            $"No hubo aterrizaje real sin archivos nuevos: modo={flight.Mode}, pico={peak}");
        ObserveShortHop();
        GD.Print(FormattableString.Invariant(
            $"C22HOPTST SHORT LANDING OK peak={peak:F3} impact={flight.LastImpactSpeed:F3} funds={income.Career.Funds:F0} missions={income.Career.CompletedMissions} rewardNotice=False"));

        // Pantalla 10: no usar PauseGame ni emitir el evento del boton; pasar
        // por Escape, el boton visible y el cambio de escena del jugador.
        C22TapFlightKey(Key.Escape);
        C22RequireFlight(_paused && _pause.IsOpen, "Escape no abrio la pausa real");
        await C22Wait(tree, 2);
        Button menu = _pause.PanelRoot.FindChildren("*", "Button", true, false).OfType<Button>()
            .Single(button => button.Text == Localization.Get("pause.menu") && button.IsVisibleInTree());
        Vector2 center = menu.GetGlobalRect().GetCenter();
        C22RequireFlight(GetViewport().GetVisibleRect().HasPoint(center), "Boton de menu fuera de la vista");
        Vector2 position = GetViewport().GetFinalTransform() * center;
        foreach (bool pressed in new[] { true, false })
        {
            Input.ParseInputEvent(new InputEventMouseButton
            {
                Position = position,
                GlobalPosition = position,
                ButtonIndex = MouseButton.Left,
                Pressed = pressed,
            });
        }
        Input.FlushBufferedEvents();

        for (int frames = 0; frames < 180 && tree.CurrentScene is not Menu; frames++)
            await C22Wait(tree, 1);
        C22RequireFlight(tree.CurrentScene is Menu menuScreen && menuScreen.SceneFilePath == "res://Scenes/Menu.tscn"
            && initialFiles.SequenceEqual(C22ProfileSnapshot(profile)),
            "El boton real no volvio al menu o guardo el salto por su cuenta");
        GD.Print("C22HOPTST PAUSE MENU OK");
    }

    private bool C22UnpaidLandingState(FlightIncome income)
    {
        string exampleReward = Hud.LandedPaidNotice(198, 1398);
        int amount = exampleReward.IndexOf("198", StringComparison.Ordinal);
        string rewardPrefix = amount > 0 ? exampleReward[..amount] : exampleReward;
        return !income.HasArmedLanding && income.Career.Funds == 1200
            && income.Career.CompletedMissions == 0
            && !_hud.MessageText.StartsWith(rewardPrefix, StringComparison.Ordinal);
    }
}
