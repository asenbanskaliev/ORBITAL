using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Parts;
using Ors.Core.Persistence;

namespace Ors.Game;

public partial class Editor
{
    private static readonly string[] VisualMatrixExpectedIds =
    {
        "capsule_small", "probe_core", "tank_1x2", "tank_2x4",
        "tank_2x8", "tank_4x8", "engine_kolibri", "engine_hawk",
        "engine_valiant", "engine_frontier", "engine_titan", "rcs_thruster",
        "booster_solid_1x2", "strut_1x1", "strut_1x4", "gravity_ring_4x2",
        "fuel_pipe_1x1", "wheel_1x1", "escape_tower_1x2", "decoupler_2x1",
        "fairing_2x2", "nose_cone_2x2", "fin_small", "parachute_2x1",
        "balloon_2x2", "heat_shield_2x1", "landing_leg", "battery_1x1",
        "base_core_2x2", "docking_port_1x1", CentralRecoveryModule.Id, FixedSolarPanel.Id,
    };

    internal async Task RunNativePartsMatrix(string output, bool english)
    {
        static void Check(bool test, string message)
        {
            if (!test) throw new InvalidOperationException(message);
        }

        string Text(string es, string en) => english ? en : es;
        var native = english ? new Vector2I(1920, 1080) : new Vector2I(1280, 720);
        var logical = new Vector2I(1280, 720);
        float scale = (float)native.X / logical.X;
        var definitions = PartCatalog.All.OrderBy(p => p.Id, StringComparer.Ordinal).ToArray();
        Check(definitions.Select(p => p.Id)
            .SequenceEqual(VisualMatrixExpectedIds.OrderBy(id => id, StringComparer.Ordinal)),
            "No coincide el conjunto exacto de IDs históricos más el panel fijo.");
        Check(_editorPartLabels.Values.Select(p => p.Id).OrderBy(x => x, StringComparer.Ordinal)
            .SequenceEqual(definitions.Select(p => p.Id)), "El editor no expone todas las piezas del catálogo.");
        var evidence = new List<object>();
        double funds = _career.Funds;
        MoveMouse(new Vector2(32, 24));
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

        foreach (PartDefinition definition in definitions)
        {
            string id = definition.Id;
            string folder = Path.Combine(output, id);
            Directory.CreateDirectory(folder);
            var button = _editorPartLabels.Single(x => x.Value.Id == id).Key;
            _paletteScroll.EnsureControlVisible(button);
            _vessel = new Vessel(Text("Auditoría de pieza", "Part audit"));
            var isolated = _vessel.AddPart(definition, -definition.Width * .5, 5);
            Rect2 isolatedBox = Area(isolated).Grow(2);
            UpdateStatus(allowTutorialRecord: false);
            using var alone = await Frame();
            var paletteRect = _paletteScroll.GetGlobalRect();
            var buttonRect = button.GetGlobalRect();
            Check(paletteRect.HasPoint(buttonRect.GetCenter()), "Entrada invisible: " + id);
            string paletteDigest = SaveCrop(alone, buttonRect.Intersection(paletteRect), folder, "catalogo.png");
            string isolatedDigest = SaveCrop(alone, isolatedBox, folder, "aislada.png");

            _vessel = new Vessel(Text("Montaje de auditoría", "Assembly audit"));
            var tank = PartCatalog.Require("tank_2x4");
            var cabin = PartCatalog.Require("capsule_small");
            PartInstance mounted;
            PartInstance peer;
            bool above = true;
            if (id == cabin.Id)
            {
                peer = _vessel.AddPart(tank, -1, 4);
                mounted = _vessel.AddPart(definition, -1, 4 + tank.Height);
            }
            else if (definition.Category is PartCategory.Engine || id == "heat_shield_2x1")
            {
                peer = _vessel.AddPart(tank, -1, 6);
                _vessel.AddPart(cabin, -1, 6 + tank.Height);
                mounted = _vessel.AddPart(definition, -definition.Width * .5, 6 - definition.Height);
                above = false;
            }
            else
            {
                peer = _vessel.AddPart(cabin, -1, 3);
                mounted = _vessel.AddPart(definition, -definition.Width * .5, 3 + cabin.Height);
            }
            var mountedRect = GridRect.Of(mounted);
            var peerRect = GridRect.Of(peer);
            var joined = DesignPlacement.Assess(new[] { peerRect }, mountedRect, null);
            // Contramodelos explícitos: las huellas nunca deben confundir hueco o solape con contacto.
            var gap = NewRect(above ? .125 : -.125);
            var overlap = NewRect(above ? -.125 : .125);
            Check(joined == DesignPlacementReason.Fits
                && DesignPlacement.Assess(new[] { peerRect }, gap, null) == DesignPlacementReason.Unjoined
                && DesignPlacement.Assess(new[] { peerRect }, overlap, null) == DesignPlacementReason.OverlapExisting,
                "No distingue contacto, hueco y solape: " + id);
            if (id == CentralRecoveryModule.Id)
                Check(CentralRecoveryModule.Fits(mounted, peer), "El módulo no está enrasado con su cápsula.");
            GridRect NewRect(double dy) =>
                new(mountedRect.MinX, mountedRect.MinY + dy, mountedRect.MaxX, mountedRect.MaxY + dy);

            UpdateStatus(allowTutorialRecord: false);
            string plan = VesselDesignStore.ToJson(_vessel);
            using var assembled = await Frame();
            using var repeat = await Frame();
            var mountBox = _vessel.Parts.Select(p => Area(p).Grow(2)).Aggregate((a, b) => a.Merge(b)).Grow(5);
            string mountDigest = SaveCrop(assembled, mountBox, folder, "montada.png");
            using var repeated = Crop(repeat, mountBox);
            Check(mountDigest == Digest(repeated) && plan == VesselDesignStore.ToJson(_vessel)
                && _career.Funds == funds, "Captura inestable o cambió el montaje: " + id);
            if (id == FixedSolarPanel.Id)
            {
                Check(button.Icon is not null && mountedRect.MinX == peerRect.MinX
                    && mountedRect.MaxX == peerRect.MaxX && mountedRect.MinY == peerRect.MaxY,
                    "El panel solar no se muestra en el catálogo o no está a ras con la cápsula.");
                _editorPieceArtPreview = false;
                try
                {
                    using var legacyPanel = await Frame();
                    using var outlineOnly = Crop(legacyPanel, Area(mounted));
                    using var painted = Crop(assembled, Area(mounted));
                    Check(Digest(outlineOnly) != Digest(painted), "El panel montado no muestra su arte.");
                    int xmin = painted.GetWidth() / 8, xmax = painted.GetWidth() * 7 / 8;
                    int ymin = painted.GetHeight() / 4, ymax = painted.GetHeight() * 3 / 4;
                    int photovoltaicPixels = 0;
                    for (int y = ymin; y < ymax; y++)
                    for (int x = xmin; x < xmax; x++)
                    {
                        Color pixel = painted.GetPixel(x, y);
                        if (pixel.B > .20f && pixel.B - pixel.R > .075f) photovoltaicPixels++;
                    }
                    Check(photovoltaicPixels > (xmax - xmin) * (ymax - ymin) / 2,
                        "Las celdas del panel no aparecen en el raster nativo.");
                }
                finally
                {
                    _editorPieceArtPreview = true;
                }
            }
            Check(assembled.SavePng(Path.Combine(folder, "editor.png")) == Error.Ok, "No se guardó editor.png.");

            evidence.Add(new
            {
                id,
                familia = definition.Category.ToString(),
                catalogo = new { visible = true, tieneIcono = button.Icon is not null, archivo = id + "/catalogo.png", sha256Raster = paletteDigest },
                aislada = new { archivo = id + "/aislada.png", sha256Raster = isolatedDigest, montajeFuncional = "no aplicable" },
                montada = new { archivo = id + "/montada.png", ventana = id + "/editor.png", sha256Raster = mountDigest,
                    repetible = true, referencia = peer.Definition.Id, fixtureLanzable = _vessel.Validate().IsValid,
                    contacto = joined.ToString(), separacionDeControl = Math.Abs(gap.MinY - mountedRect.MinY),
                    controlHueco = "Unjoined", controlSolape = "OverlapExisting" },
                alcance = "Comparación de arte y huellas. No prueba compra, vuelo, giro, sombras ni realismo por sí sola."
            });
        }

        // La misma nave de referencia en los dos tamaños. No simula vuelo.
        _vessel = new Vessel(Text("Conjunto civil de referencia", "Civil reference assembly"));
        var engine = _vessel.AddPart(PartCatalog.Require("engine_hawk"), -1, 0);
        var pilotTank = _vessel.AddPart(PartCatalog.Require("tank_2x4"), -1, 2);
        var separator = _vessel.AddPart(PartCatalog.Require("decoupler_2x1"), -1, 6);
        var capsule = _vessel.AddPart(PartCatalog.Require("capsule_small"), -1, 7);
        UpdateStatus(allowTutorialRecord: false);
        using var group = await Frame();
        Check(group.SavePng(Path.Combine(output, "conjunto.png")) == Error.Ok, "No se guardó el conjunto.");
        var seamEvidence = new[]
        {
            SaveJoint(engine, pilotTank, "conjunto-union-motor-tanque.png"),
            SaveJoint(pilotTank, separator, "conjunto-union-tanque-separador.png"),
            SaveJoint(separator, capsule, "conjunto-union-separador-capsula.png")
        };
        File.WriteAllText(Path.Combine(output, "matriz.json"), JsonSerializer.Serialize(new
        {
            commit = OS.GetEnvironment("ORS_MATRIZ_VISUAL_SHA"), ancho = native.X, alto = native.Y,
            idioma = Text("es", "en"), ids = evidence.Count, conjunto = "conjunto.png",
            escalaRaster = scale, juntasPiloto = seamEvidence, piezas = evidence
        }, new JsonSerializerOptions { WriteIndented = true }));
        GD.Print($"MATRIZARTES OK ids={evidence.Count} size={native.X}x{native.Y}");

        object SaveJoint(PartInstance a, PartInstance b, string name)
        {
            var contact = DesignPlacement.Contact(GridRect.Of(a), GridRect.Of(b))
                ?? throw new InvalidOperationException("Falta la junta en el conjunto piloto.");
            var center = ToScreen(contact.X, contact.Y);
            return new
            {
                piezas = new[] { a.Definition.Id, b.Definition.Id },
                archivo = name,
                huellas = "contacto registrado",
                sha256Raster = SaveCrop(group, new Rect2(center - new Vector2(48, 23), new Vector2(96, 46)), output, name),
                revisionesHumanasPendientes = new[] { "continuidad de microgeometría", "sombras de contacto", "microtextura y material" }
            };
        }

        async Task<Image> Frame()
        {
            QueueRedraw();
            for (int i = 0; i < 3; i++)
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            var image = GetViewport().GetTexture().GetImage();
            Check(!image.IsEmpty() && image.GetSize() == native
                && GetViewportRect().Size.IsEqualApprox((Vector2)logical), "La captura no corresponde al tamaño esperado.");
            return image;
        }

        Image Crop(Image frame, Rect2 area)
        {
            Vector2 start = (area.Position * scale).Floor(), end = (area.End * scale).Ceil();
            var bounds = new Rect2I((Vector2I)start, (Vector2I)(end - start));
            Check(bounds.Size.X > 0 && bounds.Size.Y > 0
                && new Rect2I(Vector2I.Zero, native).Encloses(bounds), "El recorte salió de la ventana.");
            return frame.GetRegion(bounds);
        }

        string SaveCrop(Image frame, Rect2 area, string folder, string name)
        {
            using var crop = Crop(frame, area);
            Check(!crop.IsEmpty() && crop.SavePng(Path.Combine(folder, name)) == Error.Ok, "No se guardó " + name);
            return Digest(crop);
        }

        static string Digest(Image image) => Convert.ToHexString(SHA256.HashData(image.GetData()));
    }
}
