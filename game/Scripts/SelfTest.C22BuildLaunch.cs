using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Editor
{
    private const string C22BuildLaunchFlag = "--c22-build-launch-test";
    private int? _c22ObservedEnter;

    private bool C22RequireFreshProfile()
    {
        try
        {
            C22ValidateProfile(fresh: System.Environment.GetEnvironmentVariable("ORS_CI_MOON_STAGE_CHECKPOINT") != "fly");
            return true;
        }
        catch (Exception error)
        {
            GD.PrintErr("C22BUILDTST FAILED profile: " + error.Message);
            GetTree().Quit(1);
            return false;
        }
    }

    internal static void C22ValidateProfile(bool fresh)
    {
        const string prefix = "ors-ci-c22-editor-";
        string? configured = System.Environment.GetEnvironmentVariable("ORS_CI_C22_PROFILE");
        C22Assert(OperatingSystem.IsWindows() && Path.IsPathFullyQualified(configured ?? ""),
            "Perfil Win64 temporal explicito requerido");
        string profile = Path.TrimEndingDirectorySeparator(Path.GetFullPath(configured!));
        string temp = Path.TrimEndingDirectorySeparator(Path.GetFullPath(Path.GetTempPath()));
        string name = Path.GetFileName(profile);
        C22Assert(name.StartsWith(prefix, StringComparison.Ordinal)
            && Guid.TryParseExact(name[prefix.Length..], "N", out _)
            && string.Equals(Path.GetDirectoryName(profile), temp, StringComparison.OrdinalIgnoreCase)
            && string.Equals(System.Environment.GetEnvironmentVariable("APPDATA"), profile, StringComparison.OrdinalIgnoreCase)
            && Directory.Exists(profile)
            && (File.GetAttributes(profile) & FileAttributes.ReparsePoint) == 0,
            "Perfil C22 no aislado");
        string design = Path.GetFullPath(GameFlow.DesignPath);
        string relative = Path.GetRelativePath(profile, design);
        C22Assert(!Path.IsPathRooted(relative)
            && relative != ".."
            && !relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal)
            && (!fresh || (!File.Exists(design) && !File.Exists(design + PlayerFile.BackupSuffix))),
            "La ruta de diseno no esta aislada o ya tiene datos");
        string directory = Path.GetDirectoryName(design)!;
        while (!string.Equals(directory, profile, StringComparison.OrdinalIgnoreCase))
        {
            C22Assert(!Directory.Exists(directory)
                || (File.GetAttributes(directory) & FileAttributes.ReparsePoint) == 0, "Ruta redirigida");
            directory = Path.GetDirectoryName(directory)!;
        }
    }

    private async void RunC22BuildLaunch()
    {
        SceneTree tree = GetTree();
        try
        {
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            if (System.Environment.GetEnvironmentVariable("ORS_CI_MOON_STAGE_CHECKPOINT") == "fly")
            {
                await C22BuildStagedMoonCheckpoint(tree);
                tree.Quit(0);
                return;
            }
            bool tenKilometres = System.Environment.GetEnvironmentVariable("ORS_CI_C22_TEN_KILOMETRES") == "1"
                || System.Environment.GetEnvironmentVariable("ORS_CI_C22_N5_QUALIFIED") == "1";
            if (tenKilometres || System.Environment.GetEnvironmentVariable("ORS_CI_C22_REPEAT_LANDING") == "1")
            {
                await C22RunSymmetricDesign(tree, tenKilometres);
                tree.Quit(0);
                return;
            }

            string design = GameFlow.DesignPath;
            C22Assert(_vessel.Parts.Count == 0 && _rotation == 0, "Editor no arranco vacio");
            if (_symmetry)
                C22Key(Key.X);
            C22Assert(!_symmetry, "La tecla X no apago la simetria");
            C22Assert(GameFlow.Settings.Difficulty == Ors.Core.Career.Difficulty.Normal && GameFlow.PendingTerrainSeed is null,
                "Configuracion inicial no determinista");

            // La sonda usa botones y coordenadas del juego; no llama a Place,
            // Launch ni SaveDesign. La preparacion de scroll solo revela controles.
            await C22PlaceByInput(tree, "engine_kolibri", 0, 0, 1);
            await C22PlaceByInput(tree, "tank_1x2", 0, 1, 2);
            // Separado a proposito: motor y tanque conectados, pero sin mando.
            // No basta con quedar en Editor: el manejador debe recibir Enter.
            _c22ObservedEnter = 0;
            C22Key(Key.Enter);
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            C22Assert(tree.CurrentScene is Editor && _c22ObservedEnter == 1
                && !File.Exists(design) && !File.Exists(design + PlayerFile.BackupSuffix),
                "Enter sin mando debe llegar al Editor sin cambiar la escena ni escribir el diseno");
            string noCommand = Localization.Get("editor.structure.noCommand");
            C22Assert(_status.Text.Contains(noCommand, StringComparison.Ordinal),
                $"La barra no muestra por qué se rechaza el lanzamiento sin mando: {_status.Text}");
            GD.Print($"C22EDITGATETST NO COMMAND OK notice={noCommand}");
            GD.Print("C22BUILDTST NEGATIVE OK");

            await C22PlaceByInput(tree, "capsule_small", 0, 3, 3);
            await C22PlaceByInput(tree, "parachute_2x1", 0, 5, 4);
            var expected = new (string Id, double X, double Y, int Rotation)[]
            {
                ("capsule_small", 0, 3, 0),
                ("engine_kolibri", 0, 0, 0),
                ("parachute_2x1", 0, 5, 0),
                ("tank_1x2", 0, 1, 0),
            };
            C22Assert(C22DesignSignature(_vessel).SequenceEqual(expected) && _vessel.Validate().IsValid,
                "El diseno de cuatro piezas no coincide antes de Enter");
            C22Assert(!File.Exists(design), "El diseno se escribio antes de Enter");
            byte[]? protectedDesign = null;
            if (System.Environment.GetEnvironmentVariable("ORS_CI_EDITOR_LAUNCH_SAVE_REFUSED") == "1")
                protectedDesign = await C22ExpectLaunchSaveRefused(tree, design, expected);
            C22Key(Key.Enter);

            // El Editor puede estar liberado aqui: el reloj y la espera pertenecen al arbol.
            for (int frames = 0; frames < 180 && tree.CurrentScene is not Main; frames++)
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            C22Assert(tree.CurrentScene is Main, "Enter no llevo a Main.tscn antes del limite");
            var flight = (Main)tree.CurrentScene!;
            C22Assert(flight.SceneFilePath == "res://Scenes/Main.tscn", "Escena de vuelo inesperada");
            C22Assert(File.Exists(design) && C22DesignSignature(VesselDesignStore.LoadFile(design)).SequenceEqual(expected),
                "El diseno escrito no conserva las cuatro piezas exactas");
            GD.Print("C22BUILDTST DESIGN OK");
            C22Assert(C22DesignSignature(flight.C22ActiveVessel).SequenceEqual(expected)
                && flight.C22TerrainSeed == 0 && GameFlow.PendingVessel is null,
                "La nave activa o la semilla no coinciden con lo esperado");
            GD.Print("C22BUILDTST FLIGHT OK");
            if (protectedDesign is not null)
            {
                C22Assert(File.ReadAllBytes(design + PlayerFile.BackupSuffix).SequenceEqual(protectedDesign)
                    && !File.ReadAllBytes(design).SequenceEqual(protectedDesign),
                    "El reintento no escribió el plano nuevo y conservó el anterior.");
                GD.Print("C21EDITORLAUNCHTST RETRY OK design=4 previousBackup=preserved");
            }
            else
            {
                if (System.Environment.GetEnvironmentVariable("ORS_CI_PLANET_RELIEF_STUDY") == "1"
                    && PadVisualAudit.Enabled && HorizonVisualAudit.Enabled)
                    await flight.CheckNearReliefProof(tree);
                else if (System.Environment.GetEnvironmentVariable("ORS_CI_PLANET_MOTION_STUDY") == "1"
                    && PadVisualAudit.Enabled && HorizonVisualAudit.Enabled)
                    await flight.CheckPlanetMotionProof(tree);
                else if (PadVisualAudit.Enabled && HorizonVisualAudit.Enabled)
                {
                    await flight.CheckPadLaunchVisuals(tree);
                    await flight.CheckHorizonVisuals(tree);
                    GD.Print("CARTOGRAFIATST OK pad=True lift=True earthGround=True earthLimb=True moonNoHalo=True");
                }
                else if (System.Environment.GetEnvironmentVariable("ORS_CI_FLIGHT_PART_CLICK") == "1")
                    await flight.CheckFlightPartClick(tree);
                else
                    await flight.C22CheckPlayerFlightControls(tree);
            }
            tree.Quit(0);
        }
        catch (Exception error)
        {
            GD.PrintErr("C22BUILDTST FAILED: " + error.Message);
            tree.Quit(1);
        }
    }

    private async Task<byte[]> C22ExpectLaunchSaveRefused(
        SceneTree tree, string design, (string Id, double X, double Y, int Rotation)[] expected)
    {
        C22ValidateProfile(fresh: true);
        // Sólo prepara la generación anterior en disco; la nave actual se construyó con clics.
        Vessel previous = VesselDesignStore.FromJson(VesselDesignStore.ToJson(_vessel));
        previous.Name = "Plano anterior no modificado";
        VesselDesignStore.Save(previous, design);
        byte[] before = File.ReadAllBytes(design);
        string warning = Localization.Get("editor.notice.launchSaveRetry");

        using (File.Open(design, FileMode.Open, System.IO.FileAccess.Read, FileShare.Read))
        {
            int enterBefore = _c22ObservedEnter ?? throw new InvalidOperationException("Contador Enter no activado.");
            C22Key(Key.Enter);
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            C22Assert(ReferenceEquals(tree.CurrentScene, this),
                "C21EDITORLAUNCHTST RED Enter cambió de escena aunque el diseño estaba bloqueado.");
            Rect2 statusRect = _status.GetGlobalRect();
            Vector2 noticeSize = _status.GetThemeFont("font").GetStringSize(
                warning, HorizontalAlignment.Left, -1, _status.GetThemeFontSize("font_size"));
            bool readable = statusRect.Size.X >= noticeSize.X && statusRect.Size.Y >= noticeSize.Y
                && GetViewportRect().Encloses(new Rect2(statusRect.Position, noticeSize));
            C22Assert(_c22ObservedEnter == enterBefore + 1 && readable
                && _status.IsVisibleInTree() && _status.Text.StartsWith(warning + "\n", StringComparison.Ordinal)
                && _status.Text.Contains(Localization.Get("editor.launch.saveRequired"), StringComparison.Ordinal)
                && !_status.Text.Contains(Localization.Get("editor.launch.ready"), StringComparison.Ordinal)
                && C22DesignSignature(_vessel).SequenceEqual(expected)
                && GameFlow.PendingVessel is null,
                $"Enter no conservó el estado: count={_c22ObservedEnter}/{enterBefore + 1} "
                + $"visible={_status.IsVisibleInTree()} exactDesign={C22DesignSignature(_vessel).SequenceEqual(expected)} "
                + $"pending={GameFlow.PendingVessel is not null} readable={readable} status={_status.Text}");
            C22Assert(File.ReadAllBytes(design).SequenceEqual(before)
                && !File.Exists(design + PlayerFile.BackupSuffix),
                "Un guardado rechazado cambió el plano anterior o creó un respaldo.");
        }

        GD.Print("C21EDITORLAUNCHTST REFUSED OK scene=Editor design=unchanged");
        GD.Print($"C21EDITORLAUNCHTST VISIBLE {_status.Text.Split('\n')[0]}");
        return before;
    }

    private async Task C22PlaceByInput(SceneTree tree, string id, int x, int y, int count, int expectedRotation = 0)
    {
        Button button = _paletteButtons.Single(b => b.Text == PartCatalog.Require(id).DisplayName);
        _paletteScroll.EnsureControlVisible(button);
        await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        Vector2 center = button.GetGlobalRect().GetCenter();
        C22Assert(_paletteScroll.GetGlobalRect().HasPoint(center), "Boton fuera de la paleta: " + id);
        int before = _vessel.Parts.Count;
        Click(center);
        C22Assert(_selected.Id == id && _vessel.Parts.Count == before, "Seleccion de paleta incorrecta: " + id);
        Vector2 cell = ToScreen(x + 0.5, y + 0.5);
        if (System.Environment.GetEnvironmentVariable("ORS_CI_MOON_EARTH_THIRD_CHUTE") == "1")
        {
            C22Assert(GetViewportRect().HasPoint(cell) && !_paletteScroll.GetGlobalRect().HasPoint(cell)
                && (!_status.GetGlobalRect().HasPoint(cell) || _status.MouseFilter == Control.MouseFilterEnum.Ignore)
                && !_shop.IsOpen, $"La celda real no está visible o un control tapa {id}: {cell}");
        }
        Click(cell);
        C22Assert(_vessel.Parts.Count == count
            && _vessel.Parts.Any(p => p.Definition.Id == id && p.GridX == x && p.GridY == y && p.Rotation == expectedRotation),
            "Colocacion incorrecta: " + id);
        GD.Print($"C22BUILDTST INPUT {id} ({x},{y}) count={count}");
    }

    private static void C22Key(Key key)
    {
        GD.Print($"C22BUILDTST INPUT {key}");
        Input.ParseInputEvent(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = true });
        Input.ParseInputEvent(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = false });
        Input.FlushBufferedEvents();
    }

    private static (string Id, double X, double Y, int Rotation)[] C22DesignSignature(Vessel vessel) =>
        vessel.Parts.OrderBy(p => p.Definition.Id, StringComparer.Ordinal)
            .Select(p => (p.Definition.Id, p.GridX, p.GridY, p.Rotation)).ToArray();

    private static void C22Assert(bool pass, string detail)
    {
        if (!pass)
            throw new InvalidOperationException(detail);
    }
}

public partial class Main
{
    internal Vessel C22ActiveVessel => _sim.Vessel;
    internal int C22TerrainSeed => _world.TerrainSeed;
}
