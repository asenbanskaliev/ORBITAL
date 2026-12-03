using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Persistence;
using Ors.Core.Text;
using Ors.Core.World;

namespace Ors.Game;

public partial class UiPhase2Probe : Node
{
    public override async void _Ready()
    {
        try
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            string[] args = OS.GetCmdlineUserArgs();
            var size = new Vector2I(int.Parse(args[0]), int.Parse(args[1]));
            if (DisplayServer.GetName() == "headless") throw new InvalidOperationException("sin renderizador de ventana");
            var view = new SubViewport { Size = size, RenderTargetUpdateMode = SubViewport.UpdateMode.Always };
            AddChild(view);
            AddChild(new TextureRect { Texture = view.GetTexture(), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, Size = new Vector2(64, 36) });
            GameFlow.UseUserDataDir(args[3]);
            Localization.SetLanguage(Language.Spanish);
            var main = GD.Load<PackedScene>("res://Scenes/Main.tscn").Instantiate<Main>();
            view.AddChild(main);
            await main.RunPhase2VisualQA(view, size, args[2]);
            GD.Print($"UI85 COMPLETE {size.X}x{size.Y} actual_client={DisplayServer.WindowGetSize()} physical=false");
            GetTree().Quit();
        }
        catch(Exception ex)
        {
            GD.Print($"UI85 FAIL {ex}");
            GetTree().Quit(1);
        }
    }
}

public partial class Main
{
    internal async Task RunPhase2VisualQA(SubViewport view, Vector2I size, string dir)
    {
        int findings = 0;
        var viewport = new Rect2(Vector2.Zero, (Vector2)size);
        void Audit(bool ok, string id)
        {
            GD.Print($"UI85 {(ok ? "PASS" : "FINDING")} {size.X}x{size.Y} {id}");
            if (!ok) findings++;
        }
        void Need(bool ok, string reason) { if (!ok) throw new InvalidOperationException(reason); }
        async Task Beat()
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        }
        async Task ClickAt(Vector2 p)
        {
            view.PushInput(new InputEventMouseMotion { Position = p, GlobalPosition = p }, true);
            await Beat();
            foreach (bool down in new[] { true, false })
                view.PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = down,
                    ButtonMask = down ? MouseButtonMask.Left : 0, Position = p, GlobalPosition = p }, true);
            await Beat();
            await Beat();
        }
        async Task Click(Control c) => await ClickAt(c.GetGlobalRect().GetCenter());
        IEnumerable<Control> Controls(Node node)
        {
            if (node is Control c && c.IsVisibleInTree()) yield return c;
            foreach (Node child in node.GetChildren())
                foreach (Control descendant in Controls(child)) yield return descendant;
        }
        void Bounds(Node root, string scope)
        {
            int tested = 0;
            foreach (Control c in Controls(root))
            {
                string text = c switch { Label l => l.Text, Button b => b.Text, _ => "" };
                if (string.IsNullOrWhiteSpace(text)) continue;
                tested++;
                var rect = c.GetGlobalRect();
                var min = c.GetMinimumSize();
                GD.Print($"UI85 BOUNDS {scope} [{rect}] min={min} {text.Replace('\n','|')}");
                Audit(viewport.Encloses(rect) && rect.Size.X + 1 >= min.X && rect.Size.Y + 1 >= min.Y,
                    $"{scope}/{c.Name} texto_en_area");
            }
            Need(tested > 0, $"controles no ejercitados: {scope}");
        }
        async Task Frame(string id)
        {
            await Beat();
            await Beat();
            using var image = view.GetTexture().GetImage();
            Need(view.GetVisibleRect() == viewport && image.GetSize() == size && !image.IsEmpty(),
                "píxeles o viewport no coinciden");
            var palette = new HashSet<Color>();
            for (int y = 8; y < size.Y; y += 13)
                for (int x = 8; x < size.X; x += 13)
                    palette.Add(image.GetPixel(x, y));
            Need(palette.Count >= 12, "contenido renderizado insuficiente");
            string output = Path.Combine(dir, $"{size.Y}-{id}.png");
            Need(image.SavePng(output) == Error.Ok, "no se pudo guardar PNG");
            GD.Print($"UI85 FRAME {id} {size.X}x{size.Y} palette={palette.Count}");
        }

        await Beat();
        await Beat();
        var original = _sim;
        var body = original.CurrentBody;
        var moon = original.World.Require("Moon");
        await Click(_mapBrowser.ToggleButton);
        Need(_renderer.MapMode && _mapBrowser.Surface.Visible, "no se abrió mapa con ratón");
        var marker = _renderer.LastBodyMarkers.First(x => ReferenceEquals(x.Body, body));
        var point = _renderer.GetGlobalTransformWithCanvas() * marker.Center;
        Need(viewport.HasPoint(point) && !_mapBrowser.ContainsControlsAt(point), "marca terrestre tapada");
        await ClickAt(point);
        Need(ReferenceEquals(_mapBrowser.Inspected, body) && _target is null &&
            _mapBrowser.SetButton.Disabled && _mapBrowser.ReasonText.Length > 0, "marca o bloqueo no funciona");
        await Click(_mapBrowser.SetButton);
        Need(_target is null && ReferenceEquals(_sim, original), "botón bloqueado actuó");
        Audit(view.GuiGetFocusOwner() is null, "mapa_no_roba_foco");
        await Frame("mapa-bloqueado");
        Bounds(_mapBrowser, "mapa-bloqueado");
        await Click(_mapBrowser.BodyButton(moon));
        Need(ReferenceEquals(_mapBrowser.Inspected, moon) && _target is null && !_mapBrowser.SetButton.Disabled,
            "inspeccionar no es fijar");
        await Click(_mapBrowser.SetButton);
        Need(ReferenceEquals(_target, moon) && ReferenceEquals(_sim, original), "destino no fijado");
        await Frame("mapa-destino");
        Bounds(_mapBrowser, "mapa-destino");
        await Click(_mapBrowser.ClearButton);
        Need(_target is null, "limpiar no funcionó");
        await Click(_mapBrowser.ToggleButton);

        PauseGame();
        await Frame("pausa");
        Bounds(_pause, "pausa");
        await Click(FindCheckpointControl<Button>(_pause, "OpenCheckpoints"));
        var pane = _checkpointPanel ?? throw new InvalidOperationException("falta panel");
        Need(pane.IsOpen && !_pause.IsOpen, "no abrió puntos con ratón");
        var editor = FindCheckpointControl<LineEdit>(pane, "CheckpointName");
        Audit(ReferenceEquals(view.GuiGetFocusOwner(), editor), "foco_inicial_nombre");
        const string pointName = "Órbita lunar antes del descenso y recuperación";
        editor.Text = pointName;
        editor.EmitSignal(LineEdit.SignalName.TextChanged, pointName);
        await Click(FindCheckpointControl<Button>(pane, "CheckpointSave"));
        var list = FindCheckpointControl<ItemList>(pane, "CheckpointList");
        Need(list.ItemCount == 1 && list.GetItemText(0) == pointName, "no se guardó punto");
        await ClickAt(list.GetGlobalRect().Position + new Vector2(32, 14));
        await Click(FindCheckpointControl<Button>(pane, "CheckpointRequestRestore"));
        var yes = FindCheckpointControl<Button>(pane, "CheckpointConfirm");
        var cancel = FindCheckpointControl<Button>(pane, "CheckpointCancel");
        Need(yes.IsVisibleInTree() && cancel.IsVisibleInTree() && ReferenceEquals(_sim, original),
            "restauró sin confirmación o diálogo invisible");
        Need(FindCheckpointControl<Button>(pane, "CheckpointSave").Disabled &&
            FindCheckpointControl<Button>(pane, "CheckpointRequestRestore").Disabled, "confirmar no bloqueó acciones");
        await Frame("punto-confirmacion");
        Bounds(pane, "punto-confirmacion");
        var confirmation = Controls(pane).OfType<Label>().Single(x => x.Text.Contains("¿Restaurar"));
        Need(confirmation.Text.Contains(pointName) && confirmation.Text.Contains("créditos"), "aviso ES incompleto");
        Audit(view.GuiGetFocusOwner() == yes || view.GuiGetFocusOwner() == cancel, "foco_dentro_del_dialogo");
        await Click(cancel);
        Need(!yes.IsVisibleInTree() && ReferenceEquals(_sim, original), "cancelar cambió el vuelo");
        await Frame("punto-cancelado");
        Bounds(pane, "punto-cancelado");
        await Click(FindCheckpointControl<Button>(pane, "CheckpointBack"));
        Need(_pause.IsOpen && !pane.IsOpen, "volver no devuelve pausa");
        ResumeGame();

        var world = new WorldSettings { TerrainSeed = 4242 };
        var system = DefaultSolarSystem.Create(world);
        var lunar = C22LanderProbe(system, system.Require("Moon"), 1200.0);
        ApplyLoadedFlight(new LoadedSave(new List<Ors.Core.Physics.FlightSimulator> { lunar }, system, world, 0));
        await Frame("luna-telemetria");
        var telemetry = _hud.MeasureTelemetry();
        GD.Print($"UI85 LUNAR {telemetry.Bounds} {telemetry.Text.Replace('\n','|')}");
        Audit(viewport.Encloses(telemetry.Bounds) && telemetry.Text.Contains("vertical") &&
            telemetry.Text.Contains("horizontal"), "telemetria_lunar_vertical_horizontal");
        GD.Print($"UI85 FINDINGS={findings} {size.X}x{size.Y}");
    }
}