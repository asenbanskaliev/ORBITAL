using System.Collections.Generic;
using System.Linq;
using Godot;
using Ors.Core.Parts;

namespace Ors.Game;

public partial class Editor
{
    // Datos inmutables de presentación. No ejecutan órdenes sobre Vessel,
    // no cambian Attached/EngineOn y no escriben ningún guardado.
    private readonly record struct StagePicture(int Index, int[] Parts, int[] Engines, int[] Released, int[] Lit);
    private StagePicture[] _sequencePicture = System.Array.Empty<StagePicture>();
    private readonly Dictionary<int, Button> _sequencePartRows = new();
    private readonly Dictionary<int, Button> _sequenceTargets = new();
    private VBoxContainer _sequenceRows = null!;
    private Button _sequenceOrder = null!;
    private Button _sequenceRehearse = null!;
    private Button _sequenceBack = null!;
    private Button _sequenceNext = null!;
    private Button _sequenceReset = null!;
    private Label _sequenceTitle = null!;
    private Button _sequenceClose = null!;
    private Label _sequenceDash = null!;
    private Label _sequenceStatus = null!;
    private bool _sequenceIsRehearsal;
    private int _sequenceStep = -1;
    private int? _sequenceDragId;
    private int? _sequenceDropIndex;
    private bool _sequenceMoving;
    private Vector2 _sequencePress;
    private Vector2 _sequencePointer;
    private string _sequenceRowsKey = "";
    private string _sequenceFeedback = "";
    private readonly HashSet<int> _sequenceGroupSelection = new();

    private readonly StyleBoxFlat _sequenceTabOn = new()
    {
        BgColor = new Color("#76e5d7"), BorderColor = new Color("#9ff4e8"),
        CornerRadiusTopLeft = 7, CornerRadiusTopRight = 7, CornerRadiusBottomLeft = 7, CornerRadiusBottomRight = 7,
        BorderWidthLeft = 1, BorderWidthTop = 1, BorderWidthRight = 1, BorderWidthBottom = 1,
    };
    private readonly StyleBoxFlat _sequenceTabOff = new()
    {
        BgColor = new Color("#172a39"), BorderColor = new Color("#314c5e"),
        CornerRadiusTopLeft = 7, CornerRadiusTopRight = 7, CornerRadiusBottomLeft = 7, CornerRadiusBottomRight = 7,
        BorderWidthLeft = 1, BorderWidthTop = 1, BorderWidthRight = 1, BorderWidthBottom = 1,
    };

    private static Color StageMint => new("#7ce5cd");
    private static Color StageAmber => new("#ffbf7a");
    private static Color StageDim => new("#9caec2");
    private string StageText(string es, string en) => WorkshopText(es, en);

    private void BuildStageSequence(VBoxContainer header, VBoxContainer parent, VBoxContainer footer)
    {
        var titleBar = new HBoxContainer();
        _sequenceTitle = new Label { Name = "StageSequenceTitle", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _sequenceTitle.AddThemeFontSizeOverride("font_size", 20);
        _sequenceTitle.AddThemeColorOverride("font_color", new Color("#e6f4ff"));
        _sequenceClose = SequenceButton("StageSequenceClose", () => SetStageShelf(false));
        _sequenceClose.Text = "×";
        _sequenceClose.CustomMinimumSize = new Vector2(30f, 27f);
        _sequenceClose.SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd;
        titleBar.AddChild(_sequenceTitle);
        titleBar.AddChild(_sequenceClose);
        header.AddChild(titleBar);
        // Idioma reflejado también cuando se cambia desde el editor.
        _sequenceDash = new Label { Name = "StageSequenceMode", AutowrapMode = TextServer.AutowrapMode.WordSmart };
        _sequenceDash.AddThemeFontSizeOverride("font_size", 12);
        header.AddChild(_sequenceDash);

        var tabs = new HBoxContainer { Name = "StageSequenceTabs" };
        _sequenceOrder = SequenceButton("StageSequenceOrder", () => ShowSequenceMode(false));
        _sequenceRehearse = SequenceButton("StageSequenceRehearse", () => ShowSequenceMode(true));
        tabs.AddChild(_sequenceOrder);
        tabs.AddChild(_sequenceRehearse);
        header.AddChild(tabs);

        _sequenceRows = new VBoxContainer { Name = "StageSequenceRows", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _sequenceRows.AddThemeConstantOverride("separation", 4);
        parent.AddChild(_sequenceRows);
        _sequenceStatus = new Label { Name = "StageSequenceStatus", AutowrapMode = TextServer.AutowrapMode.WordSmart };
        _sequenceStatus.AddThemeFontSizeOverride("font_size", 13);
        _sequenceStatus.AddThemeColorOverride("font_color", StageMint);
        parent.AddChild(_sequenceStatus);
        var walk = new HBoxContainer { Name = "StageSequenceWalk" };
        _sequenceBack = SequenceButton("StageSequenceBack", () => ChangeSequenceStep(-1));
        _sequenceNext = SequenceButton("StageSequenceNext", () => ChangeSequenceStep(1));
        _sequenceReset = SequenceButton("StageSequenceReset", ResetSequenceStep);
        walk.AddChild(_sequenceBack);
        walk.AddChild(_sequenceNext);
        walk.AddChild(_sequenceReset);
        footer.AddChild(walk);
    }

    private static Button SequenceButton(string name, System.Action action)
    {
        var button = new Button
        {
            Name = name, FocusMode = Control.FocusModeEnum.All,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            CustomMinimumSize = new Vector2(0f, 35f),
        };
        button.AddThemeFontSizeOverride("font_size", 13);
        button.Pressed += action;
        return button;
    }

    private void ResetStageSequence()
    {
        _sequenceStep = -1;
        _sequenceIsRehearsal = false;
        _sequencePicture = System.Array.Empty<StagePicture>();
        _sequenceFeedback = string.Empty;
        _sequenceGroupSelection.Clear();
        ClearSequenceDrag();
    }

    private void ShowSequenceMode(bool rehearsal)
    {
        if (!_stageShelfOpen || rehearsal == _sequenceIsRehearsal)
            return;
        ClearSequenceDrag();
        _sequenceIsRehearsal = rehearsal;
        _sequenceStep = -1;
        // Leer IDs una sola vez. La simulación es el recorrido de esa copia,
        // incluyendo el acoplamiento real de separar y arrancar la siguiente.
        if (rehearsal)
            _sequencePicture = CaptureRehearsalPicture();
        UpdateStageDraft(_vessel.Validate());
        QueueRedraw();
    }

    private StagePicture[] CaptureStagePicture() => _vessel.Stages.OrderBy(stage => stage.Index)
        .Select(stage =>
        {
            var attached = stage.Parts.Where(part => part.Attached).ToArray();
            return new StagePicture(stage.Index, attached.Select(part => part.Id).ToArray(),
                attached.Where(part => part.IsEngine).Select(part => part.Id).ToArray(),
                System.Array.Empty<int>(), System.Array.Empty<int>());
        }).ToArray();

    private StagePicture[] CaptureRehearsalPicture()
    {
        if (!_vessel.Validate().IsValid)
            return System.Array.Empty<StagePicture>();
        Vessel copy = _vessel.Clone();
        var frames = new List<StagePicture>();
        var released = new HashSet<int>();
        int count = copy.Stages.Count;
        for (int step = 0; step < count; ++step)
        {
            // La física del vuelo no se ejecuta. Usar las operaciones
            // estructurales del juego solo en la copia evita falsear el orden,
            // el grupo liberado o el encendido bloqueado por cobertura.
            if (step == 0)
                copy.SetEngines(true);
            else
                released.UnionWith(copy.SeparateStage().Parts.Select(part => part.Id));
            var active = copy.Stages[step].Parts.Where(part => part.Attached).ToArray();
            frames.Add(new StagePicture(step, active.Select(part => part.Id).ToArray(),
                active.Where(part => part.IsEngine).Select(part => part.Id).ToArray(),
                released.ToArray(), active.Where(part => part.IsEngine && part.EngineOn).Select(part => part.Id).ToArray()));
        }
        return frames.ToArray();
    }

    private void ChangeSequenceStep(int amount)
    {
        if (!_sequenceIsRehearsal || _sequencePicture.Length == 0)
            return;
        _sequenceStep = System.Math.Clamp(_sequenceStep + amount, -1, _sequencePicture.Length - 1);
        RefreshStageSequence(_vessel.Validate());
        QueueRedraw();
    }

    private void ResetSequenceStep()
    {
        if (!_sequenceIsRehearsal)
            return;
        _sequenceStep = -1;
        RefreshStageSequence(_vessel.Validate());
        QueueRedraw();
    }

    private int StageAssignment(PartInstance part) =>
        _stageDraft?.GetValueOrDefault(part.Id, part.StageIndex)
        ?? _savedStageDraft?.TargetByRuntimePart.GetValueOrDefault(part.Id, part.StageIndex)
        ?? part.StageIndex;

    private void RefreshStageSequence(StructureReport report)
    {
        if (_sequenceRows is null || !_stageShelfOpen)
            return;
        _sequenceTitle.Text = StageText("Etapas", "Stages");
        _sequenceClose.AccessibilityName = StageText("Cerrar etapas", "Close stages");
        _sequenceClose.TooltipText = StageDraftActive && DraftChanges().Count > 0
            ? StageText("Cerrar sin guardar este cambio (Esc)", "Close without saving this change (Esc)")
            : StageText("Cerrar etapas (Esc)", "Close stages (Esc)");
        _sequenceOrder.Text = StageText("Ordenar", "Order");
        _sequenceRehearse.Text = StageText("Ensayar", "Rehearse");
        ApplySequenceTabSkin(_sequenceOrder, !_sequenceIsRehearsal);
        ApplySequenceTabSkin(_sequenceRehearse, _sequenceIsRehearsal);
        _sequenceBack.Text = StageText("Anterior", "Previous");
        _sequenceNext.Text = StageText("Siguiente", "Next");
        _sequenceReset.Text = StageText("Reiniciar", "Reset");
        _sequenceBack.TooltipText = StageText("Paso anterior (←)", "Previous step (←)");
        _sequenceNext.TooltipText = StageText("Paso siguiente (→)", "Next step (→)");
        _sequenceReset.TooltipText = StageText("Volver al inicio (Inicio)", "Return to start (Home)");
        _sequenceBack.GetParent<Control>().Visible = _sequenceIsRehearsal;
        _sequenceBack.Disabled = _sequenceStep < 0;
        _sequenceNext.Disabled = !report.IsValid || _sequenceStep >= _sequencePicture.Length - 1;
        _sequenceReset.Disabled = _sequenceStep < 0;

        var groups = _sequenceIsRehearsal ? _sequencePicture : CaptureStagePicture();
        var entries = _vessel.Parts.Where(part => part.Attached && (part.IsEngine || part.Definition.IsDecoupler))
            .OrderBy(part => part.Id).ToArray();
        _sequenceDash.Text = _sequenceIsRehearsal
            ? StageText("Orden automático · copia sin guardado", "Automatic order · no-save copy")
            : StageDraftActive ? StageText("Borrador · no se aplica en vuelo", "Draft · not applied in flight")
            : _savedStageDraft is not null ? StageText("Borrador guardado · no se aplica en vuelo", "Saved draft · not applied in flight")
            : StageText("Automático · orden de arriba a abajo", "Automatic · top to bottom");
        string key = string.Join("|", new[] { _sequenceIsRehearsal.ToString(), StageDraftActive.ToString(),
            StageText("es", "en"), string.Join(",", groups.Select(g => g.Index)),
            string.Join(",", entries.Select(p => $"{p.Id}:{StageAssignment(p)}:{p.Definition.DisplayName}")) });
        if (key != _sequenceRowsKey)
        {
            _sequenceRowsKey = key;
            foreach (Node child in _sequenceRows.GetChildren())
            {
                _sequenceRows.RemoveChild(child);
                child.QueueFree();
            }
            _sequencePartRows.Clear();
            _sequenceTargets.Clear();
            foreach (StagePicture group in groups)
            {
                int index = group.Index;
                string groupTitle = _sequenceIsRehearsal
                    ? index == 0 ? StageText("Encender etapa 1", "Start stage 1")
                        : StageText($"Separar {index} · encender {index + 1}", $"Separate {index} · start {index + 1}")
                    : StageText($"Etapa {index + 1}", $"Stage {index + 1}");
                var head = SequenceButton($"StageSequenceGroup{index}", () =>
                {
                    if (_sequenceIsRehearsal && _vessel.Validate().IsValid)
                    {
                        _sequenceStep = index;
                        RefreshStageSequence(_vessel.Validate());
                        QueueRedraw();
                    }
                    else if (!_sequenceIsRehearsal)
                    {
                        _stageDraftSelection = null;
                        _sequenceGroupSelection.Clear();
                        _sequenceGroupSelection.UnionWith(_vessel.Parts.Where(p => p.Attached && StageAssignment(p) == index).Select(p => p.Id));
                        _sequenceFeedback = StageText($"Etapa {index + 1} · {_sequenceGroupSelection.Count} piezas", $"Stage {index + 1} · {_sequenceGroupSelection.Count} parts");
                        UpdateStageDraft(_vessel.Validate());
                        QueueRedraw();
                    }
                });
                head.Text = _sequenceIsRehearsal ? groupTitle : $"{index + 1}  /  {groupTitle}";
                head.Alignment = HorizontalAlignment.Left;
                head.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
                head.TooltipText = _sequenceIsRehearsal ? groupTitle :
                    StageText($"Suelta aquí para mover a etapa {index + 1}", $"Drop here to move to stage {index + 1}");
                _sequenceTargets.Add(index, head);
                _sequenceRows.AddChild(head);
                if (_sequenceIsRehearsal)
                    continue;
                foreach (PartInstance part in entries.Where(p => StageAssignment(p) == index))
                {
                    int id = part.Id;
                    var row = SequenceButton($"StageSequencePart{id}", () => SelectSequencePart(id));
                    string verb = part.IsEngine ? StageText("Encender", "Start") : StageText("Separar", "Separate");
                    row.Text = $"  {verb} · {part.Definition.DisplayName}";
                    row.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
                    row.Alignment = HorizontalAlignment.Left;
                    row.MouseDefaultCursorShape = StageDraftActive ? Control.CursorShape.Drag : Control.CursorShape.PointingHand;
                    row.TooltipText = StageDraftActive
                        ? StageText($"{verb} · {part.Definition.DisplayName}. Arrastra a una etapa (↑/↓).", $"{verb} · {part.Definition.DisplayName}. Drag to a stage (↑/↓).")
                        : $"{verb} · {part.Definition.DisplayName}";
                    _sequencePartRows.Add(id, row);
                    _sequenceRows.AddChild(row);
                }
            }
        }
        foreach ((int index, Button head) in _sequenceTargets)
        {
            bool target = _sequenceDropIndex == index;
            head.Modulate = target || (_sequenceIsRehearsal && _sequenceStep == index) ? StageMint : Colors.White;
            if (!_sequenceIsRehearsal)
                head.Text = target ? StageText($"↳ Soltar en etapa {index + 1}", $"↳ Drop on stage {index + 1}")
                    : StageText($"{index + 1}  /  Etapa {index + 1}", $"{index + 1}  /  Stage {index + 1}");
            head.Disabled = _sequenceIsRehearsal && !report.IsValid;
        }
        foreach ((int id, Button row) in _sequencePartRows)
            row.Modulate = _stageDraftSelection?.Id == id ? StageMint : Colors.White;

        _sequenceStatus.Modulate = Colors.White;
        _sequenceStatus.AddThemeColorOverride("font_color", StageMint);
        if (!report.IsValid || groups.Length == 0)
        {
            _sequenceStatus.Text = StageText("Une las piezas a la nave para ver su secuencia.", "Attach the parts to see their sequence.");
            _sequenceStatus.AddThemeColorOverride("font_color", StageAmber);
        }
        else if (_sequenceIsRehearsal && _sequenceStep < 0)
            _sequenceStatus.Text = StageText("Inicio · cohete unido; aún no se ejecuta nada.", "Start · craft attached; nothing executed yet.");
        else if (_sequenceIsRehearsal)
        {
            var active = groups[_sequenceStep];
            _sequenceStatus.Text = _sequenceStep == 0
                ? StageText("Permanece: nave completa. Se intenta encender el motor inicial.", "Remains: entire craft. The first stage attempts ignition.")
                : StageText($"Se suelta: etapa {_sequenceStep}. Sigue unida: etapa {_sequenceStep + 1} y superiores.",
                    $"Drops: stage {_sequenceStep}. Remains attached: stage {_sequenceStep + 1} and above.");
            if (active.Engines.Length > 0)
                _sequenceStatus.Text += StageText($"\nEncendido en la copia: {active.Lit.Length}/{active.Engines.Length} motores.",
                    $"Ignition on copy: {active.Lit.Length}/{active.Engines.Length} engines.");
            if (active.Engines.Length == 0)
            {
                _sequenceStatus.Text += StageText("\nEsta etapa no tiene motor.", "\nThis stage has no engine.");
                _sequenceStatus.AddThemeColorOverride("font_color", StageAmber);
            }
            else if (active.Lit.Length < active.Engines.Length)
            {
                _sequenceStatus.Text += StageText("\nRevisa la cobertura o el estado del motor.", "\nCheck engine coverage or state.");
                _sequenceStatus.AddThemeColorOverride("font_color", StageAmber);
            }
        }
        else if (StageDraftActive)
        {
            if (_sequenceMoving)
                _sequenceStatus.Text = _sequenceDropIndex is int target
                    ? StageText($"Suelta para mover a etapa {target + 1}.", $"Drop to move to stage {target + 1}.")
                    : StageText("Lleva la acción al encabezado de una etapa.", "Move the action onto a stage heading.");
            else
                _sequenceStatus.Text = _sequenceFeedback.Length > 0 ? _sequenceFeedback :
                    StageText("Arrastra una acción al encabezado. Deshacer restaura el último cambio.",
                        "Drag an action onto a heading. Undo restores the last edit.");
        }
        else if (groups.Length == 1)
            _sequenceStatus.Text = StageText("Una etapa · añade un separador para reordenar acciones.",
                "One stage · add a separator to reorder actions.");
        else
            _sequenceStatus.Text = _sequenceFeedback.Length > 0 ? _sequenceFeedback :
                StageText("Selecciona una acción para localizar su pieza.", "Select an action to locate its part.");
    }

    private void ApplySequenceTabSkin(Button tab, bool active)
    {
        StyleBoxFlat style = active ? _sequenceTabOn : _sequenceTabOff;
        Color ink = active ? new Color("#0b2831") : new Color("#e6f4ff");
        foreach (string state in new[] { "normal", "hover", "pressed" })
            tab.AddThemeStyleboxOverride(state, style);
        foreach (string state in new[] { "font_color", "font_hover_color", "font_pressed_color" })
            tab.AddThemeColorOverride(state, ink);
    }

    private void SelectSequencePart(int id)
    {
        _sequenceFeedback = string.Empty;
        _sequenceGroupSelection.Clear();
        _stageDraftSelection = _vessel.Parts.FirstOrDefault(part => part.Id == id && part.Attached &&
            (part.IsEngine || part.Definition.IsDecoupler));
        UpdateStageDraft(_vessel.Validate());
        QueueRedraw();
    }

    private bool HandleStageSequenceKeys(InputEvent input)
    {
        if (!_stageShelfOpen || input is not InputEventKey { Pressed: true, Echo: false } key)
            return false;
        if (_sequenceIsRehearsal && key.Keycode == Key.Left) ChangeSequenceStep(-1);
        else if (_sequenceIsRehearsal && key.Keycode == Key.Right) ChangeSequenceStep(1);
        else if (_sequenceIsRehearsal && key.Keycode == Key.Home) ResetSequenceStep();
        else if (!_sequenceIsRehearsal && StageDraftActive && key.Keycode == Key.Up) MoveDraftStage(-1);
        else if (!_sequenceIsRehearsal && StageDraftActive && key.Keycode == Key.Down) MoveDraftStage(1);
        else if (!_sequenceIsRehearsal && StageDraftActive && key.CtrlPressed && key.Keycode == Key.Z) UndoDraftStage();
        else return false;
        return true;
    }

    private bool HandleStageSequencePointer(InputEvent input)
    {
        if (!_stageShelfOpen || !_stageDraftPanel.Visible || _sequenceIsRehearsal)
            return false;
        if (input is InputEventMouseButton { ButtonIndex: MouseButton.Left } mouse)
        {
            if (mouse.Pressed && StageDraftActive && _stageDraftScroll.GetGlobalRect().HasPoint(mouse.Position))
            {
                Button? rowButton = _sequencePartRows.Values.FirstOrDefault(b => b.GetGlobalRect().HasPoint(mouse.Position));
                if (rowButton is null)
                    return false;
                int id = _sequencePartRows.Single(row => row.Value == rowButton).Key;
                SelectSequencePart(id);
                rowButton.GrabFocus();
                _sequencePress = mouse.Position;
                _sequencePointer = mouse.Position;
                _sequenceDragId = id;
                return true;
            }
            if (!mouse.Pressed && _sequenceDragId is int source)
            {
                int? target = _sequenceMoving ? PickSequenceDrop(mouse.Position) : null;
                ClearSequenceDrag();
                if (target is int destination && _stageDraftSelection?.Id == source)
                    MoveDraftTo(destination);
                else
                {
                    _sequenceFeedback = StageText("Orden sin cambios.", "Order unchanged.");
                    RefreshStageSequence(_vessel.Validate());
                }
                return true;
            }
        }
        if (input is InputEventMouseMotion motion && _sequenceDragId is not null)
        {
            _sequencePointer = motion.Position;
            bool began = !_sequenceMoving && motion.Position.DistanceTo(_sequencePress) >= 8f;
            _sequenceMoving |= began;
            var range = _stageDraftScroll.GetGlobalRect();
            if (_sequenceMoving && range.HasPoint(motion.Position))
            {
                if (motion.Position.Y < range.Position.Y + 20f)
                    _stageDraftScroll.ScrollVertical -= 10;
                else if (motion.Position.Y > range.End.Y - 20f)
                    _stageDraftScroll.ScrollVertical += 10;
            }
            int? next = _sequenceMoving ? PickSequenceDrop(motion.Position) : null;
            if (next != _sequenceDropIndex || began)
            {
                _sequenceDropIndex = next;
                RefreshStageSequence(_vessel.Validate());
            }
            if (_sequenceMoving)
                QueueRedraw();
            return true;
        }
        return false;
    }

    private int? PickSequenceDrop(Vector2 position)
    {
        if (!_stageDraftScroll.GetGlobalRect().HasPoint(position))
            return null;
        foreach ((int index, Button head) in _sequenceTargets)
            if (head.GetGlobalRect().HasPoint(position) && _stageDraftSelection is { } part && StageAssignment(part) != index)
                return index;
        return null;
    }

    private void ClearSequenceDrag()
    {
        _sequenceDragId = null;
        _sequenceDropIndex = null;
        _sequenceMoving = false;
        QueueRedraw();
    }

    private void DrawSequenceDragCue()
    {
        if (!_stageShelfOpen || !_sequenceMoving || _sequenceDragId is not int id || !_sequencePartRows.TryGetValue(id, out var row))
            return;
        var font = ThemeDB.FallbackFont;
        if (font is null)
            return;
        string text = row.Text.Trim();
        const int fontSize = 12;
        Vector2 size = font.GetStringSize(text, HorizontalAlignment.Left, -1, fontSize);
        Vector2 viewport = GetViewportRect().Size;
        float width = System.Math.Min(size.X + 20f, 232f);
        float leftOfPanel = _stageDraftPanel.GetGlobalRect().Position.X - width - 8f;
        Vector2 at = new(System.Math.Clamp(System.Math.Min(_sequencePointer.X - width - 18f, leftOfPanel), 8f, viewport.X - width - 8f),
            System.Math.Clamp(_sequencePointer.Y - 36f, 8f, viewport.Y - 36f));
        var box = new Rect2(at, new Vector2(width, 28f));
        DrawRect(box, new Color("#0e2830"));
        DrawRect(box, StageMint, false, 1f);
        DrawString(font, at + new Vector2(9f, 18f), text, HorizontalAlignment.Left, width - 18f, fontSize, StageMint);
    }

    private void DrawStageSequenceOutline(Vector2[] corners, int partId)
    {
        if (!_stageShelfOpen)
            return;
        Vector2[] outline = { corners[0], corners[1], corners[2], corners[3], corners[0] };
        if (!_sequenceIsRehearsal)
        {
            if (_stageDraftSelection?.Id == partId || _sequenceGroupSelection.Contains(partId))
                DrawPolyline(outline, StageMint, 4f);
            return;
        }
        if (_sequenceStep < 0 || _sequenceStep >= _sequencePicture.Length)
            return;
        if (_sequencePicture[_sequenceStep].Released.Contains(partId))
        {
            for (int i = 0; i < 4; i++)
                DrawDashedLine(outline[i], outline[i + 1], StageAmber, 3f, 7f);
        }
        else if (_sequencePicture[_sequenceStep].Parts.Contains(partId))
            DrawPolyline(outline, StageMint, 3f);
    }
}
