using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Campana C-12 (item 668, tercera tanda de C19-B): las dos copias del momento de
/// inercia de una placa, contra la tabla del catalogo.
///
/// **Riesgo al que sirve.** R07 (P0: dos copias de inercia sin atar) y R41
/// (duplicacion: la misma deuda), <c>pre19-matriz.csv:8</c> y <c>:42</c>. La
/// tabla de cobertura de <c>C19-CAMPANAS.md:1331</c> y <c>:1342</c> asigna las
/// dos filas a esta campana; la tarjeta es <c>C19-CAMPANAS.md:713-756</c> y no
/// depende de ninguna decision del propietario (el piso de 1e-6 es
/// representacion, no fisica).
///
/// **Oraculo independiente.** La tabla congelada con la ley del momento de una
/// placa rectangular, <c>I = m (w^2 + h^2) / 12</c>, evaluada en la prueba con
/// los literales del catalogo --no copiada como decimal impreso, porque
/// <c>2.33333</c> no soporta ni 1e-14 (<c>C19-TOLERANCIAS.md:231-247</c>)--.
/// Tres lados: la tabla, una nave de una sola pieza por pieza
/// (<c>Vessel.Inertia</c>, con el centro de masa en la pieza, asi que el termino
/// de ejes paralelos es cero) y el escombro que deja <c>SeparateStage</c>
/// (<c>Debris.Body.Inertia</c>, que es la segunda copia,
/// <c>FlightSimulator.cs:1236-1249</c>).
///
/// **Fixture.** <c>engine_hawk</c> (2x2, 3,5 t) + <c>tank_2x4</c> (2x4, 2,0 t
/// secas + 18,0 t lleno) + <c>decoupler_2x1</c> (2x1, 0,4 t) + <c>probe_core</c>
/// (1x1, 3,0 t). El separador pertenece a la etapa de abajo porque
/// <c>RecalculateStages</c> lo agrega y despues cierra la etapa
/// (<c>Vessel.cs:645-655</c>): los escombros son Hawk, tanque y separador, y la
/// sonda queda en la nave. La prueba afirma ese conjunto como parte de la regla.
///
/// **Tolerancia.** <c>1e-14</c> relativa, no 1e-15 (<c>C19-CAMPANAS.md:744-750</c>
/// y <c>C19-TOLERANCIAS.md:195-229</c>): las dos copias son la misma expresion, de
/// modo que la diferencia esperada es 0; el margen se compra contra una
/// reescritura futura de una de las dos, no contra el redondeo de hoy. Una
/// constante cambiada (12 a 10) da 20 %, trece ordenes por encima.
/// </summary>
public class CampaignC12Tests
{
    /// <summary>
    /// Tolerancia relativa de la inercia: 1e-14, la de la tarjeta y la revision
    /// de tolerancias.
    /// </summary>
    private const double Tolerance = 1e-14;

    /// <summary>
    /// Una fila de la tabla congelada: pieza, forma, masa y la linea del catalogo
    /// de la que salen los tres literales.
    /// </summary>
    private readonly record struct Placa(string Id, double Width, double Height, double Mass, string Where)
    {
        /// <summary>Momento propio de la placa alrededor de su centro: <c>m (w^2 + h^2) / 12</c>.</summary>
        public double ExpectedInertia => Mass * (Width * Width + Height * Height) / 12.0;
    }

    /// <summary>
    /// La tabla congelada del fixture, con la forma cerrada y la linea del
    /// catalogo. El tanque va lleno: 2,0 t secas mas 18,0 t de combustible.
    /// </summary>
    private static readonly Placa[] Placas =
    {
        new("engine_hawk", 2.0, 2.0, 3.5, "PartCatalog.cs:200-201"),
        new("tank_2x4", 2.0, 4.0, 20.0, "PartCatalog.cs:134-136"),
        new("decoupler_2x1", 2.0, 1.0, 0.4, "PartCatalog.cs:451-454"),
        new("probe_core", 1.0, 1.0, 3.0, "PartCatalog.cs:87-90"),
    };

    /// <summary>Las tres piezas que la etapa de abajo descarta, en orden alfabetico.</summary>
    private static readonly string[] EscombrosEsperados =
    {
        "decoupler_2x1",
        "engine_hawk",
        "tank_2x4",
    };

    /// <summary>
    /// La pila del fixture: motor abajo, tanque, separador y sonda arriba.
    /// </summary>
    private static Vessel Stack()
    {
        var vessel = new Vessel("Pila");
        vessel.AddPart(PartCatalog.Require("engine_hawk"), 0, 0);
        vessel.AddPart(PartCatalog.Require("tank_2x4"), 0, 2);
        vessel.AddPart(PartCatalog.Require("decoupler_2x1"), 0, 6);
        vessel.AddPart(PartCatalog.Require("probe_core"), 0, 7);
        return vessel;
    }

    /// <summary>
    /// La regla: cada placa tiene el momento de la ley por la ruta de la nave y
    /// por la ruta del escombro, y las dos copias dan el mismo numero.
    /// </summary>
    [Fact]
    public void InerciaDeUnaPlaca_LaNaveYElEscombroDanElNumeroDeLaTabla()
    {
        // Lado 1 y 2: la tabla contra una nave de una sola pieza por pieza. Con
        // una sola pieza el centro de masa cae en la pieza y el termino de ejes
        // paralelos es cero, asi que la nave mide el momento propio.
        foreach (Placa placa in Placas)
        {
            var single = new Vessel(placa.Id);
            PartInstance part = single.AddPart(PartCatalog.Require(placa.Id), 0, 0);

            Assert.True(
                System.Math.Abs(part.CurrentMass - placa.Mass) <= Tolerance * placa.Mass,
                $"masa de {placa.Id} {part.CurrentMass:0.############} t contra {placa.Mass:0.############} t " +
                $"de la tabla ({placa.Where})");

            Assert.True(
                System.Math.Abs(single.Inertia - placa.ExpectedInertia) <= Tolerance * placa.ExpectedInertia,
                $"inercia de {placa.Id} en la nave {single.Inertia:0.############} t*m^2 contra " +
                $"{placa.ExpectedInertia:0.############} t*m^2 de m*(w^2+h^2)/12 con " +
                $"w {placa.Width}, h {placa.Height}, m {placa.Mass} ({placa.Where})");
        }

        // Lado 3: el escombro. La etapa de abajo es el motor, el tanque y el
        // separador; la sonda se queda en la nave.
        Vessel ship = Stack();
        var system = DefaultSolarSystem.Create();
        CelestialBody earth = system.Require("Earth");
        var simulator = new FlightSimulator(
            system,
            ship,
            earth,
            new OrbitalState(0.0, new Vec2d(earth.Radius + 100_000.0, 0.0), Vec2d.Zero));

        StageSeparation separation = simulator.SeparateStage();

        Assert.True(separation.Separated, "la pila tiene dos etapas y el separador cierra la de abajo");
        Assert.Equal(EscombrosEsperados.Length, simulator.Debris.Count);

        string[] debrisIds = simulator.Debris
            .Select(debris => debris.Part.Definition.Id)
            .OrderBy(id => id, System.StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(EscombrosEsperados, debrisIds);

        Assert.Equal("probe_core", Assert.Single(ship.Parts, part => part.Attached).Definition.Id);

        foreach (Debris debris in simulator.Debris)
        {
            string id = debris.Part.Definition.Id;
            Placa placa = Placas.Single(row => row.Id == id);

            Assert.True(
                System.Math.Abs(debris.Body.Mass - placa.Mass) <= Tolerance * placa.Mass,
                $"masa del escombro {id} {debris.Body.Mass:0.############} t contra {placa.Mass:0.############} t");

            Assert.True(
                System.Math.Abs(debris.Body.Inertia - placa.ExpectedInertia) <= Tolerance * placa.ExpectedInertia,
                $"inercia del escombro {id} {debris.Body.Inertia:0.############} t*m^2 contra " +
                $"{placa.ExpectedInertia:0.############} t*m^2 de la tabla ({placa.Where})");
        }

        // La nave que queda es una sola pieza, asi que su inercia es la de la
        // sonda, y el cuerpo rigido tiene que llevar ese mismo numero.
        double probeInertia = Placas.Single(row => row.Id == "probe_core").ExpectedInertia;

        Assert.True(
            System.Math.Abs(ship.Inertia - probeInertia) <= Tolerance * probeInertia,
            $"inercia de la nave que queda {ship.Inertia:0.############} t*m^2 contra {probeInertia:0.############} " +
            "t*m^2 de la sonda");

        Assert.True(
            System.Math.Abs(simulator.RigidBody.Inertia - ship.Inertia) <= Tolerance * ship.Inertia,
            $"inercia del cuerpo rigido {simulator.RigidBody.Inertia:0.############} t*m^2 contra la de la nave " +
            $"{ship.Inertia:0.############} t*m^2: la separacion tiene que sincronizar la masa con la nave");
    }
}
