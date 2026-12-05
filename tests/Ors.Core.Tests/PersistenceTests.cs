using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica que guardar y cargar no pierda estado: posicion, velocidad, tiempo,
/// angulo, combustible, etapa activa y modo de vuelo.
/// </summary>
public class PersistenceTests
{
    private static SolarSystem Default => DefaultSolarSystem.Create();

    private static FlightSimulator InOrbit(out SolarSystem system)
    {
        system = Default;
        var earth = system.Require("Earth");
        var vessel = TestVessels.TwoStage();
        var sim = new FlightSimulator(system, vessel, earth, new OrbitalState(0, new Vec2d(earth.Radius + 100_000, 0), Vec2d.Zero));
        sim.SetOrbit(100_000);
        return sim;
    }

    /// <summary>
    /// Mundo seco: el apoyo sobre el agua no es el modo <see cref="FlightMode.Landed"/>,
    /// y una prueba del angulo guardado no debe depender de donde cayo el mar.
    /// </summary>
    private static SolarSystem DryWorld()
    {
        var system = new SolarSystem { Name = "Prueba" };
        system.Add("Tierra", 100_000.0, 9.8);
        system.Seal();
        return system;
    }

    /// <summary>
    /// Nave apoyada sobre la superficie con una actitud dada. El modo y el angulo
    /// son datos del vuelo, no resultados de la regla: se fijan con
    /// <see cref="FlightSimulator.RestoreState"/>, igual que hace <c>BaseSaveTests</c>.
    /// </summary>
    private static FlightSimulator LandedAt(SolarSystem system, CelestialBody body, double angle)
    {
        Vec2d position = Vec2d.FromAngle(angle, system.SurfaceRadiusAt(body, angle));
        var sim = new FlightSimulator(system, TestVessels.TwoStage(), body, new OrbitalState(0, position, Vec2d.Zero));
        sim.RestoreState(0, position, Vec2d.Zero, angle, FlightMode.Landed, 0);
        return sim;
    }

    [Fact]
    public void GuardarYCargar_ConservaPosicionVelocidadYTiempo()
    {
        var sim = InOrbit(out var system);
        sim.AdvancePhysics(12.0);

        string json = SaveGameService.ToJson(SaveGameService.Capture(sim));
        var loaded = SaveGameService.Load(json, system);

        Assert.Equal(sim.Time, loaded.Time, 6);
        Assert.Equal(sim.RigidBody.Position.X, loaded.RigidBody.Position.X, 3);
        Assert.Equal(sim.RigidBody.Position.Y, loaded.RigidBody.Position.Y, 3);
        Assert.Equal(sim.RigidBody.Velocity.X, loaded.RigidBody.Velocity.X, 6);
        Assert.Equal(sim.RigidBody.Velocity.Y, loaded.RigidBody.Velocity.Y, 6);
        Assert.Equal(sim.CurrentBody.CodeName, loaded.CurrentBody.CodeName);
    }

    [Fact]
    public void GuardarYCargar_ConservaCombustibleYEtapaActiva()
    {
        var sim = InOrbit(out var system);
        sim.Vessel.SetEngines(true);
        sim.Throttle = 1.0;
        double capacidadInicial = sim.Vessel.Parts.Sum(p => p.Definition.FuelCapacity);
        sim.AdvancePhysics(3.0);

        double fuelAntes = sim.Vessel.FuelMass;
        Assert.True(fuelAntes < capacidadInicial, "el vuelo deberia haber consumido combustible");

        string json = SaveGameService.ToJson(SaveGameService.Capture(sim));
        var loaded = SaveGameService.Load(json, system);

        Assert.Equal(fuelAntes, loaded.Vessel.FuelMass, 6);
        Assert.Equal(sim.Vessel.TotalMass, loaded.Vessel.TotalMass, 6);
        Assert.Equal(sim.Vessel.DeltaV, loaded.Vessel.DeltaV, 3);
    }

    [Fact]
    public void GuardarYCargar_ConservaLaEtapaActivaTrasSeparar()
    {
        var sim = InOrbit(out var system);
        sim.Vessel.AdvanceStage();
        sim.RefreshMass();

        string json = SaveGameService.ToJson(SaveGameService.Capture(sim));
        var loaded = SaveGameService.Load(json, system);

        Assert.Equal(1, loaded.Vessel.ActiveStageIndex);
        Assert.Equal(sim.Vessel.TotalMass, loaded.Vessel.TotalMass, 6);
    }

    [Fact]
    public void GuardarYCargar_ConservaModoYAceleracion()
    {
        var sim = InOrbit(out var system);

        // Indice 4 queda por encima del ultimo escalon de fisica (3): es el
        // primer escalon de rieles. Se fija con RestoreState porque SetIndex
        // solo mueve la escalera y deja el modo por defecto.
        sim.RestoreState(sim.Time, sim.RigidBody.Position, sim.RigidBody.Velocity, 0.0, FlightMode.OnRails, 4);
        Assert.Equal(FlightMode.OnRails, sim.Mode);

        string json = SaveGameService.ToJson(SaveGameService.Capture(sim));
        var loaded = SaveGameService.Load(json, system);

        // La simulacion nace en Physics: con la nave en OnRails la asercion
        // distingue el modo que el archivo guardo.
        Assert.Equal(FlightMode.OnRails, loaded.Mode);

        // Indice 4 = primer escalon de rieles = 5x. El valor esperado es la
        // constante del control de warp y no otra lectura de Warp.Speed, que ya
        // es funcion de Warp.Index y dejaria la asercion circular.
        Assert.Equal(5.0, loaded.Warp.Speed, 6);
        Assert.Equal(4, loaded.Warp.Index);
    }

    [Theory]
    [InlineData(4)]
    [InlineData(8)]
    public void GuardarEnRieles_ContinuaComoUnVueloSinInterrupcion(int index)
    {
        var world = DryWorld();
        var body = world.Require("Tierra");
        var orbit = ConicOrbit.Circular(body.Radius + 300_000, body.Mass);
        var original = new FlightSimulator(world, TestVessels.SingleStage(), body,
            new OrbitalState(0, orbit.PositionAt(0), orbit.VelocityAt(0)));
        original.Warp.SetIndex(index);
        const double frame = 1.0 / 60.0;
        for (int i = 0; i < 120; i++) original.Advance(frame);
        Assert.Equal(FlightMode.OnRails, original.Mode);

        var loaded = SaveGameService.Load(
            SaveGameService.ToJson(SaveGameService.Capture(original)), world);
        Assert.Equal(index, loaded.Warp.Index);
        for (int i = 0; i < 120; i++)
        {
            original.Advance(frame);
            loaded.Advance(frame);
        }

        Assert.Equal(FlightMode.OnRails, loaded.Mode);
        Assert.Equal(original.Time, loaded.Time, 6);
        Assert.InRange((original.RigidBody.Position - loaded.RigidBody.Position).Magnitude, 0, .01);
        Assert.InRange((original.RigidBody.Velocity - loaded.RigidBody.Velocity).Magnitude, 0, 1e-5);
        Assert.Equal(original.Vessel.FuelMass, loaded.Vessel.FuelMass, 6);
    }

    [Fact]
    public void GuardarYCargar_ConservaElAngulo()
    {
        var system = DryWorld();
        var body = system.Require("Tierra");

        // Un angulo distinto de cero: con la nave derecha el archivo puede
        // perder la actitud y la prueba no lo notaria.
        const double Angle = 0.375;
        var sim = LandedAt(system, body, Angle);
        Assert.Equal(Angle, sim.RigidBody.Angle, 9);

        string json = SaveGameService.ToJson(SaveGameService.Capture(sim));
        var loaded = SaveGameService.Load(json, system);

        Assert.Equal(FlightMode.Landed, loaded.Mode);

        // Tolerancia explicita de 1e-6, la misma que usa BaseSaveTests para el
        // angulo de una nave apoyada.
        Assert.True(
            System.Math.Abs(loaded.RigidBody.Angle - Angle) < 1e-6,
            $"el angulo cargado ({loaded.RigidBody.Angle}) no coincide con {Angle}");
    }

    [Fact]
    public void GuardarYCargar_ArchivoReal()
    {
        var sim = InOrbit(out var system);
        string path = Path.Combine(Path.GetTempPath(), $"ors-{Guid.NewGuid():N}.json");

        try
        {
            SaveGameService.Save(sim, path);
            Assert.True(File.Exists(path));

            var loaded = SaveGameService.LoadFile(path, system);
            Assert.Equal(sim.Time, loaded.Time, 6);
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void JsonInvalido_ProduceErrorClaro()
    {
        var system = Default;

        var error = Assert.Throws<SaveGameException>(() => SaveGameService.Load("{ esto no es json", system));

        Assert.Contains("JSON", error.Message);
    }

    [Fact]
    public void CuerpoDesconocido_ProduceErrorClaro()
    {
        var system = Default;
        string json = """
            {
              "Version": 1,
              "BodyCodeName": "PlanetaInventado",
              "Vessel": { "Name": "X", "Parts": [] }
            }
            """;

        var error = Assert.Throws<SaveGameException>(() => SaveGameService.Load(json, system));

        Assert.Contains("PlanetaInventado", error.Message);
    }

    [Fact]
    public void PiezaDesconocida_ProduceErrorClaro()
    {
        var system = Default;
        string json = """
            {
              "Version": 1,
              "BodyCodeName": "Earth",
              "Vessel": {
                "Name": "X",
                "Parts": [ { "DefinitionId": "motor_inventado" } ]
              }
            }
            """;

        var error = Assert.Throws<SaveGameException>(() => SaveGameService.Load(json, system));

        Assert.Contains("motor_inventado", error.Message);
    }

    [Fact]
    public void VersionNoSoportada_ProduceErrorClaro()
    {
        var system = Default;
        string json = """{ "Version": 99, "BodyCodeName": "Earth" }""";

        var error = Assert.Throws<SaveGameException>(() => SaveGameService.Load(json, system));

        Assert.Contains("99", error.Message);
    }

    [Fact]
    public void UnaPartidaSinNave_ProduceErrorClaro()
    {
        var system = Default;

        var error = Assert.Throws<SaveGameException>(
            () => SaveGameService.Load("""{ "Version": 1, "BodyCodeName": "Earth", "Vessel": null }""", system));

        Assert.Contains("nave", error.Message);
    }

    [Fact]
    public void UnaPartidaSinListaDePiezas_ProduceErrorClaro()
    {
        var system = Default;

        var error = Assert.Throws<SaveGameException>(
            () => SaveGameService.Load("""{ "Version": 1, "BodyCodeName": "Earth", "Vessel": { "Name": "X", "Parts": null } }""", system));

        Assert.Contains("piezas", error.Message);
    }

    [Fact]
    public void UnaPartidaConPiezaSinIdentificador_ProduceErrorClaro()
    {
        var system = Default;

        var error = Assert.Throws<SaveGameException>(
            () => SaveGameService.Load(
                """
                { "Version": 1, "BodyCodeName": "Earth",
                  "Vessel": { "Name": "X", "Parts": [ { "DefinitionId": null } ] } }
                """,
                system));

        Assert.Contains("identificador", error.Message);
    }

    [Fact]
    public void PartidaGuardada_EsJsonLegible()
    {
        var sim = InOrbit(out _);

        string json = SaveGameService.ToJson(SaveGameService.Capture(sim));

        Assert.Contains("\n", json);          // indentado, no una sola linea
        Assert.Contains("BodyCodeName", json);
        Assert.Contains("engine_hawk", json);
    }
}
