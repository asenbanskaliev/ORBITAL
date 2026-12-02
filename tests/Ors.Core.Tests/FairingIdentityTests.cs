using Ors.Core.Parts;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica que el carenado se reconozca de una sola forma en el núcleo y en el
/// HUD (ítem 448).
///
/// El reconocimiento vive en <see cref="PartDefinition.IsFairing"/> y lo leen las
/// dos rutas: la zona de activación que ofrece separarlo y la línea de telemetría
/// del HUD. Las dos fórmulas anteriores coincidían con el catálogo de hoy
/// (<c>fairing_2x2</c> es el único id con ese prefijo y es aerodinámico), así que
/// la prueba fija la regla con una pieza construida con el prefijo fuera de la
/// categoría aerodinámica, que es el único caso que las separaba.
/// </summary>
public class FairingIdentityTests
{
    /// <summary>Id de la pieza sintética: lleva el prefijo pero no la categoría.</summary>
    private const string FairingOutsideAerodynamicId = "fairing_2x2_prueba";

    /// <summary>Prefijo con el que el catálogo y el núcleo reconocen un carenado.</summary>
    private const string FairingPrefix = "fairing";

    /// <summary>
    /// Nave de una etapa con una pieza de mando propio encima, para consultar las
    /// zonas que ofrece sin que otra acción se cruce.
    /// </summary>
    private static (Vessel Vessel, PartInstance Part) ConPieza(string id, PartCategory category)
    {
        var vessel = TestVessels.SingleStage();
        var definition = new PartDefinition
        {
            Id = id,
            DisplayName = "Carenado de prueba",
            Category = category,
            Width = 2,
            Height = 2,
            DryMass = 0.1,
        };

        return (vessel, vessel.AddPart(definition, 0, 8));
    }

    [Fact]
    public void ElCarenadoDelCatalogo_SeReconoceYOfreceSepararlo()
    {
        var vessel = TestVessels.SingleStage();
        PartInstance fairing = vessel.AddPart(PartCatalog.Require("fairing_2x2"), 0, 8);

        // Las dos rutas dan el mismo veredicto: el predicado que publica el
        // núcleo (lo lee el HUD) y la zona que ofrece separarlo.
        Assert.True(fairing.Definition.IsFairing);
        Assert.Contains(
            ActivationZones.Zones(vessel),
            zone => zone.Part == fairing && zone.Action == ActivationAction.SplitFairing);
    }

    [Fact]
    public void UnCarenadoFueraDeAerodinamica_NoSeReconoceNiOfreceSepararlo()
    {
        (Vessel vessel, PartInstance part) =
            ConPieza(FairingOutsideAerodynamicId, PartCategory.Structural);

        // La misma pieza que antes ofrecía la zona sólo por su id: las dos rutas
        // tienen que darle el mismo veredicto, el del predicado común.
        Assert.False(part.Definition.IsFairing);
        Assert.DoesNotContain(
            ActivationZones.Zones(vessel),
            zone => zone.Part == part && zone.Action == ActivationAction.SplitFairing);
    }

    [Fact]
    public void EnElCatalogo_ElPrefijoYLaCategoriaDanElMismoVeredicto()
    {
        // El catálogo tiene hoy un solo id con el prefijo (fairing_2x2) y es
        // aerodinámico, así que la categoría no mueve ninguna pieza de fábrica.
        // La prueba fija esa igualdad: el prefijo sólo aparece en Aerodinámica y
        // todo el catálogo coincide con la fórmula del prefijo. Si mañana aparece
        // un carenado en otra categoría, este caso lo obliga a ser una decisión.
        PartDefinition[] conPrefijo = PartCatalog.All
            .Where(definition => definition.Id.StartsWith(FairingPrefix, StringComparison.OrdinalIgnoreCase))
            .ToArray();

        Assert.NotEmpty(conPrefijo);
        Assert.All(conPrefijo, definition => Assert.Equal(PartCategory.Aerodynamic, definition.Category));
        Assert.All(
            PartCatalog.All,
            definition => Assert.Equal(
                definition.Id.StartsWith(FairingPrefix, StringComparison.OrdinalIgnoreCase),
                definition.IsFairing));
    }
}
