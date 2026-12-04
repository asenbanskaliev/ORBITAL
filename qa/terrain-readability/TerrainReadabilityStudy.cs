using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.World;

namespace Ors.Game;

// Solo se compila dentro de la copia temporal de este ensayo visual.
public partial class WorldRenderer
{
    internal bool TerrainReadabilityStudyInk { get; set; }
    internal static readonly Color TerrainReadabilityInk = new("#b9d3df");

    private void DrawTerrainReadabilityStudy(CelestialBody body, Vector2[] surface, Vector2[]? water)
    {
        if (!TerrainReadabilityStudyInk || body.CodeName != "Earth" || water is null
            || !VisibleHorizon(surface))
            return;
        Vector2 view = GetViewportRect().Size;
        float u = view.Y / 720f;
        // Rayas de papel sobre píxeles de agua ya visibles; no se dibujan sobre
        // tierra, ni sobre la Luna. No se crea ninguna geometría del terreno.
        for (int i = 4; i < surface.Length - 4; i += 6)
        {
            if (surface[i - 2].Y - water[i - 2].Y < 8 * u
                || surface[i].Y - water[i].Y < 8 * u
                || surface[i + 2].Y - water[i + 2].Y < 8 * u)
                continue;
            Vector2 p = water[i] + new Vector2(0f, 3.4f * u);
            if (p.X < 12 * u || p.X > view.X - 12 * u || p.Y < 8 * u || p.Y > view.Y - 8 * u)
                continue;
            DrawLine(p - new Vector2(2 * u, 0), p + new Vector2(6 * u, 0), TerrainReadabilityInk, 2.4f * u, true);
        }
    }
}

public partial class Main
{
    internal async Task CheckTerrainReadabilityStudy(SceneTree tree)
    {
        SetProcess(false);
        var original = _sim;
        var earth = _system.Require("Earth");
        var moon = _system.Require("Moon");
        const double height = 900;
        const double zoom = 0.75;
        const int buckets = 720;
        double left = Enumerable.Range(0, buckets).Select(i => i * Math.Tau / buckets).First(a =>
            _system.IsWaterAt(earth, a) != _system.IsWaterAt(earth, a + Math.Tau / buckets));
        bool wetLeft = _system.IsWaterAt(earth, left);
        double right = left + Math.Tau / buckets;
        for (int i = 0; i < 24; i++)
        {
            double mid = (left + right) / 2;
            if (_system.IsWaterAt(earth, mid) == wetLeft) left = mid;
            else right = mid;
        }

        var outdir = System.Environment.GetEnvironmentVariable("ORS_CI_TERRAIN_READABILITY_OUT")
            ?? throw new InvalidOperationException("Falta ruta de evidencia del ensayo de terreno.");
        Directory.CreateDirectory(outdir);
        tree.Root.ContentScaleSize = new Vector2I(1280, 720);
        tree.Root.Size = new Vector2I(1280, 720);
        await Frames();
        HorizonVisualAudit.Require(tree.Root.GetVisibleRect().Size == new Vector2(1280,720), "Tamaño del estudio distinto.");
        await Frame(earth, (left + right) / 2, "earth-coast");
        await Frame(moon, 1.0, "moon-relief");
        GD.Print("TERRAINREADABILITY OK sameZoom=0.75 sameHeight=True color=4 gray=4 unchangedFlight=True");

        async Task Frame(CelestialBody body, double angle, string name)
        {
            var position = Vec2d.FromAngle(angle, _system.SurfaceRadiusAt(body, angle) + height);
            var fixture = new FlightSimulator(_system, original.Vessel.Clone("Encuadre local"), body,
                new OrbitalState(0, position, CoRotation.VelocityAt(body, position)));
            fixture.RigidBody.Angle = angle - Math.PI / 2;
            ApplyLoadedFlight(new LoadedSave(new List<FlightSimulator> { fixture }, _system, _world,
                null, 0, GameFlow.Tutorials));
            HorizonVisualAudit.Require(ReferenceEquals(_sim, fixture) && !_renderer.MapMode && !_renderer.SystemView
                && Math.Abs(fixture.Altitude - height) < 0.001, "Encuadre inexacto.");
            _renderer.Zoom = zoom;
            var beforePosition = fixture.RigidBody.Position;
            var beforeVelocity = fixture.RigidBody.Velocity;
            var beforeTime = fixture.Time;
            var baseline = await Capture(name + "-base", false);
            var study = await Capture(name + "-study", true);
            int count = 0, wet = 0, dry = 0, facet = 0;
            Color reference = WorldRenderer.TerrainReadabilityInk;
            for (int y = 1; y < 719; y++)
            for (int x = 1; x < 1279; x++)
            {
                Color first = baseline.GetPixel(x, y), last = study.GetPixel(x, y);
                if (Near(first, new Color(0.10f, 0.30f, 0.58f))) wet++;
                if (Near(first, new Color(0.13f, 0.12f, 0.11f)) || Near(first, new Color("#303b36"))) dry++;
                if (Near(first, new Color("#747b85")) || Near(first, new Color("#252a32"))) facet++;
                if (Near(last, reference) && Luma(last) - Luma(first) >= 0.13f)
                    count++;
            }
            HorizonVisualAudit.Require(body.CodeName == "Earth" ? wet > 100 && dry > 100 && count > 25 : wet < 25 && facet > 25 && count == 0,
                $"Muestra sin contraste o figura incoherente en {name}: agua={wet}, tierra={dry}, facetas={facet}, marcas={count}.");
            HorizonVisualAudit.Require(fixture.RigidBody.Position.Equals(beforePosition)
                && fixture.RigidBody.Velocity.Equals(beforeVelocity) && fixture.Time == beforeTime
                && _renderer.Zoom == zoom && ReferenceEquals(_sim, fixture), "El estudio alteró el encuadre o el vuelo.");
            GD.Print($"TERRAINREADABILITY FRAME {name} waterPixels={wet} groundPixels={dry} facetPixels={facet} newLumaInk={count}");
        }

        async Task<Image> Capture(string name, bool enabled)
        {
            _renderer.TerrainReadabilityStudyInk = enabled;
            _renderer.QueueRedraw();
            await Frames();
            var image = tree.Root.GetTexture().GetImage();
            HorizonVisualAudit.Require(image is not null && !image.IsEmpty()
                && image.GetSize() == new Vector2I(1280,720), $"No hay framebuffer para {name}.");
            image!.Convert(Image.Format.Rgba8);
            HorizonVisualAudit.Require(image.SavePng(Path.Combine(outdir, name + ".png")) == Error.Ok, "No se guardó color.");
            byte[] pixels = image.GetData();
            for (int i = 0; i < pixels.Length; i += 4)
            {
                byte gray = (byte)((54 * pixels[i] + 183 * pixels[i + 1] + 19 * pixels[i + 2]) / 256);
                pixels[i] = pixels[i + 1] = pixels[i + 2] = gray;
            }
            var monochrome = Image.CreateFromData(1280, 720, false, Image.Format.Rgba8, pixels);
            HorizonVisualAudit.Require(monochrome.SavePng(Path.Combine(outdir, name + "-gray.png")) == Error.Ok,
                "No se guardó gris.");
            return image;
        }

        async Task Frames()
        {
            for (int i = 0; i < 6; i++)
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        }
        static bool Near(Color a, Color b) => Math.Abs(a.R-b.R)<0.016f && Math.Abs(a.G-b.G)<0.016f && Math.Abs(a.B-b.B)<0.016f;
        static float Luma(Color color) => color.R * 0.2126f + color.G * 0.7152f + color.B * 0.0722f;
    }
}
