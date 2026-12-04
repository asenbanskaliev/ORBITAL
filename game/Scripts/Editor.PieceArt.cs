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
    private static Texture2D? _editorShieldArt;
    private static Texture2D? _editorChuteArt;
    private static Texture2D? _editorCapsuleArt;
    private static Texture2D? _editorProbeArt;
    private static readonly System.Collections.Generic.Dictionary<string, Texture2D> TankArtCache = new();

    private Texture2D? EditorPieceArt(string id)
    {
        if (!_editorPieceArtPreview)
            return null;
        if (TankRegion(id).HasValue)
        {
            if (!TankArtCache.TryGetValue(id, out var tank))
            {
                tank = GD.Load<Texture2D>($"res://Assets/Editor/Parts/{id.Replace('_', '-')}.svg");
                TankArtCache.Add(id, tank);
            }
            return tank;
        }
        return id switch
        {
            "strut_1x1" => _editorStrutArt ??= GD.Load<Texture2D>("res://Assets/Editor/Parts/strut-1x1.svg"),
            "decoupler_2x1" => _editorSeparatorArt ??= GD.Load<Texture2D>("res://Assets/Editor/Parts/decoupler-2x1.svg"),
            "heat_shield_2x1" => _editorShieldArt ??= GD.Load<Texture2D>("res://Assets/Editor/Parts/heat-shield-2x1.svg"),
            "parachute_2x1" => _editorChuteArt ??= GD.Load<Texture2D>("res://Assets/Editor/Parts/parachute-2x1.svg"),
            "capsule_small" => _editorCapsuleArt ??= GD.Load<Texture2D>("res://Assets/Editor/Parts/capsule-small.svg"),
            "probe_core" => _editorProbeArt ??= GD.Load<Texture2D>("res://Assets/Editor/Parts/probe-core.svg"),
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
        var target = new Rect2(-size * .5f, size);
        if (TankRegion(part.Definition.Id) is Rect2 tankRegion)
            DrawTextureRectRegion(art, target, tankRegion);
        else
            DrawTextureRect(art, target, false);
        DrawSetTransform(Vector2.Zero);
        return true;
    }

    private static Rect2? TankRegion(string id) => id switch
    {
        "tank_1x2" or "tank_2x4" or "tank_4x8" => new Rect2(32, 0, 64, 128),
        "tank_2x8" => new Rect2(48, 0, 32, 128),
        _ => null,
    };

    private async void RunEditorPieceArtTest()
    {
        try
        {
            string? path = System.Environment.GetEnvironmentVariable("ORS_EDITOR_VISUAL_EVIDENCE");
            if (string.IsNullOrWhiteSpace(path))
                throw new System.InvalidOperationException("Indica la carpeta de capturas nativas.");
            if (System.Environment.GetEnvironmentVariable("ORS_EDITOR_ART_TANKS") == "1")
            {
                await RunEditorTankArtCase();
                GetTree().Quit();
                return;
            }

            bool english = System.Environment.GetEnvironmentVariable("ORS_EDITOR_ART_ENGLISH") == "1";
            var size = english ? new Vector2I(1920, 1080) : new Vector2I(1280, 720);
            GetWindow().ContentScaleSize = size;
            GetWindow().Size = size;
            Localization.SetLanguage(english ? Language.English : Language.Spanish);
            _vessel = new Vessel(DeckText("Muestra de montaje", "Assembly sample"));
            bool recovery = System.Environment.GetEnvironmentVariable("ORS_EDITOR_ART_RECOVERY") == "1";
            bool command = System.Environment.GetEnvironmentVariable("ORS_EDITOR_ART_COMMAND") == "1";
            string firstId = command ? "capsule_small" : recovery ? "heat_shield_2x1" : "decoupler_2x1";
            string secondId = command ? "probe_core" : recovery ? "parachute_2x1" : "strut_1x1";
            PartInstance horizontal;
            PartInstance vertical;
            PartInstance alternate;
            if (command)
            {
                Add("tank_4x8", -1, 0);
                horizontal = Add(firstId, 0, 8);
                alternate = Add(secondId, 2, 8);
                vertical = Add(firstId, 3, 5, 1);
            }
            else if (recovery)
            {
                horizontal = Add(firstId, 0, 5);
                Add("capsule_small", 0, 6);
                alternate = Add(secondId, 0, 8);
                vertical = Add(firstId, 2, 6, 1);
            }
            else
            {
                Add("engine_hawk", 0, 0);
                Add("tank_2x4", 0, 2);
                horizontal = Add(firstId, 0, 6);
                Add("tank_2x4", 0, 7);
                Add("capsule_small", 0, 11);
                vertical = Add(firstId, 2, 4, 1);
                alternate = Add(secondId, -1, 5);
                Add(secondId, -1, 6, 1);
            }
            UpdateStatus();
            for (int i = 0; i < 10; i++)
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (GetWindow().Size != size || GetViewportRect().Size != (Vector2)size || !_vessel.Validate().IsValid)
                throw new System.InvalidOperationException("No se pudo preparar la muestra o el tamaño exacto.");

            Button? firstButton = null;
            Button? secondButton = null;
            foreach (var pair in _editorPartLabels)
            {
                if (pair.Value.Id == firstId) firstButton = pair.Key;
                if (pair.Value.Id == secondId) secondButton = pair.Key;
            }
            if (secondButton is null || firstButton is null)
                throw new System.InvalidOperationException("Faltan las dos entradas del catálogo.");

            string design = VesselDesignStore.ToJson(_vessel);
            int stages = _vessel.Stages.Count;
            double funds = _career.Funds;
            double mass = _vessel.TotalMass;
            MoveMouse(new Vector2(size.X - 12, size.Y - 12));
            _paletteScroll.EnsureControlVisible(firstButton);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            Rect2 beforeFirst = firstButton.GetGlobalRect();
            Rect2 beforeSecond = secondButton.GetGlobalRect();
            _editorPieceArtPreview = false;
            ApplyEditorPieceIcon(firstButton, firstId);
            ApplyEditorPieceIcon(secondButton, secondId);
            using Image before = await CaptureEditorPieceArt("antes");
            _editorPieceArtPreview = true;
            ApplyEditorPieceIcon(firstButton, firstId);
            ApplyEditorPieceIcon(secondButton, secondId);
            using Image after = await CaptureEditorPieceArt("despues");
            if (firstButton.Icon is null || secondButton.Icon is null || ReferenceEquals(firstButton.Icon, secondButton.Icon)
                || beforeFirst != firstButton.GetGlobalRect() || beforeSecond != secondButton.GetGlobalRect()
                || !_paletteScroll.GetGlobalRect().Intersects(beforeFirst) || !_paletteScroll.GetGlobalRect().Intersects(beforeSecond)
                || Changed(before, after, beforeFirst) < 20 || Changed(before, after, beforeSecond) < 20
                || Changed(before, after, Area(horizontal)) < 100 || Changed(before, after, Area(vertical)) < 100
                || Changed(before, after, Area(alternate)) < 100
                || design != VesselDesignStore.ToJson(_vessel) || stages != _vessel.Stages.Count
                || funds != _career.Funds || mass != _vessel.TotalMass)
                throw new System.InvalidOperationException("El arte, catálogo, giro o aislamiento no pasó.");

            string subjects = command ? "capsula=True sonda=True" : recovery ? "escudo=True paracaidas=True" : "soporte=True separador=True";
            GD.Print($"EDITORARTE OK size={size.X}x{size.Y} {subjects} giro=True catalogo=True sinCambios=True");
            GetTree().Quit();
        }
        catch (System.Exception error)
        {
            GD.Print($"EDITORARTE FALLO: {error}");
            GetTree().Quit(1);
        }

        PartInstance Add(string id, int x, int y, int rotation = 0) => _vessel.AddPart(PartCatalog.Require(id), x, y, rotation);
    }

    private async System.Threading.Tasks.Task RunEditorTankArtCase()
    {
        bool english = System.Environment.GetEnvironmentVariable("ORS_EDITOR_ART_ENGLISH") == "1";
        var size = english ? new Vector2I(1920, 1080) : new Vector2I(1280, 720);
        GetWindow().ContentScaleSize = size;
        GetWindow().Size = size;
        Localization.SetLanguage(english ? Language.English : Language.Spanish);
        _vessel = new Vessel(DeckText("Muestra de depósitos", "Tank assembly sample"));
        var shortTank = Add("tank_1x2", 2, 9);
        var midTank = Add("tank_2x4", 0, 8);
        var longTank = Add("tank_2x8", -4, 14, 1);
        var wideTank = Add("tank_4x8", -1, 0);
        var turned = Add("tank_1x2", -3, 6, 1);
        Add("capsule_small", 0, 12);
        var parts = new[] { shortTank, midTank, longTank, wideTank, turned };
        UpdateStatus();
        for (int i = 0; i < 10; i++)
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        if (GetWindow().Size != size || GetViewportRect().Size != (Vector2)size || !_vessel.Validate().IsValid)
            throw new System.InvalidOperationException("No se pudo preparar la muestra de depósitos o su tamaño exacto.");

        var buttons = new System.Collections.Generic.List<(Button Button, string Id, Rect2 Bounds)>();
        foreach (var pair in _editorPartLabels)
            if (TankRegion(pair.Value.Id).HasValue)
                buttons.Add((pair.Key, pair.Value.Id, pair.Key.GetGlobalRect()));
        if (buttons.Count != 4)
            throw new System.InvalidOperationException("Faltan entradas de depósitos en el catálogo.");
        _paletteScroll.EnsureControlVisible(buttons[3].Button);
        MoveMouse(new Vector2(size.X - 12, size.Y - 12));
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        for (int i = 0; i < buttons.Count; i++)
        {
            var entry = buttons[i];
            buttons[i] = (entry.Button, entry.Id, entry.Button.GetGlobalRect());
        }
        string design = VesselDesignStore.ToJson(_vessel);
        double funds = _career.Funds, mass = _vessel.TotalMass;
        _editorPieceArtPreview = false;
        foreach (var entry in buttons)
            ApplyEditorPieceIcon(entry.Button, entry.Id);
        using Image antes = await CaptureEditorPieceArt("antes");
        _editorPieceArtPreview = true;
        foreach (var entry in buttons)
            ApplyEditorPieceIcon(entry.Button, entry.Id);
        using Image despues = await CaptureEditorPieceArt("despues");
        foreach (var entry in buttons)
            if (entry.Button.Icon is null || entry.Bounds != entry.Button.GetGlobalRect()
                || !_paletteScroll.GetGlobalRect().Intersects(entry.Bounds) || Changed(antes, despues, entry.Bounds) < 30)
                throw new System.InvalidOperationException($"Miniatura no visible o cambió el catálogo: {entry.Id}.");
        foreach (var part in parts)
            if (Changed(antes, despues, Area(part)) < 100)
                throw new System.InvalidOperationException($"El montaje no muestra {part.Definition.Id} con giro {part.Rotation}.");
        if (design != VesselDesignStore.ToJson(_vessel) || funds != _career.Funds || mass != _vessel.TotalMass)
            throw new System.InvalidOperationException("Cambió el plano, la economía o la masa.");
        GD.Print($"EDITORARTE OK size={size.X}x{size.Y} tanques=4 giro=True catalogo=True sinCambios=True");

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
