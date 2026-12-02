using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Banda casi parabolica: estados cuya excentricidad cae a pocos ulps de 1.
/// En esa banda la anomalia verdadera no puede resolver <c>1 + e*cos(v)</c>
/// cerca de la asintota, la conica no pasa por el punto de encendido y la
/// propagacion devuelve NaN. El nodo de maniobra dibuja la orbita resultante
/// en el mapa, asi que esos estados se rechazan en lugar de propagarse.
/// </summary>
public class BandaParabolicaTests
{
    private const double EarthMu = 9.8 * 314_970.0 * 314_970.0;
    private const double ParkingRadius = 314_970.0 + 100_000.0;

    private static ConicOrbit Parking => ConicOrbit.Circular(ParkingRadius, EarthMu);

    /// <summary>
    /// El caso del defecto: frenar la componente prograde hasta 1 mm/s y
    /// empujar 100 km/s hacia adentro deja e = 1 + 8,9e-16. Antes de la guarda
    /// el nodo tenia orbita resultante con PositionAt(0) y VelocityAt(0) en NaN.
    /// </summary>
    [Fact]
    public void NodoEnLaBandaCasiParabolica_NoProduceOrbitaResultante()
    {
        var orbit = Parking;
        double speed = orbit.VelocityAt(0).Magnitude;

        var node = new ManoeuvreNode(orbit, 0, -(speed - 1e-6), -100_000);

        // El estado en el instante de la quema sigue siendo finito: el HUD
        // puede mostrar el nodo aunque no haya conica resultante.
        Assert.True(MathUtil.IsFinite(node.NodeState.Velocity),
            $"estado en la quema {node.NodeState.Velocity}");
        Assert.Null(node.ResultingOrbit);
    }

    /// <summary>
    /// Una parabola exacta es el limite de la banda: la velocidad de escape
    /// justa deja la energia en cero salvo redondeo, e = 1 y la anomalia media
    /// sale infinita menos infinita. No es un estado que el motor pueda propagar.
    /// </summary>
    [Fact]
    public void EstadoParabolicoExacto_NoProduceOrbita()
    {
        var estado = new OrbitalState(
            0,
            new Vec2d(ParkingRadius, 0),
            new Vec2d(0, KeplerSolver.EscapeVelocity(EarthMu, ParkingRadius)));

        Assert.Null(ConicOrbit.TryCreate(estado, EarthMu));
    }

    /// <summary>
    /// Justo afuera de la banda la conica sigue siendo representable: un escape
    /// apenas por encima de la velocidad de escape (e = 1 + 4e-6) se propaga y
    /// pasa por el punto de encendido. La guarda no puede llevarse esto puesto.
    /// </summary>
    [Fact]
    public void EscapeApenasFueraDeLaBanda_SePropagaPorElPuntoDeEncendido()
    {
        double escape = KeplerSolver.EscapeVelocity(EarthMu, ParkingRadius);
        var estado = new OrbitalState(0, new Vec2d(ParkingRadius, 0), new Vec2d(0, escape * (1.0 + 1e-6)));

        var orbit = ConicOrbit.TryCreate(estado, EarthMu);

        Assert.NotNull(orbit);
        Assert.True(orbit!.IsEscaping);
        Assert.True(orbit.Eccentricity - 1.0 > 1e-9, $"e-1={orbit.Eccentricity - 1.0:E3}");

        Vec2d posicion = orbit.PositionAt(0);
        Vec2d velocidad = orbit.VelocityAt(0);
        Assert.True(MathUtil.IsFinite(posicion), $"posicion {posicion}");
        Assert.True(MathUtil.IsFinite(velocidad), $"velocidad {velocidad}");
        Assert.True(posicion.IsApproximately(estado.Position, 0.01), $"{posicion} vs {estado.Position}");
        Assert.True(velocidad.IsApproximately(estado.Velocity, 0.01), $"{velocidad} vs {estado.Velocity}");
    }

    /// <summary>
    /// La guarda de la banda es simetrica: rechaza la parabola y su entorno, no
    /// cualquier excentricidad menor que uno. Una orbita cerrada de referencia
    /// (e = 0,2 en el periapsis) tiene que seguir produciendo conica, con
    /// apoapsis y periapsis finitos: el apoapsis esta en 1,5 radio de periapsis
    /// y el semieje mayor en 1,25.
    /// </summary>
    [Fact]
    public void OrbitaCerradaE02_SeCreaConApoapsisYPeriapsisCoherentes()
    {
        double velocidadPeriapsis = KeplerSolver.CircularVelocity(EarthMu, ParkingRadius)
                                    * System.Math.Sqrt(1.0 + 0.2);
        var estado = new OrbitalState(
            0,
            new Vec2d(ParkingRadius, 0),
            new Vec2d(0, velocidadPeriapsis));

        var orbit = ConicOrbit.TryCreate(estado, EarthMu);

        Assert.True(orbit is not null, "e=0,2: la orbita cerrada no se creo");
        ConicOrbit cerrada = orbit!;
        Assert.True(System.Math.Abs(cerrada.Eccentricity - 0.2) < 1e-9,
            $"e=0,2: excentricidad {cerrada.Eccentricity:0.######}");
        Assert.True(double.IsFinite(cerrada.Periapsis) && double.IsFinite(cerrada.Apoapsis),
            $"e=0,2: periapsis {cerrada.Periapsis:0.###e3} apoapsis {cerrada.Apoapsis:0.###e3}");
        Assert.True(System.Math.Abs(cerrada.Periapsis - ParkingRadius) < 1.0,
            $"e=0,2: periapsis {cerrada.Periapsis:0.###e3} vs {ParkingRadius:0.###e3}");
        Assert.True(System.Math.Abs(cerrada.Apoapsis - 1.5 * ParkingRadius) < 1.0,
            $"e=0,2: apoapsis {cerrada.Apoapsis:0.###e3} vs {1.5 * ParkingRadius:0.###e3}");
        Assert.True(cerrada.IsClosed && cerrada.Period > 0.0,
            $"e=0,2: cerrada={cerrada.IsClosed} periodo {cerrada.Period:0.##}s");
    }
    /// <summary>
    /// desde la orbita de aparcamiento con e - 1 = 5e-10 cae dentro de la banda
    /// y se rechaza; con e - 1 = 2e-9 queda afuera, la conica existe y pasa por
    /// el punto de encendido con 0,051 m de error, muy por debajo del metro. La
    /// razon que da el comentario de <see cref="ConicOrbit.TryCreate"/> se
    /// reproduce: con 4,0e-12 de exceso el error es 27,6 m, asi que una banda de
    /// 1e-12 dejaria pasar estados que erran el encendido por decenas de metros.
    /// </summary>
    [Fact]
    public void PisoDeLaBanda_RechazaJustoPorDebajoYAceptaJustoPorEncima()
    {
        var orbit = Parking;
        double speed = orbit.VelocityAt(0).Magnitude;

        var dentro = new ManoeuvreNode(orbit, 0, SpeedForExcess(5e-10) - speed, 0);
        var fuera = new ManoeuvreNode(orbit, 0, SpeedForExcess(2e-9) - speed, 0);

        Assert.Null(dentro.ResultingOrbit);

        var conica = fuera.ResultingOrbit;
        Assert.NotNull(conica);
        Assert.True(conica!.Eccentricity - 1.0 > 1e-9, $"e-1={conica.Eccentricity - 1.0:E3}");

        Vec2d posicion = conica.PositionAt(0);
        Assert.True(MathUtil.IsFinite(posicion), $"posicion {posicion}");
        double error = (posicion - fuera.NodeState.Position).Magnitude;
        Assert.True(error < 1.0, $"error en el punto de encendido {error:0.###} m");
    }

    /// <summary>
    /// Velocidad de una quema tangencial en el periapsis que deja
    /// e = 1 + <paramref name="excess"/>: e = r*v^2/mu - 1, asi que
    /// v = sqrt(mu*(2 + excess)/r).
    /// </summary>
    private static double SpeedForExcess(double excess)
        => System.Math.Sqrt(EarthMu * (2.0 + excess) / ParkingRadius);
}
