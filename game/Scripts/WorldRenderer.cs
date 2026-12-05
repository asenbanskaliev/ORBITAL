using System.Collections.Generic;
using Godot;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Crew;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;

namespace Ors.Game;

/// <summary>
/// Dibuja el mundo de vuelo y el mapa orbital.
///
/// Todo se dibuja en coordenadas de pantalla calculadas a mano, con
/// aritmetica de doble precision: la distancia a la superficie puede ser de
/// cientos de kilometros y el centro del planeta queda fuera de la pantalla,
/// asi que no se puede delegar la transformacion a la camara de Godot.
/// </summary>
public partial class WorldRenderer : Node2D
{
    private FlightSimulator _sim = null!;

    /// <summary>
    /// Vuelo dibujado. Cambiarlo por uno de otro mundo descarta la fabrica de
    /// anillos y nubes: sale del sistema en vuelo, y conservarla dibujaria la
    /// atmosfera del mundo anterior (item 490).
    /// </summary>
    public FlightSimulator Sim
    {
        get => _sim;
        set
        {
            if (!ReferenceEquals(_sim?.World, value.World))
            {
                _features = null;
            }

            _sim = value;
        }
    }

    /// <summary>Maniobra planificada que se dibuja sobre el mapa, si hay alguna.</summary>
    public ManoeuvreNode? Node { get; set; }

    /// <summary>Tramos futuros de la trayectoria, ya cambiando de cuerpo.</summary>
    public IReadOnlyList<PredictedSegment>? Prediction { get; set; }

    /// <summary>Naves de la flota, para dibujar las demas.</summary>
    public IReadOnlyList<FlightSimulator>? Fleet { get; set; }

    /// <summary>
    /// Marca de una nave de la flota en el mapa orbital: donde quedo dibujada,
    /// si es la activa y con que radio y color se pinto.
    ///
    /// No es un dato del nucleo: es el resultado del dibujo, y por eso vive al
    /// lado del renderer. La escena la cuenta para comprobar que el mapa no
    /// olvida ninguna nave.
    /// </summary>
    public readonly record struct MapMarker(Vector2 Position, bool Active, float Radius, Color Color);

    /// <summary>Marcas que dejaron las naves en el ultimo dibujo de conjunto: el
    /// mapa orbital o la vista del sistema. Esta en el orden de alta de la flota.
    /// Es la lista que recorre el propio dibujo: si la vista pinta una sola nave,
    /// aca hay una sola marca. La vista de vuelo no la toca.
    /// </summary>
    public IReadOnlyList<MapMarker> MapMarkers => _mapMarkers;

    private readonly List<MapMarker> _mapMarkers = new();

    /// <summary>
    /// Marca de una pieza dibujada en la vista de vuelo: que pieza y con que
    /// color quedo pintada.
    ///
    /// No es un dato del nucleo: es el resultado del dibujo, y por eso vive al
    /// lado del renderer. La escena la cuenta para comprobar que dos piezas del
    /// mismo tipo se pintan con colores distintos y que una pieza sin color
    /// propio usa el del catalogo.
    /// </summary>
    /// <param name="Corners">
    /// Los cuatro puntos de pantalla que se le pasaron al motor, en el orden en
    /// que los recibe el triangulador. Es lo que la escena mide para comprobar
    /// que ningun cuadrilatero sub-pixel llega al motor (ver
    /// <see cref="MinPartSidePixels"/> y el hallazgo H1 del item 598).
    /// </param>
    public readonly record struct PartMark(int PartId, Color Color, Vector2[] Corners);

    /// <summary>
    /// Marcas que dejo el ultimo dibujo de vuelo de la nave activa. Se llena al
    /// pintar cada pieza pegada; el mapa y la vista del sistema no la tocan.
    /// </summary>
    public IReadOnlyList<PartMark> PartMarks => _partMarks;

    private readonly List<PartMark> _partMarks = new();

    /// <summary>
    /// Marca de una nave dibujada como punto porque sus piezas no llegan a
    /// ocupar un pixel en pantalla.
    ///
    /// Es el resultado del dibujo, no un estado del vuelo: dice donde se pinto
    /// el punto y con que radio y color. La escena la lee para comprobar que la
    /// nave no desaparece cuando la vista la encoge por debajo de un pixel.
    /// </summary>
    public readonly record struct VesselDot(Vector2 Position, float Radius, Color Color);

    /// <summary>
    /// Puntos de nave que dejo el ultimo dibujo de vuelo. Tiene una entrada por
    /// nave pintada como punto, en el orden de la flota, y solo cuando sus
    /// piezas quedaron por debajo de <see cref="MinPartSidePixels"/>.
    /// </summary>
    public IReadOnlyList<VesselDot> VesselDots => _vesselDots;

    private readonly List<VesselDot> _vesselDots = new();

    /// <summary>
    /// Lado minimo, en pixeles, que tiene que medir una pieza para dibujarse
    /// como cuadrilatero.
    ///
    /// Por debajo de eso el poligono no se le entrega al motor: el triangulador
    /// de Godot devuelve cero triangulos para un cuadrilatero sub-pixel cuya
    /// coordenada de pantalla es grande. Medido en la ventana real (hallazgo H1
    /// del item 598): a 98,5 km de altura la escala es 0,0033 px/m y una pieza
    /// de 2x2 m llega como un cuadrilatero de 0,0066 px en (639,971; 360,003);
    /// ahi `Geometry2D.TriangulatePolygon` devuelve 0 indices, el motor
    /// registra `ERROR: Invalid polygon data, triangulation failed.` una vez por
    /// pieza y por fotograma, y la nave no se ve. El mismo cuadrilatero en el
    /// origen devuelve 6 indices, y en un barrido de lados entre 0,005 y 8 px
    /// sobre seis anclas de pantalla no fallo ninguno de 0,25 px o mas: el
    /// umbral de 1 px deja cuatro veces ese margen.
    ///
    /// La pieza que no llega se reemplaza por el punto de la nave
    /// (<see cref="VesselDots"/>), que es un circulo y no pasa por el
    /// triangulador.
    /// </summary>
    internal const float MinPartSidePixels = 1.0f;

    /// <summary>Radio, en pixeles, del punto con el que se dibuja una nave encogida.</summary>
    internal const float VesselDotPixels = 3.0f;

    /// <summary>Cuerpo elegido como destino de una transferencia.</summary>
    public CelestialBody? Target { get; set; }

    /// <summary>Plan de transferencia hacia <see cref="Target"/>, si se pudo calcular.</summary>
    public TransferPlan? Transfer { get; set; }

    /// <summary>Multiplicador manual de acercamiento.</summary>
    public double Zoom { get; set; } = 1.0;

    /// <summary>Dibuja el mapa orbital en lugar de la vista de vuelo.</summary>
    public bool MapMode { get; set; }

    /// <summary>Dibuja el sistema completo en lugar de una sola orbita.</summary>
    public bool SystemView { get; set; }

    /// <summary>
    /// Marco de la ultima vista de vuelo dibujada. Se guarda aca para poder
    /// invertir la proyeccion con los mismos numeros que se usaron al dibujar.
    /// </summary>
    private bool _hasFlightFrame;
    private Vector2 _flightCenter;
    private double _flightScale;
    private Vec2d _flightReference;

    private PlanetFeatures? _features;

    /// <summary>
    /// Anillos y nubes por cuerpo, derivados del sistema en vuelo y no del de
    /// fabrica: el preset escala la atmosfera y la altura de la capa de nubes
    /// sale de ella ( de la referencia). Se construye
    /// una sola vez por renderer: hacerlo por cuadro recorreria el sistema
    /// entero. <see cref="Sim"/> la descarta cuando el vuelo cambia de mundo.
    /// </summary>
    private PlanetFeatures Features => _features ??= PlanetFeatures.Create(Sim.World);

    private static readonly Color SkyColor = new(0.02f, 0.03f, 0.07f);
    private static readonly Color GroundColor = new(0.13f, 0.12f, 0.11f);
    private static readonly Color SurfaceColor = new(0.45f, 0.40f, 0.33f);
    private static readonly Color WaterColor = new(0.10f, 0.30f, 0.58f);

    private static readonly Color OrbitColor = new(0.45f, 0.85f, 1.0f);
    private static readonly Color PlannedColor = new(1.0f, 0.45f, 0.85f);
    private static readonly Color TargetColor = new(0.45f, 1.0f, 0.55f);
    private static readonly Color TransferColor = new(1.0f, 0.85f, 0.30f);
    private static readonly Color ShipColor = new(0.90f, 0.92f, 0.95f);

    public override void _Draw()
    {
        SaturnRingOrbitContrastOrdersInCurrentDraw = 0;
        Vector2 size = GetViewportRect().Size;
        if (!TryDrawLiveGiant(size) && (Sim is null || (!SystemView && !MapMode) || !DrawMapBackdrop(size)))
            DrawRect(new Rect2(Vector2.Zero, size), SkyColor);

        if (Sim is null)
        {
            return;
        }

        if (SystemView)
        {
            _hasFlightFrame = false;
            DrawSystemView(size);
            return;
        }

        if (MapMode)
        {
            _hasFlightFrame = false;
            DrawMap(size);
            return;
        }

        DrawStars(size);
        DrawFlight(size);
    }

    // -----------------------------------------------------------------------
    // Vista de vuelo
    // -----------------------------------------------------------------------

    private void DrawFlight(Vector2 size)
    {
        CelestialBody body = Sim.CurrentBody;
        Vec2d ship = Sim.RigidBody.Position;
        Vector2 center = size * 0.5f;

        // La escala se adapta a la altura: con la nave en el suelo se ve grande
        // y con la nave en orbita se ve el planeta entero, .
        double altitude…6187 tokens truncated…          DrawArc(point, cloudRadius, 0, Mathf.Tau, 48, new Color(1.0f, 1.0f, 1.0f, opacity * coverage), 3.0f, true);
                    DrawArc(point, cloudRadius, 0, Mathf.Tau, 48, new Color(1.0f, 1.0f, 1.0f, opacity), 1.5f, true);
                }
            }

            if (isFocus)
            {
                DrawArc(point, radius + 4.0f, 0, Mathf.Tau, 32, new Color(1, 1, 1, 0.85f), 1.5f, true);
            }

            if (body == Target)
            {
                DrawArc(point, radius + 6.0f, 0, Mathf.Tau, 32, TargetColor, 2.0f, true);
            }
        }

        if (SystemExplorerEnabled) PaintSystemGuides(GetSystemMarkers(size));

        // Naves: la flota entera, no solo la activa. El item 440 encontro que la
        // vista del sistema dibujaba una sola nave: con dos naves en vuelo, la
        // otra existia en el mundo y no aparecia aca. La proyeccion es la del
        // sistema (ejes del mundo, sin rotar) y la marca es la misma del mapa.
        Vec2d shipAbsolute = Sim.CurrentBody.SolarSystemPosition(Sim.Time) + Sim.RigidBody.Position;
        Vector2 shipPoint = DrawFleetMarkers(
            frame.Center,
            relative => Project(relative, center, frame.Scale),
            shipAbsolute);

        Vec2d velocityTip = shipAbsolute
                            + Sim.RigidBody.Velocity.Normalized * System.Math.Max(Sim.RigidBody.Position.Magnitude * 0.02, 1.0);

        DrawLine(
            shipPoint,
            Project(velocityTip - frame.Center, center, frame.Scale),
            new Color(1.0f, 0.85f, 0.4f),
            1.5f,
            true);
    }

    /// <summary>Proyeccion directa en ejes del mundo, sin rotar.</summary>
    private static Vector2 Project(Vec2d position, Vector2 center, double scale)
        => new(
            center.X + (float)(position.X * scale),
            center.Y - (float)(position.Y * scale));

    // -----------------------------------------------------------------------
    // Mapa orbital
    // -----------------------------------------------------------------------

    /// <summary>
    /// Etiqueta de texto que el mapa escribe sobre un cuerpo o una nave: el
    /// texto y el rectangulo que ocupa en pantalla, medido con la fuente con
    /// la que se pinta.
    ///
    /// No es un dato del nucleo: es el resultado del dibujo, y por eso vive al
    /// lado del renderer. La escena la mide contra el viewport para comprobar
    /// que el mapa no olvida ningun nombre y que ninguno se sale de la pantalla.
    /// </summary>
    public readonly record struct MapLabel(string Text, Rect2 Rect, Color? Ink = null);

    /// <summary>
    /// Etiquetas que dejaria el mapa orbital en el ultimo pedido: el nombre de
    /// cada cuerpo visible y el de la nave activa.
    /// </summary>
    public IReadOnlyList<MapLabel> MapLabels => _mapLabels;

    private readonly List<MapLabel> _mapLabels = new();

    /// <summary>
    /// Disco del cuerpo central en el mapa orbital: el centro y el radio con los
    /// que se pinta, y la escala que los produce.
    ///
    /// Es una sola cuenta. El dibujo del disco y el ancla de su nombre leen de
    /// aca, asi que no hay dos numeros que puedan separarse: si el nombre del
    /// cuerpo se alejara del disco, seria moviendo este unico valor, y no una
    /// copia de la escala que se quedo atras.
    /// </summary>
    public readonly record struct MapDisc(Vector2 Center, float Radius, double Scale);

    /// <summary>
    /// Distancia declarada, en pixeles, entre el borde del disco del cuerpo
    /// central y el rectangulo de su nombre. El ancla del texto y la medicion de
    /// la escena usan este numero: el nombre no se pega al disco ni se aleja de
    /// el, y un cambio del margen es un cambio visible de la politica.
    /// </summary>
    public const float MapLabelBodyGap = 4.0f;

    /// <summary>
    /// Separacion declarada, en pixeles, entre dos etiquetas del mapa. El ancla
    /// que llega despues se desplaza hasta dejar al menos este hueco: dos
    /// nombres nunca se escriben uno encima del otro.
    /// </summary>
    public const float MapLabelMargin = 2.0f;

    /// <summary>Distancia entre el borde de la marca de la nave activa y su nombre.</summary>
    private const float MapLabelMarkerGap = 3.0f;

    /// <summary>
    /// Distancia entre la marca del destino (4,5 px de radio, <see cref="DrawTarget"/>)
    /// y su nombre.
    /// </summary>
    private const float MapLabelTargetGap = 7.0f;

    /// <summary>
    /// Separacion entre dos rectangulos, en pixeles: cero si se tocan o se
    /// superponen, y la distancia entre bordes si no. Es la cuenta con la que el
    /// mapa desplaza una etiqueta y la que usa la escena para medir el solape: si
    /// cada lado tuviera su formula, la medicion mediria su copia y no el mapa.
    /// </summary>
    public static float MapLabelGap(Rect2 first, Rect2 second)
    {
        float dx = Mathf.Max(
            0.0f,
            Mathf.Max(
                first.Position.X - (second.Position.X + second.Size.X),
                second.Position.X - (first.Position.X + first.Size.X)));

        float dy = Mathf.Max(
            0.0f,
            Mathf.Max(
                first.Position.Y - (second.Position.Y + second.Size.Y),
                second.Position.Y - (first.Position.Y + first.Size.Y)));

        return Mathf.Sqrt(dx * dx + dy * dy);
    }

    /// <summary>
    /// Cuenta el disco del cuerpo central para un viewport dado: el centro, el
    /// radio y la escala del mapa, una sola vez.
    ///
    /// La usan el dibujo (<see cref="DrawMap"/>) y las etiquetas
    /// (<see cref="BuildMapLabels"/>), y la escena la lee para comparar el nombre
    /// del cuerpo contra el disco que el mapa dibuja de verdad.
    /// </summary>
    public MapDisc MapDiscFor(Vector2 size)
    {
        if (Sim is null)
        {
            return default;
        }

        CelestialBody body = Sim.CurrentBody;
        double mapScale = MapScale(size, body);

        return new MapDisc(
            ToScreen(Vec2d.Zero, Vec2d.Zero, size * 0.5f, mapScale, 0.0),
            (float)(body.Radius * mapScale),
            mapScale);
    }

    /// <summary>
    /// Proyecta una posicion relativa al cuerpo central con el marco del mapa:
    /// la unica cuenta que usan las marcas de la flota, el destino y el ancla de
    /// sus nombres. La escena la lee para medir donde cae la marca de la nave
    /// activa sin copiar la proyeccion, igual que <see cref="MapDiscFor"/>.
    /// </summary>
    public Vector2 MapPointFor(Vector2 size, Vec2d relative)
        => MapPoint(MapDiscFor(size), relative);

    /// <summary>
    /// La proyeccion del mapa para un disco ya contado. Es la misma que usaba
    /// cada llamador por su cuenta: aca esta una sola vez.
    /// </summary>
    private static Vector2 MapPoint(MapDisc disc, Vec2d relative)
        => ToScreen(relative, Vec2d.Zero, disc.Center, disc.Scale, 0.0);

    /// <summary>
    /// Arma las etiquetas del mapa orbital para un viewport dado y las deja en
    /// <see cref="MapLabels"/>.
    ///
    /// No dibuja: la recorre <see cref="DrawMapLabels"/> para pintarlas y la
    /// escena la llama con el viewport real para medirlas sin abrir una
    /// ventana, igual que <see cref="SampleSurface"/> con la superficie. La
    /// recibe el tamano como parametro para que la medicion no dependa de un
    /// nodo colgado del arbol.
    /// </summary>
    public IReadOnlyList<MapLabel> BuildMapLabels(Vector2 size)
    {
        _mapLabels.Clear();
        _mapLabelReservations.Clear();
        MapLabelReservations?.Invoke(_mapLabelReservations);

        if (Sim is null)
        {
            return _mapLabels;
        }

        CelestialBody body = Sim.CurrentBody;

        // El centro, el radio y la escala salen de una sola cuenta: la misma
        // que pinta el disco (DrawMap). Un nombre no puede caer lejos de su
        // cuerpo por una copia de la escala que se quedo atras.
        MapDisc disc = MapDiscFor(size);

        // Cuerpo central: es el unico cuerpo que el mapa pinta como disco, y su
        // nombre sale de DisplayName. Los nombres de cuerpo son datos: no se
        // traducen ni se inventan aca.
        AddMapLabel(
            body.DisplayName,
            disc.Center + new Vector2(disc.Radius + MapLabelBodyGap, 0.0f),
            size);

        // Destino elegido: tiene su marca en el mapa, asi que tambien lleva
        // nombre. La posicion relativa es la misma que usa DrawTarget; si el
        // destino esta encima del cuerpo central, DrawTarget no dibuja marca y
        // aca tampoco corresponde etiqueta.
        if (Target is not null && !ReferenceEquals(Target, body))
        {
            Vec2d relative = Target.SolarSystemPosition(Sim.Time) - body.SolarSystemPosition(Sim.Time);

            if (relative.SqrMagnitude >= 1e-9)
            {
                AddMapLabel(
                    Target.DisplayName,
                    MapPoint(disc, relative)
                    + new Vector2(MapLabelTargetGap, 0.0f),
                    size);
            }
        }

        // La marca activa comparte la misma proyección que la flota.
        AddMapLabel(
            ReadableOrbitalMap ? ActiveMapLabel(Sim.Vessel.Name) : Sim.Vessel.Name,
            MapPoint(disc, Sim.RigidBody.Position)
            + new Vector2((ReadableOrbitalMap ? FocusMarkerRadius : ActiveMarkerRadius) + MapLabelMarkerGap, 0),
            size);

        if (ReadableOrbitalMap && ShowOrbitalApsides
            && MapApsides(Sim.CurrentOrbit, body.Radius) is { } apsides)
        {
            AddApsisLabel(apsides.Pe, false, disc, size);
            AddApsisLabel(apsides.Ap, true, disc, size);
            if (MapApsides(Node?.ResultingOrbit, body.Radius) is { } forecast)
                AddApsisLabel(forecast.Pe, false, disc, size, preview: true);
        }

        return _mapLabels;
    }

    /// <summary>
    /// Tamano de fuente de las etiquetas del mapa: el mismo que usan la franja
    /// de controles y la bitacora del HUD (<c>Hud.cs:126</c>, <c>:131</c>).
    /// </summary>
    private const int MapLabelFontSize = 13;

    /// <summary>Grosor del contorno del texto, en pixeles.</summary>
    private const int MapLabelOutlineSize = 3;

    /// <summary>
    /// Color del texto y del contorno: los mismos que <c>Hud.CreateLabel</c>
    /// (<c>Hud.cs:405-407</c>). El contorno es lo que hace legible un nombre
    /// sobre el disco de un planeta o sobre una orbita.
    /// </summary>
    private static readonly Color LabelColor = new(0.92f, 0.95f, 1.0f);
    private static readonly Color LabelOutline = new(0f, 0f, 0f, 0.85f);

    /// <summary>
    /// Fuente con la que el mapa escribe sus etiquetas. Es la fuente por
    /// defecto del tema, la misma que resuelve un <see cref="Label"/> del HUD:
    /// el proyecto no define un tema propio (<c>game/project.godot</c> no trae
    /// <c>gui/theme/custom</c>), asi que no hay tabla de fuentes que duplicar.
    /// </summary>
    private static Font MapLabelFont => ThemeDB.FallbackFont;

    /// <summary>
    /// Agrega una etiqueta si el texto no esta vacio. El rectangulo sale de la
    /// fuente y del texto, se corre hacia adentro del viewport si el ancla lo
    /// dejaria afuera y, si se pisa con una etiqueta ya puesta, se desplaza
    /// hasta dejar entre las dos <see cref="MapLabelMargin"/>.
    /// </summary>
    private void AddMapLabel(string text, Vector2 anchor, Vector2 size, Color? ink = null)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        Font font = MapLabelFont;
        if (font is null)
        {
            return;
        }

        Vector2 textSize = font.GetStringSize(text, HorizontalAlignment.Left, -1, MapLabelFontSize);
        _mapLabels.Add(new MapLabel(text, PlaceMapLabel(anchor, textSize, size), ink));
    }

    /// <summary>
    /// Ubica el rectangulo de una etiqueta dentro del viewport y lejos de las
    /// etiquetas que ya estan puestas.
    ///
    /// El criterio, en orden: el ancla recortada al viewport; si se pisa, el
    /// texto baja por debajo de su marca (es el lado por el que el mapa crece,
    /// y una nave apoyada deja libre lo de abajo), despues sube, y por ultimo se
    /// corre a los costados. El paso es el alto del texto mas el margen, asi que
    /// dos nombres apilados quedan separados y no solo rozandose. Si el viewport
    /// no tiene un hueco libre el texto queda en su ancla: eso solo alcanza a un
    /// viewport mas chico que sus propios textos, que no es un caso del juego, y
    /// la escena lo delata como solape.
    ///
    /// Sin desplazamiento, dos etiquetas a la misma altura se escriben una
    /// encima de la otra: es lo que pasa en el arranque, con la nave apoyada
    /// sobre el punto del disco donde el mapa escribe el nombre de su cuerpo.
    /// </summary>
    private Rect2 PlaceMapLabel(Vector2 anchor, Vector2 textSize, Vector2 size)
    {
        Rect2 start = ClampMapLabel(anchor, textSize, size);
        if (!MapLabelCollides(start))
        {
            return start;
        }

        // Un destino situado muy lejos del viewport puede quedar acotado
        // a una esquina. Los intentos deben partir de ese rectángulo visible:
        // desplazarse unos píxeles desde la coordenada remota deja todos los
        // intentos sujetos a la misma esquina y nunca encuentra un hueco.
        if (ReadableOrbitalMap)
            anchor = start.Position + new Vector2(0, textSize.Y * .5f);

        float stepY = textSize.Y + MapLabelMargin;
        float stepX = textSize.X + MapLabelMargin;
        int stepsY = (int)Mathf.Ceil(Mathf.Max(0.0f, size.Y) / Mathf.Max(1.0f, stepY));
        int stepsX = (int)Mathf.Ceil(Mathf.Max(0.0f, size.X) / Mathf.Max(1.0f, stepX));

        for (int i = 1; i <= stepsY; i++)
        {
            Rect2 down = ClampMapLabel(anchor + new Vector2(0.0f, stepY * i), textSize, size);
            if (!MapLabelCollides(down))
            {
                return down;
            }
        }

        for (int i = 1; i <= stepsY; i++)
        {
            Rect2 up = ClampMapLabel(anchor - new Vector2(0.0f, stepY * i), textSize, size);
            if (!MapLabelCollides(up))
            {
                return up;
            }
        }

        for (int i = 1; i <= stepsX; i++)
        {
            Rect2 right = ClampMapLabel(anchor + new Vector2(stepX * i, 0.0f), textSize, size);
            if (!MapLabelCollides(right))
            {
                return right;
            }

            Rect2 left = ClampMapLabel(anchor - new Vector2(stepX * i, 0.0f), textSize, size);
            if (!MapLabelCollides(left))
            {
                return left;
            }
        }

        return start;
    }

    /// <summary>
    /// Recorta el rectangulo del texto al viewport. El ancla es el borde
    /// izquierdo y el centro vertical del texto; al correrlo se conserva ese
    /// centro, y la comparacion es contra el viewport recibido, no contra una
    /// constante.
    /// </summary>
    private Rect2 ClampMapLabel(Vector2 anchor, Vector2 textSize, Vector2 size)
    {
        // El contorno de un nombre remoto también debe quedar en pantalla.
        // Evita depender de la representación exacta del último subpíxel.
        float inset = ReadableOrbitalMap ? MapLabelOutlineSize + 2f : 0f;
        return new Rect2(new Vector2(
            Mathf.Clamp(anchor.X, inset, Mathf.Max(inset, size.X - textSize.X - inset)),
            Mathf.Clamp(anchor.Y - textSize.Y * .5f, inset, Mathf.Max(inset, size.Y - textSize.Y - inset))),
            textSize);
    }

    /// <summary>
    /// Indica si un rectangulo queda a menos de <see cref="MapLabelMargin"/> de
    /// alguna etiqueta ya puesta. La separacion se mide entre bordes
    /// (<see cref="MapLabelGap"/>): dos textos apilados con el margen justo no
    /// colisionan.
    /// </summary>
    private bool MapLabelCollides(Rect2 rect)
    {
        foreach (Rect2 reserved in _mapLabelReservations)
            if (MapLabelGap(rect, reserved) < MapLabelMargin + MapLabelOutlineSize)
                return true;

        foreach (MapLabel label in _mapLabels)
        {
            if (MapLabelGap(rect, label.Rect) < MapLabelMargin)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Pinta las etiquetas que arma <see cref="BuildMapLabels"/>. Va al final
    /// del mapa para que los nombres queden encima de las orbitas y de los
    /// discos.
    /// </summary>
    private void DrawMapLabels(Vector2 size)
    {
        Font font = MapLabelFont;
        if (font is null)
        {
            return;
        }

        // La posicion de DrawString es la linea base y no el borde superior: se
        // le suma la ascendente para que el texto caiga dentro del rectangulo
        // medido, que es el que la escena comprueba contra el viewport.
        float ascent = font.GetAscent(MapLabelFontSize);

        foreach (MapLabel label in BuildMapLabels(size))
        {
            var baseline = new Vector2(label.Rect.Position.X, label.Rect.Position.Y + ascent);

            DrawStringOutline(
                font, baseline, label.Text, HorizontalAlignment.Left, -1, MapLabelFontSize,
                MapLabelOutlineSize, LabelOutline);

            DrawString(
                font, baseline, label.Text, HorizontalAlignment.Left, -1, MapLabelFontSize,
                label.Ink ?? LabelColor);
        }
    }

    /// <summary>
    /// Escala del mapa orbital para un viewport: pixeles por metro. La usan el
    /// dibujo y las etiquetas, para que un nombre caiga sobre el disco que
    /// nombra y no sobre una copia de la cuenta.
    /// </summary>
    private double MapScale(Vector2 size, CelestialBody body)
    {
        ConicOrbit? orbit = Sim.CurrentOrbit;
        double radiusNow = Sim.RigidBody.Position.Magnitude;
        double maxRadius = orbit is not null && orbit.IsClosed
            ? orbit.Apoapsis
            : radiusNow * 1.4;

        maxRadius = System.Math.Max(maxRadius, body.Radius * 1.3);
        return size.Y * 0.42 / maxRadius * Zoom;
    }

    private void DrawMap(Vector2 size)
    {
        CelestialBody body = Sim.CurrentBody;
        ConicOrbit? orbit = Sim.CurrentOrbit;

        // El disco, su escala y el centro salen de la misma cuenta que usan las
        // etiquetas: no hay dos numeros que se puedan separar.
        MapDisc disc = MapDiscFor(size);
        Vector2 center = disc.Center;
        double mapScale = disc.Scale;

        // Cuerpo central. La corona no participa en radio, interacción ni
        // órbitas: su plano lejano queda debajo y el cercano sobre el disco.
        var saturnRing = GetSaturnRingLayers(body, center, disc.Radius, size);
        DrawSaturnRingFar(saturnRing, center, disc.Radius);
        if (!MapGiantLiveVisible)
            DrawMapBodyDisc(body, center, disc.Radius, size);
        DrawMapSun(body, center, disc.Radius, size);
        DrawSaturnRingNear(saturnRing, center, disc.Radius);

        if (body.HasAtmosphere)
        {
            DrawArc(
                center,
                (float)((body.Radius + body.AtmosphereHeight) * mapScale),
                0, Mathf.Tau, 128,
                new Color(body.MapColor.R, body.MapColor.G, body.MapColor.B, ReadableOrbitalMap ? 0.15f : 0.25f),
                ReadableOrbitalMap ? 1f : 1.5f, true);
        }

        if (orbit is not null)
        {
            DrawOrbit(orbit, center, mapScale, OrbitColor, Sim.Time,
                saturnRingRadius: saturnRing.HasValue ? disc.Radius : 0f);
        }

        // Tramos futuros: lo que pasa despues de cambiar de esfera de influencia.
        if (Prediction is not null)
        {
            for (int i = 1; i < Prediction.Count; i++)
            {
                DrawPredictedSegment(Prediction[i], center, mapScale);
            }
        }

        // Maniobra planificada: la orbita que resultaria y el punto de encendido.
        if (Node is not null)
        {
            if (Node.ResultingOrbit is not null)
            {
                DrawOrbit(Node.ResultingOrbit, center, mapScale,
                    ReadableOrbitalMap ? MapManeuverTraceInk : PlannedColor,
                    Node.Time, planned: ReadableOrbitalMap);
            }

            DrawNodeMarker(Node, center, mapScale);
        }

        // Destino elegido: donde esta, por donde va y la elipse de transferencia.
        if (Target is not null)
        {
            DrawTarget(Target, center, mapScale);
        }

        if (ReadableOrbitalMap)
            DrawMapTransferRoute(center, mapScale, body);
        else if (Transfer is not null)
            DrawOrbit(Transfer.TransferOrbit, center, mapScale, TransferColor, Sim.Time);

        if (ReadableOrbitalMap && ShowOrbitalApsides && MapApsides(orbit, body.Radius) is { } apsides)
        {
            DrawApsisMark(apsides.Pe, disc, size, false);
            DrawApsisMark(apsides.Ap, disc, size, true);
            if (MapApsides(Node?.ResultingOrbit, body.Radius) is { } forecast)
                DrawApsisMark(forecast.Pe, disc, size, false, preview: true);
        }

        // Naves: la flota entera, con la activa al frente.
        DrawMapVessels(disc);

        // Nombres: van al final para quedar encima de las orbitas y los discos.
        DrawMapLabels(size);
    }

    /// <summary>
    /// Radio del disco de la nave activa en el mapa, en pixeles. Lo lee tambien
    /// la escena, que mide el cruce de esa marca contra la franja del HUD con
    /// el mismo radio con el que se pinta: un numero copiado en la prueba
    /// mediria su copia.
    /// </summary>
    internal const float ActiveMarkerRadius = 3.5f;

    /// <summary>Radio del anillo de las demas naves en el mapa, en pixeles.</summary>
    private const float FleetMarkerRadius = 3.0f;

    /// <summary>
    /// Dibuja todas las naves de la flota y anota cada marca en
    /// <see cref="MapMarkers"/>. La usan el mapa orbital y la vista del sistema:
    /// son las dos vistas de conjunto, y en las dos el jugador tiene que ver las
    /// naves que existen, no solo la que pilota.
    ///
    /// Decision de forma: la activa conserva lo que ya tenia —disco lleno del
    /// color de la nave— y las demas quedan como anillos tenues. El disco dice
    /// cual responde a los controles y el anillo deja ver que hay otras naves sin
    /// tapar la orbita ni la marca activa. No se inventa un color por nave: la
    /// flota no guarda identidad de color, y el unico dato honesto que la
    /// distingue es el mando.
    ///
    /// La posicion de cada nave se lleva a coordenadas del sistema solar y se le
    /// resta <paramref name="origin"/>: el centro del encuadre de cada vista. Sin
    /// esa resta, una nave en la Luna se dibujaria encima de la Tierra. La
    /// proyeccion entra como funcion porque las dos vistas usan ejes distintos
    /// (el mapa gira el marco; el sistema dibuja los ejes del mundo).
    ///
    /// <paramref name="activeAbsolute"/> es la posicion de la nave activa en
    /// coordenadas del sistema solar, que el llamador ya necesitaba para la
    /// flecha de velocidad. Se recibe hecha para que la marca de la activa no se
    /// calcule por un camino y la flecha por otro.
    /// </summary>
    /// <returns>Punto de pantalla de la nave activa.</returns>
    private Vector2 DrawFleetMarkers(
        Vec2d origin,
        System.Func<Vec2d, Vector2> project,
        Vec2d activeAbsolute,
        bool focusedOrbitalMarker = false)
    {
        _mapMarkers.Clear();

        var fleetColor = new Color(ShipColor.R, ShipColor.G, ShipColor.B, 0.55f);
        Vector2 activePoint = Vector2.Zero;
        bool activePlaced = false;

        if (Fleet is not null)
        {
            foreach (FlightSimulator vessel in Fleet)
            {
                // Cada nave trae su propio instante y su propio cuerpo central:
                // la flota los mantiene iguales, pero leerlos del simulador no
                // depende de que eso siga siendo cierto.
                Vec2d absolute = vessel.CurrentBody.SolarSystemPosition(vessel.Time)
                                 + vessel.RigidBody.Position;
                Vector2 point = project(absolute - origin);
                bool isActive = ReferenceEquals(vessel, Sim);

                if (isActive)
                {
                    // Se dibuja después de los anillos si el mapa distingue el foco.
                    if (!focusedOrbitalMarker)
                        DrawCircle(point, ActiveMarkerRadius, ShipColor);
                    activePoint = point;
                    activePlaced = true;
                    _mapMarkers.Add(new MapMarker(point, true, focusedOrbitalMarker ? FocusMarkerRadius : ActiveMarkerRadius,
                        focusedOrbitalMarker ? MapFocusColor : ShipColor));
                }
                else
                {
                    DrawArc(point, FleetMarkerRadius, 0, Mathf.Tau, 12, fleetColor, 1.5f, true);
                    _mapMarkers.Add(new MapMarker(point, false, FleetMarkerRadius, fleetColor));
                }
            }
        }

        // La escena puede no haber cargado la flota todavia, o la nave activa
        // puede no estar en la lista: la vista nunca deja de marcar al que pilota.
        if (!activePlaced)
        {
            activePoint = project(activeAbsolute - origin);
            if (!focusedOrbitalMarker)
                DrawCircle(activePoint, ActiveMarkerRadius, ShipColor);
            _mapMarkers.Add(new MapMarker(activePoint, true, focusedOrbitalMarker ? FocusMarkerRadius : ActiveMarkerRadius,
                focusedOrbitalMarker ? MapFocusColor : ShipColor));
        }

        return activePoint;
    }

    /// <summary>
    /// Dibuja la flota en el mapa orbital con la proyeccion del mapa y la flecha
    /// de velocidad de la nave activa, que es la unica que puede cambiar de
    /// rumbo con los controles. Recibe el disco del mapa -centro y escala- en
    /// vez de los dos numeros sueltos, para que la marca caiga donde
    /// <see cref="MapPointFor"/> publica.
    /// </summary>
    private void DrawMapVessels(MapDisc disc)
    {
        Vec2d origin = Sim.CurrentBody.SolarSystemPosition(Sim.Time);

        Vector2 activePoint = DrawFleetMarkers(
            origin,
            relative => MapPoint(disc, relative),
            origin + Sim.RigidBody.Position,
            focusedOrbitalMarker: ReadableOrbitalMap);

        // Direccion de la velocidad, en el mismo marco relativo que las marcas.
        Vec2d velocityEnd = Sim.RigidBody.Position + Sim.RigidBody.Velocity.Normalized
            * System.Math.Max(Sim.RigidBody.Position.Magnitude * 0.05, 1.0);

        Vector2 projectedVelocity = MapPoint(disc, velocityEnd) - activePoint;
        if (ReadableOrbitalMap)
            DrawFocusedMapVessel(activePoint, projectedVelocity);
        else
            DrawLine(activePoint, activePoint + projectedVelocity, new Color(1f, .85f, .4f), 1.5f, true);
    }

    /// <summary>
    /// Dibuja un tramo futuro. La posicion se lleva al marco del cuerpo actual,
    /// porque el tramo esta expresado respecto de otro cuerpo.
    /// </summary>
    private void DrawPredictedSegment(PredictedSegment segment, Vector2 center, double mapScale)
    {
        const int samples = 160;
        var points = new Vector2[samples];
        double span = System.Math.Max(1.0, segment.Duration);
        Vec2d origin = Sim.CurrentBody.SolarSystemPosition(Sim.Time);

        for (int i = 0; i < samples; i++)
        {
            double t = segment.StartTime + span * i / (samples - 1.0);
            Vec2d absolute = segment.Body.SolarSystemPosition(t) + segment.Orbit.PositionAt(t);
            points[i] = ToScreen(absolute - origin, Vec2d.Zero, center, mapScale, 0.0);
        }

        var color = MapForecastTraceInk;
        if (ReadableOrbitalMap)
            DrawStyledOrbitalTrace(points, color, PredictedMapPattern);
        else
            DrawPolyline(points, color, 1.5f, true);
        DrawCircle(points[0], 3.0f, new Color(0.55f, 0.78f, 1.0f, 0.9f));
    }

    /// <summary>Marca del nodo: punto de encendido y direccion de la quema.</summary>
    private void DrawNodeMarker(ManoeuvreNode node, Vector2 center, double mapScale)
    {
        Vector2 point = ToScreen(node.NodeState.Position, Vec2d.Zero, center, mapScale, 0.0);
        if (ReadableOrbitalMap)
            DrawMapNodeReticle(point);
        else
            DrawCircle(point, 5.0f, PlannedColor);

        // La flecha mide una fraccion del radio para que se vea a cualquier zoom.
        double length = System.Math.Max(node.NodeState.Radius * 0.08, 1.0);
        Vec2d tip = node.NodeState.Position + node.BurnDirection * length;

        DrawLine(
            point,
            ToScreen(tip, Vec2d.Zero, center, mapScale, 0.0),
            ReadableOrbitalMap ? MapManeuverTraceInk : PlannedColor,
            2.0f,
            true);
    }

    /// <summary>
    /// Dibuja el destino: su orbita aproximada, su posicion actual relativa al
    /// cuerpo central y una marca para no perderlo de vista.
    /// </summary>
    private void DrawTarget(CelestialBody target, Vector2 center, double mapScale)
    {
        double now = Sim.Time;
        Vec2d relative = target.SolarSystemPosition(now) - Sim.CurrentBody.SolarSystemPosition(now);

        if (relative.SqrMagnitude < 1e-9)
        {
            return;
        }

        double radius = target.Orbit?.SemiMajorAxis ?? relative.Magnitude;

        DrawArc(
            ToScreen(Vec2d.Zero, Vec2d.Zero, center, mapScale, 0.0),
            (float)(radius * mapScale),
            0,
            Mathf.Tau,
            160,
            new Color(TargetColor.R, TargetColor.G, TargetColor.B, 0.35f),
            1.5f,
            true);

        Vector2 point = ToScreen(relative, Vec2d.Zero, center, mapScale, 0.0);
        DrawCircle(point, 4.5f, TargetColor);
    }

    private void DrawOrbit(ConicOrbit orbit, Vector2 center, double mapScale, Color color, double referenceTime,
        bool planned = false, float saturnRingRadius = 0f)
    {
        const int samples = 256;
        var points = new Vector2[samples];

        if (orbit.IsClosed)
        {
            for (int i = 0; i < samples; i++)
            {
                double time = orbit.Origin.Time + orbit.Period * i / samples;
                points[i] = ToScreen(orbit.PositionAt(time), Vec2d.Zero, center, mapScale, 0.0);
            }
        }
        else
        {
            // Trayectoria abierta: se muestrea el arco cercano al paso actual.
            double start = orbit.TrueAnomalyAt(referenceTime);
            for (int i = 0; i < samples; i++)
            {
                double trueAnomaly = start - 1.2 + 2.4 * i / samples;
                double radius = KeplerSolver.RadiusAtTrueAnomaly(
                    orbit.SemiLatusRectum, orbit.Eccentricity, trueAnomaly);
                if (radius <= 0 || double.IsNaN(radius) || double.IsInfinity(radius))
                {
                    points[i] = points[System.Math.Max(0, i - 1)];
                    continue;
                }

                points[i] = ToScreen(
                    KeplerSolver.PositionAtTrueAnomaly(radius, trueAnomaly, orbit.ArgumentOfPeriapsis),
                    Vec2d.Zero,
                    center,
                    mapScale,
                    0.0);
            }
        }

        if (planned)
            DrawStyledOrbitalTrace(points, color, PlannedMapPattern);
        else
        {
            if (saturnRingRadius > 0) DrawSaturnOrbitRingContrast(points, center, saturnRingRadius);
            DrawPolyline(points, color, 1.5f, true);
        }
    }

    // -----------------------------------------------------------------------
    // Utilidades
    // -----------------------------------------------------------------------

    /// <summary>
    /// Paso angular del tramo de terreno para un ancho visible y una cantidad de
    /// vertices. Es la separacion entre vertices cuantizada a una potencia de
    /// dos menor o igual: el tramo resultante tiene resolucion igual o mejor
    /// que la polilinea que se dibuja, y el paso no cambia con cada variacion
    /// minima de zoom.
    /// </summary>
    private static double ChunkStep(double window, int samples)
    {
        double desired = window / samples;
        double step = System.Math.Pow(2.0, System.Math.Floor(System.Math.Log2(desired)));
        return step > 0 ? step : desired;
    }

    /// <summary>
    /// Convierte un punto del mundo (metros, Y hacia arriba) a coordenadas de
    /// pantalla, en un marco donde la vertical local del punto de referencia
    /// queda hacia arriba. Sin esa rotacion, la nave apoyada en el suelo del
    /// ecuador se veria acostada.
    /// </summary>
    /// <param name="rotation">Angulo de la posicion de referencia respecto del centro del cuerpo.</param>
    private static Vector2 ToScreen(Vec2d world, Vec2d reference, Vector2 center, double scale, double rotation)
    {
        Vec2d offset = (world - reference).Rotate(-rotation);

        // En el marco rotado +X apunta lejos del planeta y +Y es la tangente.
        return new Vector2(
            (float)(offset.Y * scale) + center.X,
            (float)(-offset.X * scale) + center.Y);
    }

    /// <summary>
    /// Invierte la proyeccion de la ultima vista de vuelo dibujada: de un punto
    /// de pantalla devuelve la posicion del mundo, en metros, e informa si habia
    /// una vista de vuelo dibujada. El clic en el mapa no debe activar piezas de
    /// la nave.
    /// </summary>
    /// <remarks>
    /// El marco es el que uso el dibujo (centro, escala y angulo de referencia),
    /// asi que la inversa corresponde exactamente a <see cref="ToScreen"/> y no
    /// se desincroniza si cambia la formula de escala. Sin vista de vuelo en
    /// pantalla (mapa orbital o vista del sistema) devuelve
    /// <see cref="Vec2d.Zero"/> y <c>false</c>.
    /// </remarks>
    public bool TryToWorld(Vector2 screen, out Vec2d world)
    {
        if (!_hasFlightFrame)
        {
            world = Vec2d.Zero;
            return false;
        }

        // ToScreen escribe x = offset.Y * escala + centro.X y
        // y = -offset.X * escala + centro.Y; se despeja el desplazamiento en el
        // marco rotado y se vuelve al mundo girando por el angulo de referencia.
        double offsetY = (screen.X - _flightCenter.X) / _flightScale;
        double offsetX = (_flightCenter.Y - screen.Y) / _flightScale;

        world = _flightReference + new Vec2d(offsetX, offsetY).Rotate(_flightReference.AngleRadians);
        return true;
    }

    private static Color Color((float R, float G, float B) rgb) => new(rgb.R, rgb.G, rgb.B);
}
