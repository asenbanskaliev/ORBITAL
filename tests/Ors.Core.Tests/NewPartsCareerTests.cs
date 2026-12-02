using Ors.Core.Career;
using Ors.Core.Challenges;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica que las piezas nuevas del catálogo entren en la economía de carrera
/// y que los desafíos sigan siendo alcanzables con la masa actual.
///
/// Las seis piezas del cambio son las cinco que ORS no tenía
/// (<c>booster_solid_1x2</c>, <c>fuel_pipe_1x1</c>, <c>wheel_1x1</c>,
/// <c>balloon_2x2</c>, <c>escape_tower_1x2</c>) más la cápsula, cuya masa seca
/// pasó de 1 a 4 t y con ella su precio: es la pieza que ya existía y cambió.
///
/// El criterio de desbloqueo que estas pruebas fijan es el que aplica el
/// código, no una intuición: <see cref="UpgradeTree"/> no es una compuerta
/// universal. Sólo bloquea las nueve piezas que declara en
/// <see cref="CareerUpgrade.UnlockedParts"/>, y el resto del catálogo se compra
/// pieza por pieza con <see cref="CareerRules.Buy"/> al precio de
/// <see cref="CareerRules.PriceOf"/>. Ninguna de las cinco piezas nuevas figura
/// en una mejora, así que se compran con créditos desde el principio.
/// </summary>
public class NewPartsCareerTests
{
    private static readonly string[] NewParts =
    {
        "booster_solid_1x2",
        "fuel_pipe_1x1",
        "wheel_1x1",
        "balloon_2x2",
        "escape_tower_1x2",
    };

    private const string Capsule = "capsule_small";

    [Fact]
    public void LasSeisPiezasDelCambio_TienenPrecioPositivo()
    {
        // Precio = base de categoría + 10 créditos por tonelada seca.
        // Motor 400 + 10 × 2 = 420; Structural 40 + 10 × 0,10 / 0,5 / 1,5;
        // Utility 100 + 10 × 0,4; Command 500 + 10 × 4.
        var expected = new Dictionary<string, int>
        {
            ["booster_solid_1x2"] = 420,
            ["fuel_pipe_1x1"] = 41,
            ["wheel_1x1"] = 45,
            ["balloon_2x2"] = 104,
            ["escape_tower_1x2"] = 55,
            [Capsule] = 540,
        };

        // La masa de la cápsula es la premisa del cálculo: si vuelve a cambiar,
        // esta prueba tiene que fallar acá y no en un número suelto.
        Assert.Equal(4.0, PartCatalog.Require(Capsule).DryMass, 6);

        foreach ((string partId, int price) in expected)
        {
            Assert.Equal(price, CareerRules.PriceOf(partId));
            Assert.True(CareerRules.PriceOf(partId) > 0, $"{partId} no puede salir gratis");

            // Todas se pueden comprar con los fondos de una carrera nueva, sin
            // premio de misión de por medio.
            Assert.True(
                CareerRules.PriceOf(partId) <= CareerRules.StartingFunds,
                $"{partId} cuesta más que los fondos iniciales");
        }
    }

    [Fact]
    public void LasPiezasNuevas_NoEstanDetrasDeUnaMejora()
    {
        string[] gated = UpgradeTree.All
            .SelectMany(upgrade => upgrade.UnlockedParts)
            .ToArray();

        var career = CareerRules.NewCareer();

        foreach (string partId in NewParts)
        {
            // El árbol no las declara: comprar mejoras no es la vía para tenerlas.
            Assert.DoesNotContain(partId, gated, StringComparer.OrdinalIgnoreCase);

            // Y la carrera tampoco las regala al empezar: cuestan créditos.
            Assert.False(CareerRules.IsUnlocked(career, partId), $"{partId} salió desbloqueada");
        }

        // La consecuencia del criterio: sin comprar ninguna mejora, una carrera
        // nueva puede comprar las cinco con sus fondos iniciales.
        int total = NewParts.Sum(CareerRules.PriceOf);
        Assert.True(total <= CareerRules.StartingFunds);

        foreach (string partId in NewParts)
        {
            Assert.True(CareerRules.Buy(career, partId).Success, $"no se pudo comprar {partId}");
            Assert.True(CareerRules.IsUnlocked(career, partId));
        }

        Assert.Equal(CareerRules.StartingFunds - total, career.Funds, 6);
        Assert.Empty(CareerUpgrades.Ids(career));
    }

    [Fact]
    public void LaTienda_DescuentaElPrecioYRechazaSinFondos()
    {
        foreach (string partId in NewParts)
        {
            int price = CareerRules.PriceOf(partId);

            // Con los créditos justos: la compra entra y el saldo queda en cero.
            var career = new CareerState { Funds = price };

            UnlockResult bought = CareerRules.Buy(career, partId);

            Assert.True(bought.Success, $"no se pudo comprar {partId} con {price} créditos");
            Assert.Null(bought.Rejection);
            Assert.True(CareerRules.IsUnlocked(career, partId));
            Assert.Equal(0.0, career.Funds, 6);

            // Un crédito menos: no alcanza, no se descuenta nada y la pieza sigue
            // bloqueada, así que la nave que la use no se puede construir.
            var poor = new CareerState { Funds = price - 1 };

            UnlockResult rejected = CareerRules.Buy(poor, partId);

            Assert.False(rejected.Success);
            Assert.Contains("fondos", rejected.Rejection);
            Assert.Equal(price - 1, poor.Funds, 6);
            Assert.False(CareerRules.IsUnlocked(poor, partId));
            Assert.Empty(poor.UnlockedParts);
            Assert.False(CareerRules.CanBuild(poor, new[] { partId }, out _));
        }
    }

    /// <summary>
    /// El desafío de los 10 km se sigue alcanzando con las piezas que la carrera
    /// entrega al empezar, y esa nave lleva la cápsula de 4 t: es la
    /// comprobación de que el aumento de masa no volvió imposible el primer
    /// objetivo del catálogo.
    ///
    /// Se vuela de verdad, no se teletransporta la nave: despegue desde el suelo
    /// seco de la Tierra con el piloto de ascenso del núcleo, que es el mismo
    /// que usa el jugador. El piloto apunta a 25 km y estira el giro hasta los
    /// 60 km para no cortar el motor antes de la marca y para que el perfil sea
    /// casi vertical: lo que se mide es si el conjunto sube, no si el piloto
    /// sabe virar.
    /// </summary>
    [Fact]
    public void ElDesafioDeDiezKilometros_SeAlcanzaConElCatalogoInicial()
    {
        SolarSystem system = DefaultSolarSystem.Create();
        CelestialBody earth = system.Require("Earth");
        double angle = TestVessels.DryAngle(system, earth);

        var career = CareerRules.NewCareer();
        Vessel vessel = StarterStack(career);

        // La masa que se lleva al despegue incluye la cápsula de 4 t.
        Assert.Equal(4.0, PartCatalog.Require(Capsule).DryMass, 6);
        Assert.True(vessel.DryMass >= PartCatalog.Require(Capsule).DryMass);

        // Un metro de aire bajo la nave, como en las pruebas de vuelo: el
        // origen de la pila es el centro del motor, así que apoyarla en el
        // terreno dejaría la tobera enterrada y la detección de contacto no la
        // dejaría despegar.
        double radius = system.SurfaceRadiusAt(earth, angle) + 1.0;
        var state = new OrbitalState(0, Vec2d.FromAngle(angle, radius), Vec2d.Zero);
        var sim = new FlightSimulator(system, vessel, earth, state);

        // La actitud de una nave apoyada la fija quien la apoya: el eje del motor
        // mira al centro del cuerpo, así que el empuje sale radial.
        sim.RestoreState(
            0,
            Vec2d.FromAngle(angle, radius),
            Vec2d.Zero,
            angle - System.Math.PI / 2.0,
            FlightMode.Landed,
            0);
        sim.Launch();
        Assert.Equal(FlightMode.Physics, sim.Mode);

        var pilot = new AscentGuidance { TargetAltitude = 25_000.0, TurnEndAltitude = 60_000.0 };
        Challenge challenge = ChallengeCatalog.Require("challenge_10km");
        double maxAltitude = 0.0;

        // Tope de 300 s simulados, muy por encima de los 65 s que tarda la pila
        // mínima en cruzar los 10 km: el margen no esconde un vuelo al límite.
        for (int step = 0; step < 3_000 && !challenge.Completed && sim.Mode is FlightMode.Physics; step++)
        {
            pilot.Update(sim);

            // El piloto fija la actitud pero no la sostiene: el empuje sale por
            // debajo del centro de masa, así que sin ruedas de reacción la nave
            // gira sola. Acá se mantiene el giro en cero para medir una cosa por
            // vez: si la masa de la cápsula deja alcanzar la altura.
            sim.RigidBody.AngularVelocity = 0;

            sim.AdvancePhysics(0.1);
            challenge.Update(sim);
            maxAltitude = System.Math.Max(maxAltitude, sim.Altitude);
        }

        Assert.True(
            challenge.Completed,
            $"desafío {challenge.State}, vuelo {sim.Mode}, altura máxima {maxAltitude:F0} m, "
            + $"t {sim.Time:F1} s, combustible {vessel.FuelMass:F2} t, "
            + $"empuje {vessel.ActiveThrust:F1} tf, masa {vessel.TotalMass:F2} t");
        Assert.False(challenge.Failed);
        Assert.Equal(challenge.Steps.Count, challenge.CompletedStepCount);
    }

    /// <summary>
    /// Cohete armado sólo con piezas que la carrera desbloquea al empezar, en la
    /// disposición de pila del editor. Si alguien saca una pieza del conjunto
    /// inicial, esta prueba falla al construir la nave.
    ///
    /// Lleva dos motores y dos tanques a propósito: el desbloqueo de carrera es
    /// del tipo de pieza, no de una unidad, así que repetir una pieza que ya se
    /// tiene no cuesta créditos. La pila mínima de un motor y un tanque también
    /// pasa el desafío, pero con ocho metros de margen sobre los 10 000 (se midió
    /// con este mismo perfil de vuelo); el par de motores lo pasa con holgura y
    /// deja la prueba lejos del borde.
    /// </summary>
    private static Vessel StarterStack(CareerState career)
    {
        var vessel = new Vessel("Inicial");

        foreach ((string partId, double gridX, double gridY) in new[]
        {
            ("engine_kolibri", 0.0, 0.0),
            ("engine_kolibri", 1.0, 0.0),
            ("tank_1x2", 0.0, 1.0),
            ("tank_1x2", 1.0, 1.0),
            ("capsule_small", 0.0, 3.0),
            ("parachute_2x1", 0.0, 5.0),
        })
        {
            Assert.True(CareerRules.IsUnlocked(career, partId), $"{partId} no viene con la carrera nueva");
            vessel.AddPart(PartCatalog.Require(partId), gridX, gridY);
        }

        // Las aletas van al costado del tanque, como en el editor.
        Assert.True(CareerRules.IsUnlocked(career, "fin_small"));
        vessel.AddPart(PartCatalog.Require("fin_small"), 2.0, 1.0);

        return vessel;
    }
}
