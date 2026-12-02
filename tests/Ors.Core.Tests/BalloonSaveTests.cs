using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica que la reserva de gas del globo sobreviva a guardar y cargar: un
/// globo a medio gastar vuelve con lo que le quedaba, uno agotado no revive, y
/// una partida escrita antes de que el gas viajara al archivo abre con el globo
/// lleno, que es el caso declarado de compatibilidad hacia atrás.
/// </summary>
public class BalloonSaveTests
{
    private static readonly SolarSystem World = DefaultSolarSystem.Create();

    /// <summary>Densidad de aire con la que el globo sustenta y gasta gas.</summary>
    private const double AirDensity = 0.005;

    private const double Gravity = 9.8;

    private static Vessel BalloonVessel()
    {
        var vessel = new Vessel("Globo");
        vessel.AddPart(PartCatalog.Require("probe_core"), 0, 0);
        vessel.AddPart(PartCatalog.Require("balloon_2x2"), 0, 2);
        return vessel;
    }

    private static PartInstance BalloonOf(Vessel vessel)
        => vessel.Parts.First(part => BalloonRules.IsBalloon(part.Definition));

    private static FlightSimulator Launched(Vessel vessel)
    {
        var earth = World.Require("Earth");
        var state = new OrbitalState(0, new Vec2d(earth.Radius + 100_000, 0), new Vec2d(0, 1_500));
        return new FlightSimulator(World, vessel, earth, state);
    }

    [Fact]
    public void ElGloboGuardadoYLeido_ConservaElGasQueLeQuedaba()
    {
        Vessel vessel = BalloonVessel();
        PartInstance balloon = BalloonOf(vessel);

        // Un globo que sustentó 30 de los 90 segundos que trae lleno.
        double spent = BalloonRules.Consume(vessel, AirDensity, Gravity, 30.0);
        Assert.Equal(30.0, spent, 9);

        double remaining = BalloonRules.RemainingGas(balloon);
        Assert.Equal(BalloonRules.InflationSeconds - 30.0, remaining, 9);

        var sim = Launched(vessel);
        string json = SaveGameService.ToJson(SaveGameService.Capture(sim));

        Assert.Contains("\"GasRemaining\"", json, System.StringComparison.Ordinal);

        FlightSimulator loaded = SaveGameService.Load(json, World);

        Assert.Equal(remaining, BalloonRules.RemainingGas(BalloonOf(loaded.Vessel)), 9);
    }

    [Fact]
    public void UnaPartidaSinElCampo_Nuevo_AbreConElGloboLleno()
    {
        // Una partida escrita antes de que el gas viajara al archivo no tiene el
        // campo. Al abrirla el globo queda lleno: no hay dato que perder, y así
        // se declara en la documentación del formato.
        var sim = Launched(BalloonVessel());
        string json = SaveGameService.ToJson(SaveGameService.Capture(sim));

        string sinGas = System.Text.RegularExpressions.Regex.Replace(
            json,
            ",\\s*\"GasRemaining\":\\s*[0-9.eE+-]+",
            string.Empty);

        Assert.DoesNotContain("GasRemaining", sinGas, System.StringComparison.Ordinal);

        FlightSimulator loaded = SaveGameService.Load(sinGas, World);

        PartInstance balloon = BalloonOf(loaded.Vessel);
        Assert.Equal(BalloonRules.InflationSeconds, BalloonRules.RemainingGas(balloon), 9);
        Assert.True(BalloonRules.IsInflated(balloon));
    }

    [Fact]
    public void UnGloboAgotado_SeGuardaAgotadoYNoReviveAlCargar()
    {
        Vessel vessel = BalloonVessel();
        PartInstance balloon = BalloonOf(vessel);

        BalloonRules.Consume(vessel, AirDensity, Gravity, BalloonRules.InflationSeconds);
        Assert.False(BalloonRules.IsInflated(balloon));

        var sim = Launched(vessel);
        FlightSimulator loaded = SaveGameService.Load(
            SaveGameService.ToJson(SaveGameService.Capture(sim)),
            World);

        PartInstance reloaded = BalloonOf(loaded.Vessel);
        Assert.Equal(0.0, BalloonRules.RemainingGas(reloaded), 9);
        Assert.False(BalloonRules.IsInflated(reloaded));
    }
}
