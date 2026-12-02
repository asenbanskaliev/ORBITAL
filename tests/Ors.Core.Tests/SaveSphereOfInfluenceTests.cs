using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica que la carga reexprese el estado de una partida vieja en el marco del
/// cuerpo que hoy contiene la nave.
///
/// La esfera de influencia de un cuerpo sale de su distancia y de las masas, de
/// modo que cambia cuando cambia el sistema. Un archivo guardado con la esfera
/// anterior deja la nave fuera del cuerpo que el archivo declara; al cargarla sin
/// corregir, la nave vuela alrededor de un cuerpo cuya esfera ya no la contiene.
/// </summary>
public class SaveSphereOfInfluenceTests
{
    private const double LunaSemiMajorAxis = 20_000_000.0;

    /// <summary>
    /// Velocidad guardada en el marco de la luna. La componente X no es cero: con
    /// X = 0 la comparacion de la velocidad se reduce a la Y y una mutacion que
    /// altere la X no se ve.
    /// </summary>
    private static readonly Vec2d VelocidadEnMarcoLunar = new(150.0, 700.0);

    /// <summary>
    /// Sistema de dos cuerpos con la esfera de la luna escalada. El multiplicador
    /// es el dato que cambia entre versiones del sistema: la jerarquia, las masas
    /// y la orbita quedan iguales, y solo la esfera de la luna se mueve.
    /// </summary>
    private static SolarSystem Sistema(double multiplicadorLuna)
    {
        var system = new SolarSystem { Name = "Prueba SOI" };
        var sol = system.Add("Sol", 1_000_000.0, 100.0);
        var luna = system.Add("Luna", 20_000.0, 1.5);
        luna.Parent = sol;
        luna.Orbit = ConicOrbit.Circular(LunaSemiMajorAxis, sol.Mass);
        luna.SphereOfInfluenceMultiplier = multiplicadorLuna;
        system.Seal();
        return system;
    }

    /// <summary>Simulador en el marco de la luna, a la distancia indicada de su centro.</summary>
    private static FlightSimulator EnMarcoLunar(SolarSystem system, Vec2d posicion)
    {
        var luna = system.Require("Luna");
        return new FlightSimulator(
            system,
            TestVessels.SingleStage(),
            luna,
            new OrbitalState(0, posicion, VelocidadEnMarcoLunar));
    }

    [Fact]
    public void CargarPartidaConEsferaVieja_SubeAlAncestroQueLaContiene()
    {
        var antes = Sistema(3.0);
        var lunaAntes = antes.Require("Luna");

        // Guardada dentro de la esfera vieja: el archivo es correcto para su sistema.
        // El punto no cae sobre un eje para que la comparacion de abajo cubra las
        // dos componentes y no solo la X: con Y = 0, duplicar la Y no se ve.
        double radioViejo = lunaAntes.SphereOfInfluence * 0.9;
        var posicion = new Vec2d(radioViejo * 0.6, radioViejo * 0.8);
        Assert.False(lunaAntes.IsOutsideSphereOfInfluence(posicion));

        string json = SaveGameService.ToJson(SaveGameService.Capture(EnMarcoLunar(antes, posicion)));

        // El sistema actual achico la esfera: el mismo punto quedo fuera de la luna.
        var ahora = Sistema(0.5);
        var lunaAhora = ahora.Require("Luna");
        var solAhora = ahora.Require("Sol");
        Assert.True(lunaAhora.IsOutsideSphereOfInfluence(posicion));

        FlightSimulator cargada = SaveGameService.Load(json, ahora);

        // El unico ancestro que contiene la nave es el sol.
        Assert.Equal("Sol", cargada.CurrentBody.CodeName);

        // El reanclaje cambia el origen y no la nave. Se afirma sobre el estado
        // relativo al cuerpo nuevo, que es el guardado corrido por el
        // desplazamiento entre marcos, en vez de repetir que el contenedor es el
        // sol: la raiz del sistema tiene esfera infinita y siempre la contiene.
        // El desplazamiento se afirma distinto de cero para que la igualdad de
        // abajo no se cumpla cuando el marco no cambio.
        Vec2d desplazamientoDeMarco = lunaAhora.SolarSystemPosition(0) - solAhora.SolarSystemPosition(0);
        Vec2d velocidadDeMarco = lunaAhora.SolarSystemVelocity(0) - solAhora.SolarSystemVelocity(0);
        Assert.True(desplazamientoDeMarco.Magnitude > 1_000_000.0,
            $"el marco no cambio: la luna esta a {desplazamientoDeMarco.Magnitude:0.###} m del centro del sol");

        Vec2d posicionEnMarcoSolar = posicion + desplazamientoDeMarco;
        Assert.True((cargada.RigidBody.Position - posicionEnMarcoSolar).Magnitude < 1e-3,
            $"el reanclaje movio la nave {(cargada.RigidBody.Position - posicionEnMarcoSolar).Magnitude:0.###} m");

        Vec2d velocidadEnMarcoSolar = VelocidadEnMarcoLunar + velocidadDeMarco;
        Assert.True((cargada.RigidBody.Velocity - velocidadEnMarcoSolar).Magnitude < 1e-6,
            $"el reanclaje cambio la velocidad en {(cargada.RigidBody.Velocity - velocidadEnMarcoSolar).Magnitude:0.###} m/s");
    }

    [Fact]
    public void CargarPartidaConEsferaVigente_ConservaElCuerpoYElEstado()
    {
        var system = Sistema(3.0);
        var luna = system.Require("Luna");

        // Bien adentro de la esfera: la partida y el sistema coinciden. El punto no
        // cae sobre un eje, igual que en la prueba anterior, para que la asercion
        // de la Y no compare contra un cero.
        double radio = luna.SphereOfInfluence * 0.5;
        var posicion = new Vec2d(radio * 0.6, radio * 0.8);
        string json = SaveGameService.ToJson(SaveGameService.Capture(EnMarcoLunar(system, posicion)));

        FlightSimulator cargada = SaveGameService.Load(json, system);

        Assert.Equal("Luna", cargada.CurrentBody.CodeName);
        Assert.Equal(posicion.X, cargada.RigidBody.Position.X, 6);
        Assert.Equal(posicion.Y, cargada.RigidBody.Position.Y, 6);
        Assert.Equal(150.0, cargada.RigidBody.Velocity.X, 6);
        Assert.Equal(700.0, cargada.RigidBody.Velocity.Y, 6);
    }
}
