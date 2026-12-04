using Godot;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Editor
{
    private bool _editorPieceArtPreview = true;
    private static Texture2D? _editorStrutArt;
    private static Texture2D? _editorSeparatorArt;

    private Texture2D? EditorPieceArt(string id)
    {
        if (!_editorPieceArtPreview)
            return null;
        return id switch
        {
            "strut_1x1" => _editorStrutArt ??= GD.Load<Texture2D>("res://Assets/Editor/Parts/strut-1x1.svg"),
            "decoupler_2x1" => _editorSeparatorArt ??= GD.Load<Texture2D>("res://Assets/Editor/Parts/decoupler-2x1.svg"),
            _ => null,
        };
    }

    private void ApplyEditorPieceIcon(Button button, string id)
    {
        button.Icon = EditorPieceArt(id);
        if (button.Icon is not null)
            button.AddThemeConstantOverride("icon_max_width", 16);
    }

    private bool DrawEditorPieceArt(PartInstance part, Vector2 topLeft, Vector2 bottomRight, bool disconnected)
    {
        // Los avisos y los colores elegidos por el jugador conservan el dibujo anterior.
        if (disconnected || part.CustomColor is not null || EditorPieceArt(part.Definition.Id) is not Texture2D art)
            return false;

        var size = bottomRight - topLeft;
        var center = topLeft + size * .5f;
        if ((part.Rotation & 1) != 0)
            size = new Vector2(size.Y, size.X);
        // Giramos la ilustración dentro de la misma huella que usa la cuadrícula.
        DrawSetTransform(center, -Mathf.Pi * .5f * part.Rotation);
        DrawTextureRect(art, new Rect2(-size * .5f, size), false);
        DrawSetTransform(Vector2.Zero);
        return true;
    }

    private async void RunEditorPieceArtTest()
    {
        try
        {
            string? path = System.Environment.GetEnvironmentVariable("ORS_EDITOR_VISUAL_EVIDENCE");
            if (string.IsNullOrWhiteSpace(path))
                throw new System.InvalidOperationException("Indica la carpeta de capturas nativas.");

            bool english = System.Environment.GetEnvironmentVariable("ORS_EDITOR_ART_ENGLISH") == "1";
            var size = english ? new Vector2I(1920, 1080) : new Vector2I(1280, 720);
            GetWindow().ContentScaleSize = size;
            GetWindow().Size = size;
            Localization.SetLanguage(english ? Language.English : Language.Spanish);
            _vessel = new Vessel(DeckText("Muestra de montaje", "Assembly sample"));
            Add("engine_hawk", 0, 0);
            Add("tank_2x4", 0, 2);
            var horizontal = Add("decoupler_2x1", 0, 6);
            Add("tank_2x4", 0, 7);
            Add("capsule_small", 0, 11);
            var vertical = Add("decoupler_2x1", 2, 4, 1);
            var connector = Add("strut_1x1", -1, 5);
            Add("strut_1x1", -1, 6, 1);
            UpdateStatus();
            for (int i = 0; i < 10; i++)
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (GetWindow().Size != size || GetViewportRect().Size != (Vector2)size || !_vessel.Validate().IsValid)
                throw new System.InvalidOperationException("No se pudo preparar la muestra o el tamaño exacto.");

            Button? separatorButton = null;
            Button? connectorButton = null;
            foreach (var pair in _editorPartLabels)
            {
                if (pair.Value.Id == "decoupler_2x1") separatorButton = pair.Key;
                if (pair.Value.Id == "strut_1x1") connectorButton = pair.Key;
            }
            if (connectorButton is null || separatorButton is null)
                throw new System.InvalidOperationException("Faltan las dos entradas del catálogo.");

            string design = VesselDesignStore.ToJson(_vessel);
            int stages = _vessel.Stages.Count;
            double funds = _career.Funds;
            double mass = _vessel.TotalMass;
            MoveMouse(new Vector2(size.X - 12, size.Y - 12));
            _paletteScroll.EnsureControlVisible(separatorButton);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            Rect2 oldSeparator = separatorButton.GetGlobalRect();
            Rect2 oldConnector = connectorButton.GetGlobalRect();
            _editorPieceArtPreview = false;
            ApplyEditorPieceIcon(separatorButton, "decoupler_2x1");
            ApplyEditorPieceIcon(connectorButton, "strut_1x1");
            using Image before = await CaptureEditorPieceArt("antes");
            _editorPieceArtPreview = true;
            ApplyEditorPieceIcon(separatorButton, "decoupler_2x1");
            ApplyEditorPieceIcon(connectorButton, "strut_1x1");
            using Image after = await CaptureEditorPieceArt("despues");
            if (separatorButton.Icon is null || connectorButton.Icon is null || ReferenceEquals(separatorButton.Icon, connectorButton.Icon)
                || oldSeparator != separatorButton.GetGlobalRect() || oldConnector != connectorButton.GetGlobalRect()
                || !_paletteScroll.GetGlobalRect().Intersects(oldSeparator) || !_paletteScroll.GetGlobalRect().Intersects(oldConnector)
                || Changed(before, after, oldSeparator) < 20 || Changed(before, after, oldConnector) < 20
                || Changed(before, after, Area(horizontal)) < 100 || Changed(before, after, Area(vertical)) < 100
                || Changed(before, after, Area(connector)) < 100
                || design != VesselDesignStore.ToJson(_vessel) || stages != _vessel.Stages.Count
                || funds != _career.Funds || mass != _vessel.TotalMass)
                throw new System.InvalidOperationException("El arte, catálogo, giro o aislamiento no pasó.");

            GD.Print($"EDITORARTE OK size={size.X}x{size.Y} soporte=True separador=True giro=True catalogo=True sinCambios=True");
            GetTree().Quit();
        }
        catch (System.Exception error)
        {
            GD.Print($"EDITORARTE FALLO: {error}");
            GetTree().Quit(1);
        }

        PartInstance Add(string id, int x, int y, int rotation = 0) => _vessel.AddPart(PartCatalog.Require(id), x, y, rotation);
    }

    private async System.Threading.Tasks.Task<Image> CaptureEditorPieceArt(string label)
    {
        QueueRedraw();
        for (int i = 0; i < 3; i++)
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        Image shot = GetViewport().GetTexture().GetImage();
        string path = System.Environment.GetEnvironmentVariable("ORS_EDITOR_VISUAL_EVIDENCE")!;
        if (shot.IsEmpty() || shot.SavePng(System.IO.Path.Combine(path, label + ".png")) != Error.Ok)
        {
            shot.Dispose();
            throw new System.InvalidOperationException("Falló la captura " + label);
        }
        return shot;
    }

    private Rect2 Area(PartInstance part)
    {
        GridRect rect = GridRect.Of(part);
        Vector2 top = ToScreen(rect.MinX, rect.MaxY);
        return new Rect2(top, ToScreen(rect.MaxX, rect.MinY) - top).Grow(-2f);
    }

    private static int Changed(Image before, Image after, Rect2 region)
    {
        int count = 0;
        int left = (int)System.Math.Max(0f, region.Position.X);
        int right = (int)System.Math.Min(before.GetWidth(), region.End.X);
        int top = (int)System.Math.Max(0f, region.Position.Y);
        int bottom = (int)System.Math.Min(before.GetHeight(), region.End.Y);
        for (int y = top; y < bottom; y++)
        for (int x = left; x < right; x++)
            if (!before.GetPixel(x, y).IsEqualApprox(after.GetPixel(x, y)))
                count++;
        return count;
    }
}
