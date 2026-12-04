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

// Este archivo entra solo en la copia temporal de exportación del ensayo.
public partial class WorldRenderer
{
    internal bool StudyCoastInkEnabled { get; set; }
    internal static readonly Color StudyCoastInk = new("#9ec4d4");

    // Recibe exactamente los vértices de agua/terreno de DrawTerrain. Se pinta
    // sobre el agua, antes de la capa de suelo que ya recorta la costa.
    private void DrawWetEdgeStudy(CelestialBody body, SurfaceProfile profile, Vector2[] surface, Vector2[] water)
    {
        if (!StudyCoastInkEnabled || body.CodeName != "Earth" || profile.WaterRadius is not double level
            || !VisibleHorizon(surface))
            return;
        float unit = GetViewportRect().Size.Y / 720f;
        int count = surface.Length;
        var segments = new HashSet<int>();
        for (int i = 1; i < count; i++)
        {
            bool leftWet = profile.GroundRadius[i - 1] < level;
            bool rightWet = profile.GroundRadius[i] < level;
            if (leftWet == rightWet) continue;
            int wet = leftWet ? i - 1 : i;
            int direction = leftWet ? -1 : 1;
            for (int step = 0; step < 12; step++)
            {
                int a = wet + step * direction;
                int b = a + direction;
                if (a < 0 || a >= count || b < 0 || b >= count
                    || profile.GroundRadius[a] >= level || profile.GroundRadius[b] >= level) break;
                if (surface[a].Y - water[a].Y >= 5 * unit && surface[b].Y - water[b].Y >= 5 * unit)
                    segments.Add(Math.Min(a, b));
            }
        }
        foreach (int i in segments.Order())
        {
            Vector2 inward = new(0, 2.6f * unit);
            DrawLine(water[i] + inward, water[i + 1] + inward, StudyCoastInk, 1.8f * unit, true);
        }
    }

    // Elección declarada antes de capturar. No inventa orillas: usa SampleSurface
    // y la misma proyección de DrawTerrain, sin modificar relieve ni cámara.
    internal static bool StudyCanFrame(SolarSystem system, CelestialBody earth, double angle, double height,
        double zoom, bool openSea)
    {
        const int w = 1280, h = 720, samples = 220;
        var center = new Vector2(w / 2f, h / 2f);
        var ship = Vec2d.FromAngle(angle, system.SurfaceRadiusAt(earth, angle) + height);
        double scale = Math.Clamp(h * 0.45 / (height + 14) * zoom, 0.00002, 400);
        double span = Math.Min(Math.PI, w / (2 * scale) / earth.Radius * 1.25 + 0.002);
        var profile = SampleSurface(system, earth, angle, span, samples);
        if (profile.WaterRadius is not double water) return false;
        int wet = 0, land = 0, nearSeam = 0;
        bool anyDryAtAll = false;
        for (int i = 0; i < samples; i++)
        {
            bool dry = profile.GroundRadius[i] >= water;
            anyDryAtAll |= dry;
            Vector2 here = ToScreen(Vec2d.FromAngle(profile.Angles[i], water), ship, center, scale, angle);
            Vector2 ground = ToScreen(Vec2d.FromAngle(profile.Angles[i], profile.GroundRadius[i]), ship, center, scale, angle);
            if (here.X < 180 || here.X > 1100 || here.Y < 380 || here.Y > 555) continue;
            if (dry) land++;
            if (ground.Y - here.Y < 12) continue;
            wet++;
            for (int j = Math.Max(0,i-12); j <= Math.Min(samples-1,i+12); j++)
            {
                if (profile.GroundRadius[j] >= water) { nearSeam++; break; }
            }
        }
        return openSea ? !anyDryAtAll && wet > 30 : land > 10 && wet > 14 && nearSeam > 4;
    }
}

public partial class Main
{
    internal async Task CheckWetEdgeStudy(SceneTree tree)
    {
        SetProcess(false);
        var original = _sim;
        var earth = _system.Require("Earth");
        var moon = _system.Require("Moon");
        const double height = 260;
        const double zoom = 0.55;
        const int bins = 720;
        var coastCandidates = Enumerable.Range(0, bins).Select(i => i * Math.Tau / bins)
            .Where(a => _system.IsWaterAt(earth, a) != _system.IsWaterAt(earth, a + Math.Tau / bins))
            .Select(a =>
            {
                double left = a, right = a + Math.Tau / bins;
                bool wetLeft = _system.IsWaterAt(earth, left);
                for (int i = 0; i < 22; i++)
                {
                    double mid = (left + right) / 2;
                    if (_system.IsWaterAt(earth, mid) == wetLeft) left = mid;
                    else right = mid;
                }
                return (left + right) / 2;
            });
        double? coast = coastCandidates.Select(a => (double?)a).FirstOrDefault(a =>
            WorldRenderer.StudyCanFrame(_system, earth, a!.Value, height, zoom, false));
        double? openSea = Enumerable.Range(0,bins).Select(i => (double?)(i*Math.Tau/bins)).FirstOrDefault(a =>
            WorldRenderer.StudyCanFrame(_system, earth, a!.Value, height, zoom, true));
        GD.Print($"WETEDGESTUDY FRAMECHECK coast={coast.HasValue} deep={openSea.HasValue} declaredZoom={zoom}");
        HorizonVisualAudit.Require(coast.HasValue && openSea.HasValue, "El encuadre común no ofrece costa y agua abierta en la banda declarada.");
        var outdir = System.Environment.GetEnvironmentVariable("ORS_CI_WET_EDGE_OUT")
            ?? throw new InvalidOperationException("Falta ruta de evidencia del ensayo de costa.");
        Directory.CreateDirectory(outdir);
        tree.Root.ContentScaleSize = new Vector2I(1280, 720);
        tree.Root.Size = new Vector2I(1280, 720);
        await Frames();
        HorizonVisualAudit.Require(tree.Root.GetVisibleRect().Size == new Vector2(1280,720), "Viewport del estudio distinto.");
        await Frame(earth, coast.GetValueOrDefault(), "coast");
        await Frame(earth, openSea.GetValueOrDefault(), "deep-water");
        await Frame(moon, 1.0, "moon");
        GD.Print("WETEDGESTUDY OK sameFraming=True color=6 gray=6 noLandMarks=True noOpenSeaMarks=True moonUnchanged=True");

        async Task Frame(CelestialBody body, double angle, string name)
        {
            var position = Vec2d.FromAngle(angle, _system.SurfaceRadiusAt(body, angle) + height);
            var fixture = new FlightSimulator(_system, original.Vessel.Clone("Encuadre visual aislado"), body,
                new OrbitalState(0, position, CoRotation.VelocityAt(body, position)));
            fixture.RigidBody.Angle = angle - Math.PI / 2;
            ApplyLoadedFlight(new LoadedSave(new List<FlightSimulator> { fixture }, _system, _world,
                null, 0, GameFlow.Tutorials));
            HorizonVisualAudit.Require(ReferenceEquals(_sim, fixture) && !_renderer.MapMode && !_renderer.SystemView
                && Math.Abs(fixture.Altitude-height)<0.001, "No se mantuvo el encuadre del estudio.");
            _renderer.Zoom = zoom;
            var beforePosition = fixture.RigidBody.Position;
            var beforeVelocity = fixture.RigidBody.Velocity;
            var beforeTime = fixture.Time;
            var baseline = await Capture(name + "-base", false);
            var study = await Capture(name + "-study", true);
            var water = new Color(0.10f,0.30f,0.58f);
            var ground = new Color(0.13f,0.12f,0.11f);
            var bank = new Color("#303b36");
            var facetLight = new Color("#747b85");
            var facetShade = new Color("#252a32");
            int waterRoi=0, landRoi=0, facetRoi=0, brightWetRoi=0, changed=0, changedOutsideWater=0;
            for (int y=0; y<720; y++)
            for (int x=0; x<1280; x++)
            {
                Color before = baseline.GetPixel(x,y), after = study.GetPixel(x,y);
                bool wet = Near(before,water);
                bool roi = x is >=180 and <=1100 && y is >=380 and <=575;
                if (roi && wet) waterRoi++;
                if (roi && (Near(before,ground) || Near(before,bank))) landRoi++;
                if (roi && (Near(before,facetLight) || Near(before,facetShade))) facetRoi++;
                if (Near(before,after)) continue;
                changed++;
                if (!wet) changedOutsideWater++;
                if (roi && wet && Luma(after) - Luma(before) >= 0.18f) brightWetRoi++;
            }
            GD.Print($"WETEDGESTUDY FRAME {name} waterROI={waterRoi} landROI={landRoi} facetsROI={facetRoi} changed={changed} outsideWater={changedOutsideWater} visibleGrayInk={brightWetRoi}");
            HorizonVisualAudit.Require(name switch
            {
                "coast" => waterRoi>500 && landRoi>500 && brightWetRoi>30 && changedOutsideWater==0,
                "deep-water" => waterRoi>1500 && changed==0,
                _ => waterRoi<25 && facetRoi>30 && changed==0,
            }, $"La imagen no confirma el criterio de {name}.");
            HorizonVisualAudit.Require(fixture.RigidBody.Position.Equals(beforePosition)
                && fixture.RigidBody.Velocity.Equals(beforeVelocity) && fixture.Time == beforeTime
                && _renderer.Zoom == zoom && ReferenceEquals(_sim, fixture), "Cambió el encuadre o la nave dentro de la comparación.");
        }

        async Task<Image> Capture(string name, bool enabled)
        {
            _renderer.StudyCoastInkEnabled=enabled;
            _renderer.QueueRedraw();
            await Frames();
            var image=tree.Root.GetTexture().GetImage();
            HorizonVisualAudit.Require(image is not null && !image.IsEmpty() && image.GetSize()==new Vector2I(1280,720),
                $"No hay framebuffer de {name}.");
            image!.Convert(Image.Format.Rgba8);
            HorizonVisualAudit.Require(image.SavePng(Path.Combine(outdir,name+".png"))==Error.Ok, "No se guardó color.");
            byte[] pixels=image.GetData();
            for (int i=0;i<pixels.Length;i+=4)
            {
                byte l=(byte)((54*pixels[i]+183*pixels[i+1]+19*pixels[i+2])/256);
                pixels[i]=pixels[i+1]=pixels[i+2]=l;
            }
            var mono=Image.CreateFromData(1280,720,false,Image.Format.Rgba8,pixels);
            HorizonVisualAudit.Require(mono.SavePng(Path.Combine(outdir,name+"-gray.png"))==Error.Ok, "No se guardó gris.");
            return image;
        }

        async Task Frames()
        {
            for (int i=0;i<6;i++) await tree.ToSignal(tree,SceneTree.SignalName.ProcessFrame);
        }
        static bool Near(Color a, Color b) => Math.Abs(a.R-b.R)<0.013f && Math.Abs(a.G-b.G)<0.013f && Math.Abs(a.B-b.B)<0.013f;
        static float Luma(Color c) => c.R*0.2126f+c.G*0.7152f+c.B*0.0722f;
    }
}
