using System.Collections.Generic;
using Godot;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;

namespace Ors.Game;

/// <summary>
/// Prueba de escena del color por pieza (item 408) y del cuadrilatero que se le
/// entrega al motor (hallazgo H1 del item 598).
///
/// Una nave con dos piezas del mismo tipo y colores distintos tiene que dibujar
/// dos colores distintos, y una pieza sin color propio tiene que dibujarse con el
/// color del catalogo. Se arma un <see cref="WorldRenderer"/> real, se lo cuelga
/// de la escena y se lee la lista que llena el propio dibujo: no es una cuenta
/// paralela, es lo que quedo pintado.
///
/// La segunda regla vive aca y no en una bandera propia porque la cifra de
/// escenas esta publicada en `README.md` y `tools/verify.ps1` la cruza contra su
/// tabla: una bandera nueva obliga a tocar dos documentos vivos. Esta escena ya
/// arma la nave y el renderer reales, que es justo lo que la regla necesita.
/// La regla: ninguna pieza sub-pixel se le entrega al triangulador del motor
/// (devuelve cero triangulos y el motor registra `ERROR: Invalid polygon data,
/// triangulation failed.`), y una nave encogida por debajo de un pixel se
/// dibuja como punto para no desaparecer.
///
/// La bandera se atiende despues de _Ready, como la de flota, porque el dibujo
/// necesita un cuadro del motor.
/// </summary>
public static partial class SelfTest
{
    private const string ColorTankId = "tank_2x4";

    private const string ColorCapsuleId = "capsule_small";

    private static readonly PartColor BlueMark = new(0x1C, 0x5E, 0xBA);

    private static readonly PartColor RedMark = new(0xD9, 0x26, 0x33);

    /// <summary>Lo que dejo pintado un cuadro del renderer.</summary>
    /// <param name="Marks">Piezas pintadas como cuadrilatero, con sus cuatro puntos de pantalla.</param>
    /// <param name="Dots">Naves pintadas como punto por estar encogidas.</param>
    /// <param name="Screen">Tamano del area de dibujo del cuadro, el mismo que usa <c>_Draw</c>.</param>
    private readonly record struct Paint(
        IReadOnlyList<WorldRenderer.PartMark> Marks,
        IReadOnlyList<WorldRenderer.VesselDot> Dots,
        Vector2 Screen);

    internal static async void StartColorSelfTest()
    {
        try
        {
            bool ok = await RunPartColorDrawTest();
            GD.Print(ok ? "COLORTEST OK" : "COLORTEST FALLIDO");
            Quit(ok ? 0 : 1);
        }
        catch (System.Exception error)
        {
            // Una excepcion despues de un await no tiene quien la reciba: la
            // escena seguiria girando y el lanzador la cortaria sin veredicto.
            GD.Print($"COLORTEST FALLIDO: excepcion {error.GetType().Name}: {error.Message}");
            Quit(1);
        }
    }

    private static async System.Threading.Tasks.Task<bool> RunPartColorDrawTest()
    {
        var tree = (SceneTree)Engine.GetMainLoop();

        // La escena tiene que estar armada antes de colgarle un nodo.
        await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);

        Node? root = tree.CurrentScene;
        if (root is null)
        {
            GD.Print("COLORTEST FALLIDO: no hay escena actual.");
            return false;
        }

        var system = DefaultSolarSystem.Create();
        CelestialBody earth = system.Require("Earth");

        // Dos tanques iguales apilados: mismo tipo, distinto color elegido. La
        // capsula queda sin color propio y tiene que salir con el del catalogo.
        var vessel = new Vessel("Colores");
        PartInstance first = vessel.AddPart(PartCatalog.Require(ColorTankId), 0, 0);
        PartInstance second = vessel.AddPart(PartCatalog.Require(ColorTankId), 0, 4);
        PartInstance plain = vessel.AddPart(PartCatalog.Require(ColorCapsuleId), 0, 8);

        first.CustomColor = BlueMark;
        second.CustomColor = RedMark;

        Vec2d position = Vec2d.FromAngle(0.0, earth.Radius + 20.0);
        var grounded = new FlightSimulator(
            system,
            vessel,
            earth,
            new OrbitalState(0, position, new Vec2d(0, 1_500)));

        // Fase 1: la nave a 20 m del suelo. Ocupa decenas de pixeles, asi que
        // las tres piezas se pintan como cuadrilatero y ninguna se encoge.
        Paint painted = await PaintVesselAsync(root, tree, grounded, 1.0, 3);

        WorldRenderer.PartMark? firstMark = MarkOf(painted.Marks, first.Id);
        WorldRenderer.PartMark? secondMark = MarkOf(painted.Marks, second.Id);
        WorldRenderer.PartMark? plainMark = MarkOf(painted.Marks, plain.Id);

        string firstHex = firstMark is WorldRenderer.PartMark a ? HexOf(a.Color) : "nada";
        string secondHex = secondMark is WorldRenderer.PartMark b ? HexOf(b.Color) : "nada";
        string plainHex = plainMark is WorldRenderer.PartMark c ? HexOf(c.Color) : "nada";
        string catalogHex = HexOf(PartColors.For(plain.Definition.Category));

        bool counted = painted.Marks.Count == 3;
        bool distinct = firstHex != secondHex;
        bool ownColors = firstHex == BlueMark.ToHex() && secondHex == RedMark.ToHex();
        bool catalog = plainHex == catalogHex;
        bool colorsOk = counted && distinct && ownColors && catalog;

        // Fase 2: la misma nave en orbita circular de 100 km, el caso medido en
        // la ventana real (hallazgo H1 del 598). A esa altura la escala es
        // 0,0033 px/m y una pieza de 2 m mide 0,0066 px: si ese cuadrilatero se
        // le entrega al motor, el triangulador devuelve cero triangulos y la
        // nave no se dibuja.
        FlightSimulator orbiting = InOrbit(system, earth, vessel, 100_000.0);
        Paint atOrbit = await PaintVesselAsync(root, tree, orbiting, 1.0, 3);

        // Fase 3: la nave apoyada y la vista alejada. Es el mismo encogimiento
        // por zoom, sin cambiar de altura: la regla no puede depender del vuelo.
        Paint zoomedOut = await PaintVesselAsync(root, tree, grounded, 0.02, 3);

        bool groundQuads = QuadsDrawable(painted.Marks, out string groundWhy);
        bool groundKept = painted.Marks.Count == 3 && painted.Dots.Count == 0;
        bool orbitQuads = QuadsDrawable(atOrbit.Marks, out string orbitWhy);
        bool orbitDot = atOrbit.Dots.Count == 1;
        bool orbitCentered = orbitDot
                             && atOrbit.Dots[0].Position.DistanceTo(atOrbit.Screen * 0.5f) <= 1.0f
                             && Mathf.IsEqualApprox(atOrbit.Dots[0].Radius, WorldRenderer.VesselDotPixels);
        bool zoomQuads = QuadsDrawable(zoomedOut.Marks, out string zoomWhy);
        bool zoomDot = zoomedOut.Dots.Count == 1;

        bool drawOk = groundQuads && groundKept && orbitQuads && orbitDot && orbitCentered
                      && zoomQuads && zoomDot;
        bool ok = colorsOk && drawOk;

        GD.Print($"COLORTEST piezas={painted.Marks.Count}/3 primera={firstHex} segunda={secondHex} " +
                 $"tercera={plainHex} catalogo={catalogHex} distintos={distinct} " +
                 $"colores_propios={ownColors} usa_catalogo={catalog} ok={colorsOk}");
        GD.Print($"DRAWTEST suelo_piezas={painted.Marks.Count} suelo_puntos={painted.Dots.Count} " +
                 $"orbita_piezas={atOrbit.Marks.Count} orbita_puntos={atOrbit.Dots.Count} " +
                 $"orbita_centrado={orbitCentered} zoom_piezas={zoomedOut.Marks.Count} " +
                 $"zoom_puntos={zoomedOut.Dots.Count} lado_minimo={WorldRenderer.MinPartSidePixels} " +
                 $"suelo_cuadrilateros={groundWhy} orbita_cuadrilateros={orbitWhy} " +
                 $"zoom_cuadrilateros={zoomWhy} ok={drawOk}");

        return ok;
    }

    /// <summary>
    /// Cuelga un <see cref="WorldRenderer"/> real con el vuelo pedido y devuelve
    /// lo que quedo pintado. Espera cuadros hasta que el dibujo cierre: o pintó
    /// todas las piezas, o pintó el punto de la nave.
    /// </summary>
    /// <param name="parts">Piezas que se esperan pintadas en la vista sin encoger.</param>
    private static async System.Threading.Tasks.Task<Paint> PaintVesselAsync(
        Node root,
        SceneTree tree,
        FlightSimulator sim,
        double zoom,
        int parts)
    {
        var renderer = new WorldRenderer { Sim = sim, Zoom = zoom };

        try
        {
            root.AddChild(renderer);

            // El dibujo lo pide el motor: se refresca y se esperan cuadros hasta
            // que la vista de vuelo haya pintado las piezas o el punto.
            for (int i = 0; i < 8 && renderer.PartMarks.Count < parts && renderer.VesselDots.Count == 0; i++)
            {
                renderer.QueueRedraw();
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            }

            return new Paint(renderer.PartMarks, renderer.VesselDots, renderer.GetViewportRect().Size);
        }
        finally
        {
            renderer.GetParent()?.RemoveChild(renderer);
            renderer.Free();
        }
    }

    /// <summary>
    /// Comprueba la regla que evita el `ERROR:` de triangulacion: todo
    /// cuadrilatero que el renderer entrega al motor mide al menos
    /// <see cref="WorldRenderer.MinPartSidePixels"/> de lado menor, y el
    /// triangulador del motor le saca triangulos. Se mide con el mismo
    /// <see cref="Geometry2D.TriangulatePolygon"/> que usa Godot adentro.
    /// </summary>
    private static bool QuadsDrawable(IReadOnlyList<WorldRenderer.PartMark> marks, out string why)
    {
        foreach (WorldRenderer.PartMark mark in marks)
        {
            float side = WorldRenderer.ShortSideOf(mark.Corners);

            if (side < WorldRenderer.MinPartSidePixels)
            {
                why = $"lado={side}";
                return false;
            }

            if (Geometry2D.TriangulatePolygon(mark.Corners).Length == 0)
            {
                why = $"triangula=0 lado={side}";
                return false;
            }
        }

        why = "ok";
        return true;
    }

    /// <summary>Nave en orbita circular de la altura pedida, como la deja el salto F6.</summary>
    private static FlightSimulator InOrbit(
        SolarSystem system,
        CelestialBody body,
        Vessel vessel,
        double altitude)
    {
        var sim = new FlightSimulator(
            system,
            vessel,
            body,
            new OrbitalState(0, Vec2d.FromAngle(0.0, body.Radius + altitude), Vec2d.Zero));

        sim.SetOrbit(altitude, 0.0);
        return sim;
    }

    /// <summary>Marca de una pieza dibujada, o null si el dibujo no la pinto.</summary>
    private static WorldRenderer.PartMark? MarkOf(
        IReadOnlyList<WorldRenderer.PartMark> marks,
        int partId)
    {
        foreach (WorldRenderer.PartMark mark in marks)
        {
            if (mark.PartId == partId)
            {
                return mark;
            }
        }

        return null;
    }

    /// <summary>Color dibujado como #RRGGBB, redondeado a 8 bits por canal.</summary>
    private static string HexOf(Color color)
    {
        int r = (int)System.Math.Clamp(System.MathF.Round(color.R * 255f), 0f, 255f);
        int g = (int)System.Math.Clamp(System.MathF.Round(color.G * 255f), 0f, 255f);
        int b = (int)System.Math.Clamp(System.MathF.Round(color.B * 255f), 0f, 255f);
        return $"#{r:X2}{g:X2}{b:X2}";
    }
}
