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

    private IReadOnlyList<PredictedSegment>? _approachRoute;
    private CelestialBody? _approachTarget;
    private FlightSimulator? _approachFlight;
    private ApproachEstimate? _approach;
    internal ApproachEstimate? MapApproach()
    {
        if (Target is null || Target == Sim.CurrentBody
            || Sim.Mode is not (FlightMode.Physics or FlightMode.OnRails)
            || Sim.CurrentBody.IsInsideAtmosphere(Sim.RigidBody.Position)
            || Prediction is not { Count: > 0 } route || route[0].Body != Sim.CurrentBody)
            return null;
        if (!ReferenceEquals(route, _approachRoute) || Target != _approachTarget || Sim != _approachFlight)
        {
            _approachRoute = route;
            _approachTarget = Target;
            _approachFlight = Sim;
            _approach = ClosestApproach.Estimate(route, Target, Sim.Time);
        }
        // Una predicción vieja nunca anuncia una aproximación que ya pasó.
        return _approach is { } value && value.Time >= Sim.Time ? value : null;
    }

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
        _recoveryBagMarks.Clear();
        Vector2 size = GetViewportRect().Size;
        if (!TryDrawLiveGiant(size) && (Sim is null || (!SystemView && !MapMode) || (!DrawSystemBackdrop(size) && !DrawMapBackdrop(size))))
            DrawRect(new Rect2(Vector2.Zero, size), SkyColor);

        if (Sim is null)
        {
            return;
        }

        ObserveWaterContact();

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
        double altitude = System.Math.Max(Sim.Altitude, 0.0);
        double scale = size.Y * 0.45 / System.Math.Max(altitude + 14.0, 14.0) * Zoom;
        scale = System.Math.Clamp(scale, 0.00002, 400.0);

        // Se recuerda el marco exacto del dibujo: la inversa de pantalla a mundo
        // tiene que usar estos mismos numeros, no una copia de la formula.
        _flightCenter = center;
        _flightScale = scale;
        _flightReference = ship;
        _hasFlightFrame = true;

        DrawAtmosphereTint(body, scale, size);
        DrawTerrain(body, ship, center, scale);
        ObserveLaunchSite(Sim);
        DrawLaunchPlatform(ship, center, scale);
        PaintWaterSpray(body, ship, center, scale);
        DrawVessel(Sim, ship, center, scale);
        PaintWetHullLine(body, ship, center, scale);
        DrawDebris(Sim, ship, center, scale, size);
        DrawCrew(Sim, ship, center, scale);

        // Las demas naves de la flota, atenuadas: la activa manda.
        if (Fleet is not null)
        {
            foreach (FlightSimulator other in Fleet)
            {
                if (!ReferenceEquals(other, Sim) && other.CurrentBody == Sim.CurrentBody)
                {
                    DrawVessel(other, ship, center, scale, new Color(1f, 1f, 1f, 0.55f));
                    DrawDebris(other, ship, center, scale, size);
                }
            }
        }
    }

    private void DrawStars(Vector2 size)
    {
        // Estrellas fijas generadas con una semilla constante: no parpadean
        // entre fotogramas porque no dependen del tiempo.
        var rng = new RandomNumberGenerator();
        rng.Seed = 0x5F5EED;

        for (int i = 0; i < 160; i++)
        {
            float x = rng.Randf() * size.X;
            float y = rng.Randf() * size.Y;
            float brightness = 0.25f + rng.Randf() * 0.65f;
            float radius = rng.Randf() < 0.9f ? 1.0f : 1.8f;
            DrawCircle(new Vector2(x, y), radius, new Color(brightness, brightness, brightness));
        }
    }

    private void DrawAtmosphereTint(CelestialBody body, double scale, Vector2 size)
    {
        double density = body.AtmosphericDensity(System.Math.Max(Sim.AltitudeAboveSeaLevel, 0.0));
        double surface = body.Atmosphere?.SurfaceDensity ?? 0.0;
        if (density <= 0 || surface <= 0)
        {
            return;
        }

        float alpha = (float)System.Math.Clamp(density / surface * 0.35, 0.0, 0.35);
        DrawRect(new Rect2(Vector2.Zero, size), new Color(0.20f, 0.45f, 0.90f, alpha));
    }

    private void DrawTerrain(CelestialBody body, Vec2d ship, Vector2 center, double scale)
    {
        // Si la superficie no entra en pantalla, no hay nada que dibujar.
        double altitude = System.Math.Max(Sim.Altitude, 0.0);
        if (altitude * scale > GetViewportRect().Size.Y * 3.0)
        {
            return;
        }

        double shipAngle = ship.AngleRadians;
        double halfWidthMeters = GetViewportRect().Size.X / (2.0 * scale);
        double span = System.Math.Min(System.Math.PI, halfWidthMeters / body.Radius * 1.25 + 0.002);

        const int samples = 220;

        // La geometria sale de SampleSurface: la misma cuenta que prueba
        // `--mar-test`, sin pasar por pantalla.
        SurfaceProfile profile = SampleSurface(Sim.World, body, shipAngle, span, samples);

        var surface = new Vector2[samples];
        for (int i = 0; i < samples; i++)
        {
            surface[i] = ToScreen(
                Vec2d.FromAngle(profile.Angles[i], profile.GroundRadius[i]),
                ship, center, scale, shipAngle);
        }

        // Cierre del poligono por debajo, para rellenar el suelo solido.
        double closure = ClosureRadius(body);
        var polygon = new Vector2[samples + 2];
        System.Array.Copy(surface, polygon, samples);
        polygon[samples] = ToScreen(Vec2d.FromAngle(shipAngle + span, closure), ship, center, scale, shipAngle);
        polygon[samples + 1] = ToScreen(Vec2d.FromAngle(shipAngle - span, closure), ship, center, scale, shipAngle);

        Vector2[]? water = null;
        if (profile.WaterRadius is double waterRadius)
        {
            water = new Vector2[samples + 2];

            for (int i = 0; i < samples; i++)
            {
                water[i] = ToScreen(Vec2d.FromAngle(profile.Angles[i], waterRadius), ship, center, scale, shipAngle);
            }

            water[samples] = ToScreen(Vec2d.FromAngle(shipAngle + span, closure), ship, center, scale, shipAngle);
            water[samples + 1] = ToScreen(Vec2d.FromAngle(shipAngle - span, closure), ship, center, scale, shipAngle);
        }

        // El orden importa y vive en SurfaceOrder: el mar va primero, como un
        // sector de disco hasta la cota del agua, y el terreno se pinta despues,
        // asi lo tapa donde esta mas alto y donde queda por debajo se ve el azul.
        // Ese orden evita recortar poligonos a mano; si se invierte, el agua tapa
        // el suelo. Lo fija la prueba `--mar-test`.
        foreach (SurfaceLayer layer in SurfaceOrder)
        {
            switch (layer)
            {
                case SurfaceLayer.Water when water is not null && profile.WaterRadius is double seaRadius:
                    PaintWater(water, body, ship, center, scale, seaRadius, closure);
                    break;
                case SurfaceLayer.Ground:
                    DrawColoredPolygon(polygon, GroundColor);
                    break;
            }
        }

        DrawPolyline(surface, SurfaceColor, 2.0f, true);
    }

    // -----------------------------------------------------------------------
    // Superficie: geometria y orden de las capas
    // -----------------------------------------------------------------------

    /// <summary>Capa de superficie de la vista de vuelo.</summary>
    internal enum SurfaceLayer
    {
        /// <summary>Mar, como sector de disco hasta la cota del agua.</summary>
        Water,

        /// <summary>Terreno solido; se pinta despues y tapa el agua donde esta mas alto.</summary>
        Ground,
    }

    private static readonly SurfaceLayer[] SurfaceLayerOrder =
    {
        SurfaceLayer.Water,
        SurfaceLayer.Ground,
    };

    /// <summary>
    /// Orden en que <see cref="DrawTerrain"/> pinta las capas de superficie, y la
    /// unica fuente de ese orden: el dibujo lo recorre en vez de llamar a las dos
    /// capas por separado. Si el mar dejara de ir primero, el agua taparia el
    /// suelo. Lo fija `--mar-test`.
    /// </summary>
    internal static IReadOnlyList<SurfaceLayer> SurfaceOrder => SurfaceLayerOrder;

    /// <summary>
    /// Cota del mar en metros desde el centro del cuerpo: radio mas nivel del
    /// mar. Es el radio del sector de agua, o null si el cuerpo no tiene mar.
    /// </summary>
    internal static double? WaterRadius(CelestialBody body)
        => body.SeaLevel is double level ? body.Radius + level : null;

    /// <summary>
    /// Radio del cierre inferior de los poligonos de superficie. El suelo solido
    /// se rellena desde la superficie hasta aca, por debajo del mar y del terreno.
    /// </summary>
    internal static double ClosureRadius(CelestialBody body) => body.Radius * 0.9;

    /// <summary>
    /// Geometria de la superficie de la vista de vuelo, en metros desde el
    /// centro del cuerpo. Una muestra por vertice, con el mismo angulo para el
    /// terreno y el agua, que es lo que hace comparable a las dos capas.
    /// </summary>
    internal sealed class SurfaceProfile
    {
        internal SurfaceProfile(double[] angles, double[] groundRadius, double? waterRadius)
        {
            Angles = angles;
            GroundRadius = groundRadius;
            WaterRadius = waterRadius;
        }

        /// <summary>Angulo de cada muestra, en radianes.</summary>
        internal IReadOnlyList<double> Angles { get; }

        /// <summary>Radio del terreno en cada muestra: radio del cuerpo mas altura.</summary>
        internal IReadOnlyList<double> GroundRadius { get; }

        /// <summary>Cota del agua, igual para todas las muestras; null sin mar.</summary>
        internal double? WaterRadius { get; }
    }

    /// <summary>
    /// Muestrea el arco visible con la misma cuenta que usa el dibujo.
    ///
    /// Las alturas salen de un tramo generado a demanda. El paso se deriva del
    /// ancho visible: es la separacion entre vertices cuantizada a una potencia
    /// de dos menor o igual, asi que el tramo muestrea al menos tan fino como la
    /// polilinea y la interpolacion del tramo nunca empeora el dibujo. Cuantizar
    /// hacia abajo deja el paso estable ante cambios chicos de zoom (menos tramos
    /// distintos en el cache) a costa de, como maximo, el doble de muestras por
    /// tramo.
    ///
    /// No dibuja nada: por eso `--mar-test` puede comprobar el orden del mar y la
    /// cota del agua sin una ventana ni un solo pixel.
    /// </summary>
    internal static SurfaceProfile SampleSurface(
        SolarSystem system,
        CelestialBody body,
        double shipAngle,
        double span,
        int samples)
    {
        double window = 2.0 * span;
        TerrainChunk chunk = system.GetTerrainChunk(body, shipAngle, window, ChunkStep(window, samples));

        var angles = new double[samples];
        var ground = new double[samples];

        for (int i = 0; i < samples; i++)
        {
            double t = i / (double)(samples - 1);
            double angle = shipAngle - span + 2.0 * span * t;
            angles[i] = angle;
            ground[i] = body.Radius + chunk.HeightAt(angle);
        }

        return new SurfaceProfile(angles, ground, WaterRadius(body));
    }

    /// <summary>
    /// Dibuja una nave. Se le pasa el simulador para poder dibujar tambien las
    /// otras naves de la flota, expresadas en el marco de la nave de referencia.
    /// </summary>
    private void DrawVessel(
        FlightSimulator simulator,
        Vec2d reference,
        Vector2 center,
        double scale,
        Color? tint = null)
    {
        Ors.Core.Physics.RigidBody2D body = simulator.RigidBody;
        double referenceAngle = reference.AngleRadians;
        double cos = System.Math.Cos(body.Angle);
        double sin = System.Math.Sin(body.Angle);
        Vec2d com = body.LocalCenterOfMass;

        // Las marcas son del dibujo de la nave activa: las otras naves de la
        // flota recorren el mismo camino y no deben pisar lo que ve el jugador de
        // su propia nave.
        bool active = ReferenceEquals(simulator, Sim);
        bool shrunk = false;
        long nozzleStarted = active && MeasureFlightNozzleFinish ? System.Diagnostics.Stopwatch.GetTimestamp() : 0;

        if (active)
        {
            _flightNozzleWorkTicks = 0;
            BeginRecoveryClusterPass(simulator);
            _partMarks.Clear();
            _vesselDots.Clear();
        }

        if (active)
            DrawFlightExhaust(simulator, reference, center, scale, referenceAngle);

        RecoverySunLight? exhaustSun = null;
        bool exhaustFuel = active && ShowFlightNozzleFinish && simulator.Vessel.HasReachableFuel;
        foreach (PartInstance part in simulator.Vessel.Parts)
        {
            if (!part.Attached)
            {
                continue;
            }

            double w = part.Definition.Width;
            double h = part.Definition.Height;
            if (part.Rotation % 2 == 1)
            {
                (w, h) = (h, w);
            }

            var corners = new Vector2[4];
            var local = new[]
            {
                new Vec2d(part.GridX, part.GridY),
                new Vec2d(part.GridX + w, part.GridY),
                new Vec2d(part.GridX + w, part.GridY + h),
                new Vec2d(part.GridX, part.GridY + h),
            };

            for (int i = 0; i < 4; i++)
            {
                // Punto local -> desplazamiento respecto del centro de masa
                // -> giro de la nave -> mundo.
                Vec2d fromCom = local[i] - com;
                var rotated = new Vec2d(
                    fromCom.X * cos - fromCom.Y * sin,
                    fromCom.X * sin + fromCom.Y * cos);

                corners[i] = ToScreen(body.Position + rotated, reference, center, scale, referenceAngle);
            }

            Color color = PartColorOf(part);

            // Una pieza que en pantalla no llega a un pixel no se le entrega al
            // triangulador: ver MinPartSidePixels. La nave no desaparece, se
            // pinta como punto unas lineas mas abajo.
            float shortSide = ShortSideOf(corners);
            if (shortSide < MinPartSidePixels)
            {
                shrunk = true;
                continue;
            }

            if (active && ShowRecoveryArt && part.ParachuteDeployed)
            {
                if (part.Definition.Id == CentralRecoveryModule.Id)
                    DrawRecoveryCluster(simulator, part, corners, reference, center, scale, referenceAngle);
                else
                    DrawRecoveryCanopy(simulator, part, corners, reference, center, scale, referenceAngle);
            }
            RecoverySunLight? moduleSun = active && ShowRecoveryArt && IsCentralRecoveryAssembly(simulator.Vessel, part)
                ? ClusterSun(simulator, reference, center, scale, referenceAngle) : null;
            // El paquete integrado se representa en la silueta de la
            // cápsula, pero conserva aquí su marca de pieza seleccionable.
            if (!(ShowRecoveryArt && DrawFlushCentralPackage(simulator.Vessel, part)))
            {
                PartInstance? flushPack = FlushCentralPackForCabin(simulator.Vessel, part);
                Color? capPaint = flushPack?.CustomColor is not null ? PartColorOf(flushPack) : null;
                if (!DrawRecoveryProfile(part, corners, tint ?? Colors.White, moduleSun,
                    flushPack is not null, capPaint))
                    DrawColoredPolygon(corners, color);
                else
                {
                    Color flange = moduleSun is RecoverySunLight sun
                        ? SolarTint(sun, Vector2.Up) * (tint ?? Colors.White) : tint ?? Colors.White;
                    DrawRecoveryMount(simulator.Vessel, part, corners, flange);
                }
            }
            if (active && ShowFlightNozzleFinish && part.IsEngine && shortSide >= 13f)
            {
                long work = nozzleStarted != 0 ? System.Diagnostics.Stopwatch.GetTimestamp() : 0;
                exhaustSun ??= ClusterSun(simulator, reference, center, scale, referenceAngle);
                DrawFlightNozzleFinish(part, corners, color, simulator, exhaustFuel, exhaustSun.Value);
                if (work != 0) _flightNozzleWorkTicks += System.Diagnostics.Stopwatch.GetTimestamp() - work;
            }
            DrawRecoveryFloatBags(simulator, part, corners, active, tint ?? Colors.White);

            if (active)
            {
                _partMarks.Add(new PartMark(part.Id, color, corners));
            }
        }

        // Marcador del centro de masa: ayuda a entender por que la nave gira.
        Vector2 comScreen = ToScreen(body.Position, reference, center, scale, referenceAngle);
        DrawCircle(comScreen, 2.0f, ShipColor);

        if (shrunk)
        {
            // La nave entera ocupa menos que un pixel: se dibuja un punto del
            // color con el que se pinta la nave. Es un circulo, no un poligono,
            // asi que no pasa por el triangulador y no puede fallar.
            Color dotColor = tint ?? ShipColor;
            DrawCircle(comScreen, VesselDotPixels, dotColor);

            if (active)
            {
                _vesselDots.Add(new VesselDot(comScreen, VesselDotPixels, dotColor));
            }
        }
        if (nozzleStarted != 0)
        {
            FlightNozzleVesselMicroseconds = System.Diagnostics.Stopwatch.GetElapsedTime(nozzleStarted).TotalMicroseconds;
            FlightNozzleWorkMicroseconds = _flightNozzleWorkTicks * (1_000_000.0 / System.Diagnostics.Stopwatch.Frequency);
            FlightNozzleMeasurementSerial++;
        }
    }

    /// <summary>
    /// Dibuja al tripulante que esta afuera. Es una figura chica y clara: en el
    /// vacio, un punto apenas visible no se distingue de una estrella.
    ///
    /// La figura muestra su actitud con un tramo corto que sale del cuerpo y
    /// apunta hacia donde mira. <see cref="CrewMember.Angle"/> es absoluto, en el
    /// mundo, mientras que el marco del dibujo esta girado por la vertical local
    /// del punto de referencia; por eso la marca no se calcula en pantalla: se
    /// arma como un punto del mundo por delante del tripulante y la proyecta
    /// <see cref="ToScreen"/>, que es la que resta la rotacion del marco, igual
    /// que las piezas en <see cref="DrawVessel"/>. Restarla tambien aca la
    /// restaria dos veces y la marca giraria junto con la nave.
    /// </summary>
    private void DrawCrew(FlightSimulator simulator, Vec2d reference, Vector2 center, double scale)
    {
        CrewMember? outside = CrewRoster.Of(simulator.Vessel).Outside;

        if (outside is null || outside.State != CrewState.OnEva)
        {
            return;
        }

        double referenceAngle = reference.AngleRadians;
        Vector2 point = ToScreen(outside.Position, reference, center, scale, referenceAngle);
        var suitColor = new Color(0.98f, 0.86f, 0.60f);

        // La actitud se dibuja antes que el cuerpo, para que el disco tape el
        // arranque del tramo. La longitud se pide en pixeles y se lleva a metros
        // con la escala del cuadro: la marca mide lo mismo de cerca y de lejos.
        // La direccion sale de Vec2d.FromAngle(outside.Angle), la misma
        // convencion antihoraria de AngularVelocity, sin ningun cambio de signo.
        const double markPixels = 10.0;
        Vec2d markTip = outside.Position + Vec2d.FromAngle(outside.Angle) * (markPixels / scale);
        DrawLine(point, ToScreen(markTip, reference, center, scale, referenceAngle), suitColor, 2.0f, true);

        DrawCircle(point, 4.0f, suitColor);
        DrawCircle(point, 6.5f, new Color(0.98f, 0.86f, 0.60f, 0.30f));
    }

    /// <summary>
    /// Dibuja los escombros que se desprendieron de una nave.
    ///
    /// Son restos, no una nave: se dibujan apagados, sin marcador de centro de
    /// masa y sin responder a los controles. Cada escombro tiene su propio
    /// cuerpo, asi que se dibuja centrado en su posicion y girado por su angulo.
    /// </summary>
    private void DrawDebris(FlightSimulator simulator, Vec2d reference, Vector2 center, double scale, Vector2 size)
    {
        double referenceAngle = reference.AngleRadians;

        foreach (Debris debris in simulator.Debris)
        {
            PartInstance part = debris.Part;
            Ors.Core.Physics.RigidBody2D body = debris.Body;

            double w = part.Definition.Width;
            double h = part.Definition.Height;
            if (part.Rotation % 2 == 1)
            {
                (w, h) = (h, w);
            }

            if (!TryDebrisProjection(body.Position, body.Angle, w, h, reference, referenceAngle,
                    center, scale, size, out Vector2[]? corners))
            {
                ObserveDebrisPrecisionWitness(body.Position, body.Angle, w, h, reference, referenceAngle, center, scale, size);
                continue;
            }

            Color color = PartColorOf(part);
            DrawColoredPolygon(corners!, new Color(color.R * 0.6f, color.G * 0.6f, color.B * 0.6f, 0.85f));
        }
    }

    /// <summary>
    /// Color con el que se pinta una pieza: el propio de la instancia, o el del
    /// catalogo si no tiene. La regla vive en <see cref="PartColors.Of"/>, la
    /// misma que usa el editor, para que una pieza pintada en el editor salga
    /// pintada igual en el vuelo.
    /// </summary>
    private static Color PartColorOf(PartInstance part) => PartColors.Of(part);

    /// <summary>
    /// Lado menor, en pixeles, de un cuadrilatero de pantalla escrito en el orden
    /// de <see cref="DrawVessel"/>: 0-1 es un lado y 0-3 el otro. Es la cuenta
    /// que decide si el poligono se le puede entregar al motor; ver
    /// <see cref="MinPartSidePixels"/>.
    /// </summary>
    internal static float ShortSideOf(Vector2[] quad)
    {
        float along = (quad[1] - quad[0]).Length();
        float across = (quad[3] - quad[0]).Length();
        return Mathf.Min(along, across);
    }

    // -----------------------------------------------------------------------
    // Vista del sistema
    // -----------------------------------------------------------------------

    /// <summary>
    /// Dibuja el nivel actual del sistema: el cuerpo donde estas y sus hijos
    /// directos, con sus orbitas. En orbita terrestre se ve Tierra y Luna; en
    /// orbita heliocentrica, todos los planetas.
    ///
    /// Las posiciones son reales; los tamanios son esquematicos, porque en un
    /// cuadro de 10^11 metros el Sol y un asteroide no comparten escala.
    /// </summary>
    private void DrawSystemView(Vector2 size)
    {
        var frame = GetSystemFrame(size);
        LastDrawnSystemFocus = frame.Focus.CodeName;
        _lastDrawnSystemOrbits.Clear();
        _lastSystemOrbitStart.Clear();
        Vector2 center = SystemCenter(size);
        var overview = GetSystemOverviewScale(frame, size);

        // Orbitas de los hijos directos, congeladas respecto del padre. El
        // recorrido sale de la consulta del mundo y no del orden de insercion:
        // asi un hijo nunca se dibuja antes que su padre, aunque el sistema se
        // haya armado al reves. Entre hermanos la consulta conserva el orden de
        // declaracion (ver SolarSystem.BodiesByDepth), asi que el dibujo queda
        // igual que antes.
        Vector2[]? highlighted = null;
        CelestialBody? highlightedBody = null;
        var markers = UseSystemChartOrbitStyle ? GetSystemMarkers(size) : null;
        Rect2[] orbitLabels = markers is null ? System.Array.Empty<Rect2>() : new Rect2[markers.Count];
        if (markers is not null)
            for (int i = 0; i < markers.Count; i++) orbitLabels[i] = markers[i].Label.Grow(3f);
        foreach (CelestialBody body in Sim.World.BodiesByDepth())
        {
            if (!IsChildInSystemChart(body, frame.Focus) || body.Orbit is null || body.Orbit.Period <= 0)
            {
                continue;
            }

            const int samples = 128;
            var points = new Vector2[samples + 1];

            for (int i = 0; i < samples; i++)
                points[i] = ProjectSystem(SystemChartOrbitPoint(body, (double)i / samples), center, frame, overview);

            points[samples] = points[0];
            bool highlight = SystemExplorerEnabled && body == SystemGuideSelection;
            if (UseSystemChartOrbitStyle)
            {
                if (highlight)
                {
                    highlighted = points;
                    highlightedBody = body;
                }
                else PaintSystemChartOrbit(points, body, selected: false, orbitLabels);
            }
            else if (SystemExplorerEnabled && SystemChartDepthEnabled)
            {
                if (highlight) highlighted = points;
                else DrawPolyline(points, new Color(.31f, .41f, .56f, .44f), 1f, true);
            }
            else
            {
                DrawPolyline(points, highlight ? new Color(.49f, .72f, .92f, .82f)
                    : new Color(.32f, .42f, .58f, .52f), highlight ? 1.6f : 1f, true);
            }
            _lastDrawnSystemOrbits.Add(body.CodeName);
            _lastSystemOrbitStart[body.CodeName] = points[0];
        }

        // La traza activa se dibuja encima del resto, pero debajo de cuerpos y rótulos.
        if (highlighted is not null)
        {
            if (highlightedBody is not null)
                PaintSystemChartOrbit(highlighted, highlightedBody, selected: true, orbitLabels);
            else DrawPolyline(highlighted, new Color(.51f, .75f, .95f, .92f), 1.7f, true);
        }

        PaintSystemFlightRoute(size, center, frame, overview);

        // Cuerpos, en el mismo orden que las orbitas: la consulta pone al padre
        // antes que al hijo y deja a los hermanos en el orden en que se declararon.
        foreach (CelestialBody body in Sim.World.BodiesByDepth())
        {
            bool isFocus = body == frame.Focus;
            bool isChild = IsChildInSystemChart(body, frame.Focus);

            if (!isFocus && !isChild)
            {
                continue;
            }

            Vector2 point = ProjectSystem(SystemChartPosition(body, frame), center, frame, overview);
            float radius = SystemExplorerEnabled ? SystemDiscRadius(body, frame, size, overview) : SystemMapFrame.PixelRadius(body);

            // Los anillos van antes del disco para que el cuerpo los tape en el
            // centro: son datos del nucleo y hasta ahora no los dibujaba nadie.
            if (Features.HasRing(body.CodeName))
            {
                PlanetRing? ring = Features.RingFor(body.CodeName);

                if (ring is not null)
                {
                    float inner = radius * (float)(ring.InnerRadius / body.Radius);
                    float outer = radius * (float)(ring.OuterRadius / body.Radius);
                    if (isFocus && overview is { } chartScale)
                    {
                        inner = (float)SystemRadiusOnChart(ring.InnerRadius, chartScale);
                        outer = (float)SystemRadiusOnChart(ring.OuterRadius, chartScale);
                        if (SystemChartCameraActive)
                        {
                            inner *= SystemChartCameraZoom;
                            outer *= SystemChartCameraZoom;
                        }
                    }
                    var ringColor = new Color(ring.Color.R, ring.Color.G, ring.Color.B, (float)ring.Opacity * (SystemExplorerEnabled ? .64f : 1f));
                    if (SystemChartCameraActive)
                    {
                        DrawSetTransform(point, 0, new Vector2(1f, SystemChartInclinationY));
                        DrawArc(Vector2.Zero, (inner + outer) * 0.5f, 0, Mathf.Tau, 48, ringColor,
                            System.Math.Max(1f, outer - inner), true);
                        DrawSetTransform(Vector2.Zero);
                    }
                    else
                    {
                        DrawArc(point, (inner + outer) * 0.5f, 0, Mathf.Tau, 48, ringColor,
                            System.Math.Max(1f, outer - inner), true);
                    }
                }
            }

            if (SystemExplorerEnabled)
                PaintSystemDisc(body, point, radius, isFocus);
            else
                DrawMapBodyDisc(body, point, radius, size);

            // La capa de nubes se dibuja como un anillo de borde y no como un
            // disco: un disco relleno taparia el planeta, y aca no hay texturas
            // para imitar el sprite frontal de la referencia. El borde marca la
            // altura de la capa sobre la superficie, con un minimo en pixeles
            // para que a escala de mapa no se pierda (ver mas abajo).
            //
            // La cobertura es densidad, no oclusion: con cobertura parcial solo
            // se insinua un halo; el disco relleno queda reservado al caso en
            // que la capa cubre el planeta entero.
            if (!SystemExplorerEnabled && Features.HasClouds(body.CodeName))
            {
                CloudLayer? layer = Features.CloudsFor(body.CodeName);

                if (layer is not null)
                {
                    // Separacion radial de la capa respecto del limbo, en
                    // pixeles. La escala de tamanios del mapa es esquematica
                    // (ver SystemMapFrame.PixelRadius): con la Tierra dibujada
                    // en 16 px, los 3000 m de la capa en Normal sobre 6371 km de
                    // radio dan 0.0075 px y el halo queda pegado al limbo. Por
                    // eso el desplazamiento se dibuja con un piso: 2.5 px dejan el
                    // borde interno de la pasada ancha -3 px de grosor, centrada
                    // en el anillo- a 1 px del disco, que es lo que hace leer la
                    // capa como una capa aparte.
                    //
                    // Se toma el maximo y no el piso a secas para que la altura
                    // fisica mande cuando el cuerpo se dibuje mas grande: recien
                    // a unos 5300 px de radio la capa real supera esos 2.5 px.
                    // La decision es de dibujo, no de fisica: ni el modelo ni el
                    // valor de altura cambian.
                    const float minCloudOffsetPixels = 2.5f;
                    float cloudOffset = Mathf.Max(
                        radius * (float)(layer.Height / body.Radius),
                        minCloudOffsetPixels);
                    float cloudRadius = radius + cloudOffset;
                    float opacity = (float)layer.Opacity;
                    float coverage = (float)layer.Coverage;

                    if (coverage >= 1.0f)
                    {
                        DrawCircle(point, cloudRadius, new Color(1.0f, 1.0f, 1.0f, opacity));
                    }

                    // Una pasada ancha y tenue lleva la cobertura; la pasada
                    // fina y plena dibuja el borde de la capa.
                    DrawArc(point, cloudRadius, 0, Mathf.Tau, 48, new Color(1.0f, 1.0f, 1.0f, opacity * coverage), 3.0f, true);
                    DrawArc(point, cloudRadius, 0, Mathf.Tau, 48, new Color(1.0f, 1.0f, 1.0f, opacity), 1.5f, true);
                }
            }

            if (isFocus && !SystemExplorerEnabled)
            {
                DrawArc(point, radius + 4.0f, 0, Mathf.Tau, 32, new Color(1, 1, 1, 0.85f), 1.5f, true);
            }

            if (!SystemReferenceChartActive && body == Target)
            {
                DrawArc(point, radius + 6.0f, 0, Mathf.Tau, 32, TargetColor, 2.0f, true);
            }
        }

        if (SystemExplorerEnabled) PaintSystemGuides(markers ?? GetSystemMarkers(size));
        if (SystemReferenceChartActive) return; // Las naves no comparten las órbitas de referencia.

        // Naves: la flota entera, no solo la activa. El item 440 encontro que la
        // vista del sistema dibujaba una sola nave: con dos naves en vuelo, la
        // otra existia en el mundo y no aparecia aca. La proyeccion es la del
        // sistema (ejes del mundo, sin rotar) y la marca es la misma del mapa.
        Vec2d shipAbsolute = Sim.CurrentBody.SolarSystemPosition(Sim.Time) + Sim.RigidBody.Position;
        double chartLimit = IsInnerSystemFocus(frame.Focus) && overview is { } interior ? interior.Edge : double.PositiveInfinity;
        Vector2 shipPoint = DrawFleetMarkers(
            frame.Center,
            relative => ProjectSystem(relative, center, frame, overview),
            shipAbsolute, maximumChartDistance: chartLimit);

        Vec2d velocityTip = shipAbsolute
                            + Sim.RigidBody.Velocity.Normalized * System.Math.Max(Sim.RigidBody.Position.Magnitude * 0.02, 1.0);

        if (double.IsFinite(chartLimit) && (shipAbsolute - frame.Center).Magnitude > chartLimit) return;
        if (SystemExplorerEnabled)
        {
            PaintSystemFlightVectors(size, center, frame, overview, shipAbsolute - frame.Center, shipPoint);
            return;
        }
        DrawLine(
            shipPoint,
            ProjectSystem(velocityTip - frame.Center, center, frame, overview),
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
            Vec2d relative = Target.PositionRelativeTo(body, Sim.Time);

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

        AddWarpTransitionLabel(disc, size);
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
        BeginObjectiveSlotFrame(size);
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
            if (ReadableOrbitalMap && MapApproach() is { } approach)
                DrawApproachMark(approach, Target, center, mapScale, size);
        }

        if (Transfer is not null)
        {
            DrawOrbit(Transfer.TransferOrbit, center, mapScale, TransferColor, Sim.Time);
        }

        if (ReadableOrbitalMap && ShowOrbitalApsides && MapApsides(orbit, body.Radius) is { } apsides)
        {
            DrawApsisMark(apsides.Pe, disc, size, false);
            DrawApsisMark(apsides.Ap, disc, size, true);
            if (MapApsides(Node?.ResultingOrbit, body.Radius) is { } forecast)
                DrawApsisMark(forecast.Pe, disc, size, false, preview: true);
        }

        DrawWarpTransition(disc, size);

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
        bool focusedOrbitalMarker = false, double maximumChartDistance = double.PositiveInfinity)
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
                Vec2d relative = absolute - origin;
                if (double.IsFinite(maximumChartDistance) && relative.Magnitude > maximumChartDistance) continue;
                Vector2 point = project(relative);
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
        if (!activePlaced && (!double.IsFinite(maximumChartDistance) || (activeAbsolute - origin).Magnitude <= maximumChartDistance))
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
        double span = segment.Duration;
        if (!(span > 0) || !double.IsFinite(span)) return;

        for (int i = 0; i < samples; i++)
        {
            double t = segment.StartTime + span * i / (samples - 1.0);
            Vec2d relative = segment.Body.PositionRelativeTo(Sim.CurrentBody, t) + segment.Orbit.PositionAt(t);
            points[i] = ToScreen(relative, Vec2d.Zero, center, mapScale, 0.0);
        }

        RecordObjectivePath(points);
        var color = MapForecastTraceInk;
        if (ReadableOrbitalMap)
            DrawStyledOrbitalTrace(points, color, PredictedMapPattern);
        else
            DrawPolyline(points, color, 1.5f, true);
        DrawCircle(points[0], 3.0f, new Color(0.55f, 0.78f, 1.0f, 0.9f));
    }

    /// <summary>Marca del nodo: punto de encendido y direccion de la quema.</summary>
    internal const float MapNodeHitRadius = 14f;

    internal Vector2 MapNodeScreenPoint(ManoeuvreNode node, Vector2 size)
    {
        var disk = MapDiscFor(size);
        return ToScreen(node.NodeState.Position, Vec2d.Zero, disk.Center, disk.Scale, 0);
    }

    private void DrawNodeMarker(ManoeuvreNode node, Vector2 center, double mapScale)
    {
        Vector2 point = ToScreen(node.NodeState.Position, Vec2d.Zero, center, mapScale, 0.0);
        if (ReadableOrbitalMap)
        {
            DrawMapNodeReticle(point);
            if (node.ReferenceOrbit.IsClosed && node.Time > Sim.Time)
                DrawArc(point, 11, 0, Mathf.Tau, 24, new Color(1f, .74f, .42f, .65f), 1.2f, true);
        }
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
    private void DrawApproachMark(ApproachEstimate approach, CelestialBody target, Vector2 center, double mapScale, Vector2 size)
    {
        // La trayectoria y las marcas comparten el marco del cuerpo actual
        // evaluado al instante futuro, también para el primer tramo.
        double t = approach.Time;
        Vec2d predicted = approach.Segment.Body.PositionRelativeTo(Sim.CurrentBody, t) + approach.Segment.Orbit.PositionAt(t);
        Vec2d destination = target.PositionRelativeTo(Sim.CurrentBody, t);
        Vector2 a = ToScreen(predicted, Vec2d.Zero, center, mapScale, 0);
        Vector2 b = ToScreen(destination, Vec2d.Zero, center, mapScale, 0);
        var bounds = new Rect2(Vector2.Zero, size).Grow(-8);
        if (!a.IsFinite() || !b.IsFinite() || !bounds.HasPoint(a) || !bounds.HasPoint(b)) return;
        Color ink = new(.75f, .97f, .68f, .92f);
        DrawArc(a, 5, 0, Mathf.Tau, 24, ink, 1.5f, true);
        DrawRect(new Rect2(b - new Vector2(4, 4), new Vector2(8, 8)), ink, false, 1.5f);
        if (a.DistanceSquaredTo(b) > 25) DrawLine(a, b, ink, 1, true);
    }

    private void DrawTarget(CelestialBody target, Vector2 center, double mapScale)
    {
        double now = Sim.Time;
        Vec2d relative = target.PositionRelativeTo(Sim.CurrentBody, now);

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

        RecordObjectivePath(points);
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
