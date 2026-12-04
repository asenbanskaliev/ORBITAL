using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Career;
using Ors.Core.Challenges;
using Ors.Core.Persistence;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Menu
{
    private async void RunC22Purchase()
    {
        SceneTree tree = GetTree();
        try
        {
            if (SelfTest.HasFlag("--editor-stage-scope-test"))
            {
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                C22ClickMenuButton("menu.build");
                for (int frame = 0; frame < 180 && tree.CurrentScene is not Editor; frame++)
                    await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                C22RequireReopen(tree.CurrentScene is Editor, "Construir no abrió la comparación de etapas.");
                GD.Print("STAGESCOPE MENU BUILD OK");
                ((Editor)tree.CurrentScene!).RunStageScopeTest();
                return;
            }

            if (SelfTest.HasFlag("--editor-reflection-test"))
            {
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                C22ClickMenuButton("menu.build");
                for (int frame = 0; frame < 180 && tree.CurrentScene is not Editor; frame++)
                    await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                C22RequireReopen(tree.CurrentScene is Editor, "Construir no abrió el editor de marcas.");
                GD.Print("REFLECTION MENU BUILD OK");
                ((Editor)tree.CurrentScene!).RunReflectionVisualTest();
                return;
            }

            if (SelfTest.HasFlag("--editor-atlas-test"))
            {
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                C22ClickMenuButton("menu.build");
                for (int frame = 0; frame < 180 && tree.CurrentScene is not Editor; frame++)
                    await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                C22RequireReopen(tree.CurrentScene is Editor, "Construir no abrió el Atlas.");
                GD.Print("ATLASCATALOG MENU BUILD OK");
                ((Editor)tree.CurrentScene!).RunAtlasCatalogTest();
                return;
            }

            if (SelfTest.HasFlag("--editor-mounted-rotation-test"))
            {
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                C22ClickMenuButton("menu.build");
                for (int frames = 0; frames < 180 && tree.CurrentScene is not Editor; frames++)
                    await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                C22RequireReopen(tree.CurrentScene is Editor, "Construir no abrió el editor normal.");
                GD.Print("MOUNTEDROTATION MENU BUILD OK");
                ((Editor)tree.CurrentScene!).RunMountedRotationTest();
                return;
            }

            if (System.Environment.GetEnvironmentVariable("ORS_CI_MENU_FREE_FLIGHT") == "1"
                && System.Environment.GetEnvironmentVariable("ORS_EDITOR_CHECK_FREE_FLIGHT") == "1")
            {
                _ = Editor.RequirePersistStageDraftProfile();
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                C22ClickMenuButton("menu.build");
                for (int frames = 0; frames < 180 && tree.CurrentScene is not Editor; frames++)
                    await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                C22RequireReopen(tree.CurrentScene is Editor, "Construir no abrió el editor para el vuelo libre");
                GD.Print("INTEGRATEDFLIGHT MENU BUILD OK");
                ((Editor)tree.CurrentScene!).RunPersistStageDraftTest();
                return;
            }

            string? stageMode = System.Environment.GetEnvironmentVariable("ORS_CI_MOON_STAGE_CHECKPOINT");
            if ((PadVisualAudit.Enabled && HorizonVisualAudit.Enabled || stageMode is "earn" or "fly"
                    || System.Environment.GetEnvironmentVariable("ORS_CI_EDITOR_LAUNCH_SAVE_REFUSED") == "1"
                    || System.Environment.GetEnvironmentVariable("ORS_CI_LOSS_RECOVERY") == "1"
                    || System.Environment.GetEnvironmentVariable("ORS_CI_FLIGHT_PART_CLICK") == "1"
                    || System.Environment.GetEnvironmentVariable("ORS_CI_FIRST_MOON_LEG") == "1"
                    || System.Environment.GetEnvironmentVariable("ORS_CI_MAP_PLANET_VOLUME") == "1")
                && SelfTest.HasFlag("--c22-build-launch-test"))
            {
                // A release executable cannot override project.godot's startup
                // scene from CLI. Use the actual menu button; Editor owns the test.
                Editor.C22ValidateProfile(fresh: stageMode != "fly");
                bool moonProbe = System.Environment.GetEnvironmentVariable("ORS_CI_FIRST_MOON_LEG") == "1";
                if (moonProbe && stageMode != "fly" || stageMode == "earn")
                {
                    string profile = System.Environment.GetEnvironmentVariable("ORS_CI_C22_PROFILE")!;
                    C22RequireReopen(Main.C22ProfileSnapshot(profile).Length == 0, "El perfil lunar no está vacío.");
                }
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                if (PadVisualAudit.Enabled && HorizonVisualAudit.Enabled)
                    await PadVisualAudit.Prepare(tree);
                if (C22PracticeJourneyEnabled)
                    await C22PracticeJourneyEnterFromHub(tree, stageMode ?? throw new InvalidOperationException("Falta fase de práctica"));
                else
                    C22ClickMenuButton("menu.build");
                for (int frames = 0; frames < 180 && tree.CurrentScene is not Editor; frames++)
                    await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                C22RequireReopen(tree.CurrentScene is Editor, "El menú exportado no abrió el editor.");
                if (stageMode is "earn" or "fly")
                    GD.Print($"MOONSTAGETST MENU OK phase={stageMode} pid={System.Environment.ProcessId}");
                else if (moonProbe)
                    GD.Print($"MOONLEGTST MENU BUILD OK pid={System.Environment.ProcessId} blank=True");
                return;
            }

            Editor.C22ValidateProfile(fresh: false);
            string? mode = System.Environment.GetEnvironmentVariable(Editor.C22PurchaseMode);
            C22RequireReopen(mode is "buy" or "check", "Modo de compra invalido");
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            C22ClickMenuButton("menu.build");
            for (int frames = 0; frames < 180 && tree.CurrentScene is not Editor; frames++)
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);

            C22RequireReopen(tree.CurrentScene is Editor, "Construir del menu no abrio el editor");
            await ((Editor)tree.CurrentScene!).C22CheckPurchase(tree, verifyExisting: mode == "check");
            tree.Quit(0);
        }
        catch (Exception error)
        {
            GD.PrintErr("C22BUILDTST FAILED purchase: " + error.Message);
            tree.Quit(1);
        }
    }
}

public partial class Editor
{
    internal const string C22PurchaseMode = "ORS_CI_C22_PURCHASE_MODE";
    private const string C22UpgradeId = "upgrade_rcs";
    private const double C22FundsBeforePurchase = 1398;

    internal async Task C22CheckPurchase(SceneTree tree, bool verifyExisting)
    {
        CareerUpgrade offer = UpgradeTree.Find(C22UpgradeId)
            ?? throw new InvalidOperationException("No se encontro la mejora del recorrido");
        double expectedFunds = C22FundsBeforePurchase - offer.Cost;
        string challengeBefore = File.ReadAllText(GameFlow.ChallengePath);
        string careerBefore = File.ReadAllText(GameFlow.CareerPath);
        string slotBefore = File.ReadAllText(GameFlow.SavePath);
        C22Assert(_challenges.CompletedSteps(Main.C22ChallengeId) == 1
            && _challenges.ToJson() == challengeBefore && _career.CompletedMissions == 1,
            "El editor no leyo el paso real de 5 km y una mision");

        string offerText = string.Format(Localization.Get("shop.offer"), UpgradeText.Name(offer), offer.Cost);
        C22Key(Key.F7);
        await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        C22Assert(_shop.IsOpen, "F7 no abrio la tienda");
        Button[] buttons = _shop.FindChildren("*", "Button", true, false).OfType<Button>()
            .Where(button => button.Text == offerText && button.IsVisibleInTree()).ToArray();

        if (verifyExisting)
        {
            C22Assert(buttons.Length == 0 && CareerUpgrades.IsPurchased(_career, C22UpgradeId)
                && _career.Funds == expectedFunds && File.Exists(GameFlow.UpgradePath)
                && careerBefore == File.ReadAllText(GameFlow.CareerPath)
                && challengeBefore == File.ReadAllText(GameFlow.ChallengePath)
                && slotBefore == File.ReadAllText(GameFlow.SavePath),
                "El editor de un proceso nuevo no recupero fondos, mejora y desafio");
            GD.Print(FormattableString.Invariant(
                $"C22PURCHASETST REOPEN OK id={C22UpgradeId} funds={_career.Funds:F0} steps=1 pid={System.Environment.ProcessId}"));
            return;
        }

        C22Assert(buttons.Length == 1 && !CareerUpgrades.IsPurchased(_career, C22UpgradeId)
            && _career.Funds == C22FundsBeforePurchase && !File.Exists(GameFlow.UpgradePath)
            && careerBefore == File.ReadAllText(GameFlow.CareerPath)
            && challengeBefore == File.ReadAllText(GameFlow.ChallengePath)
            && slotBefore == File.ReadAllText(GameFlow.SavePath),
            "Solo abrir la tienda altero los archivos o no puso a la vista la oferta");
        GD.Print("C22PURCHASETST OFFER OK");

        // El boton real llama Buy y el editor recibe Purchased; el arnes no
        // escribe fondos, mejoras ni progreso ni invoca la compra directamente.
        Vector2 center = buttons[0].GetGlobalRect().GetCenter();
        C22Assert(GetViewport().GetVisibleRect().HasPoint(center), "Oferta fuera de la vista");
        Click(center);
        await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);

        C22Assert(_shop.IsOpen && CareerUpgrades.IsPurchased(_career, C22UpgradeId)
            && _career.Funds == expectedFunds && _career.CompletedMissions == 1
            && _shop.Notice == string.Format(Localization.Get("shop.bought"), UpgradeText.Name(offer), offer.Cost),
            $"El clic no realizo una sola compra: saldo={_career.Funds}, aviso={_shop.Notice}");
        CareerState diskCareer = CareerState.FromJson(File.ReadAllText(GameFlow.CareerPath));
        CareerUpgrades.FromJson(File.ReadAllText(GameFlow.UpgradePath), diskCareer);
        string challengeAfter = File.ReadAllText(GameFlow.ChallengePath);
        C22Assert(diskCareer.Funds == expectedFunds && diskCareer.CompletedMissions == 1
            && CareerUpgrades.IsPurchased(diskCareer, C22UpgradeId)
            && ChallengeProgress.FromJson(challengeAfter).CompletedSteps(Main.C22ChallengeId) == 1
            && challengeAfter == challengeBefore
            && File.ReadAllText(GameFlow.ChallengePath + PlayerFile.BackupSuffix) == challengeBefore
            && File.ReadAllText(GameFlow.CareerPath + PlayerFile.BackupSuffix) == careerBefore
            && slotBefore == File.ReadAllText(GameFlow.SavePath),
            "La compra no reescribio los tres primarios sin alterar desafio o partida");
        C22Key(Key.F7);
        C22Assert(!_shop.IsOpen, "F7 no cerro la tienda");
        GD.Print(FormattableString.Invariant(
            $"C22PURCHASETST BUY OK id={C22UpgradeId} cost={offer.Cost:F0} funds={diskCareer.Funds:F0} missions=1 steps=1 pid={System.Environment.ProcessId}"));
    }
}
