using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Career;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Editor
{
    private async void RunEditorEditingTest()
    {
        try
        {
            if (OS.GetEnvironment("ORS_EDITOR_TANK_FUNCTIONAL") == "1")
            {
                await RunTankEditorRoundtrip();
                GetTree().Quit();
                return;
            }

            bool english = OS.GetEnvironment("ORS_EDITOR_EDIT_ENGLISH") == "1";
            Localization.SetLanguage(english ? Language.English : Language.Spanish);
            var expectedSize = english ? new Vector2I(1920, 1080) : new Vector2I(1280, 720);
            GetWindow().ContentScaleSize = expectedSize;
            GetWindow().Size = expectedSize;
            _vessel = new Vessel("Banco");
            _designHistory.Clear();
            _savedDesignJson = VesselDesignStore.ToJson(_vessel);
            _career = CareerRules.NewCareer();
            CareerRules.Award(_career, 10_000_000);
            foreach (var part in PartCatalog.All) CareerRules.Buy(_career, part.Id);
            _shop.Initialize(_career);
            _symmetry = true; _rotation = 0;
            _selected = PartCatalog.Require("tank_1x2");
            UpdateStatus(allowTutorialRecord: false);
            await Frames();
            Need(GetWindow().Size == expectedSize, "resolución inesperada");

            Click(ToScreen(2.5, 2.5));
            await Frames();
            Need(_vessel.Parts.Count == 2 && !_editorUndo.Disabled, "colocación simétrica");
            string pair = VesselDesignStore.ToJson(_vessel);
            Click(_editorUndo.GetGlobalRect().GetCenter());
            await Frames();
            Need(_vessel.Parts.Count == 0 && !_editorRedo.Disabled, "deshacer simetría");
            Click(_editorRedo.GetGlobalRect().GetCenter());
            await Frames();
            Need(VesselDesignStore.ToJson(_vessel) == pair, "rehacer simetría");
            PressKey(Key.C, ToScreen(2.5, 2.5));
            await Frames();
            Need(VesselDesignStore.ToJson(_vessel) != pair, "pintura");
            _UnhandledInput(new InputEventKey { Keycode = Key.Z, CtrlPressed = true, Pressed = true });
            await Frames();
            Need(VesselDesignStore.ToJson(_vessel) == pair, "deshacer con teclado");
            PressKey(Key.Delete);
            await Frames();
            Need(_vessel.Parts.Count == 0 && _editorRedo.Disabled, "edición nueva invalida rehacer");
            Click(_editorUndo.GetGlobalRect().GetCenter());
            await Frames();
            Need(VesselDesignStore.ToJson(_vessel) == pair, "recuperar borrador borrado");
            await Capture("historial");

            Click(_catalogSearch.GetGlobalRect().GetCenter());
            await Frames();
            Need(_catalogSearch.HasFocus(), "foco de búsqueda");
            foreach (var letter in new[] { Key.H, Key.A, Key.W, Key.K })
            {
                Input.ParseInputEvent(new InputEventKey { Keycode = letter, Unicode = (uint)letter, Pressed = true });
                Input.ParseInputEvent(new InputEventKey { Keycode = letter, Pressed = false });
                Input.FlushBufferedEvents();
            }
            await Frames();
            Need(_editorPartLabels.Count(p => p.Key.Visible) == 1
                && _editorPartLabels.Single(p => p.Key.Visible).Value.Id == "engine_hawk",
                "búsqueda por teclado");
            _UnhandledInput(new InputEventKey { Keycode = Key.Enter, Pressed = true });
            Need(VesselDesignStore.ToJson(_vessel) == pair, "escribir no modifica el borrador");
            await Capture("busqueda");
            _catalogSearch.Text = "zzzzzz";
            RefreshEditorSearch();
            await Frames();
            Need(_catalogEmpty.Visible && !_editorPartLabels.Any(p => p.Key.Visible), "sin resultados");
            _catalogSearch.Text = ""; RefreshEditorSearch(); _catalogSearch.ReleaseFocus();
            Need(_editorPartLabels.All(p => p.Key.Visible), "restaurar catálogo");
            await VerifyFavorites(pair);
            await VerifyClipboard(pair);

            PressKey(Key.Escape);
            await Frames();
            Need(_editorExit.Visible && VesselDesignStore.ToJson(_vessel) == pair, "salida protegida");
            _editorExit.Hide();

            _vessel = new Vessel("Lanzamiento");
            _vessel.AddPart(PartCatalog.Require("engine_hawk"), 0, 0);
            _vessel.AddPart(PartCatalog.Require("tank_2x4"), 0, 2);
            _vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 6);
            Need(_vessel.Validate().IsValid && CareerLaunchRejection().Length == 0, "preparación de nave válida");
            UpdateStatus(allowTutorialRecord: false);
            string scratch = Path.Combine(Path.GetTempPath(), "ors-edicion-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(scratch);
            string previousPath = _designPath;
            try
            {
                _designPath = scratch; // una carpeta no puede ser el archivo del plano
                var previous = GameFlow.PendingVessel;
                Click(_editorLaunch.GetGlobalRect().GetCenter());
                await Frames();
                Need(GameFlow.PendingVessel == previous && GetTree().CurrentScene == this
                    && _editorDetails.Visible && _notice.Contains(Localization.Get("editor.notice.designSaveFailed").Split('{')[0]),
                    "fallo de guardado no debe iniciar vuelo");
                await Capture("guardado-bloqueado");
                _designPath = Path.Combine(scratch, "valido.json");
                Need(SaveDesign() && File.Exists(_designPath), "guardado válido");
                Need(VesselDesignStore.ToJson(VesselDesignStore.LoadFile(_designPath)) == _savedDesignJson, "ida y vuelta");
            }
            finally
            {
                _designPath = previousPath;
                Directory.Delete(scratch, true);
            }

            GD.Print($"EDITOREDICION OK size={expectedSize.X}x{expectedSize.Y} espejo=True historial=True teclado=True busqueda=True salida=True guardado=True");
            GetTree().Quit();
        }
        catch (Exception error)
        {
            GD.Print($"EDITOREDICION FALLIDO {error}");
            GetTree().Quit(1);
        }
    }

    private async Task VerifyClipboard(string design)
    {
        async Task ControlClick(Vector2 canvas)
        {
            var point = GetViewport().GetFinalTransform() * canvas;
            foreach (bool down in new[] { true, false })
            {
                Input.ParseInputEvent(new InputEventMouseButton
                { ButtonIndex = MouseButton.Left, Pressed = down, CtrlPressed = true, Position = point, GlobalPosition = point });
                Input.FlushBufferedEvents();
                await Frames();
            }
        }
        async Task ControlKey(Key key)
        {
            foreach (bool down in new[] { true, false })
            {
                Input.ParseInputEvent(new InputEventKey { Keycode = key, CtrlPressed = true, Pressed = down });
                Input.FlushBufferedEvents();
                await Frames();
            }
        }
        await ControlClick(ToScreen(2.5, 2.5));
        await ControlClick(ToScreen(-2.5, 2.5));
        Need(_groupSelection.Count == 2 && VesselDesignStore.ToJson(_vessel) == design, "selección sin edición");
        await ControlKey(Key.C);
        Need(_groupClipboard?.Count == 2 && VesselDesignStore.ToJson(_vessel) == design, "copiar grupo");
        var destination = ToScreen(-2.5, 8.5);
        MoveMouse(destination);
        await Frames();
        int before = _designHistory.UndoCount;
        await ControlKey(Key.V);
        Need(_vessel.Parts.Count == 4 && _groupSelection.Count == 2 && _designHistory.UndoCount == before + 1,
            "pegar grupo en una edición");
        await Capture("grupo");
        string pasted = VesselDesignStore.ToJson(_vessel);
        await ControlKey(Key.V);
        Need(VesselDesignStore.ToJson(_vessel) == pasted && _designHistory.UndoCount == before + 1, "rechazar superposición");
        await ControlKey(Key.Z);
        Need(VesselDesignStore.ToJson(_vessel) == design, "deshacer todo el grupo");
        await ControlKey(Key.Y);
        Need(VesselDesignStore.ToJson(_vessel) == pasted, "rehacer todo el grupo");
        await ControlKey(Key.Z);
        Need(VesselDesignStore.ToJson(_vessel) == design && _groupSelection.Count == 0, "restaurar borrador");
        GD.Print("EDITORGRUPO OK seleccion=True copia=True pegado=True rechazo=True historial=True");
    }

    private async Task VerifyFavorites(string design)
    {
        string folder = Path.Combine(Path.GetTempPath(), "ors-fav-" + Guid.NewGuid().ToString("N"));
        _favoritesPathOverride = Path.Combine(folder, "favoritos.json");
        try
        {
            LoadFavorites();
            var previous = _career.Funds;
            _selected = PartCatalog.Require("engine_hawk");
            RefreshEditorSearch();
            Click(_favoriteSelected.GetGlobalRect().GetCenter());
            await Frames();
            Need(_favorites.Contains("engine_hawk") && _favoriteSelected.Text == "★"
                && _career.Funds == previous, "favorito no modifica economía");
            Click(_favoriteFilter.GetGlobalRect().GetCenter());
            await Frames();
            Need(_onlyFavorites && _editorPartLabels.Count(p => p.Key.Visible) == 1
                && _editorPartLabels.Single(p => p.Key.Visible).Value.Id == "engine_hawk",
                "filtrar favorito");
            await Capture("favoritos");
            LoadFavorites();
            Need(_favorites.Contains("engine_hawk"), "persistencia de favoritos");
            _catalogSearch.Text = "zzzzzz";
            RefreshEditorSearch();
            Need(_catalogEmpty.Visible, "búsqueda combinada");
            _catalogSearch.Text = "";
            RefreshEditorSearch();
            Click(_favoriteSelected.GetGlobalRect().GetCenter());
            await Frames();
            Need(_catalogEmpty.Visible && _favorites.Count == 0, "quitar favorito");
            Click(_favoriteFilter.GetGlobalRect().GetCenter());
            await Frames();
            Need(!_onlyFavorites && _editorPartLabels.All(p => p.Key.Visible)
                && VesselDesignStore.ToJson(_vessel) == design && _career.Funds == previous,
                "restauración del catálogo sin editar");
            GD.Print("EDITORFAVORITOS OK persistencia=True filtro=True economia=True borrador=True");
        }
        finally
        {
            _favoritesPathOverride = null;
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
            LoadFavorites();
            RefreshEditorSearch();
        }
    }

    private static void Need(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private async Task Frames()
    {
        for (int i = 0; i < 6; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    }

    private async Task Capture(string name)
    {
        string path = OS.GetEnvironment("ORS_EDITOR_EDIT_EVIDENCE");
        if (string.IsNullOrEmpty(path)) return;
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        Directory.CreateDirectory(path);
        using var img = GetViewport().GetTexture().GetImage();
        Need(img.SavePng(Path.Combine(path, name + ".png")) == Error.Ok, "captura " + name);
    }
}
