using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica el color propio de cada pieza: que viaje con la nave en la partida y
/// en el plano guardado, que dos piezas del mismo tipo conserven colores
/// distintos y que una pieza sin color propio no escriba el campo, de modo que
/// el catalogo siga mandando y una partida vieja se abra igual que antes.
/// </summary>
public class PartColorTests
{
    private static readonly SolarSystem World = DefaultSolarSystem.Create();

    private const string TankId = "tank_2x4";

    private static readonly PartColor Blue = new(0x1C, 0x5E, 0xBA);

    private static readonly PartColor Red = new(0xD9, 0x26, 0x33);

    /// <summary>Nave con dos tanques iguales: el caso de dos piezas del mismo tipo.</summary>
    private static Vessel VesselWithTwoTanks()
    {
        var vessel = new Vessel("Dos tanques");
        vessel.AddPart(PartCatalog.Require("probe_core"), 0, 0);
        vessel.AddPart(PartCatalog.Require(TankId), 0, 2);
        vessel.AddPart(PartCatalog.Require(TankId), 0, 6);
        return vessel;
    }

    /// <summary>Los tanques en el orden en que se apilan: el de abajo primero.</summary>
    private static PartInstance[] Tanks(Vessel vessel)
        => vessel.Parts
            .Where(part => part.Definition.Id == TankId)
            .OrderBy(part => part.GridY)
            .ToArray();

    private static FlightSimulator Launched(Vessel vessel)
    {
        CelestialBody earth = World.Require("Earth");
        var state = new OrbitalState(0, new Vec2d(earth.Radius + 100_000, 0), new Vec2d(0, 1_500));
        return new FlightSimulator(World, vessel, earth, state);
    }

    [Fact]
    public void UnColorPorPieza_SobreviveAlGuardadoDeLaPartida()
    {
        Vessel vessel = VesselWithTwoTanks();
        Tanks(vessel)[0].CustomColor = Blue;

        string json = SaveGameService.ToJson(SaveGameService.Capture(Launched(vessel)));
        Assert.Contains($"\"CustomColor\": \"{Blue.ToHex()}\"", json, System.StringComparison.Ordinal);

        PartInstance[] loaded = Tanks(SaveGameService.Load(json, World).Vessel);

        Assert.Equal(Blue, loaded[0].CustomColor);
        Assert.Null(loaded[1].CustomColor);
    }

    [Fact]
    public void DosPiezasDelMismoTipo_ConservanColoresDistintos()
    {
        Vessel vessel = VesselWithTwoTanks();
        PartInstance[] tanks = Tanks(vessel);
        tanks[0].CustomColor = Blue;
        tanks[1].CustomColor = Red;

        string json = SaveGameService.ToJson(SaveGameService.Capture(Launched(vessel)));
        Assert.Contains(Blue.ToHex(), json, System.StringComparison.Ordinal);
        Assert.Contains(Red.ToHex(), json, System.StringComparison.Ordinal);

        PartInstance[] loaded = Tanks(SaveGameService.Load(json, World).Vessel);

        Assert.Equal(Blue, loaded[0].CustomColor);
        Assert.Equal(Red, loaded[1].CustomColor);
        Assert.NotEqual(loaded[0].CustomColor, loaded[1].CustomColor);
    }

    [Fact]
    public void ElPlanoDeLaNave_ConservaElColorDeCadaPieza()
    {
        Vessel vessel = VesselWithTwoTanks();
        PartInstance[] tanks = Tanks(vessel);
        tanks[0].CustomColor = Red;
        tanks[1].CustomColor = Blue;

        string json = VesselDesignStore.ToJson(vessel);
        Assert.Contains(Red.ToHex(), json, System.StringComparison.Ordinal);
        Assert.Contains(Blue.ToHex(), json, System.StringComparison.Ordinal);

        PartInstance[] loaded = Tanks(VesselDesignStore.FromJson(json));

        Assert.Equal(Red, loaded[0].CustomColor);
        Assert.Equal(Blue, loaded[1].CustomColor);
    }

    [Fact]
    public void UnaPiezaSinColorPropio_NoEscribeElCampoYVuelveSinColor()
    {
        // El valor por defecto es "sin color propio": manda el color del catalogo
        // y el archivo no cambia. Es lo que deja abiertas las partidas y los
        // planos escritos antes de que el color existiera.
        Vessel vessel = VesselWithTwoTanks();

        string partida = SaveGameService.ToJson(SaveGameService.Capture(Launched(vessel)));
        Assert.DoesNotContain("CustomColor", partida, System.StringComparison.Ordinal);
        Assert.All(
            SaveGameService.Load(partida, World).Vessel.Parts,
            part => Assert.Null(part.CustomColor));

        string plano = VesselDesignStore.ToJson(vessel);
        Assert.DoesNotContain("CustomColor", plano, System.StringComparison.Ordinal);
        Assert.All(
            VesselDesignStore.FromJson(plano).Parts,
            part => Assert.Null(part.CustomColor));
    }

    [Fact]
    public void UnColorIlegible_SeRechazaAlCargar()
    {
        Vessel vessel = VesselWithTwoTanks();
        Tanks(vessel)[0].CustomColor = Blue;

        string partida = SaveGameService.ToJson(SaveGameService.Capture(Launched(vessel)))
            .Replace(Blue.ToHex(), "azul", System.StringComparison.Ordinal);

        var error = Assert.Throws<SaveGameException>(() => SaveGameService.Load(partida, World));
        Assert.Equal(
            "La pieza 'tank_2x4' tiene un color 'azul' que no es #RRGGBB.",
            error.Message);

        string plano = VesselDesignStore.ToJson(vessel)
            .Replace(Blue.ToHex(), "azul", System.StringComparison.Ordinal);

        var designError = Assert.Throws<DesignException>(() => VesselDesignStore.FromJson(plano));
        Assert.Equal(
            "La pieza 'tank_2x4' tiene un color 'azul' que no es #RRGGBB.",
            designError.Message);
    }

    [Fact]
    public void ElTextoDelColor_EsCanonicoYVuelveAEntrar()
    {
        // El archivo escribe #RRGGBB en mayusculas, y ese mismo texto vuelve a
        // entrar como el color que lo origino.
        Assert.Equal("#1C5EBA", Blue.ToHex());
        Assert.Equal("#D92633", Red.ToHex());

        Assert.True(PartColor.TryParse(Blue.ToHex(), out PartColor parsed));
        Assert.Equal(Blue, parsed);
    }

    [Fact]
    public void ElTextoDelColor_SeLeeConSuFormaExacta()
    {
        // Recorta los extremos, pero exige el numeral y exactamente seis digitos
        // hexadecimales: un texto con otra forma se rechaza en vez de inventar
        // un color.
        Assert.True(PartColor.TryParse("  #1C5EBA ", out PartColor padded));
        Assert.Equal(Blue, padded);

        Assert.False(PartColor.TryParse(null, out _));
        Assert.False(PartColor.TryParse("   ", out _));
        Assert.False(PartColor.TryParse("#1C5EB", out _));
        Assert.False(PartColor.TryParse("#1C5EBA0", out _));
        Assert.False(PartColor.TryParse("x1C5EBA", out _));
        Assert.False(PartColor.TryParse("#GGGGGG", out _));
    }

    [Fact]
    public void ClonarUnaPieza_ConservaSuColorPropio()
    {
        // La copia de una pieza es una pieza mas de la nave: lleva el mismo color
        // propio que la original.
        Vessel vessel = VesselWithTwoTanks();
        PartInstance tank = Tanks(vessel)[0];
        tank.CustomColor = Blue;

        PartInstance clone = tank.Clone();

        Assert.Equal(Blue, clone.CustomColor);
    }
}
