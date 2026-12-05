using System;
using Godot;
using Ors.Core.Orbital;

namespace Ors.Game;

public partial class Hud
{
    private Func<string?>? _readMapManeuverExecution;
    private Func<bool>? _executeMapManeuver, _cancelMapManeuver;
    private VBoxContainer _mapExecuteControls = null!;
    private Button _mapExecuteStart = null!, _mapExecuteConfirm = null!, _mapExecuteCancel = null!, _mapBurnCancel = null!;
    private Label _mapExecuteNotice = null!;
    private ManoeuvreNode? _mapExecutePending;

    internal void ConnectMapManeuverExecution(Func<string?> read, Func<bool> execute, Func<bool> cancel)
        => (_readMapManeuverExecution, _executeMapManeuver, _cancelMapManeuver) = (read, execute, cancel);

    private void BuildMapExecution(VBoxContainer rows)
    {
        _mapExecuteControls = new VBoxContainer { Name = "MapExecuteControls", MouseFilter = Control.MouseFilterEnum.Ignore };
        _mapExecuteControls.AddThemeConstantOverride("separation", 3);
        rows.AddChild(_mapExecuteControls);
        _mapExecuteNotice = MapLabel("MapExecuteNotice");
        _mapExecuteNotice.AddThemeFontSizeOverride("font_size", 12);
        _mapExecuteControls.AddChild(_mapExecuteNotice);
        var buttons = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        _mapExecuteControls.AddChild(buttons);
        _mapExecuteStart = MapButton(buttons, "MapExecuteStart", () =>
        {
            if (_readMapManeuverExecution?.Invoke() is null)
            {
                _mapExecutePending = Node;
                _mapNodeExpanded = false;
            }
        });
        _mapExecuteConfirm = MapButton(buttons, "MapExecuteConfirm", () =>
        {
            if (_mapExecutePending is null || !ReferenceEquals(_mapExecutePending, Node)) return;
            if (_executeMapManeuver?.Invoke() == true) _mapExecutePending = null;
        });
        _mapExecuteCancel = MapButton(buttons, "MapExecuteCancel", () => _mapExecutePending = null);
        _mapBurnCancel = MapButton(buttons, "MapBurnCancel", () => _cancelMapManeuver?.Invoke());
    }

    private void RefreshMapExecution(bool es)
    {
        if (!ReferenceEquals(_mapExecutePending, Node) || _mapNodeEditing)
            _mapExecutePending = null;
        bool running = Burn is { IsFinished: false };
        _mapExecuteControls.Visible = running || !_mapNodeEditing && !_mapNodeExpanded
            && _readMapManeuverExecution is not null;
        if (!_mapExecuteControls.Visible) return;
        _mapBurnCancel.Visible = running;
        _mapBurnCancel.Text = es ? "Cancelar maniobra" : "Cancel maneuver";
        if (running)
        {
            _mapExecutePending = null;
            _mapExecuteStart.Hide();
            _mapExecuteConfirm.Hide();
            _mapExecuteCancel.Hide();
            _mapExecuteNotice.Visible = true;
            _mapExecuteNotice.Text = es ? "Piloto de maniobra al mando" : "Maneuver autopilot in control";
            return;
        }
        string? blocked = _readMapManeuverExecution?.Invoke();
        bool confirming = _mapExecutePending is not null;
        if (confirming && blocked is not null)
        {
            _mapExecutePending = null;
            confirming = false;
        }

        _mapExecuteStart.Visible = !confirming;
        _mapExecuteStart.Disabled = blocked is not null;
        _mapExecuteStart.Text = es ? "Ejecutar…" : "Execute…";
        _mapExecuteStart.TooltipText = blocked ?? (es ? "Abre la confirmación. Todavía no enciende motores." : "Open confirmation. Does not start engines yet.");
        _mapExecuteConfirm.Visible = _mapExecuteCancel.Visible = confirming;
        _mapExecuteConfirm.Text = es ? "Confirmar ejecución" : "Confirm execution";
        _mapExecuteCancel.Text = es ? "Cancelar" : "Cancel";
        _mapExecuteNotice.Visible = confirming || blocked is not null;
        _mapExecuteNotice.Text = WrapMapExecutionMessage(confirming
            ? (es ? "Enciende los motores y cede el mando al piloto." : "Starts the engines and gives the pilot control.")
            : blocked ?? "");
    }

    private string WrapMapExecutionMessage(string text)
    {
        if (text.Length == 0) return text;
        // La ficha se dimensiona antes de mostrarse. Autowrap mediría contra
        // su ancho anterior (hasta un píxel si estaba oculta) y escondería
        // toda la ficha por una altura ficticia. Medimos un ancho estable.
        const float width = 228;
        var font = _mapExecuteNotice.GetThemeFont("font");
        int size = _mapExecuteNotice.GetThemeFontSize("font_size");
        var lines = new System.Collections.Generic.List<string>();
        string line = "";
        foreach (string word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            string candidate = line.Length == 0 ? word : line + " " + word;
            if (line.Length > 0 && font.GetStringSize(candidate, HorizontalAlignment.Left, -1, size).X > width)
            {
                lines.Add(line);
                line = word;
            }
            else
                line = candidate;
        }
        if (line.Length > 0) lines.Add(line);
        return string.Join("\n", lines);
    }
}
