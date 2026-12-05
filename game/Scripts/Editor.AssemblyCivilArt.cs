using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Editor
{
    private bool _showCivilAssemblyArt = true;
    private static readonly string[] CivilAssemblyIds = {
        "capsule_small", "tank_2x4", "tank_1x2", "decoupler_2x1", "engine_hawk", "engine_kolibri",
    };
    private static readonly Dictionary<string, Texture2D> CivilAssemblyArtCache = new();
    private static readonly Dictionary<string, Texture2D> CivilAssemblyIconCache = new();

    private static Texture2D? LoadCivilProfile(string id, Dictionary<string, Texture2D> cache, string suffix)
    {
        if (cache.TryGetValue(id, out var cached))
            return cached;
        if (GD.Load<Texture2D>($"res://Assets/Editor/Parts/Assembly/Civil/{id.Replace('_', '-')}{suffix}.svg") is not Texture2D texture)
            return null;
        cache.Add(id, texture);
        return texture;
    }

    private static Texture2D? CivilAssemblyPieceArt(string id)
        => Array.IndexOf(CivilAssemblyIds, id) >= 0 ? LoadCivilProfile(id, CivilAssemblyArtCache, "") : null;

    private Texture2D? CivilAssemblyTankIcon(string id)
        => _showCivilAssemblyArt && (id is "tank_2x4" or "tank_1x2")
            ? LoadCivilProfile(id, CivilAssemblyIconCache, "-icon") : null;

    private async Task RunCivilAssemblyGeometryAudit()
    {
        if (DisplayServer.GetName() == "headless")
            throw new InvalidOperationException("Hace falta una ventana real para la comparación.");
        bool english = System.Environment.GetEnvironmentVariable("ORS_EDITOR_ART_ENGLISH") == "1";
        var size = english ? new Vector2I(1920, 1080) : new Vector2I(1280, 720);
        GetWindow().ContentScaleSize = size;
        GetWindow().Size = size;
        Localization.SetLanguage(english ? Language.English : Language.Spanish);
        RefreshEditorPaletteLanguage();
        var palette = CivilAssemblyIds.ToDictionary(id => id,
            id => _editorPartLabels.Single(x => x.Value.Id == id).Key);

        LateralFixture spaced = MakeLayout(compact: false, supports: true);
        LateralFixture disconnected = MakeLayout(compact: false, supports: false);
        LateralFixture compact = MakeLayout(compact: true, supports: false);
        Require(spaced.Ship.Validate().IsValid && !disconnected.Ship.Validate().IsValid,
            "El control separado necesita puntales reales.");
        Require(compact.Ship.Validate().IsValid && compact.Ship.Parts.Count == 11
            && compact.Ship.Parts.Count(p => p.Definition.Id == "strut_1x1") == 0,
            "El banco compacto necesita contacto sin puntales ni solapes.");
        Require(FaceGap(spaced, left: true) == 1 && FaceGap(spaced, left: false) == 1
            && FaceGap(compact, left: true) == 0 && FaceGap(compact, left: false) == 0,
            "La separación lateral no coincide con las huellas del banco.");
        Require(spaced.Center.Definition.Id == compact.Center.Definition.Id
            && compact.Ship.Parts.Count(p => p.IsEngine) == 3,
            "Cambió la composición de los tres módulos propulsores.");

        _vessel = spaced.Ship;
        SetCivil(false);
        UpdateStatus();
        for (int i = 0; i < 10; i++)
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        Require(GetWindow().Size == size && GetViewportRect().Size == (Vector2)size,
            "El tamaño de la ventana no coincide con el banco.");
        MoveMouse(new Vector2(size.X - 12, size.Y - 12));
        using Image spacedOld = await CaptureEditorPieceArt("01-separado-anterior");

        _vessel = compact.Ship;
        UpdateStatus();
        string design = VesselDesignStore.ToJson(_vessel);
        int stages = _vessel.Stages.Count;
        double funds = _career.Funds, mass = _vessel.TotalMass;
        using Image closeOld = await CaptureEditorPieceArt("02-compacto-anterior");
        Require(Changed(spacedOld, closeOld, Area(compact.Right)) >= 120,
            "El contacto directo no quedó visible en la misma cámara.");

        SetCivil(true);
        using Image closeCivil = await CaptureEditorPieceArt("03-compacto-civil");
        Require(Changed(closeOld, closeCivil, Area(compact.Center)) >= 300
            && Changed(closeOld, closeCivil, Area(compact.Left)) >= 100
            && Changed(closeOld, closeCivil, Area(compact.Right)) >= 100,
            "No se ve el cambio de piel en los tres cuerpos.");
        Require(VesselDesignStore.ToJson(_vessel) == design && stages == _vessel.Stages.Count
            && funds == _career.Funds && mass == _vessel.TotalMass && VesselDesignStore.FromJson(design).Validate().IsValid,
            "Alternar el arte cambió la nave, la carrera o las etapas.");

        var iconHeights = palette.ToDictionary(x => x.Key, x => x.Value.GetGlobalRect().Size.Y);
        foreach (string id in CivilAssemblyIds)
        {
            var def = PartCatalog.Require(id);
            Texture2D? texture = CivilAssemblyPieceArt(id);
            Require(texture is not null && texture.GetWidth() == def.Width * 64 && texture.GetHeight() == def.Height * 64
                && palette[id].Icon is not null, "Huella o icono no verificados: " + id);
        }
        foreach (var (id, part) in new[] {
            ("tank_2x4", compact.Center), ("tank_1x2", compact.Left),
        })
        {
            Button button = palette[id];
            _paletteScroll.EnsureControlVisible(button);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            SetCivil(false);
            using Image oldIcon = await CaptureEditorPieceArt("icono-anterior-" + id);
            Rect2 bounds = button.GetGlobalRect();
            SetCivil(true);
            using Image civilIcon = await CaptureEditorPieceArt("icono-civil-" + id);
            Require(button.GetGlobalRect() == bounds && bounds.Size.Y == iconHeights[id]
                && Changed(oldIcon, civilIcon, bounds.Intersection(_paletteScroll.GetGlobalRect())) >= 12,
                "No se ve la miniatura civil con tamaño estable: " + id);
            using Image profile = CivilAssemblyPieceArt(id)!.GetImage();
            int lip = part.Definition.Width * 2;
            int right = profile.GetWidth() - lip;
            foreach (int y in new[] { 0, profile.GetHeight() - 1 })
                Require(profile.GetPixel(lip - 1, y).A <= .05f && profile.GetPixel(lip, y).A >= .95f
                    && profile.GetPixel(right - 1, y).A >= .95f && profile.GetPixel(right, y).A <= .05f,
                    "La brida de depósito no comparte el receso de piel: " + id);
        }

        GD.Print($"EDITORGEOMETRIA CIVIL OK size={size.X}x{size.Y} huecoAntes=1 huecoDespues=0 materiales=True planos=True");

        void SetCivil(bool show)
        {
            _showCivilAssemblyArt = show;
            foreach (var (id, button) in palette)
                ApplyEditorPieceIcon(button, id);
        }

        static LateralFixture MakeLayout(bool compact, bool supports)
        {
            var vessel = new Vessel("Banco de montaje");
            PartInstance Add(string id, int x, int y) => vessel.AddPart(PartCatalog.Require(id), x, y);
            Add("engine_hawk", -1, 0);
            PartInstance center = Add("tank_2x4", -1, 2);
            Add("decoupler_2x1", -1, 6);
            Add("tank_2x4", -1, 7);
            Add("capsule_small", -1, 11);
            int left = compact ? -2 : -3, right = compact ? 1 : 2;
            int foot = compact ? 0 : 1;
            Add("engine_kolibri", left, foot);
            PartInstance leftTank = Add("tank_1x2", left, foot + 1);
            Add("tank_1x2", left, foot + 3);
            Add("engine_kolibri", right, foot);
            PartInstance rightTank = Add("tank_1x2", right, foot + 1);
            Add("tank_1x2", right, foot + 3);
            if (supports)
            {
                foreach (int x in new[] { -2, 1 })
                {
                    Add("strut_1x1", x, 3);
                    Add("strut_1x1", x, 5);
                }
            }
            return new(vessel, center, leftTank, rightTank);
        }

        static double FaceGap(LateralFixture model, bool left)
        {
            GridRect center = GridRect.Of(model.Center);
            GridRect side = GridRect.Of(left ? model.Left : model.Right);
            if (System.Math.Min(center.MaxY, side.MaxY) <= System.Math.Max(center.MinY, side.MinY))
                throw new InvalidOperationException("El montaje perdió el contacto vertical de comparación.");
            return left ? center.MinX - side.MaxX : side.MinX - center.MaxX;
        }

        static void Require(bool ok, string detail)
        {
            if (!ok) throw new InvalidOperationException(detail);
        }
    }

    private readonly record struct LateralFixture(Vessel Ship, PartInstance Center, PartInstance Left, PartInstance Right);
}
