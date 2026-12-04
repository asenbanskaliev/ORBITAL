using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Menu
{
    private static bool C22PracticeJourneyEnabled =>
        System.Environment.GetEnvironmentVariable("ORS_CI_LUNAR_PRACTICE_COMBINED") == "1";

    private async Task C22PracticeJourneyEnterFromHub(SceneTree tree, string phase)
    {
        if (phase is not ("earn" or "fly") || LunarPracticeGuide.Enabled)
            throw new InvalidOperationException("La practica de cada proceso debe comenzar desactivada");
        C22ClickMenuButton("menu.career");
        for (int frames = 0; frames < 180 && tree.CurrentScene is not Hub; frames++)
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        var hub = tree.CurrentScene as Hub ?? throw new InvalidOperationException("Carrera no abrió el Hub real");
        await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        int expectedFunds = phase == "earn" ? 1200 : 1398;
        int expectedMissions = phase == "earn" ? 0 : 1;
        string[] paths = { GameFlow.CareerPath, GameFlow.UpgradePath, GameFlow.SavePath, GameFlow.ChallengePath, GameFlow.DesignPath };
        string[] ReadFiles() => paths.Select(path => File.Exists(path) ? File.ReadAllText(path) : "<absent>").ToArray();
        string[] before = ReadFiles();
        var toggle = (Button)hub.FindChild("LunarPracticeToggle", true, false)!;
        var card = (Control)hub.FindChild("LunarPracticeDetails", true, false)!;
        var recipe = (Label)hub.FindChild("LunarPracticeRecipe", true, false)!;
        var actions = (Control)hub.FindChild("Actions", true, false)!;
        if (card.IsVisibleInTree() || hub.Career.Funds != expectedFunds || hub.Career.CompletedMissions != expectedMissions)
            throw new InvalidOperationException("No se observó perfil de juego real antes de activar la guía");

        PracticeClick(hub, toggle);
        await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        string moneyCue = phase == "earn"
            ? LunarPracticeGuide.Text("Faltan 120 créditos", "Short by 120 credits")
            : LunarPracticeGuide.Text("Con saldo suficiente", "With enough funds");
        if (!LunarPracticeGuide.Enabled || !card.IsVisibleInTree() || !recipe.IsVisibleInTree()
            || !hub.GetViewportRect().Encloses(card.GetGlobalRect()) || card.GetGlobalRect().Intersects(actions.GetGlobalRect())
            || !recipe.Text.Contains("1320", StringComparison.Ordinal) || !recipe.Text.Contains(moneyCue, StringComparison.Ordinal)
            || !recipe.Text.Contains(LunarPracticeGuide.Text("amerizaje", "splashdown"), StringComparison.Ordinal)
            || !before.SequenceEqual(ReadFiles()) || hub.Career.Funds != expectedFunds || hub.Career.CompletedMissions != expectedMissions)
            throw new InvalidOperationException("La ficha no mostró la compra legítima o modificó datos");
        GD.Print($"LUNARPRACTICEROUTETST HUB OK phase={phase} funds={expectedFunds} missions={expectedMissions} noWrites=True");

        Button build = actions.GetChildren().OfType<Button>().Single(item => item.Text == Localization.Get("hub.action.build"));
        PracticeClick(hub, build);
    }
}

public partial class Main
{
    private void C22PracticeJourneyHint(string milestone, string spanish, string english)
    {
        if (System.Environment.GetEnvironmentVariable("ORS_CI_LUNAR_PRACTICE_COMBINED") != "1")
            return;
        string prefix = LunarPracticeGuide.Text("Práctica: ", "Practice: ");
        string hint = prefix + LunarPracticeGuide.Text(spanish, english);
        // MeasureTelemetry publica la misma Label de _Process: no crea una
        // segunda interfaz ni acelera el reloj para obtener la comprobación.
        bool forAtlasCapture = System.Environment.GetEnvironmentVariable("ORS_CI_ATLAS_STOCK_CAPTURE") is not null;
        bool openDetails = forAtlasCapture && _hud.AtlasDetails.IsVisibleInTree() && !_hud.AtlasLegacyVisible;
        if (openDetails)
            ClickOrdinaryButton(_hud.AtlasDetails);
        var painted = _hud.MeasureTelemetry();
        bool actualVisibleLabel = _hud.FindChildren("*", "Label", true, false).OfType<Label>().Any(label =>
            label.IsVisibleInTree() && label.Text == painted.Text && label.Text.Contains(hint, StringComparison.Ordinal));
        if (openDetails)
        {
            ClickOrdinaryButton(_hud.AtlasDetails);
            _hud.AtlasDetails.ReleaseFocus();
        }
        C22RequireFlight(LunarPracticeGuide.Enabled && _hud.Sim == _sim && actualVisibleLabel,
            $"La pista {milestone} no está en la etiqueta real; se esperó: {hint}");
        GD.Print($"LUNARPRACTICEROUTETST HINT OK step={milestone}");
    }
}
