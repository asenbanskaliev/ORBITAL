using System;
using Godot;

namespace Ors.Game;

// Sólo progreso no urgente. La cola de mensajes operativos del HUD no se sustituye.
public partial class Hud
{
    internal Func<Rect2, Vector2, bool>? CanPlaceObjectiveNotice { get; set; }
    internal Action? MapObjectivesLayoutChanged { get; set; }
    private bool _messageIsChallengeProgress;
    private (string Milestone, string Next)? _objectiveProgress;
    private ulong _objectiveNoticeUntil;
    private bool _objectiveUnread;
    internal bool ObjectivePreviewPending => _objectiveUnread && Time.GetTicksMsec() <= _objectiveNoticeUntil;
    private bool _objectivesOpen;
    private bool _objectiveReturnFocus;
    private Button _objectiveNotice = null!;
    private Button _objectivesMenu = null!;
    private Button _objectivesBack = null!;
    private Panel _objectiveDot = null!;
    private PanelContainer _objectivesCard = null!;
    private Label _objectivesHeading = null!;
    private Label _objectivesMilestoneTitle = null!;
    private Label _objectivesMilestone = null!;
    private Label _objectivesNextTitle = null!;
    private Label _objectivesNext = null!;

    internal void ShowChallengeProgress(string milestone, string next, string legacy, bool orbital)
    {
        if (OS.GetEnvironment("ORS_DIAG_MAP_OBJECTIVES_LEGACY") == "1")
        {
            ShowMessage(legacy); // control A/B, nunca es el comportamiento normal
            return;
        }
        _objectiveProgress = (milestone, next);
        _objectiveUnread = true;
        _objectiveNoticeUntil = Time.GetTicksMsec() + 7000;
        // No se escribe sobre un aviso de operación que ya se esté leyendo.
        if (!orbital && (_message.Text.Length == 0 || _messageIsChallengeProgress))
        {
            ShowMessage(legacy);
            _messageIsChallengeProgress = true;
        }
    }

    private void InstallMapObjectives(VBoxContainer actions, VBoxContainer detail)
    {
        _objectiveNotice = new Button { Name = "MapObjectiveNotice", Visible = false, FocusMode = Control.FocusModeEnum.All };
        _objectiveNotice.CustomMinimumSize = new Vector2(0, 29);
        _objectiveNotice.AddThemeFontSizeOverride("font_size", 13);
        foreach (var key in new[] { "normal", "hover", "pressed" })
            _objectiveNotice.AddThemeStyleboxOverride(key, MapSurface(new Color(.07f, .16f, .22f, .98f)));
        SetSystemFocusStyle(_objectiveNotice);
        SetSystemFocusStyle(_compactMapOptions);
        _compactMapOptions.FocusMode = Control.FocusModeEnum.Click; // no ocupa Tab de selección de destino
        _objectiveNotice.Pressed += OpenMapObjectives;
        _compactMapControls.AddChild(_objectiveNotice);
        _objectiveDot = new Panel { Name = "MapObjectiveUnread", Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore, Size = new Vector2(5, 5) };
        var dot = new StyleBoxFlat { BgColor = new Color(.57f, .88f, .77f) };
        dot.SetCornerRadiusAll(3);
        _objectiveDot.AddThemeStyleboxOverride("panel", dot);
        _compactMapOptions.AddChild(_objectiveDot);

        _objectivesMenu = MapButton(detail, "MapObjectives", OpenMapObjectives);
        SetSystemFocusStyle(_objectivesMenu);
        detail.MoveChild(_objectivesMenu, 2);
        _objectivesCard = new PanelContainer { Name = "MapObjectivesCard", Visible = false, CustomMinimumSize = new Vector2(246, 0) };
        _objectivesCard.AddThemeStyleboxOverride("panel", MapSurface(new Color(.058f, .095f, .155f, .99f)));
        actions.AddChild(_objectivesCard);
        _objectivesCard.Resized += () => MapObjectivesLayoutChanged?.Invoke();
        var items = new VBoxContainer { CustomMinimumSize = new Vector2(226, 0) };
        items.AddThemeConstantOverride("separation", 5);
        _objectivesCard.AddChild(items);
        _objectivesHeading = AddLabel("MapObjectivesHeading", 15, new Color(.90f, .96f, 1));
        _objectivesMilestoneTitle = AddLabel("MapObjectivesMilestoneTitle", 12, new Color(.56f, .88f, .76f));
        _objectivesMilestone = AddLabel("MapObjectivesMilestone", 13, new Color(.84f, .92f, .95f));
        _objectivesNextTitle = AddLabel("MapObjectivesNextTitle", 12, new Color(.61f, .79f, .93f));
        _objectivesNext = AddLabel("MapObjectivesNext", 13, new Color(.84f, .92f, .95f));
        _objectivesBack = MapButton(items, "MapObjectivesBack", () => CloseMapObjectives(keepMenu: true));
        SetSystemFocusStyle(_objectivesBack);

        Label AddLabel(string name, int size, Color ink)
        {
            var label = MapLabel(name);
            label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            label.AddThemeFontSizeOverride("font_size", size);
            label.AddThemeColorOverride("font_color", ink);
            items.AddChild(label);
            return label;
        }
    }

    private void OpenMapObjectives()
    {
        _objectivesOpen = true;
        _mapMenuOpen = true;
        _mapDetailsOpen = false;
        _objectiveUnread = false;
        _objectiveReturnFocus = true;
    }

    private void CloseMapObjectives(bool keepMenu)
    {
        if (_objectivesCard is null) return;
        _objectiveReturnFocus = keepMenu && _objectivesOpen;
        _objectivesOpen = false;
        bool occupied = _objectivesCard.Visible || _objectiveNotice.Visible;
        _objectivesCard.Hide();
        _objectiveNotice.Hide();
        _objectiveDot.Hide();
        if (occupied) MapObjectivesLayoutChanged?.Invoke();
    }

    private void RefreshMapObjectives(MapHudView view, Vector2 viewport, bool spanish, bool full)
    {
        if (view != MapHudView.Orbital)
        {
            CloseMapObjectives(keepMenu: false);
            _objectivesMenu.Hide();
            _compactMapOptions.AccessibilityName = spanish ? "Mapa" : "Map";
            _compactMapOptions.AccessibilityDescription = "";
            return;
        }

        if (_messageIsChallengeProgress)
        {
            _message.Text = string.Empty;
            _messageIsChallengeProgress = false;
        }

        string title = spanish ? "Objetivos" : "Objectives";
        string unread = spanish ? "Objetivos actualizados" : "Objectives updated";
        _objectiveDot.Position = new Vector2(_compactMapOptions.Size.X - 7, 2);
        _objectiveDot.Visible = _objectiveUnread;
        _compactMapOptions.AccessibilityName = spanish ? "Mapa" : "Map";
        _compactMapOptions.AccessibilityDescription = _objectiveUnread ? unread : "";
        _objectivesMenu.Text = title;
        _objectivesMenu.AccessibilityName = _objectiveUnread ? unread : title;
        _objectivesMenu.Visible = _mapMenuOpen && !_objectivesOpen && _objectiveProgress.HasValue;
        bool cardWasVisible = _objectivesCard.Visible;
        bool noticeWasVisible = _objectiveNotice.Visible;
        _objectivesCard.Visible = _mapMenuOpen && _objectivesOpen;

        if (_objectivesCard.Visible)
        {
            _objectivesHeading.Text = title;
            _objectivesMilestoneTitle.Text = spanish ? "Hito completado" : "Milestone completed";
            _objectivesMilestone.Text = _objectiveProgress?.Milestone ?? "";
            _objectivesMilestone.Visible = _objectivesMilestoneTitle.Visible = _objectiveProgress.HasValue;
            _objectivesNextTitle.Text = spanish ? "Siguiente objetivo" : "Next objective";
            string next = _objectiveProgress?.Next ?? ChallengeText;
            _objectivesNext.Text = next.Length > 0 ? next : (spanish ? "Sin objetivo activo." : "No active objective.");
            _objectivesBack.Text = spanish ? "Volver al menú" : "Back to menu";
        }

        if (_objectiveReturnFocus)
        {
            _objectiveReturnFocus = false;
            if (_objectivesCard.Visible) _objectivesBack.GrabFocus();
            else if (_objectivesMenu.IsVisibleInTree()) _objectivesMenu.GrabFocus();
        }

        _objectiveNotice.Text = spanish ? "Objetivo logrado" : "Milestone reached";
        _objectiveNotice.TooltipText = title;
        _objectiveNotice.AccessibilityName = unread;
        float y = _compactMapReadout.GetGlobalRect().End.Y + 7;
        var slot = new Rect2(new Vector2(16, y), _objectiveNotice.GetCombinedMinimumSize().Max(new Vector2(132, 29)));
        bool showNotice = ObjectivePreviewPending && viewport.X >= 720 && !full && !_compactMapStatus.Visible && !LogOpen
            && _message.Text.Length == 0 && !_objectivesCard.Visible
            && (!_compactMapMenu.Visible || !_compactMapMenu.GetGlobalRect().Grow(6).Intersects(slot))
            && new Rect2(Vector2.Zero, viewport).Encloses(slot)
            && CanPlaceObjectiveNotice?.Invoke(slot, viewport) == true;
        if (!showNotice && _objectiveNotice.HasFocus()) _compactMapOptions.GrabFocus();
        _objectiveNotice.Visible = showNotice;
        _objectiveNotice.Position = slot.Position;
        _objectiveNotice.Size = slot.Size;
        if (noticeWasVisible != showNotice || cardWasVisible != _objectivesCard.Visible)
            MapObjectivesLayoutChanged?.Invoke();
    }
}
