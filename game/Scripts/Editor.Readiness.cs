using System.Linq;
using Godot;
using Ors.Core.Parts;

namespace Ors.Game;

public partial class Editor
{
    private void UpdateEditorReadiness(StructureReport report, string details)
    {
        string rejected = report.IsValid ? CareerLaunchRejection() : string.Empty;
        bool blocked = !report.IsValid || rejected.Length != 0;
        bool attention = blocked || !_vessel.IsFlyable || _vessel.HasDryLiquidEngine;
        bool notice = _notice.Length != 0;
        string label = attention ? DeckText("Revisar", "Review")
            : notice ? DeckText("Aviso", "Notice") : DeckText("Listo", "Ready");
        string reason = rejected.Length > 0
            ? string.Format(Ors.Core.Text.Localization.Get("editor.notice.launchRejected"), rejected)
            : details;
        _editorBrief.Text = label;
        _editorBrief.TooltipText = DeckText("Abrir motivo", "Open reason");
        _editorBrief.AccessibilityName = label;
        _editorBrief.AccessibilityDescription = _editorBrief.TooltipText;
        var color = attention ? new Color("#ffd299") : new Color("#ede6d9");
        foreach (string key in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color" })
            _editorBrief.AddThemeColorOverride(key, color);
        _editorReason.Text = reason + (notice && _notice != reason ? "\n" + _notice : string.Empty);
        UpdateQuickReview(report, rejected.Length > 0);
    }

    private async System.Threading.Tasks.Task<bool> ReportEditorSpatialPreview()
    {
        if (System.Environment.GetEnvironmentVariable("ORS_EDITOR_SPATIAL_EVIDENCE") != "1")
            return true;

        var window = GetWindow();
        Vector2I initialSize = window.Size, initialContent = window.ContentScaleSize;
        var ready = _vessel;
        var selection = _selected;
        var career = _career;
        bool symmetry = _symmetry;
        int rotation = _rotation;
        int readyParts = ready.Parts.Count;

        await PointAt(new Vector2(24, 28));
        bool idleImage = await CaptureEditorDeck("reposo");
        bool readyLabel = _editorBrief.Text == DeckText("Listo", "Ready") && StatusFits();
        Click(_editorBrief.GetGlobalRect().GetCenter());
        await Settle();
        bool readyReason = CardFits() && CurrentStep("ready") && !_reviewNavigation.Visible;
        bool readyImage = await CaptureEditorDeck("listo-tarjeta");
        GD.Print($"EDITORREVIEW_READY label={readyLabel} open={_editorReview.Visible} fit={CardFits()} step={_reviewSteps[_reviewIndex].Code} nav={_reviewNavigation.Visible}");
        if (_editorReview.Visible)
            PressKey(Key.Escape);

        _vessel = new Vessel("Banco de estructura sin piezas");
        _notice = string.Empty;
        UpdateStatus();
        QueueRedraw();
        await Settle();
        bool blockedLabel = _editorBrief.Text == DeckText("Revisar", "Review") && StatusFits();
        Click(_editorBrief.GetGlobalRect().GetCenter());
        await Settle();
        bool blockedReason = CardFits() && CurrentStep("empty") && !_reviewNavigation.Visible;
        bool blockedImage = await CaptureEditorDeck("revisar");
        if (_editorReview.Visible)
            PressKey(Key.Escape);

        var previousPending = GameFlow.PendingVessel;
        bool designExisted = System.IO.File.Exists(_designPath);
        byte[] previousDesign = designExisted ? System.IO.File.ReadAllBytes(_designPath) : [];
        Click(_editorLaunch.GetGlobalRect().GetCenter());
        await Settle();
        bool guard = GetTree().CurrentScene == this && GameFlow.PendingVessel == previousPending
            && System.IO.File.Exists(_designPath) == designExisted
            && (!designExisted || System.IO.File.ReadAllBytes(_designPath).SequenceEqual(previousDesign));

        _vessel.AddPart(PartCatalog.Require("tank_1x2"), 0, 0);
        _vessel.AddPart(PartCatalog.Require("tank_1x2"), 4, 0);
        UpdateStatus();
        QueueRedraw();
        Click(_editorBrief.GetGlobalRect().GetCenter());
        await Settle();
        bool multiple = CardFits() && CurrentStep("command") && _reviewNavigation.Visible
            && _reviewSteps.Count == 2 && _reviewPrevious.Disabled && !_reviewNext.Disabled;
        if (!_reviewNext.Disabled)
            Click(_reviewNext.GetGlobalRect().GetCenter());
        await Settle();
        multiple &= CardFits() && CurrentStep("disconnected") && !_reviewPrevious.Disabled && _reviewNext.Disabled
            && _reviewPosition.Text == DeckText("2 de 2", "2 of 2");
        bool multipleImage = await CaptureEditorDeck("revision-multiple");
        if (!_reviewPrevious.Disabled)
            Click(_reviewPrevious.GetGlobalRect().GetCenter());
        await Settle();
        multiple &= CurrentStep("command") && _vessel.Parts.Count == 2;
        if (_editorReview.Visible)
            PressKey(Key.Escape);

        _vessel = ready.Clone();
        _career = Ors.Core.Career.CareerRules.NewCareer();
        _shop.Initialize(_career);
        _selected = PartCatalog.All.First(part => !Ors.Core.Career.CareerRules.IsUnlocked(_career, part.Id));
        _symmetry = false;
        _rotation = 0;
        double top = ready.Parts.Where(part => part.Attached).Max(part => GridRect.Of(part).MaxY);
        Vector2 target = ToScreen(.5, top + .5);
        var locked = _selected;
        _vessel.AddPart(locked, 0, top);
        double funds = _career.Funds;
        UpdateStatus();
        QueueRedraw();
        Click(_editorBrief.GetGlobalRect().GetCenter());
        await Settle();
        bool careerCard = _vessel.Validate().IsValid && CardFits() && CurrentStep("career")
            && !_reviewNavigation.Visible && _career.Funds == funds && !_shop.IsOpen;
        bool careerImage = await CaptureEditorDeck("revision-carrera");
        if (_editorReview.Visible)
            PressKey(Key.Escape);
        _vessel = ready.Clone();
        UpdateStatus();
        await PointAt(target);
        bool lockedImage = await CaptureEditorDeck("celda-bloqueada");
        bool lockedBefore = _drawnPlacementHint == PlacementHint.Locked && MarkerHasContrast();
        Click(target);
        await Settle();
        bool lockedGuard = lockedBefore && _vessel.Parts.Count == readyParts && _career.Funds == funds;

        _career = career;
        _shop.Initialize(_career);
        _vessel = ready.Clone();
        _selected = PartCatalog.Require("tank_1x2");
        UpdateStatus();
        var overlap = ToScreen(.5, .5);
        await PointAt(overlap);
        bool warned = _drawnPlacementHint == PlacementHint.Review
            && _drawnPlacementReason == DeckText("Pieza superpuesta", "Part overlap");
        await PointAt(target);
        bool ghostImage = await CaptureEditorDeck("colocar");
        bool validBefore = _drawnPlacementHint == PlacementHint.Fits && MarkerHasContrast();
        Click(target);
        await Settle();
        GD.Print($"EDITORREVIEW_POINT viewport={GetViewport().GetMousePosition()} intended={target} hint={_drawnPlacementHint} contrast={validBefore} marker={_drawnMarkerCenter}");
        bool placed = validBefore && _vessel.Parts.Count == readyParts + 1 && _vessel.Parts.Any(part =>
            part.Definition.Id == "tank_1x2" && part.Attached && GridRect.Of(part).MinY == top
            && GridRect.Of(part).MinX == 0.0);

        // Banco independiente: encaje a una pieza con posición fraccionaria
        // y modo libre mediante los mismos botones y clics de construcción.
        _vessel = new Vessel("Banco de encaje");
        _vessel.AddPart(PartCatalog.Require("tank_1x2"), -.25, 0);
        _selected = PartCatalog.Require("tank_1x2");
        _symmetry = false;
        _rotation = 0;
        UpdateStatus();
        Click(_placementModeButton.GetGlobalRect().GetCenter());
        await Settle();
        Vector2 magneticTarget = ToScreen(-.20, 2.10);
        await PointAt(magneticTarget);
        bool modes = _placementMode == DesignPlacementMode.Magnet && _drawnPlacementHint == PlacementHint.Fits
            && PlacementPosition(ToGrid(PlacementCursor)) is { } snap
            && System.Math.Abs(snap.X + .25) < 1e-9 && System.Math.Abs(snap.Y - 2) < 1e-9;
        GD.Print($"EDITORPOSICION_IMAN cursor={PlacementCursor} esperado={magneticTarget} modo={_placementMode} pista={_drawnPlacementHint} resuelto={PlacementPosition(ToGrid(PlacementCursor))}");
        bool magnetImage = await CaptureEditorDeck("iman");
        Click(magneticTarget);
        await Settle();
        modes &= _vessel.Parts.Count == 2 && _vessel.Parts.Any(p =>
            System.Math.Abs(p.GridX + .25) < 1e-9 && System.Math.Abs(p.GridY - 2) < 1e-9);
        Click(_placementModeButton.GetGlobalRect().GetCenter());
        await Settle();
        Vector2 freeTarget = ToScreen(2.25, 4.25);
        await PointAt(freeTarget);
        modes &= _placementMode == DesignPlacementMode.Free && _drawnPlacementHint == PlacementHint.Review;
        GD.Print($"EDITORPOSICION_LIBRE cursor={PlacementCursor} esperado={freeTarget} modo={_placementMode} pista={_drawnPlacementHint}");
        bool freeImage = await CaptureEditorDeck("libre");
        Click(freeTarget);
        await Settle();
        modes &= _vessel.Parts.Count == 3 && _vessel.Parts.Any(p =>
            System.Math.Abs(p.GridX - 2.25) < .05 && System.Math.Abs(p.GridY - 4.25) < .05);
        Click(_placementModeButton.GetGlobalRect().GetCenter());
        await Settle();
        modes &= _placementMode == DesignPlacementMode.Grid;
        GD.Print($"EDITORPOSICION modos={modes} capturas={magnetImage && freeImage}");

        bool mirrorAudit = true;
        if (System.Environment.GetEnvironmentVariable("ORS_EDITOR_MIRROR_EVIDENCE") == "1")
        {
            // Mismos eventos que usa el editor, con un bloqueo únicamente en el lado reflejado.
            _vessel = new Vessel("Banco de patas simétricas");
            var support = PartCatalog.Require("tank_2x4");
            _vessel.AddPart(support, -1, 0);
            _career = Ors.Core.Career.CareerState.FromJson(career.ToJson());
            if (!Ors.Core.Career.CareerRules.IsUnlocked(_career, "landing_leg")) _career.UnlockedParts.Add("landing_leg");
            _shop.Initialize(_career);
            _selected = PartCatalog.Require("landing_leg");
            _symmetry = true;
            _rotation = 0;
            UpdateStatus();
            Vector2 footTarget = ToScreen(1.25, .25);
            await PointAt(footTarget);
            bool bothFit = _drawnPlacementHint == PlacementHint.Fits
                && _drawnPrimaryHint == PlacementHint.Fits && _drawnMirrorHint == PlacementHint.Fits
                && _vessel.Parts.Count == 1;
            bool pairImage = await CaptureEditorDeck("patas-simetria");
            Click(footTarget);
            await Settle();
            bool placedPair = _vessel.Parts.Count == 3 && _vessel.Parts.Count(p => p.Definition.Id == "landing_leg") == 2;
            _vessel = new Vessel("Banco con espejo ocupado");
            _vessel.AddPart(support, -1, 0);
            _vessel.AddPart(PartCatalog.Require("tank_1x2"), -2, 0);
            UpdateStatus();
            await PointAt(footTarget);
            bool mirrorOnly = _drawnPlacementHint == PlacementHint.Review
                && _drawnPrimaryHint == PlacementHint.Neutral && _drawnMirrorHint == PlacementHint.Review
                && _drawnPlacementReason == DeckText("El lado espejo está ocupado", "Mirrored side is occupied")
                && _vessel.Parts.Count == 2;
            bool blockedPairImage = await CaptureEditorDeck("patas-espejo-ocupado");
            await PointAt(ToScreen(-1.75, .25));
            bool cursorOnly = _drawnPlacementHint == PlacementHint.Review
                && _drawnPrimaryHint == PlacementHint.Review && _drawnMirrorHint == PlacementHint.Neutral
                && _drawnPlacementReason == DeckText("El lado del cursor está ocupado", "Cursor side is occupied");
            GD.Print($"EDITORESPEJO caben={bothFit} coloca={placedPair} soloEspejo={mirrorOnly} soloCursor={cursorOnly} capturas={pairImage && blockedPairImage}");
            mirrorAudit = bothFit && placedPair && mirrorOnly && cursorOnly && pairImage && blockedPairImage;
            _career = career;
            _shop.Initialize(_career);
        }

        _vessel = ready;
        _selected = selection;
        _symmetry = symmetry;
        _rotation = rotation;
        _notice = string.Empty;
        UpdateStatus();
        var reduced = new Vector2I(960, 540);
        window.ContentScaleSize = reduced;
        window.Size = reduced;
        for (int i = 0; i < 10; i++)
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        Click(_editorBrief.GetGlobalRect().GetCenter());
        await Settle();
        bool reducedFits = window.Size == reduced && StatusFits() && !UseEditorHangar(GetViewportRect().Size)
            && GetViewportRect().Encloses(_editorDeck.GetGlobalRect()) && CardFits();
        bool reducedImage = await CaptureEditorDeck("vista-reducida");
        if (_editorReview.Visible)
            PressKey(Key.Escape);
        await Settle();
        Click(_editorMenu.GetGlobalRect().GetCenter());
        await Settle();
        bool reducedMenu = EditorMenuFits() && _utilityItems.Visible && EditorPaletteFits();
        bool reducedMenuImage = await CaptureEditorDeck("menu-reducido");
        if (_editorUtility.Visible)
            PressKey(Key.Escape);
        window.ContentScaleSize = initialContent;
        window.Size = initialSize;
        await Settle();

        using Image mask = _workSurfaceMask?.GetImage() ?? Image.CreateEmpty(1, 1, false, Image.Format.Rgba8);
        bool softSurface = mask.GetWidth() == 64 && mask.GetPixel(0, 0).A < .001f
            && mask.GetPixel(32, 32).A is > .14f and < .20f;
        GD.Print($"EDITORSPATIAL ready={readyLabel && readyReason} blocked={blockedLabel && blockedReason} guard={guard} placement={placed} reduced={reducedFits} softField={softSurface}");
        GD.Print($"EDITORMENUS_REDUCED menu={reducedMenu} palette={reducedMenu}");
        GD.Print($"EDITORREVIEW multiple={multiple} career={careerCard} lockedClick={lockedGuard} warning={warned}");
        return readyLabel && readyReason && blockedLabel && blockedReason && blockedImage && idleImage && readyImage && guard
            && multiple && multipleImage && careerCard && careerImage && lockedGuard && lockedImage && warned
            && ghostImage && placed && modes && magnetImage && freeImage && mirrorAudit
            && reducedFits && reducedImage && softSurface && reducedMenu && reducedMenuImage;

        async System.Threading.Tasks.Task Settle()
        {
            for (int i = 0; i < 3; i++)
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }

        async System.Threading.Tasks.Task PointAt(Vector2 position)
        {
            // El editor consume el evento de movimiento, igual que el clic.
            // No se pide al sistema mover el cursor físico en otra resolución.
            MoveMouse(position);
            QueueRedraw();
            await Settle();
        }

        bool CurrentStep(string key) => _reviewSteps[_reviewIndex].Code == key;
        bool CardFits()
            => _editorReview.IsVisibleInTree() && !_editorDetails.Visible
               && _editorReview.Size.Y <= 112 && GetViewportRect().Encloses(_editorReview.GetGlobalRect())
               && _reviewTitle.GetLineCount() + _reviewAction.GetLineCount() is >= 2 and <= 3;

        bool MarkerHasContrast()
        {
            using Image image = GetViewport().GetTexture().GetImage();
            int cx = Mathf.RoundToInt(_drawnMarkerCenter.X), cy = Mathf.RoundToInt(_drawnMarkerCenter.Y);
            if (cx < 8 || cy < 8 || cx + 8 >= image.GetWidth() || cy + 8 >= image.GetHeight())
                return false;
            float min = 1, max = 0;
            for (int y = cy - 8; y <= cy + 8; y++)
            for (int x = cx - 8; x <= cx + 8; x++)
            {
                Color color = image.GetPixel(x, y);
                float light = .2126f * color.R + .7152f * color.G + .0722f * color.B;
                min = Mathf.Min(min, light);
                max = Mathf.Max(max, light);
            }
            return max - min > .30f;
        }

        bool StatusFits()
        {
            var font = _editorBrief.GetThemeFont("font");
            float width = font.GetStringSize(_editorBrief.Text, fontSize: _editorBrief.GetThemeFontSize("font_size")).X;
            var style = _editorBrief.GetThemeStylebox("normal");
            return _editorBrief.Size.X >= width + style.GetMargin(Side.Left) + style.GetMargin(Side.Right)
                && _editorDeck.GetGlobalRect().Encloses(_editorBrief.GetGlobalRect());
        }
    }
}
