using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Parts;
using Ors.Core.Persistence;

namespace Ors.Game;

public partial class Editor
{
    internal async Task RunStageAssemblyPilot(string output, bool english)
    {
        var native = english ? new Vector2I(1920, 1080) : new Vector2I(1280, 720);
        var colors = new[] { new Color("#65bac2"), new Color("#e6cca2") };
        var evidence = new List<object>();

        foreach (var id in new[] { "tank_1x2", "tank_2x4", "tank_2x8", "tank_4x8" })
        {
            _vessel = new Vessel("Banco visual de etapas");
            var motor = PartCatalog.Require("engine_hawk");
            var tank = PartCatalog.Require(id);
            var sep = PartCatalog.Require("decoupler_2x1");
            // Baseline: real grid at the editor's centre, not fabricated hardware dimensions.
            double start = 3 - (motor.Height + tank.Height + sep.Height) * .5;
            var lower = _vessel.AddPart(motor, -motor.Width * .5, start);
            var middle = _vessel.AddPart(tank, -tank.Width * .5, start + motor.Height);
            var upper = _vessel.AddPart(sep, -sep.Width * .5, start + motor.Height + tank.Height);
            var pairs = new[] { (lower, middle), (middle, upper) };
            var points = pairs.Select(pair =>
            {
                var a = GridRect.Of(pair.Item1);
                var b = GridRect.Of(pair.Item2);
                var edge = DesignPlacement.Contact(a, b)
                    ?? throw new InvalidOperationException("No hay junta: " + id);
                double left = Math.Max(a.MinX, b.MinX), right = Math.Min(a.MaxX, b.MaxX);
                if (right <= left || a.MaxY != b.MinY
                    || DesignPlacement.Assess(new[] { a }, Shift(b, .125), null) != DesignPlacementReason.Unjoined
                    || DesignPlacement.Assess(new[] { a }, Shift(b, -.125), null) != DesignPlacementReason.OverlapExisting)
                    throw new InvalidOperationException("Falso contacto: " + id);
                return (Left: ToScreen(left, edge.Y), Right: ToScreen(right, edge.Y));
            }).ToArray();

            var saved = VesselDesignStore.ToJson(_vessel);
            var reopened = VesselDesignStore.FromJson(saved);
            if (!reopened.Parts.Select(p => (p.Definition.Id, p.GridX, p.GridY, p.Rotation))
                .SequenceEqual(_vessel.Parts.Select(p => (p.Definition.Id, p.GridX, p.GridY, p.Rotation))))
                throw new InvalidOperationException("El plano perdió geometría: " + id);

            UpdateStatus(allowTutorialRecord: false);
            MoveMouse(new Vector2(32, 24));
            using var baseline = await Raster();
            var preview = new Node2D { ZIndex = 5 };
            AddChild(preview);
            try
            {
                preview.Draw += () =>
                {
                    for (int i = 0; i < points.Length; i++)
                    {
                        var (left, right) = points[i];
                        // Outside-facing markers leave the joint itself and part silhouette unobstructed.
                        DrawBracket(left, -1, colors[i]);
                        DrawBracket(right, 1, colors[i]);
                    }

                    void DrawBracket(Vector2 anchor, int direction, Color tint)
                    {
                        var a = anchor + new Vector2(direction * 3, 0);
                        var b = anchor + new Vector2(direction * 9, 0);
                        preview.DrawLine(a, b, tint, 2, true);
                        preview.DrawLine(b - new Vector2(0, 3), b + new Vector2(0, 3), tint, 2, true);
                    }
                };
                preview.QueueRedraw();
                using var annotated = await Raster();
                Save(baseline, id + "-sin-guias.png");
                Save(annotated, id + "-guias.png");
                // Protect the piece art: both guide pairs must add pixels outside, never down the axis.
                float scale = (float)native.X / 1280;
                foreach (var (left, right) in points)
                {
                    if (!ChangedNear(left - new Vector2(8, 0)) || !ChangedNear(right + new Vector2(8, 0))
                        || ChangedNear((left + right) * .5f))
                        throw new InvalidOperationException("La guía falta o tapa el eje: " + id);
                }

                bool ChangedNear(Vector2 logical)
                {
                    var raster = new Vector2I(Mathf.RoundToInt(logical.X * scale), Mathf.RoundToInt(logical.Y * scale));
                    if (!new Rect2I(Vector2I.Zero, native).Grow(-3).HasPoint(raster))
                        throw new InvalidOperationException("La junta sale de la vista: " + id);
                    for (int y = -2; y <= 2; y++)
                        for (int x = -2; x <= 2; x++)
                            if (baseline.GetPixel(raster.X + x, raster.Y + y) != annotated.GetPixel(raster.X + x, raster.Y + y))
                                return true;
                    return false;
                }
            }
            finally
            {
                RemoveChild(preview);
                preview.QueueFree();
            }
            if (saved != VesselDesignStore.ToJson(_vessel))
                throw new InvalidOperationException("La vista modificó el plano: " + id);
            evidence.Add(new { id, ancho = tank.Width, alto = tank.Height, juntas = points.Length, guardado = true });
        }
        File.WriteAllText(Path.Combine(output, "etapas.json"), JsonSerializer.Serialize(new
        {
            commit = OS.GetEnvironment("ORS_MATRIZ_VISUAL_SHA"), ancho = native.X, alto = native.Y, variantes = evidence
        }));
        GD.Print($"ETAPASVISUAL OK variantes={evidence.Count} size={native.X}x{native.Y}");

        static GridRect Shift(GridRect r, double dy) => new(r.MinX, r.MinY + dy, r.MaxX, r.MaxY + dy);
        async Task<Image> Raster()
        {
            for (int i = 0; i < 3; i++)
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            var frame = GetViewport().GetTexture().GetImage();
            if (frame.IsEmpty() || frame.GetSize() != native)
                throw new InvalidOperationException("Resolución nativa inesperada.");
            return frame;
        }
        void Save(Image frame, string name)
        {
            if (frame.SavePng(Path.Combine(output, name)) != Error.Ok)
                throw new InvalidOperationException("No se guardó " + name);
        }
    }
}
