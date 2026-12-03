using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Career;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Settings;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Menu
{
    private async void RunC21739Ui()
    {
        SceneTree tree = GetTree();
        try
        {
            Editor.C22ValidateProfile(fresh: true);
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);

            string settingsPath = Path.Combine(GameFlow.UserDataDir, "ajustes.json");
            var settings = C21739Collision.Seed(settingsPath,
                """{"Version":99,"FutureOnly":{"sentinel":"ors-c21-settings-v99"}}""",
                () => GameSettingsStore.Save(GameFlow.Settings, settingsPath));
            C22ClickMenuButton("menu.settings");
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            GetChildren().OfType<SettingsPanel>().Single().C21739CheckRefusal(settings, settingsPath);
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);

            string careerPath = GameFlow.CareerPath;
            var career = C21739Collision.Seed(careerPath,
                """{"Version":99,"Funds":9500,"UnlockedParts":[],"CompletedMissions":8}""",
                () => CareerRules.NewCareer().SaveFile(careerPath));
            C22ClickMenuButton("menu.build");
            for (int frames = 0; frames < 180 && tree.CurrentScene is not Editor; frames++)
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);

            C21739Collision.Require(tree.CurrentScene is Editor, "El menú no llegó al editor.");
            await ((Editor)tree.CurrentScene!).C21739CheckPaletteRefusal(tree, career, careerPath);
            tree.Quit(0);
        }
        catch (Exception error)
        {
            GD.PrintErr("C21739UITST FAILED: " + error);
            tree.Quit(1);
        }
    }
}

public partial class SettingsPanel
{
    internal void C21739CheckRefusal(C21739Collision collision, string path)
    {
        var back = FindChildren("*", "Button", true, false).OfType<Button>()
            .Single(button => button.Text == Localization.Get("settings.back"));
        bool wasMuted = GameSettingsStore.Load(path).Muted;

        // El cambio del control emite Toggled; Volver emite la señal pública del botón.
        _mute.ButtonPressed = !wasMuted;
        string warning = Localization.Get("settings.saveFailedRetry");
        C21739Collision.Require(_status.Text == warning && _settings.Muted != wasMuted,
            "El control no notificó que el ajuste de sesión no se guardó.");
        collision.RequireUnchanged();
        back.EmitSignal(Button.SignalName.Pressed);
        C21739Collision.Require(Visible && !IsQueuedForDeletion() && _status.Text == warning,
            "Volver cerró el panel o quitó el aviso pese al fallo.");
        collision.RequireUnchanged();

        collision.Unblock();
        back.EmitSignal(Button.SignalName.Pressed);
        C21739Collision.Require(!Visible && IsQueuedForDeletion() && GameSettingsStore.Load(path).Muted != wasMuted,
            "Volver no reintentó, guardó y cerró tras quitar el bloqueo.");
        collision.RequireArchived();
        GD.Print("C21739UITST SETTINGS REFUSED BACK RETRY OK");
    }
}

public partial class Editor
{
    internal async Task C21739CheckPaletteRefusal(SceneTree tree, C21739Collision collision, string path)
    {
        PartDefinition part = PartCatalog.All.First(candidate =>
            !CareerRules.IsUnlocked(_career, candidate.Id)
            && UpgradeTree.UpgradeForPart(candidate.Id) is null
            && CareerRules.PriceOf(candidate.Id) <= _career.Funds
            && _paletteButtons.Any(button => button.Text == candidate.DisplayName));
        Button button = _paletteButtons.Single(candidate => candidate.Text == part.DisplayName);
        _paletteScroll.EnsureControlVisible(button);
        await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        Vector2 center = button.GetGlobalRect().GetCenter();
        C22Assert(_paletteScroll.GetGlobalRect().HasPoint(center), "La pieza de compra quedó fuera de la paleta.");
        double initialFunds = _career.Funds;
        double expectedFunds = initialFunds - CareerRules.PriceOf(part.Id);

        Click(center);
        string warning = Localization.Get("editor.notice.purchaseSaveFailedRetry");
        C22Assert(CareerRules.IsUnlocked(_career, part.Id) && _career.Funds == expectedFunds
            && _status.Text.StartsWith(warning, StringComparison.Ordinal),
            $"No se vio la compra de sesión con un aviso veraz: {_status.Text}");
        collision.RequireUnchanged();

        Click(center);
        C22Assert(_career.Funds == expectedFunds && _status.Text.StartsWith(warning, StringComparison.Ordinal),
            "El reintento fallido volvió a cobrar u ocultó la advertencia.");
        collision.RequireUnchanged();
        collision.Unblock();

        Click(center);
        CareerState disk = CareerState.LoadFile(path, out bool recovered);
        C22Assert(!recovered && CareerRules.IsUnlocked(disk, part.Id) && disk.Funds == expectedFunds
            && _career.Funds == expectedFunds
            && _status.Text.StartsWith(Localization.Get("editor.notice.purchaseSaved"), StringComparison.Ordinal),
            $"El reintento no persistió la compra sin cobrar dos veces: {_status.Text}");
        collision.RequireArchived();
        GD.Print($"C21739UITST PALETTE REFUSED RETRY OK part={part.Id} start={initialFunds} end={expectedFunds}");
    }
}

// El único cambio artificial es el destino de archivo en un perfil temporal.
// El guardar se efectúa únicamente por los callbacks de la escena.
internal sealed class C21739Collision
{
    private const string Blocker = "colisión deliberada de archivo";
    private readonly string _path;
    private readonly string _archive;
    private readonly byte[] _initial;
    private readonly byte[] _future;

    private C21739Collision(string path, byte[] initial, byte[] future)
    {
        _path = path;
        _archive = path + PlayerFile.BackupSuffix + ".future-" + Convert.ToHexString(SHA256.HashData(future));
        _initial = initial;
        _future = future;
    }

    internal static C21739Collision Seed(string path, string future, Action seed)
    {
        Require(!File.Exists(path) && !Directory.Exists(path)
            && !File.Exists(path + PlayerFile.BackupSuffix) && !Directory.Exists(path + PlayerFile.BackupSuffix),
            "Se necesita un perfil realmente nuevo.");
        seed();
        var fixture = new C21739Collision(path, File.ReadAllBytes(path), Encoding.UTF8.GetBytes(future));
        Require(!File.Exists(fixture._archive) && !Directory.Exists(fixture._archive), "Archivo de prueba previo.");
        File.WriteAllBytes(path + PlayerFile.BackupSuffix, fixture._future);
        File.WriteAllText(fixture._archive, Blocker);
        return fixture;
    }

    internal void RequireUnchanged()
    {
        Require(File.ReadAllBytes(_path).SequenceEqual(_initial)
            && File.ReadAllBytes(_path + PlayerFile.BackupSuffix).SequenceEqual(_future)
            && File.ReadAllText(_archive) == Blocker, "El fallo cambió un archivo de entrada.");
    }

    internal void Unblock()
    {
        RequireUnchanged();
        File.Delete(_archive);
    }

    internal void RequireArchived() => Require(File.ReadAllBytes(_archive).SequenceEqual(_future),
        "El reintento no preservó el testigo de la versión futura.");

    internal static void Require(bool ok, string why)
    {
        if (!ok)
            throw new InvalidOperationException(why);
    }
}
