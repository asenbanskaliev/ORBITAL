using Ors.Core.Challenges;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Physics;
using Ors.Core.Text;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica los desafíos por pasos: que un paso posterior no se cumpla sin los
/// anteriores, que la destrucción cierre el desafío como fallido, que cada paso
/// del catálogo sea alcanzable de verdad y que el progreso sobreviva a un
/// guardado y una carga.
///
/// Corre en la colección de textos porque desde el ítem 555 el nombre y la
/// descripción de un desafío salen de la tabla: con otra prueba cambiando el
/// idioma a la vez, la foto en español dependería del orden.
/// </summary>
[Collection("TextosLocalizados")]
public class ChallengeTests
{
    private static SolarSystem Default => DefaultSolarSystem.Create();

    /// <summary>
    /// Nave apoyada en tierra firme, a un metro del terreno, con el simulador en
    /// modo física. Es el estado de partida de cualquier desafío.
    /// </summary>
    private static FlightSimulator LandedOn(SolarSystem system, CelestialBody body, double angle)
    {
        double terrain = system.TerrainHeightAt(body, angle);
        var state = new OrbitalState(0, Vec2d.FromAngle(angle, body.Radius + terrain + 1.0), Vec2d.Zero);

        return new FlightSimulator(system, TestVessels.SingleStage(), body, state);
    }

    /// <summary>
    /// Nave en vuelo a la altura pedida sobre la superficie del cuerpo, en modo
    /// física y sin velocidad. Es la situación que cumple cualquier paso de
    /// altura mínima, porque la altura se mide contra el terreno y no contra el
    /// radio del cuerpo.
    /// </summary>
    private static FlightSimulator AtAltitude(SolarSystem system, CelestialBody body, double altitude)
    {
        double angle = TestVessels.DryAngle(system, body);
        double radius = system.SurfaceRadiusAt(body, angle) + altitude;
        var state = new OrbitalState(0, Vec2d.FromAngle(angle, radius), Vec2d.Zero);

        return new FlightSimulator(system, TestVessels.SingleStage(), body, state);
    }

    /// <summary>
    /// Nave que ya recorrió, como arco sobre la superficie, más distancia que la
    /// que pide el paso.
    ///
    /// El paso fija su origen la primera vez que mira un vuelo, así que la
    /// situación se arma en dos tiempos: se lo mira desde el punto de partida y
    /// recién después se mueve la nave. Sin esa primera mirada, el origen se
    /// anclaría en el destino y la distancia recorrida sería cero.
    /// </summary>
    private static FlightSimulator AfterTravelling(SolarSystem system, CelestialBody body, DistanceTravelledStep step)
    {
        double origin = TestVessels.DryAngle(system, body);
        var sim = LandedOn(system, body, origin);

        // Primera mirada: ancla el origen del paso en este ángulo.
        step.IsMet(sim);

        double destination = origin + (step.MinimumDistance + 500.0) / body.Radius;
        double radius = system.SurfaceRadiusAt(body, destination) + 1.0;
        sim.RestoreState(0, Vec2d.FromAngle(destination, radius), Vec2d.Zero, 0, FlightMode.Physics, 0);

        return sim;
    }

    /// <summary>
    /// Nave en órbita circular por encima del periapsis que pide el paso y del
    /// borde de la atmósfera: las dos condiciones que exige el paso, cubiertas.
    /// </summary>
    private static FlightSimulator InOrbit(SolarSystem system, CelestialBody body, OrbitReachedStep step)
    {
        var sim = LandedOn(system, body, TestVessels.DryAngle(system, body));
        double clearance = System.Math.Max(step.MinimumPeriapsisAltitude, body.AtmosphereHeight);
        sim.SetOrbit(clearance + 5_000.0);

        return sim;
    }

    /// <summary>Nave apoyada sobre el terreno del cuerpo que pide el paso.</summary>
    private static FlightSimulator RestingOn(SolarSystem system, CelestialBody body)
    {
        double angle = TestVessels.DryAngle(system, body);
        double radius = system.SurfaceRadiusAt(body, angle);
        var sim = LandedOn(system, body, angle);
        sim.RestoreState(0, Vec2d.FromAngle(angle, radius), Vec2d.Zero, 0, FlightMode.Landed, 0);

        return sim;
    }

    /// <summary>
    /// Nave que acaba de posarse a menos velocidad que la tolerancia del paso:
    /// se deja caer cinco centímetros sobre suelo seco y se avanza hasta el
    /// contacto.
    ///
    /// La nave arranca con la velocidad de rotación del suelo: el contacto se
    /// mide contra la superficie, y una nave quieta contra un suelo que pasa a
    /// 46 m/s no es un descenso suave sino un choque (item 562).
    ///
    /// La caída es obligatoria: el simulador sólo publica la velocidad del
    /// último impacto después de un contacto real, y una nave colocada en el
    /// suelo no tiene golpe que mostrar. Si la caída no alcanza la tolerancia,
    /// la prueba lo dice con la velocidad medida en lugar de dar el paso por
    /// alcanzable sin serlo.
    /// </summary>
    private static FlightSimulator JustTouchedDown(SolarSystem system, CelestialBody body, ImpactStep step)
    {
        double angle = TestVessels.DryAngle(system, body);
        double radius = system.SurfaceRadiusAt(body, angle) + 0.05;
        Vec2d position = Vec2d.FromAngle(angle, radius);
        var sim = new FlightSimulator(
            system,
            TestVessels.SingleStage(),
            body,
            new OrbitalState(0, position, TestVessels.SurfaceVelocity(body, position)));

        sim.AdvancePhysics(0.5);

        if (sim.Mode is not FlightMode.Landed)
        {
            throw new Xunit.Sdk.XunitException(
                $"La nave no se posó sobre '{body.CodeName}': modo={sim.Mode} v={sim.LastImpactSpeed:0.00}.");
        }

        if (sim.LastImpactSpeed > step.MaximumImpactSpeed)
        {
            throw new Xunit.Sdk.XunitException(
                $"La caída de 5 cm llega a {sim.LastImpactSpeed:0.00} m/s, más que la tolerancia " +
                $"de {step.MaximumImpactSpeed:0.00} m/s del paso '{step.Id}'.");
        }

        return sim;
    }

    /// <summary>
    /// Construye una situación en la que el paso se cumple.
    ///
    /// Un paso nuevo del catálogo sin situación testigo hace fallar la prueba en
    /// lugar de pasar por omisión: así el catálogo no puede ganar un paso que
    /// nunca devuelva verdadero.
    /// </summary>
    /// <exception cref="Xunit.Sdk.XunitException">El tipo de paso no tiene situación testigo.</exception>
    private static FlightSimulator SituationWhereMet(SolarSystem system, ChallengeStep step)
    {
        var earth = system.Require("Earth");

        return step switch
        {
            MinimumAltitudeStep altitude => AtAltitude(system, earth, altitude.MinimumAltitude + 500.0),
            DistanceTravelledStep distance => AfterTravelling(system, earth, distance),
            OrbitReachedStep orbit => InOrbit(system, earth, orbit),
            LandingStep landing => RestingOn(system, system.Require(landing.TargetBodyCode)),
            ImpactStep impact => JustTouchedDown(system, earth, impact),
            _ => throw new Xunit.Sdk.XunitException(
                $"El paso '{step.Id}' ({step.GetType().Name}) no tiene situación testigo en esta prueba."),
        };
    }

    [Fact]
    public void UnDesafioSinPasosCumplidos_NoEstaCompleto()
    {
        var system = Default;
        var earth = system.Require("Earth");
        double angle = TestVessels.DryAngle(system, earth);
        var sim = LandedOn(system, earth, angle);
        Challenge challenge = ChallengeCatalog.Require("challenge_10km");

        challenge.Update(sim);

        Assert.Equal(ChallengeState.InProgress, challenge.State);
        Assert.False(challenge.Completed);
        Assert.False(challenge.Failed);
        Assert.Equal(0, challenge.CompletedStepCount);
        Assert.Empty(challenge.CompletedStepIds);
        Assert.Equal(challenge.Steps[0].Id, challenge.NextStep!.Id);
    }

    [Fact]
    public void LosPasosSeCumplenEnOrden()
    {
        var system = Default;
        var earth = system.Require("Earth");
        double angle = TestVessels.DryAngle(system, earth);

        var altitude = new MinimumAltitudeStep("step_altura", "Ascender a 2 km sobre el terreno.", 2_000.0);
        var landing = new LandingStep("step_tierra", "Aterrizar en la Tierra.", "Earth");
        var challenge = new Challenge(
            "challenge_orden",
            "Despegar y volver",
            new ChallengeStep[] { altitude, landing });

        var sim = LandedOn(system, earth, angle);

        // Apoyada en el suelo el último paso ya es cierto, pero el primero no:
        // mirar el vuelo no puede regalar el desafío.
        sim.RestoreState(0, Vec2d.FromAngle(angle, earth.Radius + 1.0), Vec2d.Zero, 0, FlightMode.Landed, 0);

        Assert.False(challenge.Update(sim));
        Assert.Equal(0, challenge.CompletedStepCount);
        Assert.False(challenge.Completed);

        // Sube por encima del umbral: se cumple el primero y nada más.
        sim.RestoreState(10, Vec2d.FromAngle(angle, earth.Radius + 5_000.0), Vec2d.Zero, 0, FlightMode.Physics, 0);

        Assert.True(challenge.Update(sim));
        Assert.Equal(1, challenge.CompletedStepCount);
        Assert.Equal(new[] { altitude.Id }, challenge.CompletedStepIds);
        Assert.False(challenge.Completed);
        Assert.Equal(landing.Id, challenge.NextStep!.Id);

        // Y recién al volver al suelo se cumple el segundo.
        sim.RestoreState(20, Vec2d.FromAngle(angle, earth.Radius + 1.0), Vec2d.Zero, 0, FlightMode.Landed, 0);

        Assert.True(challenge.Update(sim));
        Assert.True(challenge.Completed);
        Assert.False(challenge.Failed);
        Assert.Equal(new[] { altitude.Id, landing.Id }, challenge.CompletedStepIds);
        Assert.Null(challenge.NextStep);
    }

    [Fact]
    public void SiLaNaveSeDestruye_ElDesafioFalla()
    {
        var system = Default;
        var earth = system.Require("Earth");
        double angle = TestVessels.DryAngle(system, earth);
        double terrain = system.TerrainHeightAt(earth, angle);

        // Una caída de 200 m destruye la nave: es el mismo escenario que usa la
        // prueba de choque del simulador.
        var state = new OrbitalState(0, Vec2d.FromAngle(angle, earth.Radius + terrain + 200.0), Vec2d.Zero);
        var sim = new FlightSimulator(system, TestVessels.SingleStage(), earth, state);
        Challenge challenge = ChallengeCatalog.Require("challenge_10km");

        sim.AdvancePhysics(30.0);

        Assert.Equal(FlightMode.Destroyed, sim.Mode);
        Assert.True(challenge.Update(sim));
        Assert.True(challenge.Failed);
        Assert.False(challenge.Completed);
        Assert.Equal(0, challenge.CompletedStepCount);

        // Un desafío terminado no vuelve a cambiar.
        Assert.False(challenge.Update(sim));
        Assert.True(challenge.Failed);
    }

    [Fact]
    public void LosTresDesafiosDelCatalogoTienenPasosAlcanzables()
    {
        IReadOnlyList<Challenge> challenges = ChallengeCatalog.Create();

        Assert.Equal(3, challenges.Count);
        Assert.Equal(ChallengeCatalog.Ids, challenges.Select(challenge => challenge.Id));

        // El nombre sale de la tabla (item 555): se fija el texto que el jugador
        // ya leia en español, con la tilde que el HUD le quita al mostrarlo.
        Localization.SetLanguage(Language.Spanish);

        Assert.Equal(
            new[] { "Alcanzar 10 km", "Poner una nave en órbita", "Volver a la superficie" },
            challenges.Select(challenge => challenge.Name));

        var system = Default;
        var earth = system.Require("Earth");
        double angle = TestVessels.DryAngle(system, earth);
        var sim = LandedOn(system, earth, angle);

        foreach (Challenge challenge in challenges)
        {
            Assert.NotEmpty(challenge.Steps);
            Assert.False(string.IsNullOrWhiteSpace(challenge.Description));
            Assert.Equal(
                challenge.Steps.Count,
                challenge.Steps.Select(step => step.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count());

            foreach (ChallengeStep step in challenge.Steps)
            {
                Assert.False(string.IsNullOrWhiteSpace(step.Description));

                // Un vuelo todavía en el aire, a un metro del suelo, no cumple
                // ningún paso del catálogo: despegar no regala progreso.
                Assert.False(step.IsMet(sim), $"{challenge.Id}/{step.Id} se cumplió con la nave en el suelo");

                // Y cada paso tiene al menos una situación en la que sí se
                // cumple. Sin esta mitad, un paso que devolviera siempre false
                // pasaría la comprobación anterior y el nombre de la prueba
                // prometería una alcanzabilidad que nadie midió.
                FlightSimulator situation = SituationWhereMet(system, step);

                Assert.True(
                    step.IsMet(situation),
                    $"{challenge.Id}/{step.Id} no se cumple ni en su situación testigo");

                // El borde del mismo paso: la altura exacta es la que manda.
                // Un metro por debajo no se cumple y un metro por encima sí;
                // con el umbral a la mitad, el caso de abajo también se
                // cumpliría y el borde quedaría invisible.
                if (step is MinimumAltitudeStep threshold)
                {
                    FlightSimulator justBelow = AtAltitude(
                        system, earth, threshold.MinimumAltitude - 1.0);
                    FlightSimulator justAbove = AtAltitude(
                        system, earth, threshold.MinimumAltitude + 1.0);

                    Assert.False(
                        step.IsMet(justBelow),
                        $"{challenge.Id}/{step.Id} se cumplió 1 m por debajo de {threshold.MinimumAltitude} m");
                    Assert.True(
                        step.IsMet(justAbove),
                        $"{challenge.Id}/{step.Id} no se cumplió 1 m por encima de {threshold.MinimumAltitude} m");
                }
            }
        }

        // Un tipo de paso que ningún desafío usa es código muerto: el catálogo
        // tiene que ofrecer el paso de impacto, no sólo compilarlo.
        Assert.Contains(
            challenges.SelectMany(challenge => challenge.Steps),
            step => step is ImpactStep);
    }

    [Fact]
    public void ElProgreso_SeGuardaYCarga()
    {
        var system = Default;
        var earth = system.Require("Earth");
        double angle = TestVessels.DryAngle(system, earth);
        var sim = LandedOn(system, earth, angle);
        Challenge challenge = ChallengeCatalog.Require("challenge_10km");
        var progress = new ChallengeProgress();

        Assert.False(progress.Track(challenge, sim));
        Assert.Equal(0, progress.CompletedSteps(challenge.Id));

        // Por encima de los 10 km se cumplen los dos pasos del desafío.
        sim.RestoreState(10, Vec2d.FromAngle(angle, earth.Radius + 12_000.0), Vec2d.Zero, 0, FlightMode.Physics, 0);

        Assert.True(progress.Track(challenge, sim));
        Assert.True(progress.IsCompleted(challenge.Id));

        ChallengeProgress loaded = ChallengeProgress.FromJson(progress.ToJson());

        Assert.Equal(ChallengeProgress.CurrentVersion, loaded.Version);
        Assert.True(loaded.IsCompleted(challenge.Id));
        Assert.False(loaded.IsFailed(challenge.Id));
        Assert.Equal(challenge.Steps.Count, loaded.CompletedSteps(challenge.Id));
        Assert.Equal(progress.ToJson(), loaded.ToJson());

        // Un archivo retocado a mano no puede adelantar un paso posterior sin
        // los anteriores: el orden que exige el vuelo se exige también al
        // cargar.
        const string outOfOrder = """
            {
              "Version": 1,
              "Challenges": [
                {
                  "ChallengeId": "challenge_10km",
                  "CompletedSteps": ["step_10km"],
                  "Completed": false,
                  "Failed": false
                }
              ]
            }
            """;

        Assert.Throws<ChallengeException>(() => ChallengeProgress.FromJson(outOfOrder));
    }

    [Fact]
    public void SembrarPasosEnOrden_LosDejaCumplidos()
    {
        var system = Default;
        var earth = system.Require("Earth");
        double angle = TestVessels.DryAngle(system, earth);
        var sim = LandedOn(system, earth, angle);
        Challenge challenge = ChallengeCatalog.Require("challenge_10km");

        string firstStep = challenge.Steps[0].Id;

        Assert.True(challenge.TryRestore(new[] { firstStep }));
        Assert.Equal(1, challenge.CompletedStepCount);
        Assert.Equal(new[] { firstStep }, challenge.CompletedStepIds);
        Assert.Equal(ChallengeState.InProgress, challenge.State);
        Assert.False(challenge.Completed);
        Assert.Equal(challenge.Steps[1].Id, challenge.NextStep!.Id);

        // Sembrar es estado, no una nueva medicion: el paso sembrado queda
        // cumplido aunque el vuelo actual ya no lo cumpla (la nave esta en el
        // suelo, por debajo de los 5 km).
        Assert.False(challenge.Update(sim));
        Assert.Equal(1, challenge.CompletedStepCount);
        Assert.Equal(new[] { firstStep }, challenge.CompletedStepIds);
    }

    [Fact]
    public void SembrarUnPasoSaltado_SeRechazaYNoCambiaNada()
    {
        var system = Default;
        var earth = system.Require("Earth");
        double angle = TestVessels.DryAngle(system, earth);
        var sim = LandedOn(system, earth, angle);
        Challenge challenge = ChallengeCatalog.Require("challenge_10km");

        // El catalogo pide el paso de 5 km antes que el de 10 km: un archivo
        // que solo trae el segundo no es un prefijo valido.
        Assert.False(challenge.TryRestore(new[] { challenge.Steps[1].Id }));
        Assert.Equal(0, challenge.CompletedStepCount);
        Assert.Empty(challenge.CompletedStepIds);
        Assert.Equal(ChallengeState.InProgress, challenge.State);
        Assert.False(challenge.Completed);
        Assert.Equal(challenge.Steps[0].Id, challenge.NextStep!.Id);

        // Un identificador que no es del desafio tampoco se acepta, y el
        // rechazo no deja el primer paso a medio sembrar.
        Assert.False(challenge.TryRestore(new[] { challenge.Steps[0].Id, "step_inventado" }));
        Assert.Equal(0, challenge.CompletedStepCount);
        Assert.Empty(challenge.CompletedStepIds);
        Assert.Equal(challenge.Steps[0].Id, challenge.NextStep!.Id);

        // Despues del rechazo el vuelo sigue evaluando desde el primer paso.
        sim.RestoreState(10, Vec2d.FromAngle(angle, earth.Radius + 7_000.0), Vec2d.Zero, 0, FlightMode.Physics, 0);

        Assert.True(challenge.Update(sim));
        Assert.Equal(1, challenge.CompletedStepCount);
        Assert.Equal(new[] { challenge.Steps[0].Id }, challenge.CompletedStepIds);
        Assert.Equal(challenge.Steps[1].Id, challenge.NextStep!.Id);
    }

    [Fact]
    public void UnDesafioSembradoCompleto_InformaCompletado()
    {
        var system = Default;
        var earth = system.Require("Earth");
        double angle = TestVessels.DryAngle(system, earth);
        var sim = LandedOn(system, earth, angle);
        Challenge challenge = ChallengeCatalog.Require("challenge_10km");
        string[] allSteps = challenge.Steps.Select(step => step.Id).ToArray();

        Assert.True(challenge.TryRestore(allSteps));
        Assert.True(challenge.Completed);
        Assert.False(challenge.Failed);
        Assert.Equal(ChallengeState.Completed, challenge.State);
        Assert.Equal(challenge.Steps.Count, challenge.CompletedStepCount);
        Assert.Equal(allSteps, challenge.CompletedStepIds);
        Assert.Null(challenge.NextStep);

        // Es lo que mira el HUD para escribir "completado": un vuelo en el
        // suelo no puede devolver el desafio al primer paso.
        Assert.False(challenge.Update(sim));
        Assert.True(challenge.Completed);
        Assert.Equal(challenge.Steps.Count, challenge.CompletedStepCount);
    }

    /// <summary>
    /// Progreso armado como el archivo: los desafíos nombrados quedan cumplidos
    /// con todos sus pasos y el resto ni siquiera tiene entrada. Se arma por el
    /// mismo camino que la carga real (<see cref="ChallengeProgress.FromJson"/>)
    /// para que un archivo inválido falle acá y no en el juego.
    /// </summary>
    private static ChallengeProgress Completed(params string[] challengeIds)
    {
        var entries = challengeIds.Select(id =>
        {
            Challenge challenge = ChallengeCatalog.Require(id);
            string steps = string.Join(",", challenge.Steps.Select(step => $"\"{step.Id}\""));

            return $"{{\"ChallengeId\":\"{id}\",\"CompletedSteps\":[{steps}]," +
                   "\"Completed\":true,\"Failed\":false}";
        });

        return ChallengeProgress.FromJson(
            $"{{\"Version\":1,\"Challenges\":[{string.Join(",", entries)}]}}");
    }

    [Fact]
    public void ElDesafioActivo_EsElPrimeroQueFaltaCumplir()
    {
        // Sin progreso se juega el primero del catálogo, que es lo que el vuelo
        // hacía siempre y tiene que seguir haciendo.
        Assert.Equal("challenge_10km", ChallengeCatalog.Active(Completed()).Id);

        // Cumplida la altura, el vuelo pasa a la órbita. Sin esto los otros dos
        // desafíos del catálogo sólo existían en las pruebas.
        Assert.Equal("challenge_orbit", ChallengeCatalog.Active(Completed("challenge_10km")).Id);

        Assert.Equal(
            "challenge_return",
            ChallengeCatalog.Active(Completed("challenge_10km", "challenge_orbit")).Id);

        // Con los tres cumplidos no hay uno nuevo: se queda el último, que
        // reúne altura, órbita y regreso, en vez de volver al primero como si
        // el progreso guardado no existiera.
        Assert.Equal(
            "challenge_return",
            ChallengeCatalog.Active(Completed("challenge_10km", "challenge_orbit", "challenge_return")).Id);

        Assert.Throws<ArgumentNullException>(() => ChallengeCatalog.Active(null!));
    }

    [Fact]
    public void UnDesafioFallido_SigueSiendoElActivo()
    {
        // Fallar no es cumplir: la nave destruida deja el desafío pendiente y el
        // vuelo siguiente lo vuelve a proponer en lugar de saltarlo.
        ChallengeProgress failed = ChallengeProgress.FromJson(
            "{\"Version\":1,\"Challenges\":[{" +
            "\"ChallengeId\":\"challenge_10km\"," +
            "\"CompletedSteps\":[],\"Completed\":false,\"Failed\":true}]}");

        Assert.Equal("challenge_10km", ChallengeCatalog.Active(failed).Id);
    }
}
