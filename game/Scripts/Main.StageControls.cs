using Godot;
using System;
using System.Linq;
using Ors.Core.Crew;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.Settings;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Main
{
    private PanelContainer _stageMousePanel = null!;
    private Button _stageShelfToggle = null!;
    private bool _stageShelfOpen;
    private CheckButton _stageManualChoice = null!;
    private Label _stageMouseStatus = null!;
    private Button _stageLiftoff = null!, _stageSeparate = null!, _stageIgnite = null!;
    private bool _manualStageIgnition;
    private bool _stageAwaitingIgnition;
    private string? _completedLaunchNotice;
    private const string TutorialLaunchTitleKey = "tutorial.flight.launch.title";

    internal bool ManualStageCommandsActive => _manualStageIgnition;

    private string? MapStageIgnitionInstruction()
        => ManualStageCommandsActive && _stageAwaitingIgnition
            ? StageIgnitionHint(_renderer.MapMode || _renderer.SystemView)
            : null;

    private static string StageIgnitionHint(bool inMap)
        => inMap
            ? StageText("Cierra el mapa. En Etapas: «Encender siguiente».", "Close the map. In Stages, choose ‘Ignite next stage’.")
            : StageText("En Etapas, pulsa «Encender siguiente».", "In Stages, choose ‘Ignite next stage’.");

    private static string StageDirectIgnitionHint()
        => StageText("Usa el mando de encendido de la etapa.", "Use the stage ignition control.");

    private string? StageAssistanceBlock()
        => ManualStageCommandsActive
            ? MapStageIgnitionInstruction() ?? StageText("Desactiva el encendido manual antes de usar el piloto.",
                "Turn off manual staging before using the autopilot.")
            : null;

    private static string StageText(string es, string en)
        => Localization.Current == Language.English ? en : es;

    private void InstallStageControls()
    {
        _stageShelfToggle = new Button
        {
            Name = "FlightStagingMenu",
            FocusMode = Control.FocusModeEnum.None,
            ToggleMode = true,
        };
        _stageShelfToggle.AddThemeFontSizeOverride("font_size", 14);
        _hud.AddChild(_stageShelfToggle);
        _stageShelfToggle.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomRight);
        _stageShelfToggle.OffsetLeft = -134;
        _stageShelfToggle.OffsetRight = -18;
        _stageShelfToggle.OffsetTop = -52;
        _stageShelfToggle.OffsetBottom = -16;
        _stageShelfToggle.Pressed += () =>
        {
            if (!StageControlsVisible()) return;
            SetStageShelfOpen(!_stageShelfOpen);
        };

        _stageMousePanel = new PanelContainer { Name = "FlightStaging", MouseFilter = Control.MouseFilterEnum.Stop };
        _hud.AddChild(_stageMousePanel);
        _stageMousePanel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomRight);
        _stageMousePanel.OffsetRight = -18;
        _stageMousePanel.OffsetBottom = -60;
        _stageMousePanel.OffsetLeft = -434;
        _stageMousePanel.OffsetTop = -162;
        var style = new StyleBoxFlat
        {
            BgColor = new Color("#0c1726"),
            BorderColor = new Color("#314766"),
            ContentMarginLeft = 8, ContentMarginTop = 5, ContentMarginRight = 8, ContentMarginBottom = 5,
        };
        style.SetCornerRadiusAll(6);
        style.SetBorderWidthAll(1);
        _stageMousePanel.AddThemeStyleboxOverride("panel", style);
        var column = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        _stageMousePanel.AddChild(column);
        _stageManualChoice = new CheckButton { Name = "ManualStageIgnition", FocusMode = Control.FocusModeEnum.None };
        _stageManualChoice.Toggled += SetManualStageChoice;
        _stageManualChoice.AddThemeFontSizeOverride("font_size", 13);
        column.AddChild(_stageManualChoice);
        _stageMouseStatus = new Label { Name = "FlightStagingStatus", MouseFilter = Control.MouseFilterEnum.Ignore };
        _stageMouseStatus.AddThemeFontSizeOverride("font_size", 13);
        column.AddChild(_stageMouseStatus);
        var row = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        column.AddChild(row);
        // Posiciones distintas y estables: repetir un clic tras separar no pulsa encendido.
        _stageLiftoff = StageButton(row, "FlightLiftoff", LiftOffFromMouse);
        _stageSeparate = StageButton(row, "FlightSeparateStage", SeparateFromStageControls);
        _stageIgnite = StageButton(row, "FlightIgniteNextStage", IgniteFromStageControls);
        RefreshStageControls();
    }

    private static Button StageButton(HBoxContainer row, string name, Action press)
    {
        var control = new Button
        {
            Name = name,
            FocusMode = Control.FocusModeEnum.None,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            CustomMinimumSize = new Vector2(0, 32),
        };
        control.AddThemeFontSizeOverride("font_size", 13);
        control.Pressed += press;
        row.AddChild(control);
        return control;
    }

    private bool StageControlsVisible()
        => !_paused && !_sandboxPanel.IsOpen && !_renderer.MapMode && !_renderer.SystemView
           && CrewRoster.Of(_vessel).Outside is null
           && (_sim.Mode == FlightMode.Landed || _sim.Mode == FlightMode.Physics && _sim.Warp.IsPhysicsMode);

    private bool HasStageToSeparate()
        => _vessel.ActiveStageIndex + 1 < _vessel.Stages.Count
           && _vessel.Stages[_vessel.ActiveStageIndex].Parts.Any(p => p.Attached && p.Definition.IsDecoupler);

    private bool HasArmedUpperEngine()
        => _vessel.Parts.Any(p => p.Attached && p.IsEngine && p.EngineOn && p.StageIndex > _vessel.ActiveStageIndex);

    private bool BlockUnscheduledEngineClick(PartInstance part)
        => _manualStageIgnition && part.IsEngine
           && (part.StageIndex > _vessel.ActiveStageIndex
               || _stageAwaitingIgnition && part.StageIndex == _vessel.ActiveStageIndex);

    private void ResetManualStageControls()
    {
        // La preferencia pertenece al vuelo en memoria. Una partida antigua,
        // cargada o revertida no recibe cambios de formato ni enciende nada.
        _manualStageIgnition = false;
        _stageAwaitingIgnition = false;
        _stageShelfOpen = false;
        _completedLaunchNotice = null;
    }

    private void SetStageShelfOpen(bool open, bool byKeyboard = false)
    {
        _stageShelfOpen = open;
        _stageManualChoice.ReleaseFocus();
        _stageManualChoice.FocusMode = Control.FocusModeEnum.None;
        RefreshStageControls();
        if (open && byKeyboard && !_stageManualChoice.Disabled)
        {
            _stageManualChoice.FocusMode = Control.FocusModeEnum.All;
            _stageManualChoice.GrabFocus();
        }
    }

    private bool HandleStageShelfKey(Key key)
    {
        if (_stageShelfToggle is null || !StageControlsVisible())
            return false;
        if (key == Key.Escape && _stageShelfOpen)
        {
            SetStageShelfOpen(false);
            return true;
        }
        // Tab sigue siendo el destino y un F3 configurado por el jugador no se roba.
        if (key == Key.F3 && KeyMap.ActionFor(key) is null)
        {
            SetStageShelfOpen(!_stageShelfOpen, byKeyboard: true);
            return true;
        }
        return false;
    }

    private void SetManualStageChoice(bool pressed)
    {
        _stageManualChoice.ReleaseFocus();
        _stageManualChoice.FocusMode = Control.FocusModeEnum.None;
        if (!StageControlsVisible() || Piloting || _stageAwaitingIgnition || pressed && HasArmedUpperEngine())
        {
            _stageManualChoice.SetPressedNoSignal(_manualStageIgnition);
            return;
        }

        _manualStageIgnition = pressed;
        RefreshStageControls();
    }

    private string? StageEngineBlock()
    {
        var engines = _vessel.Parts.Where(p => p.Attached && p.IsEngine && p.StageIndex == _vessel.ActiveStageIndex).ToArray();
        if (engines.Length == 0)
            return StageText("No hay motor en esta etapa.", "This stage has no engine.");
        var exposed = engines.Where(p => !CoverageRules.IsCovered(_vessel, p)).ToArray();
        if (exposed.Length == 0)
            return StageText("Motor tapado: revisa la pieza que lo cubre.", "Engine obstructed: check the covering part.");
        if (!exposed.Any(p => p.Definition.SolidFuel
            ? p.EngineOn && p.Fuel > 0 || BoosterRules.CanIgnite(p, out _)
            : _vessel.HasReachableFuel))
            return StageText("No hay combustible utilizable.", "No usable propellant.");
        return null;
    }

    private void RefreshStageControls()
    {
        if (_stageMousePanel is null)
            return;

        bool visible = StageControlsVisible();
        _stageShelfToggle.Visible = visible;
        _stageShelfToggle.Text = StageText("Etapas", "Stages");
        _stageShelfToggle.TooltipText = KeyMap.ActionFor(Key.F3) is null
            ? StageText("F3 abre el panel; Esc lo cierra. No acciona motores.",
                "F3 opens the panel; Esc closes it. Does not fire engines.")
            : StageText("Abre el panel; no despega ni activa motores.",
                "Opens the panel without launching or firing engines.");
        _stageShelfToggle.SetPressedNoSignal(_stageShelfOpen);
        _stageMousePanel.Visible = visible && _stageShelfOpen;
        if (!_stageMousePanel.Visible) return;

        bool grounded = _sim.Mode == FlightMode.Landed;
        string? blocked = grounded || _stageAwaitingIgnition ? StageEngineBlock() : null;
        bool upperArmed = _manualStageIgnition && HasArmedUpperEngine();
        _stageManualChoice.Text = StageText("Encendido manual tras separar", "Manual ignition after staging");
        _stageManualChoice.TooltipText = StageText("Solo este vuelo. Es independiente del diseño guardado.",
            "Only this flight. This does not change the saved design.");
        _stageManualChoice.SetPressedNoSignal(_manualStageIgnition);
        _stageManualChoice.Disabled = Piloting || _stageAwaitingIgnition || !_manualStageIgnition && HasArmedUpperEngine();
        _stageLiftoff.Text = StageText("Despegar", "Lift off");
        _stageLiftoff.TooltipText = StageText("Enciende la etapa activa y aplica potencia de despegue.",
            "Starts the active stage and applies liftoff throttle.");
        _stageLiftoff.Disabled = !grounded || Piloting || _stageAwaitingIgnition || blocked is not null;
        _stageSeparate.Text = StageText("Separar etapa", "Separate stage");
        _stageSeparate.Disabled = grounded || Piloting || _stageAwaitingIgnition || upperArmed || !HasStageToSeparate();
        _stageIgnite.Text = StageText("Encender siguiente", "Ignite next stage");
        _stageIgnite.Disabled = Piloting || !_stageAwaitingIgnition || blocked is not null;
        _stageIgnite.TooltipText = StageText("Enciende los motores disponibles de la etapa, incluidos los sólidos.",
            "Starts available engines in this stage, including solid boosters.");
        _stageMouseStatus.Text = Piloting
            ? StageText("Vuelo asistido activo", "Assisted flight active")
            : blocked ?? (upperArmed ? StageText("Ya hay un motor superior activo.", "An upper engine is already active.")
                : _stageAwaitingIgnition ? StageText("Etapa separada · motores apagados", "Stage separated · engines off")
                : grounded ? StageText("En plataforma", "On the pad")
                : StageText($"Etapa activa {_vessel.ActiveStageIndex + 1}", $"Active stage {_vessel.ActiveStageIndex + 1}"));
    }

    private void LiftOffFromMouse()
    {
        if (!StageControlsVisible() || _sim.Mode != FlightMode.Landed || Piloting || _stageAwaitingIgnition)
            return;

        if (StageEngineBlock() is { } blocked)
        {
            _hud.ShowMessage(blocked);
            return;
        }

        ExecuteLaunch(_sim, _vessel, _revert);
        // El mando de ratón es Despegar, no el histórico Enter con acelerador aparte.
        // El siguiente fotograma copia el eje del piloto al simulador.
        // Si solo se escribe Throttle aquí, esa copia lo devolvería a cero.
        _throttle = 1.0;
        _sim.Throttle = _throttle;
        RefreshStageControls();
    }

    private void ShowCompletedFlightTutorialNotice(string titleKey, string notice)
    {
        _completedLaunchNotice = titleKey == TutorialLaunchTitleKey ? notice : null;
        _hud.ShowMessage(notice);
    }

    private void RetireCompletedLaunchNotice()
    {
        // Solo se borra nuestro aviso de despegue; calor, impacto u otros
        // avisos que ya ocuparon el rótulo no pierden visibilidad.
        if (_completedLaunchNotice is { } notice && _hud.MeasureMessage().Text == notice)
            _hud.ShowMessage(string.Empty);
        _completedLaunchNotice = null;
    }

    private void SeparateFromStageControls()
    {
        if (!StageControlsVisible() || _sim.Mode != FlightMode.Physics || Piloting || _stageAwaitingIgnition
            || !HasStageToSeparate() || _manualStageIgnition && HasArmedUpperEngine())
            return;

        StageSeparation outcome = _sim.SeparateStage(igniteNextStage: !_manualStageIgnition);
        if (!outcome.Separated) return;
        RetireCompletedLaunchNotice();
        _audio.PlayStage();
        _stageAwaitingIgnition = _manualStageIgnition;
        if (_stageAwaitingIgnition && _vessel.Parts.All(p => !p.Attached || !p.IsEngine || p.StageIndex != _vessel.ActiveStageIndex))
        {
            _stageAwaitingIgnition = false;
        }
        RefreshStageControls();
    }

    private void IgniteFromStageControls()
    {
        if (!StageControlsVisible() || Piloting || !_stageAwaitingIgnition)
            return;

        if (StageEngineBlock() is { } blocked)
        {
            _hud.ShowMessage(blocked);
            return;
        }

        if (_sim.Mode == FlightMode.Landed)
            ExecuteLaunch(_sim, _vessel, _revert);
        else
            _vessel.SetEngines(true);

        _stageAwaitingIgnition = false;
        // Reemplazar únicamente el recordatorio ya resuelto. Otro aviso de
        // vuelo puede seguir siendo válido y no lo debe tapar este mando.
        string notice = _hud.MeasureMessage().Text;
        if (notice.Length == 0 || notice == StageIgnitionHint(inMap: true)
            || notice == StageIgnitionHint(inMap: false) || notice == StageDirectIgnitionHint())
            _hud.ShowMessage(StageText("Motores de la etapa encendidos.", "Stage engines started."));
        RefreshStageControls();
    }

    private bool HandleManualStagingKey(InputEventKey key)
    {
        if (!_manualStageIgnition)
            return false;

        KeyAction? action = KeyMap.ActionFor(key.Keycode);
        if (action == KeyAction.Separate)
        {
            SeparateFromStageControls();
            return true;
        }

        if (_stageAwaitingIgnition && action == KeyAction.Launch)
        {
            // El atajo de despegue no confirma un encendido diferido.
            _hud.ShowMessage(MapStageIgnitionInstruction()!);
            return true;
        }

        if (action == KeyAction.Manoeuvre || action == KeyAction.Transfer && !key.ShiftPressed)
        {
            _hud.ShowMessage(StageAssistanceBlock()!);
            return true;
        }

        return false;
    }
}
