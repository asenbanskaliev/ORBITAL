using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica los escombros: la pieza que se desprende por impacto deja de ser
/// parte de la nave y pasa a ser un cuerpo libre con su masa, su velocidad y su
/// propia caida.
/// </summary>
public class DebrisTests
{
    private const double Radius = 100_000.0;

    private const double Gravity = 9.8;

    /// <summary>Cuerpo unico sin agua ni atmosfera: el contacto es siempre terreno.</summary>
    private static SolarSystem FlatWorld()
    {
        var system = new SolarSystem { Name = "Prueba" };
        system.Add("Suelo", Radius, Gravity);
        system.Seal();
        return system;
    }

    /// <summary>
    /// Deja caer la nave en vertical desde una altura dada sobre la superficie.
    /// La actitud se alinea con la vertical radial, asi que la pieza de abajo es
    /// la que toca primero.
    /// </summary>
    private static FlightSimulator Drop(Vessel vessel, SolarSystem system, double height)
    {
        var body = system.Require("Suelo");
        double surface = system.SurfaceRadiusAt(body, 0.0);
        var sim = new FlightSimulator(
            system,
            vessel,
            body,
            new OrbitalState(0, new Vec2d(surface + height, 0), Vec2d.Zero));

        sim.RigidBody.Angle = -System.Math.PI / 2;
        return sim;
    }

    /// <summary>
    /// Capsula de mando con una aleta colgando por debajo: la aleta queda en el
    /// camino y la capsula por encima de la superficie.
    /// </summary>
    private static Vessel CapsuleWithFin(out PartInstance fin, out PartInstance capsule)
    {
        var vessel = new Vessel("Aleta");
        fin = vessel.AddPart(PartCatalog.Require("fin_small"), 0, 2);
        capsule = vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 4);
        return vessel;
    }

    /// <summary>
    /// Avanza paso a paso hasta que aparece el primer escombro, para mirarlo en
    /// el instante del impacto y no despues de varias caidas.
    /// </summary>
    private static FlightSimulator AdvanceUntilDebris(FlightSimulator sim)
    {
        int guard = 0;
        while (sim.Debris.Count == 0 && guard++ < 2000)
        {
            sim.AdvancePhysics(FlightSimulator.MaxPhysicsStep);
        }

        return sim;
    }

    [Fact]
    public void SepararUnaEtapa_ConvierteAlaEtapaDescartadaEnEscombros()
    {
        var system = FlatWorld();
        var body = system.Require("Suelo");
        var vessel = TestVessels.TwoStage();

        var sim = new FlightSimulator(
            system,
            vessel,
            body,
            new OrbitalState(0, new Vec2d(body.Radius + 50_000, 0), new Vec2d(0, 500)));

        int partsBefore = vessel.Parts.Count;
        StageSeparation separation = sim.SeparateStage();

        Assert.True(separation.Separated, "la nave de prueba tiene dos etapas");
        Assert.Equal(separation.Parts.Count, sim.Debris.Count);
        Assert.All(separation.Parts, part => Assert.False(part.Attached));

        // La nave se queda con lo que no se descarto; nada de eso es escombro.
        Assert.Equal(partsBefore, separation.Parts.Count + vessel.Parts.Count(p => p.Attached));
    }

    [Fact]
    public void LaEtapaDescartada_SeAlejaDeLaNave()
    {
        var system = FlatWorld();
        var body = system.Require("Suelo");
        var vessel = TestVessels.TwoStage();

        var sim = new FlightSimulator(
            system,
            vessel,
            body,
            new OrbitalState(0, new Vec2d(body.Radius + 50_000, 0), new Vec2d(0, 500)));

        StageSeparation separation = sim.SeparateStage();
        Assert.True(separation.DeltaV > 0, "un separador pirotecnico empuja");

        // Ambos cuerpos reciben impulsos opuestos. La distancia aumenta
        // a la suma de las dos velocidades relativas al centro previo.
        Debris debris = sim.Debris[0];
        Vec2d relative = sim.RigidBody.Velocity - debris.Body.Velocity;

        Assert.Equal(separation.DeltaV + separation.SeparationSpeed, relative.Magnitude, 6);
    }

    [Fact]
    public void DesprenderPorImpacto_CreaUnEscombroConLaMasaDeLaPieza()
    {
        var system = FlatWorld();
        var vessel = CapsuleWithFin(out var fin, out _);
        double finMass = fin.CurrentMass;

        var sim = Drop(vessel, system, 7.5);
        var result = sim.AdvancePhysics(10.0);

        Assert.True(result.Landed,
            $"el golpe es moderado y la nave tiene que seguir volando; modo={sim.Mode} " +
            $"crashed={result.Crashed} v={sim.LastImpactSpeed:0.00}");
        Assert.False(fin.Attached, "la aleta golpea el suelo y se desprende");

        Assert.Single(sim.Debris);
        Debris debris = sim.Debris[0];
        Assert.Same(fin, debris.Part);
        Assert.Equal(finMass, debris.Body.Mass, 9);
        Assert.Equal(Vec2d.Zero, debris.Body.LocalCenterOfMass);
        Assert.True(debris.Body.Inertia > 0, "el escombro tiene inercia propia");
    }

    [Fact]
    public void ElEscombro_ArrancaConLaVelocidadDelPunto()
    {
        var system = FlatWorld();

        // El mando va abajo: el golpe lo arranca y la nave queda sin piloto, asi
        // que el cuerpo no frena y la velocidad de choque sigue disponible para
        // comparar contra la del escombro.
        var vessel = new Vessel("Sonda");
        vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
        vessel.AddPart(PartCatalog.Require("tank_2x4"), 0, 2);

        var sim = Drop(vessel, system, 20.0);

        // Se gira la nave justo antes del contacto: el centro de la pieza tiene
        // entonces una velocidad que el centro de masa no tiene. El umbral deja
        // margen para un par de pasos: se fija el giro cuando todavia no hubo
        // ningun desprendimiento y falta poco para el suelo.
        while (sim.Debris.Count == 0 && sim.Altitude > 3.0)
        {
            sim.AdvancePhysics(FlightSimulator.MaxPhysicsStep);
        }

        sim.RigidBody.AngularVelocity = 0.8;
        double angular = sim.RigidBody.AngularVelocity;

        AdvanceUntilDebris(sim);

        Assert.Single(sim.Debris);

        // La nave se destruye sin frenar: el cuerpo conserva la velocidad de
        // choque, que es contra la que se compara la del escombro.
        Assert.Equal(FlightMode.Destroyed, sim.Mode);

        Debris debris = sim.Debris[0];

        // v = v_centro + w x r, con r desde el centro de masa hasta el centro de
        // la pieza: es la velocidad del punto, no la del centro de masa.
        Vec2d offset = debris.Body.Position - sim.RigidBody.Position;
        Vec2d rotational = new Vec2d(-angular * offset.Y, angular * offset.X);
        Vec2d expected = sim.RigidBody.Velocity + rotational;

        Assert.Equal(expected.X, debris.Body.Velocity.X, 6);
        Assert.Equal(expected.Y, debris.Body.Velocity.Y, 6);

        // El termino angular no es un detalle: sin el, la diferencia seria cero.
        Assert.True(rotational.Magnitude > 0.5,
            $"la pieza esta lejos del centro de masa y tiene que salir con giro: {rotational.Magnitude:0.000}");
        Assert.True((debris.Body.Velocity - sim.RigidBody.Velocity).Magnitude > 0.5,
            "el escombro no puede arrancar con la velocidad del centro de masa");
    }

    [Fact]
    public void ElEscombro_CaeBajoLaGravedad()
    {
        var system = FlatWorld();
        var vessel = CapsuleWithFin(out _, out _);

        var sim = Drop(vessel, system, 7.5);
        AdvanceUntilDebris(sim);

        Assert.Equal(FlightMode.Landed, sim.Mode);
        Debris debris = sim.Debris[0];
        Vec2d start = debris.Body.Position;

        // La nave ya esta quieta sobre el suelo; el escombro sigue cayendo.
        sim.AdvancePhysics(0.5);

        Vec2d end = debris.Body.Position;

        Assert.Equal(FlightMode.Landed, sim.Mode);
        Assert.True(start.Magnitude - end.Magnitude > 6.0,
            $"en medio segundo tiene que caer varios metros: {start.Magnitude - end.Magnitude:0.000}");
        Assert.True(debris.Body.Velocity.X < -15.0,
            $"la gravedad lo acelera hacia el suelo: {debris.Body.Velocity}");
    }

    [Fact]
    public void MasEscombrosQueElTope_DescartanLosMasViejos()
    {
        var system = FlatWorld();

        // Fila de piezas fragiles bajo el mando: todas quedan por debajo de la
        // superficie a la vez y todas ceden, asi que un solo golpe desprende mas
        // piezas que el tope de escombros. La fila usa aletas (8 m/s) y no
        // estructuras porque con las tolerancias reales las estructuras valen
        // 12,5 m/s, lo mismo que el mando: a la velocidad que suelta la fila
        // tambien soltaria la capsula, y el mando roto se llevaria el primer
        // lugar de la lista. La aleta no existe en la referencia y conserva la
        // calibracion anterior, que es la que mantiene la fila mas fragil que
        // el mando.
        var vessel = new Vessel("Fila");
        vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 2);

        // La fila es mas larga que el tope escrito a mano. Armar
        // MaxDebris + 1 piezas deja el fixture atado a la constante: si el tope
        // baja, la fila baja con el y la prueba sigue verde.
        const int maxDebrisLiteral = 32;
        const int finCount = 40;

        var fins = new List<PartInstance>();
        for (int i = 0; i < finCount; i++)
        {
            fins.Add(vessel.AddPart(PartCatalog.Require("fin_small"), i, 0));
        }

        var sim = Drop(vessel, system, 7.5);
        sim.AdvancePhysics(10.0);

        // El tope escrito a mano, ademas del derivado: con la constante mutada
        // a 16 el derivado se mueve con ella y solo el literal la delata.
        Assert.Equal(maxDebrisLiteral, FlightSimulator.MaxDebris);
        Assert.Equal(maxDebrisLiteral, sim.Debris.Count);
        Assert.Equal(FlightSimulator.MaxDebris, sim.Debris.Count);

        // Se conservan los ultimos del impacto y se descartan los mas viejos.
        Assert.DoesNotContain(sim.Debris, debris => ReferenceEquals(debris.Part, fins[0]));
        Assert.Same(fins[finCount - maxDebrisLiteral], sim.Debris[0].Part);
        Assert.Same(fins[^1], sim.Debris[^1].Part);
    }

    [Fact]
    public void EnRieles_LosEscombrosQuedanCongelados()
    {
        var system = FlatWorld();
        var vessel = CapsuleWithFin(out _, out _);

        var sim = Drop(vessel, system, 7.5);
        sim.AdvancePhysics(5.0);

        Assert.Single(sim.Debris);
        Debris debris = sim.Debris[0];

        // La nave vuelve a una orbita estable y se acelera el tiempo: el salto
        // en rieles propaga solo la nave.
        sim.SetOrbit(50_000.0);
        Vec2d frozen = debris.Body.Position;
        double timeBefore = sim.Time;

        sim.Warp.SetIndex(sim.Warp.MaxPhysicsIndex + 1);
        sim.Advance(60.0);

        Assert.Equal(FlightMode.OnRails, sim.Mode);
        Assert.True(sim.Time > timeBefore, "la nave tiene que haber saltado");
        Assert.Equal(frozen, debris.Body.Position);
    }
}
