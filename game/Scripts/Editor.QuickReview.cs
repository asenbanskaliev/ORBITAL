using System.Collections.Generic;
using System.Linq;
using Godot;
using Ors.Core.Numerics;
using Ors.Core.Parts;

namespace Ors.Game;

public partial class Editor
{
    private readonly record struct ReviewStep(string Code, string Reason, string Action);
    private Panel _editorReview = null!;
    private Label _reviewTitle = null!, _reviewAction = null!, _reviewPosition = null!;
    private HBoxContainer _reviewNavigation = null!;
    private Button _reviewPrevious = null!, _reviewNext = null!;
    private List<ReviewStep> _reviewSteps = [];
    private int _reviewIndex;
    private Vec2d[] _reviewWeakCorners = [];

    private void BuildQuickReview()
    {
        // Un Panel fija el contorno incluso antes de que Godot mida el texto. Un
        // PanelContainer podía heredar el alto provisional de las etiquetas con ancho cero.
        _editorReview = new Panel
        {
            Name = "EditorQuickReview",
            Visible = false,
            ClipContents = true,
            MouseFilter = Control.MouseFilterEnum.Stop,
        };
        _editorReview.VisibilityChanged += QueueRedraw;
        _editorReview.AddThemeStyleboxOverride("panel", _editorDetails.GetThemeStylebox("panel"));
        AddChild(_editorReview);
        var stack = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        _editorReview.AddChild(stack);
        stack.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        stack.OffsetLeft = stack.OffsetTop = 5;
        stack.OffsetRight = stack.OffsetBottom = -5;
        stack.AddThemeConstantOverride("separation", 3);
        _reviewTitle = DeckReadout();
        _reviewTitle.Name = "ReviewReason";
        _reviewTitle.AddThemeFontSizeOverride("font_size", 15);
        _reviewTitle.AddThemeColorOverride("font_color", new Color("#ffe4bb"));
        _reviewAction = DeckReadout();
        _reviewAction.Name = "ReviewNextAction";
        _reviewAction.AddThemeFontSizeOverride("font_size", 13);
        stack.AddChild(_reviewTitle);
        stack.AddChild(_reviewAction);
        _reviewNavigation = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        stack.AddChild(_reviewNavigation);
        _reviewPrevious = DeckButton(_reviewNavigation, "ReviewPrevious", "‹", () => ChangeReviewStep(-1));
        _reviewPosition = new Label { HorizontalAlignment = HorizontalAlignment.Center };
        _reviewPosition.CustomMinimumSize = new Vector2(49, 0);
        _reviewPosition.AddThemeFontSizeOverride("font_size", 12);
        _reviewNavigation.AddChild(_reviewPosition);
        _reviewNext = DeckButton(_reviewNavigation, "ReviewNext", "›", () => ChangeReviewStep(1));
    }

    private void UpdateQuickReview(StructureReport report, bool careerBlocked)
    {
        var steps = new List<ReviewStep>();
        if (!_vessel.Parts.Any(part => part.Attached))
        {
            steps.Add(new("empty", DeckText("La nave no tiene piezas.", "The ship has no parts."),
                DeckText("Elige una cápsula en el catálogo.", "Choose a capsule from the catalogue.")));
        }
        else
        {
            if (!report.HasCommandModule)
                steps.Add(new("command", DeckText("Falta un módulo de mando.", "A command module is missing."),
                    DeckText("Pon una cápsula o un núcleo.", "Add a capsule or a probe core.")));
            if (report.OverlappingPairs.Count > 0)
                steps.Add(new("overlap", DeckText("Hay piezas superpuestas.", "Parts overlap."),
                    DeckText("Retira una y colócala al lado.", "Remove one and place it beside the other.")));
            if (report.DisconnectedPartIds.Count > 0)
                steps.Add(new("disconnected", DeckText("Hay piezas sin unir.", "Some parts are disconnected."),
                    DeckText("Recolócalas hasta que se toquen.", "Reposition them until they touch.")));
        }
        if (careerBlocked)
            steps.Add(new("career", DeckText("Hay una pieza sin desbloquear.", "A part is still locked."),
                DeckText("Sustitúyela o abre Mejoras (F7).", "Replace it or open Upgrades (F7).")));
        if (steps.Count == 0 && !report.IsValid)
            steps.Add(new("structure", DeckText("La estructura necesita cambios.", "The build needs changes."),
                DeckText("Abre el menú y consulta Detalles.", "Open the menu to see the details.")));
        if (steps.Count == 0 && !_vessel.HasAttachedEngine)
            steps.Add(new("engine", DeckText("Falta un motor.", "An engine is missing."),
                DeckText("Monta un motor del catálogo.", "Add an engine from the catalogue.")));
        if (steps.Count == 0 && (!_vessel.IsFlyable || _vessel.HasDryLiquidEngine))
            steps.Add(new("fuel", DeckText("Falta combustible para un motor.", "An engine needs fuel."),
                DeckText("Une un depósito al motor.", "Connect a fuel tank to the engine.")));
        if (_reviewWeakCorners.Length > 0)
            steps.Add(new("corner", DeckText("Unión por esquina.", "Corner-only joint."),
                DeckText("Une las caras marcadas.", "Join the marked edges.")));
        if (steps.Count == 0)
            steps.Add(_notice.Length > 0
                ? new("notice", DeckText("Hay un aviso del editor.", "There is an editor notice."),
                    DeckText("Abre el menú y consulta Detalles.", "Open the menu to see the details."))
                : new("ready", DeckText("Nave lista.", "Ship ready."),
                    DeckText("Pulsa Lanzar para continuar.", "Select Launch to continue.")));

        if (!_reviewSteps.SequenceEqual(steps))
            _reviewIndex = 0;
        _reviewSteps = steps;
        RefreshReviewStep();
    }

    private void ToggleQuickReview()
    {
        if (_shop.IsOpen)
            return;
        _editorDetails.Hide();
        CloseEditorUtility();
        _editorReview.Visible = !_editorReview.Visible;
        if (_editorReview.Visible)
        {
            _reviewIndex = 0;
            RefreshReviewStep();
        }
        QueueRedraw();
    }

    private void ChangeReviewStep(int offset)
    {
        _reviewIndex = System.Math.Clamp(_reviewIndex + offset, 0, _reviewSteps.Count - 1);
        RefreshReviewStep();
        QueueRedraw();
    }

    private void RefreshReviewStep()
    {
        ReviewStep step = _reviewSteps[_reviewIndex];
        _reviewTitle.Text = step.Reason;
        _reviewTitle.AddThemeColorOverride("font_color", new Color(step.Code == "ready" ? "#ede6d9" : "#ffe4bb"));
        _reviewAction.Text = step.Action;
        _reviewNavigation.Visible = _reviewSteps.Count > 1;
        _reviewPrevious.Disabled = _reviewIndex == 0;
        _reviewNext.Disabled = _reviewIndex == _reviewSteps.Count - 1;
        _reviewPrevious.AccessibilityName = _reviewPrevious.TooltipText = DeckText("Motivo anterior", "Previous reason");
        _reviewNext.AccessibilityName = _reviewNext.TooltipText = DeckText("Motivo siguiente", "Next reason");
        _reviewPosition.Text = string.Format(DeckText("{0} de {1}", "{0} of {1}"), _reviewIndex + 1, _reviewSteps.Count);
        LayoutQuickReview();
    }

    private void DrawQuickReviewCornerMarkers()
    {
        if (_editorReview is null || !_editorReview.Visible || _reviewSteps.Count == 0
            || _reviewSteps[_reviewIndex].Code != "corner")
            return;

        foreach (var corner in _reviewWeakCorners)
        {
            Vector2 point = ToScreen(corner.X, corner.Y);
            if (!GetViewportRect().HasPoint(point))
                continue;
            DrawCircle(point, 8, new Color("#17202a"));
            DrawArc(point, 7, 0, Mathf.Tau, 24, new Color("#ffc66b"), 2, antialiased: true);
            DrawCircle(point, 2, new Color("#ffc66b"));
        }
    }

    private void LayoutQuickReview()
    {
        if (_editorReview is null)
            return;
        float screenWidth = GetViewportRect().Size.X;
        float gridRight = Origin.X + (float)(GridHalfWidth * PixelsPerUnit);
        float width = Mathf.Clamp(screenWidth - gridRight - 20, 138, 270);
        _editorReview.Position = new Vector2(screenWidth - width - 12, _editorDeck.Position.Y + _editorDeck.Size.Y + 8);
        float available = width - 10;
        float height = 13 + ReviewLabelHeight(_reviewTitle, available) + ReviewLabelHeight(_reviewAction, available);
        if (_reviewNavigation.Visible)
            height += 3 + _reviewNavigation.GetCombinedMinimumSize().Y;
        _editorReview.Size = new Vector2(width, Mathf.Ceil(height));

        static float ReviewLabelHeight(Label label, float textWidth)
        {
            int size = label.GetThemeFontSize("font_size");
            Font font = label.GetThemeFont("font");
            int lines = font.GetStringSize(label.Text, fontSize: size).X > textWidth ? 2 : 1;
            return lines * Mathf.Ceil(font.GetHeight(size))
                + (lines - 1) * label.GetThemeConstant("line_spacing");
        }
    }
}
