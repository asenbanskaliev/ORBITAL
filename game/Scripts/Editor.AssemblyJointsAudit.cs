using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Editor
{
    private async Task RunAssemblyJointsAudit(string output)
    {
        bool detail = System.Environment.GetEnvironmentVariable("ORS_EDITOR_ART_ENGLISH") == "1";
        Vector2I logical = new(1280, 720), native = detail ? new(1920, 1080) : logical;
        GetWindow().ContentScaleSize = logical;
        GetWindow().Size = native;
        Localization.SetLanguage(detail ? Language.English : Language.Spanish);
        string id = System.Environment.GetEnvironmentVariable("ORS_EDITOR_TANK_VARIANT") ?? "tank_2x4";
        var definition = PartCatalog.Require(id);
        Need(TryMountedTankStyle(id, out var tankStyle), "El catálogo solicitado no tiene perfil de montaje activo.");
        var assembly = new Vessel(DeckText("Muestra · tres uniones", "Sample · three joints"));
        var capsule = assembly.AddPart(PartCatalog.Require("capsule_small"), 0, 3 + definition.Height);
        var tank = assembly.AddPart(definition, (2 - definition.Width) * .5, 3);
        var separator = assembly.AddPart(PartCatalog.Require("decoupler_2x1"), 0, 2);
        var hawk = assembly.AddPart(PartCatalog.Require("engine_hawk"), 0, 0);
        _vessel = assembly;
        UpdateStatus();
        for (int i = 0; i < 10; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        _geometryPreview.Refresh(_vessel);
        Need(GetWindow().Size == native && GetViewportRect().Size == (Vector2)logical
            && assembly.Parts.All(p => !_geometryPreview.IsDisconnected(p.Id))
            && TankAssemblyContacts(tank) == 3 && MountedHawkArt() is not null
            && TryCabinTankSeat(capsule, out _),
            "No se preparó la nave, las piezas o la resolución.");
        var chain = new[] { capsule, tank, separator, hawk };
        var shipRects = chain.Select(GridRect.Of).ToArray();
        var widths = chain.Select(part => AdaptationRules.AdaptedWidth(_vessel, part)).ToArray();
        bool widthsDiffer = definition.Width != capsule.Definition.Width;
        var tankRect = GridRect.Of(tank);
        Need(widthsDiffer == (tankRect.MaxX - tankRect.MinX != capsule.Definition.Width),
            "La diferencia real de ancho se perdió en la muestra.");
        for (int i = 0; i < shipRects.Length - 1; i++)
            Need(shipRects[i].MinY == shipRects[i + 1].MaxY
                && Math.Min(shipRects[i].MaxX, shipRects[i + 1].MaxX)
                    - Math.Max(shipRects[i].MinX, shipRects[i + 1].MinX) >= 1,
                "No coinciden axialmente las tres huellas de ensamblaje.");
        var (upperShadow, lowerShadow) = TankEndOverlap(tank);
        uint expectedShadow = definition.Width > 2 ? OverlapBits(.25, .75) : uint.MaxValue;
        Need(upperShadow == expectedShadow && lowerShadow == expectedShadow,
            "El intervalo de sombra no coincide con el ancho realmente unido.");
        float side = TankContactFade(upperShadow, .10f), mid = TankContactFade(upperShadow, .5f);
        Need(mid == 1 && side == (definition.Width > 2 ? 0f : 1f),
            "La sombra de contacto se propagó a los lados libres.");
        Vector3 shop = AssemblyLightForGrid(0);
        foreach (int turned in new[] { 1, 2, 3 })
        {
            Vector3 local = AssemblyLightForGrid(turned);
            Vector2 restored = new Vector2(local.X, local.Y).Rotated(turned * -Mathf.Pi * .5f);
            Need(restored.IsEqualApprox(new Vector2(shop.X, shop.Y)), "La luz giró con el sprite al montar o reflejar.");
        }
        // RGBA del dibujo real importado en Compatibility: el borde
        // transparente mantiene alfa cero, pero no introduce RGB negro en
        // filtrado. El lateral libre se prueba en el tanque más ancho.
        using var rendered = MakeMountedTankVolume(new(0, upperShadow, lowerShadow, true), tankStyle);
        using var pixels = rendered.GetImage();
        int centerRow = pixels.GetHeight() / 2;
        bool alphaEdge = false;
        for (int x = 0; x < pixels.GetWidth() / 7; x++)
        {
            Color p = pixels.GetPixel(x, centerRow);
            if (p.A == 0 && p.R + p.G + p.B > .20f) { alphaEdge = true; break; }
        }
        Need(alphaEdge, "El borde alfa puede filtrar color negro al acercar.");
        if (definition.Width > 2)
        {
            using var noContact = MakeMountedTankVolume(new(0, 0, 0, true), tankStyle);
            using var control = noContact.GetImage();
            int y = pixels.GetHeight() / 21;
            int xSide = pixels.GetWidth() / 7, xMid = pixels.GetWidth() / 2;
            Need(pixels.GetPixel(xSide, y) == control.GetPixel(xSide, y)
                && pixels.GetPixel(xMid, y).G < control.GetPixel(xMid, y).G - .02f,
                "La sombra apaga un lado sin contacto o no se ve donde se apoyan.");
        }
        GD.Print($"JUNTASLUZ OK id={id} taller=True sombraLocal=True alfa=True");
        // La nave grande usa la ruta de índice. Mantener el banco de píxeles
        // anterior y comprobar que las máscaras que alimentan el raster son idénticas.
        _vessel = new Vessel("Banco de contactos densos");
        var probes = new System.Collections.Generic.List<PartInstance>();
        var column = PartCatalog.Require("tank_4x8");
        for (int i = 0; i < 10; i++)
            _vessel.AddPart(column, 0, i * 8);
        for (int y = 0; y < 72; y += 4)
        {
            probes.Add(_vessel.AddPart(definition, 4, y, 1));
            probes.Add(_vessel.AddPart(definition, -definition.Height, y, 3));
        }
        // Cuatro orientaciones, bordes exactos y vecinos más estrechos/anchos.
        probes.Add(_vessel.AddPart(definition, 0, 80));
        probes.Add(_vessel.AddPart(definition, 0, -definition.Height, 2));
        _geometryPreview.Refresh(_vessel);
        ResetTankFaceIndex();
        int scan = 0, lookup = 0;
        foreach (var probe in probes)
        {
            var expected = TankEndOverlap(probe, false, out int visitedScan);
            var actual = TankEndOverlap(probe, true, out int visitedIndex);
            Need(actual == expected && actual != default, "El índice alteró una máscara de contacto o el banco perdió contacto.");
            scan += visitedScan;
            lookup += visitedIndex;
        }
        Need(lookup * 2 < scan, "El índice no redujo al menos a la mitad los candidatos a revisar.");
        GD.Print($"JUNTASINDICE OK id={id} revisados={scan}/{lookup} iguales=True");
        ResetTankFaceIndex();
        _vessel = assembly;
        _geometryPreview.Refresh(_vessel);
        var oldDesign = VesselDesignStore.ToJson(_vessel);
        var oldMass = _vessel.TotalMass;
        var oldFunds = _career.Funds;
        var icon = _editorPartLabels.Single(p => p.Value.Id == tank.Definition.Id).Key;
        _paletteScroll.EnsureControlVisible(icon);
        MoveMouse(new Vector2(logical.X - 12, logical.Y - 12));

        // Fondo control para medir huecos reales, no comparar el valor de una
        // pieza oscura con el negro. Sólo se usa en el banco; queda restaurado.
        _vessel = new Vessel("Control sin apoyo");
        var alone = _vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 7);
        _geometryPreview.Refresh(_vessel);
        Need(!TryCabinTankSeat(alone, out _), "El remate apareció en una cara sin apoyo.");
        _vessel = new Vessel("Fondo de medida");
        using var back = await CaptureEditorPieceArt("fondo-control");
        _vessel = assembly;
        SetClassic(true);
        _editorCabinSeatOffForAudit = true;
        using var before = await CaptureEditorPieceArt("conjunto-actual");
        SetClassic(false);
        using var joined = await CaptureEditorPieceArt("conjunto-previo-sin-remate");
        _editorCabinSeatOffForAudit = false;
        using var after = await CaptureEditorPieceArt("conjunto-candidato");
        _forceTankFaceIndexForAudit = true;
        QueueRedraw();
        for (int i = 0; i < 3; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        using var withIndex = GetViewport().GetTexture().GetImage();
        _forceTankFaceIndexForAudit = false;
        Need(withIndex.GetData().AsSpan().SequenceEqual(after.GetData()), "El índice alteró los píxeles montados.");
        GD.Print($"JUNTASINDICEPIXEL OK id={id} igualdad=True");
        float scale = (float)native.X / logical.X;
        Need(before.GetSize() == native && after.GetSize() == native, "El raster no coincide con la ventana.");
        Rect2 At(Rect2 r) => new(r.Position * scale, r.Size * scale);
        foreach (var piece in chain.Skip(1))
            Need(Changed(before, after, At(Area(piece))) > 210, "Falta arte conjunto de " + piece.Definition.Id);
        Rect2 capsuleFoot = At(Area(capsule).Grow(2));
        Rect2 seatBand = new(capsuleFoot.Position + new Vector2(0, capsuleFoot.Size.Y * .919f),
            new Vector2(capsuleFoot.Size.X, capsuleFoot.Size.Y * .081f + .5f));
        byte[] left = joined.GetData(), right = after.GetData();
        int channels = left.Length / (native.X * native.Y);
        for (int y = 0; y < native.Y; y++)
        for (int x = 0; x < native.X; x++)
        {
            if (seatBand.HasPoint(new Vector2(x, y))) continue;
            int pixel = channels * (y * native.X + x);
            for (int c = 0; c < channels; c++)
                Need(left[pixel + c] == right[pixel + c], "El remate alteró el resto de la cápsula, la nave o el editor.");
        }
        Need(Changed(joined, after, seatBand) > 24
            && Changed(before, after, At(icon.GetGlobalRect())) == 0
            && oldDesign == VesselDesignStore.ToJson(_vessel) && oldMass == _vessel.TotalMass && oldFunds == _career.Funds
            && chain.Select(GridRect.Of).SequenceEqual(shipRects)
            && chain.Select(part => AdaptationRules.AdaptedWidth(_vessel, part)).SequenceEqual(widths), "Cambió cápsula, miniatura, huella o plano.");
        string[] names = { "capsula-tanque", "tanque-separador", "separador-hawk" };
        for (int j = 0; j < names.Length; j++)
        {
            Vector2 point = ToScreen(1, shipRects[j].MinY) * scale;
            double prior = Gap(before, point), withoutSeat = Gap(joined, point), current = Gap(after, point);
            Need(current < prior && (j == 0 ? current <= 2.1 && current + 1 <= withoutSeat : current <= 3.5 && current == withoutSeat),
                $"El hueco visual no se cerró en {names[j]}: {prior:F2}/{current:F2} px lógicos.");
            SaveJoint(before, point, names[j] + "-actual");
            SaveJoint(after, point, names[j] + "-candidato");
            if (j == 0) SaveJoint(joined, point, "capsula-tanque-previo-sin-remate");
            GD.Print(FormattableString.Invariant($"JUNTA {names[j]} actual={prior:F2} previo={withoutSeat:F2} candidato={current:F2}"));
        }
        int builds = _tankVolumeTextureBuilds;
        double a1 = await Measure(true), b1 = await Measure(false), b2 = await Measure(false), a2 = await Measure(true);
        double p95A = Math.Max(a1, a2), p95B = Math.Max(b1, b2);
        Need(_tankVolumeTextureBuilds == builds && p95B < p95A * 1.65 + 3,
            "El montaje regeneró texturas en reposo o salió del presupuesto de render.");
        GD.Print(FormattableString.Invariant($"JUNTASRENDIMIENTO OK id={id} p95={p95A:F2}/{p95B:F2} texturas={builds}"));

        async Task<double> Measure(bool classic)
        {
            SetClassic(classic);
            _editorCabinSeatOffForAudit = classic;
            for (int i = 0; i < 6; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            double[] frames = new double[36];
            for (int i = 0; i < frames.Length; i++)
            {
                long t = System.Diagnostics.Stopwatch.GetTimestamp();
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                frames[i] = System.Diagnostics.Stopwatch.GetElapsedTime(t).TotalMilliseconds;
            }
            Array.Sort(frames);
            return frames[34];
        }

        GD.Print($"JUNTASCONJUNTO OK id={id} size={native.X}x{native.Y} uniones=3 ventanillas=True icono=True huella=True plano=True fuera=False anchosDistintos={widthsDiffer}");

        double Gap(Image shot, Vector2 center)
        {
            int range = (int)Math.Ceiling(16 * scale), found = 0;
            int Cy = (int)Math.Round(center.Y), Cx = (int)Math.Round(center.X);
            int total = 0;
            // El eje de la pila coincide con una línea vertical de la rejilla.
            // Seis rayos fijos y simétricos a sus lados, todos dentro de la
            // junta más estrecha, miden material sin ese cruce oscuro.
            int span = (int)Math.Ceiling(7 * scale);
            Need(Cx - span >= 0 && Cx + span < shot.GetWidth()
                && Cy - range >= 0 && Cy + range < shot.GetHeight(),
                "La junta no deja visibles ambos frentes dentro del encuadre.");
            foreach (int logicalOffset in new[] { -7, -6, -5, 5, 6, 7 })
            {
                int x = Cx + (int)Math.Round(logicalOffset * scale);
                int upper = Cy - range - 1, lower = Cy + range + 1;
                for (int y = Cy - 1; y >= Cy - range; y--)
                    if (Painted(x, y)) { upper = y; break; }
                for (int y = Cy; y <= Cy + range; y++)
                    if (Painted(x, y)) { lower = y; break; }
                Need(upper >= Cy - range && lower <= Cy + range, "Falta uno de los dos frentes visibles.");
                total += Math.Max(0, lower - upper - 1);
                found++;
            }
            return total / (found * (double)scale);

            bool Painted(int x, int y)
            {
                Color a = shot.GetPixel(x, y), b = back.GetPixel(x, y);
                // La rejilla oscurecida por el borde no cuenta como material
                // visible. La diferencia firmada conserva el mismo umbral
                // de luz y evita falsos ceros al cambiar el raster.
                return a.R + a.G + a.B - (b.R + b.G + b.B) > .154f;
            }
        }

        void SetClassic(bool classic)
        {
            _tankVolumeClassicForAudit = classic;
            _separatorClassicForAudit = classic;
            _hawkMountedClassicForAudit = classic;
        }

        void SaveJoint(Image frame, Vector2 p, string name)
        {
            int dx = (int)(42 * scale), dy = (int)(16 * scale);
            var rect = new Rect2I((int)p.X - dx, (int)p.Y - dy, dx * 2, dy * 2);
            using var crop = frame.GetRegion(rect);
            Need(!crop.IsEmpty() && crop.SavePng(Path.Combine(output, name + ".png")) == Error.Ok, "Faltó detalle de la junta.");
        }

        static void Need(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    }
}
