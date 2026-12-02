using Ors.Core.Career;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica que el aterrizaje de precisión tenga una consecuencia verificable en
/// vuelo: la pata de aterrizaje absorbe más impacto cuando la mejora está
/// comprada. Sin la mejora la pata sufre el golpe nominal; con la mejora el
/// mismo escenario la deja con más integridad, y ninguna otra pieza cambia.
///
/// El número honesto es la integridad de la pata, no <see cref="FlightSimulator.CrashSpeed"/>:
/// el umbral catastrófico se toma de la pieza más frágil de la nave y en una
/// nave real siempre hay una pieza más frágil que la pata, así que la mejora no
/// lo mueve. La pata sí es la que toca el suelo, y eso es lo que se mide.
/// </summary>
public class PrecisionLandingTests
{
    private const double Radius = 100_000.0;

    private const double Gravity = 9.8;

    /// <summary>Cuerpo único sin agua: el contacto es siempre terreno.</summary>
    private static SolarSystem FlatWorld()
    {
        var system = new SolarSystem { Name = "Prueba" };
        system.Add("Suelo", Radius, Gravity);
        system.Seal();
        return system;
    }

    /// <summary>
    /// Nave mínima con la pata de aterrizaje debajo del módulo de mando. La pata
    /// es la única pieza que toca el suelo, de modo que la integridad que cambia
    /// es sólo la suya.
    /// </summary>
    private static Vessel CapsuleOnLeg(out PartInstance leg, out PartInstance capsule)
    {
        var vessel = new Vessel("Pata");
        leg = vessel.AddPart(PartCatalog.Require("landing_leg"), 0, 0);
        capsule = vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 2);
        return vessel;
    }

    /// <summary>
    /// Deja caer la nave en vertical con la pata hacia el suelo. Se alinea la
    /// actitud con la vertical radial, igual que en <see cref="PartIntegrityTests"/>:
    /// así las piezas de abajo son las que tocan primero.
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
    /// Corre el mismo escenario de caída con el multiplicador dado y devuelve la
    /// integridad final de la pata (y la del mando, para comprobar que no cambió).
    /// Con <c>null</c> no se toca la propiedad: el simulador usa su default.
    /// </summary>
    private static double LegIntegrityAfterLanding(double? multiplier, out double capsuleIntegrity)
    {
        var system = FlatWorld();
        var vessel = CapsuleOnLeg(out var leg, out var capsule);

        // 6 m de caída: unos 10,8 m/s, por debajo de la tolerancia nominal de la
        // pata (12,5 m/s). Sin la mejora la pata pierde cerca de la mitad de su
        // integridad; con la mejora el mismo golpe le deja bastante más.
        var sim = Drop(vessel, system, 6.0);
        if (multiplier is not null)
        {
            sim.LandingToleranceMultiplier = multiplier.Value;
        }

        var result = sim.AdvancePhysics(10.0);
        Assert.True(result.Landed, $"la nave tiene que aterrizar; modo={sim.Mode} v={sim.LastImpactSpeed:0.00}");

        capsuleIntegrity = capsule.Integrity;
        return leg.Integrity;
    }

    [Fact]
    public void LandingRules_ReconoceSoloLasPatas()
    {
        Assert.True(LandingRules.IsLandingGear(PartCatalog.Require("landing_leg")));
        Assert.False(LandingRules.IsLandingGear(PartCatalog.Require("capsule_small")));
        Assert.False(LandingRules.IsLandingGear(PartCatalog.Require("fin_small")));

        // Las dos condiciones de la regla, cada una sola: el paracaídas es
        // utilitario y no es una pata; una pieza estructural con el id de la
        // pata tampoco lo es. Sin estas dos filas cada mitad de la regla se
        // podía borrar sin que la prueba lo notara.
        Assert.False(LandingRules.IsLandingGear(PartCatalog.Require("parachute_2x1")));

        var estructural = new PartDefinition
        {
            Id = "landing_leg",
            DisplayName = "Pata estructural",
            Category = PartCategory.Structural,
        };
        Assert.False(LandingRules.IsLandingGear(estructural));
    }

    [Fact]
    public void LandingRules_EscalaSoloLaToleranciaDeLasPatas()
    {
        PartDefinition leg = PartCatalog.Require("landing_leg");
        PartDefinition capsule = PartCatalog.Require("capsule_small");

        Assert.Equal(leg.CrashTolerance * 1.5, LandingRules.EffectiveCrashTolerance(leg, 1.5), 9);
        Assert.Equal(leg.CrashTolerance, LandingRules.EffectiveCrashTolerance(leg, 1.0), 9);
        Assert.Equal(capsule.CrashTolerance, LandingRules.EffectiveCrashTolerance(capsule, 1.5), 9);
    }

    [Fact]
    public void SinLaMejora_ElMultiplicadorEsNeutro()
    {
        var career = CareerRules.NewCareer();

        Assert.False(UpgradeRules.HasFeature(career, UpgradeFeature.PrecisionLanding));
        Assert.Equal(1.0, PrecisionLandingRules.ToleranceMultiplier(career), 9);
    }

    [Fact]
    public void ConLaMejora_ElMultiplicadorEscalaLaPata()
    {
        var career = CareerRules.NewCareer();
        career.Funds = 10_000;

        Assert.True(UpgradeRules.Buy(career, UpgradeTree.Find("upgrade_thermal")!));
        Assert.True(UpgradeRules.Buy(career, UpgradeTree.Find("upgrade_landing")!));

        Assert.True(UpgradeRules.HasFeature(career, UpgradeFeature.PrecisionLanding));
        Assert.Equal(PrecisionLandingRules.ToleranceBoost, PrecisionLandingRules.ToleranceMultiplier(career), 9);
        Assert.True(PrecisionLandingRules.ToleranceMultiplier(career) > 1.0);

        // El número es balance, no una constante libre: 1,5 es el valor que
        // documenta `PrecisionLandingRules.cs:22` y ninguna otra prueba lo
        // fijaba — cambiar la constante dejaba las siete en verde.
        Assert.Equal(1.5, PrecisionLandingRules.ToleranceMultiplier(career), 9);
    }

    [Fact]
    public void ConLaMejoraComprada_LaPataSufreMenosDanoEnElMismoEscenario()
    {
        // Las dos ramas arrancan del mismo punto: la carrera sin la mejora y una
        // carrera que compró la rama térmica y después el aterrizaje.
        var careerSin = CareerRules.NewCareer();
        var careerCon = CareerRules.NewCareer();
        careerCon.Funds = 10_000;
        Assert.True(UpgradeRules.Buy(careerCon, UpgradeTree.Find("upgrade_thermal")!));
        Assert.True(UpgradeRules.Buy(careerCon, UpgradeTree.Find("upgrade_landing")!));

        double sin = LegIntegrityAfterLanding(
            PrecisionLandingRules.ToleranceMultiplier(careerSin), out double capsulaSin);
        double con = LegIntegrityAfterLanding(
            PrecisionLandingRules.ToleranceMultiplier(careerCon), out double capsulaCon);

        Assert.True(sin > 0.0, $"sin la mejora la pata no se desprende: {sin:0.000}");
        Assert.True(con > sin, $"con la mejora la pata tiene que aguantar mas: con={con:0.000} sin={sin:0.000}");

        // El multiplicador sólo toca a las patas: el módulo de mando termina con
        // la misma integridad en las dos ramas.
        Assert.Equal(capsulaSin, capsulaCon, 9);
    }

    [Fact]
    public void ElDefaultDeLaTolerancia_EsNeutroSinTocarLaPropiedad()
    {
        // Un simulador recién construido, sin ninguna escritura en la propiedad:
        // el aterrizaje tiene que ser idéntico a la rama que asigna 1.0 a mano.
        // Así el default deja de ser un número que nadie lee.
        var system = FlatWorld();
        var vessel = CapsuleOnLeg(out var leg, out var capsule);
        var sim = Drop(vessel, system, 6.0);

        var result = sim.AdvancePhysics(10.0);
        Assert.True(result.Landed, $"la nave tiene que aterrizar; modo={sim.Mode} v={sim.LastImpactSpeed:0.00}");

        double nominal = LegIntegrityAfterLanding(1.0, out double capsuleNominal);

        // Aterrizar sin tocar la propiedad tiene que dejar exactamente la misma
        // integridad que la rama nominal, en la pata y en el mando.
        Assert.Equal(nominal, leg.Integrity, 9);
        Assert.Equal(capsuleNominal, capsule.Integrity, 9);

        // Y el número que se leyó es el neutro, no otro.
        Assert.Equal(1.0, sim.LandingToleranceMultiplier, 9);
    }

    [Fact]
    public void ConLaMejora_CrashSpeedEscalaLaUnicaPata()
    {
        // Una nave de una sola pata: no hay otra pieza más frágil que fije el
        // mínimo, así que el único límite del choque es la tolerancia de la pata.
        var system = FlatWorld();
        var vessel = new Vessel("SoloPata");
        vessel.AddPart(PartCatalog.Require("landing_leg"), 0, 0);
        var sim = Drop(vessel, system, 6.0);

        Assert.Equal(12.5, sim.CrashSpeed, 9);

        sim.LandingToleranceMultiplier = 1.5;

        Assert.Equal(18.75, sim.CrashSpeed, 9);
    }
}
