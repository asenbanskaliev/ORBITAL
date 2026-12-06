using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Career;
using Ors.Core.Parts;

namespace Ors.Game;

public partial class Editor
{
    internal async Task RunNativeAnchorAudit(string output, bool english)
    {
        var native = english ? new Vector2I(1920, 1080) : new Vector2I(1280, 720);
        float scale = native.X / 1280f;
        const string legId = "landing_leg";
        _vessel = new Vessel("Banco de contacto lateral");
        _vessel.AddPart(PartCatalog.Require("tank_2x4"), -1, 0);
        _career = CareerState.FromJson(_career.ToJson());
        if (!CareerRules.IsUnlocked(_career, legId))
            _career.UnlockedParts.Add(legId);
        _shop.Initialize(_career);
        _selected = PartCatalog.Require(legId);
        _symmetry = true;
        _rotation = 0;
        _placementMode = DesignPlacementMode.Grid;
        UpdateStatus(allowTutorialRecord: false);

        var away = new Vector2(32, 24);
        var target = ToScreen(1.25, .25);
        var shiftedTarget = ToScreen(1.25, 2.25);
        // Oráculo geométrico del montaje: un tanque entre -1 y 1, dos patas
        // laterales de 2 celdas. Estos centros no llaman a DesignPlacement.Contact.
        var leftAnchor = ToScreen(-1, 1);
        var rightAnchor = ToScreen(1, 1);
        using var baseline = await Frame(away);
        using var shifted = await Frame(shiftedTarget);
        var controls = new[]
        {
            PixelsNear(shifted, baseline, leftAnchor),
            PixelsNear(shifted, baseline, rightAnchor),
            PixelsNear(shifted, baseline, ToScreen(-1, 3)),
            PixelsNear(shifted, baseline, ToScreen(1, 3))
        };
        // Rojo deliberado: el encaje sigue siendo válido pero la unión se desplazó
        // dos celdas. La búsqueda en la posición original debe rechazar ambos lados.
        Require(_drawnPlacementHint == PlacementHint.Fits && controls[0] == 0 && controls[1] == 0
            && controls[2] >= 2 && controls[3] >= 2,
            "El control desplazado no se distinguió en los píxeles: " + string.Join(",", controls));
        Save(shifted, "shifted-controls");

        using var hovered = await Frame(target);
        var contacts = new[] { PixelsNear(hovered, baseline, leftAnchor), PixelsNear(hovered, baseline, rightAnchor) };
        Require(_drawnPlacementHint == PlacementHint.Fits && _drawnMirrorHint == PlacementHint.Fits
            && contacts.All(p => p >= 2), "Faltan contactos nativos bilaterales: " + string.Join(",", contacts));
        Save(hovered, "mirrored-anchors");

        Click(target);
        using var mounted = await Frame(away);
        GridRect[] expected = [new(-2, 0, -1, 2), new(1, 0, 2, 2)];
        GridRect[] renderedParts = _vessel.Parts.Where(p => p.Definition.Id == legId).Select(GridRect.Of)
            .OrderBy(x => x.MinX).ToArray();
        Require(_vessel.Parts.Count == 3 && renderedParts.SequenceEqual(expected),
            "El clic del editor no colocó las dos huellas esperadas.");
        Require(EditorPieceArt(legId) is not null, "Falta el arte de la pata en este corte.");
        var left = Bounds(expected[0]);
        var right = Bounds(expected[1]);
        var combined = Bounds(new GridRect(-2, 0, 2, 2)).Grow(6);
        int[] pixels = [0, 0, 0];
        Require(new Rect2I(Vector2I.Zero, native).Encloses(combined), "La región del montaje salió de la ventana.");
        for (int y = combined.Position.Y; y < combined.End.Y; y++)
        for (int x = combined.Position.X; x < combined.End.X; x++)
        {
            if (Distance(mounted.GetPixel(x, y), baseline.GetPixel(x, y)) <= .07f) continue;
            var point = new Vector2I(x, y);
            if (left.Grow(-2).HasPoint(point)) pixels[0]++;
            else if (right.Grow(-2).HasPoint(point)) pixels[1]++;
            else if (!left.Grow(3).HasPoint(point) && !right.Grow(3).HasPoint(point)) pixels[2]++;
        }
        Require(pixels[0] >= 12 && pixels[1] >= 12 && pixels[2] == 0,
            "La diferencia visible no se limita a las huellas previstas: " + string.Join(",", pixels));
        Save(mounted, "mounted-pair");

        File.WriteAllText(Path.Combine(output, Path.ChangeExtension("anchors", "json")), JsonSerializer.Serialize(new
        {
            commit = OS.GetEnvironment("ORS_MATRIZ_VISUAL_SHA"),
            ancho = native.X, alto = native.Y,
            contactos = contacts, controlDesplazado = controls, silueta = pixels
        }, new JsonSerializerOptions { WriteIndented = true }));
        GD.Print($"ANCLAJESNATIVOS OK size={native.X}x{native.Y} contactos=2 sabotaje=True siluetas=2 fuera=0");

        int PixelsNear(Image frame, Image before, Vector2 position)
        {
            Vector2 point = position * scale;
            var center = (Vector2I)point.Round();
            int radius = Mathf.CeilToInt(2.2f * scale);
            Require(new Rect2I(Vector2I.Zero, native).Encloses(new Rect2I(center - new Vector2I(radius, radius),
                new Vector2I(2 * radius + 1, 2 * radius + 1))), "Punto de contacto fuera de la captura.");
            int count = 0;
            for (int y = center.Y - radius; y <= center.Y + radius; y++)
            for (int x = center.X - radius; x <= center.X + radius; x++)
            {
                if (new Vector2(x, y).DistanceTo(point) > 2.2f * scale) continue;
                var actual = frame.GetPixel(x, y);
                if (Distance(actual, GuideInk) < .20f && Distance(actual, before.GetPixel(x, y)) > .10f) count++;
            }
            return count;
        }

        Rect2I Bounds(GridRect rect)
        {
            var start = (Vector2I)(ToScreen(rect.MinX, rect.MaxY) * scale).Floor();
            var end = (Vector2I)(ToScreen(rect.MaxX, rect.MinY) * scale).Ceil();
            return new Rect2I(start, end - start);
        }

        async Task<Image> Frame(Vector2 pointer)
        {
            MoveMouse(pointer);
            QueueRedraw();
            for (int i = 0; i < 3; i++)
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            var image = GetViewport().GetTexture().GetImage();
            Require(!image.IsEmpty() && image.GetSize() == native
                && GetViewportRect().Size.IsEqualApprox(new Vector2(1280, 720)), "Se esperaba el viewport nativo.");
            return image;
        }

        void Save(Image image, string name) =>
            Require(image.SavePng(Path.Combine(output, Path.ChangeExtension(name, "png"))) == Error.Ok,
                "No pudo guardarse " + name);

        static float Distance(Color a, Color b) =>
            Mathf.Max(Mathf.Abs(a.R - b.R), Mathf.Max(Mathf.Abs(a.G - b.G), Mathf.Abs(a.B - b.B)));

        static void Require(bool ok, string error)
        {
            if (!ok) throw new InvalidOperationException(error);
        }
    }
}
