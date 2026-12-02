using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica la integridad por pieza y el desprendimiento por impacto: un golpe
/// moderado arranca lo que estaba en el camino y deja volar el resto, uno brutal
/// destruye la nave, y el camino termico sigue soltando la cola como antes.
/// </summary>
public class PartIntegrityTests
{
    private const double Radius = 100_000.0;

    private const double Gravity = 9.8;

    /// <summary>Cuerpo unico sin agua: el contacto es siempre terreno.</summary>
    private static SolarSystem FlatWorld()
    {
        var system = new SolarSystem { Name = "Prueba" };
        system.Add("Suelo", Radius, Gravity);
        system.Seal();
        return system;
    }

    /// <summary>
    /// Deja caer la nave en vertical desde una altura dada sobre la superficie.
    /// La actitud se alinea con la vertical radial: asi las piezas de abajo son
    /// las que tocan primero.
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
    /// Capsula de mando con una aleta colgando por debajo. Es la nave mas chica
    /// que puede golpear con algo que no sea el mando: la aleta queda en el
    /// camino y la capsula por encima de la superficie.
    /// </summary>
    private static Vessel CapsuleWithFin(out PartInstance fin, out PartInstance capsule)
    {
        var vessel = new Vessel("Aleta");
        fin = vessel.AddPart(PartCatalog.Require("fin_small"), 0, 2);
        capsule = vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 4);
        return vessel;
    }

    [Fact]
    public void UnaPiezaTieneIntegridadCompletaAlConstruirse()
    {
        var vessel = TestVessels.SingleStage();

        Assert.All(vessel.Parts, p => Assert.Equal(1.0, p.Integrity));

        // El clon tiene que llevarse el estado, no reiniciarlo.
        var damaged = vessel.Parts[0];
        damaged.Integrity = 0.4;

        var clone = damaged.Clone();

        Assert.Equal(0.4, clone.Integrity);
        Assert.Equal(1.0, vessel.Parts[1].Integrity);
    }

    [Fact]
    public void ImpactarUnaAleta_RompeLaAletaYNoLaNave()
    {
        var system = FlatWorld();
        var vessel = CapsuleWithFin(out var fin, out var capsule);

        double massBefore = vessel.TotalMass;
        double finMass = fin.CurrentMass;

        // 7.5 m de caida: unos 12 m/s. Golpea la aleta y tambien el borde de la
        // capsula, pero solo la aleta cede: la tolerancia es por pieza.
        var sim = Drop(vessel, system, 7.5);

        var result = sim.AdvancePhysics(10.0);

        Assert.True(result.Landed,
            $"el golpe es moderado: la nave tiene que seguir volando; modo={sim.Mode} " +
            $"crashed={result.Crashed} v={sim.LastImpactSpeed:0.00} alt={sim.Altitude:0.00} " +
            $"fin={fin.Attached} cap={capsule.Attached}");
        Assert.Equal(FlightMode.Landed, sim.Mode);
        Assert.False(fin.Attached, "la aleta golpeo el suelo y tiene que desprenderse");
        Assert.True(capsule.Attached, "el modulo de mando aguanta el mismo golpe");
        Assert.Equal(0.0, fin.Integrity);
        Assert.InRange(capsule.Integrity, 0.01, 0.99);
        Assert.Equal(massBefore - finMass, vessel.TotalMass, 9);
        Assert.Equal(0, vessel.BurnedOffCount);
    }

    [Fact]
    public void UnGolpeSuave_NoRompeNada()
    {
        var system = FlatWorld();
        var vessel = CapsuleWithFin(out var fin, out _);

        // Media tolerancia de la aleta: 4 m/s, una caida de 0.8 m.
        var sim = Drop(vessel, system, 0.8);

        var result = sim.AdvancePhysics(5.0);

        Assert.True(result.Landed);
        Assert.True(fin.Integrity < 1.0, $"la integridad tiene que bajar: {fin.Integrity:0.000}");
        Assert.True(fin.Integrity > 0.0, $"un golpe suave no destruye la pieza: {fin.Integrity:0.000}");
        Assert.All(vessel.Parts, p => Assert.True(p.Attached, $"se desprendio {p}"));
    }

    [Fact]
    public void DosGolpesSuaves_RompenLoQueUnoFuerte()
    {
        var system = FlatWorld();

        // Golpes al 90 % de la tolerancia (7.2 de 8 m/s, una caida de 2.64 m).
        // Con el factor de ajuste 0.7 cada golpe quita 0.9^2 * 0.7 = 0.567 de
        // integridad: uno deja la pieza con vida, dos la sueltan. Se usa el 90 %
        // y no menos porque por debajo de ~1.2 veces la tolerancia hace falta
        // acumular varios golpes; el factor no se sube para no romper piezas por
        // debajo de su propia tolerancia.
        const double height = 2.64;

        var oneHit = CapsuleWithFin(out var finOnce, out _);
        Drop(oneHit, system, height).AdvancePhysics(5.0);

        Assert.True(finOnce.Attached, "un solo golpe suave no tiene que soltar la pieza");
        Assert.True(finOnce.Integrity > 0.0, $"todavia tiene integridad: {finOnce.Integrity:0.000}");

        var twoHits = CapsuleWithFin(out var finTwice, out _);
        Drop(twoHits, system, height).AdvancePhysics(5.0);
        // El segundo golpe: la misma nave vuelve a caer desde la misma altura.
        Drop(twoHits, system, height).AdvancePhysics(5.0);

        Assert.False(finTwice.Attached, "dos golpes suaves sueltan lo que uno solo no");
    }

    [Fact]
    public void ElSobrecalentamiento_SigueSoltandoLaCola()
    {
        var vessel = TestVessels.SingleStage();
        var engine = vessel.Parts.Single(p => p.Definition.Id == "engine_hawk");
        var tank = vessel.Parts.Single(p => p.Definition.Id == "tank_2x4");
        var capsule = vessel.Parts.Single(p => p.Definition.Category == PartCategory.Command);

        // Quemar el tanque del medio deja al motor colgando: se va con el.
        var lost = vessel.BurnOff(tank);

        Assert.Equal(new[] { tank.Id, engine.Id }, lost.Select(p => p.Id));
        Assert.False(tank.Attached);
        Assert.False(engine.Attached);
        Assert.True(capsule.Attached);
        Assert.Equal(2, vessel.BurnedOffCount);
        Assert.Equal(capsule.CurrentMass, vessel.TotalMass, 9);
    }

    [Fact]
    public void SinModuloDeMandoUnido_LaNaveSeDestruye()
    {
        var system = FlatWorld();

        // El mando va abajo: es el que recibe el golpe. El tanque de arriba
        // tambien se golpea y cede, pero lo que deja la nave sin pilotar es la
        // perdida del mando.
        var vessel = new Vessel("Sonda");
        var capsule = vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
        vessel.AddPart(PartCatalog.Require("tank_2x4"), 0, 2);

        // 20 m de caida: unos 20 m/s, muy por debajo del golpe catastrofico
        // (36 m/s), asi que la unica causa posible de la destruccion es la
        // perdida del mando.
        var sim = Drop(vessel, system, 20.0);
        double catastrophicSpeed = sim.CrashSpeed * FlightSimulator.CatastrophicImpactFactor;

        var result = sim.AdvancePhysics(10.0);

        Assert.True(sim.LastImpactSpeed < catastrophicSpeed,
            $"el golpe no es catastrofico: {sim.LastImpactSpeed:0.0} contra {catastrophicSpeed:0.0}");
        Assert.True(result.Crashed);
        Assert.Equal(FlightMode.Destroyed, sim.Mode);
        Assert.False(capsule.Attached, "el mando golpeo el suelo y tiene que desprenderse");
        Assert.DoesNotContain(vessel.Parts,
            p => p.Attached && p.Definition.Category == PartCategory.Command);
    }

    [Fact]
    public void UnGolpeSobreElUmbralCatastrofico_DestruyeLaNaveAunqueElMandoNoToqueElSuelo()
    {
        var system = FlatWorld();
        var vessel = TestVessels.SingleStage();
        var capsule = vessel.Parts.Single(p => p.Definition.Category == PartCategory.Command);

        // La nave cae con la capsula arriba: el mando no toca el suelo, asi que
        // el dano por integridad solo arrancaria el motor y el tanque y la nave
        // quedaria apoyada. La caida de 27 m llega a unos 23 m/s, por encima del
        // umbral catastrofico (4 x 5,5 = 22 m/s): la unica causa posible de la
        // destruccion es ese umbral, no la perdida del mando.
        var sim = Drop(vessel, system, 27.0);
        double catastrophicSpeed = sim.CrashSpeed * FlightSimulator.CatastrophicImpactFactor;

        // El umbral escrito a mano: 5,5 m/s de tolerancia del motor Hawk, la
        // pieza mas fragil de esta nave, por el factor publicado 4. Se afirma
        // ademas del derivado porque el derivado se mueve con la constante: al
        // bajarla, el umbral y el resultado acompanan y la prueba no distingue.
        const double catastrophicLiteral = 22.0;
        Assert.Equal(catastrophicLiteral, catastrophicSpeed, 6);

        var result = sim.AdvancePhysics(10.0);

        Assert.True(sim.LastImpactSpeed > catastrophicSpeed,
            $"el golpe tiene que pasar el umbral: {sim.LastImpactSpeed:0.00} contra {catastrophicSpeed:0.00}");
        Assert.True(result.Crashed, $"el impacto sobre el umbral destruye la nave; modo={sim.Mode}");
        Assert.Equal(FlightMode.Destroyed, sim.Mode);
        Assert.False(result.Landed);
        Assert.True(capsule.Attached,
            "el mando quedo por encima del suelo: lo destruyo el umbral, no la perdida del mando");
    }
}
