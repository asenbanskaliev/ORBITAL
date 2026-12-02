using Ors.Core.Parts;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica la adaptacion geometrica entre piezas: una pieza estructural o
/// aerodinamica ajusta su ancho al de la vecina que tiene encima, en vez de
/// exigir una pieza dedicada por diametro.
///
/// La regla se explica en una frase: el ancho adaptado es el ancho horizontal
/// del vecino inmediato de arriba, recortado al rango [0.5, 2.0] veces el ancho
/// original de la pieza; sin vecina arriba o si la pieza no adapta, conserva su
/// ancho.
///
/// Nada de esto mueve la geometria real de la nave: son los numeros y las
/// reglas que la capa de juego usa para dibujar y para explicar por que una
/// pieza no se adapta.
/// </summary>
public class AdaptationTests
{
    [Fact]
    public void UnaPiezaEstructuralEntreDosAnchos_SeAdaptaAlVecino()
    {
        // Tanque de 1 de ancho abajo, estructura de 1 de ancho en el medio y
        // tanque de 2 de ancho arriba: la estructura tiene que encontrarse con
        // la vecina de arriba, no con la de abajo.
        var vessel = new Vessel("Adaptada");
        vessel.AddPart(PartCatalog.Require("tank_1x2"), 0, 0);
        var estructura = vessel.AddPart(PartCatalog.Require("strut_1x4"), 0, 2);
        vessel.AddPart(PartCatalog.Require("tank_2x4"), 0, 6);

        Assert.True(AdaptationRules.CanAdapt(vessel, estructura, out string motivo));
        Assert.Empty(motivo);
        Assert.Null(AdaptationRules.WhyNotAdaptable(vessel, estructura));

        // El ancho original es 1 y el vecino de arriba mide 2: el resultado es
        // el del vecino, no el propio.
        Assert.Equal(2.0, AdaptationRules.AdaptedWidth(vessel, estructura), 9);

        Assert.Same(estructura, Assert.Single(AdaptationRules.AdaptablePieces(vessel)));
    }

    [Fact]
    public void UnMotorNoSeAdapta()
    {
        // Un motor, un tanque y el mando con un vecino de arriba mas ancho: los
        // tres conservan su ancho porque no son piezas de envoltura.
        var vessel = new Vessel("Sin envoltura");
        var motor = vessel.AddPart(PartCatalog.Require("engine_hawk"), 0, 0);
        vessel.AddPart(PartCatalog.Require("tank_4x8"), 0, 2);

        var tanque = vessel.AddPart(PartCatalog.Require("tank_1x2"), 6, 0);
        vessel.AddPart(PartCatalog.Require("tank_4x8"), 6, 2);

        var mando = vessel.AddPart(PartCatalog.Require("probe_core"), 12, 0);
        vessel.AddPart(PartCatalog.Require("tank_4x8"), 12, 1);

        Assert.False(AdaptationRules.CanAdapt(vessel, motor, out string motivoMotor));
        Assert.False(AdaptationRules.CanAdapt(vessel, tanque, out string motivoTanque));
        Assert.False(AdaptationRules.CanAdapt(vessel, mando, out string motivoMando));

        // El motivo sirve para avisar en el editor: nombra la pieza y dice que
        // no adapta.
        Assert.Contains(motor.Definition.DisplayName, motivoMotor);
        Assert.Contains("no adapta", motivoMotor);
        Assert.Contains(tanque.Definition.DisplayName, motivoTanque);
        Assert.Contains(mando.Definition.DisplayName, motivoMando);

        // No adaptar es conservar el ancho propio, no copiar el del vecino.
        Assert.Equal(2.0, AdaptationRules.AdaptedWidth(vessel, motor), 9);
        Assert.Equal(1.0, AdaptationRules.AdaptedWidth(vessel, tanque), 9);
        Assert.Equal(1.0, AdaptationRules.AdaptedWidth(vessel, mando), 9);

        Assert.Empty(AdaptationRules.AdaptablePieces(vessel));
    }

    [Fact]
    public void ElAnchoAdaptado_RespetaElRangoMinimoYMaximo()
    {
        // El catalogo no trae una pieza estructural de 6 de ancho: se define en
        // la prueba para poder pedir un vecino mucho mas angosto que la pieza.
        var ancha = new PartDefinition
        {
            Id = "test_strut_6x1",
            DisplayName = "Estructura ancha de prueba",
            Category = PartCategory.Structural,
            Width = 6, Height = 1,
        };

        // Minimo: la pieza mide 6 y el vecino de arriba mide 1. Sin recorte el
        // ancho seria 1, pero el piso es 0.5 * 6 = 3.
        var vessel = new Vessel("Piso");
        var estructura = vessel.AddPart(ancha, 0, 0);
        vessel.AddPart(PartCatalog.Require("tank_1x2"), 0, 1);

        Assert.Equal(3.0, AdaptationRules.AdaptedWidth(vessel, estructura), 9);

        // Maximo: la pieza mide 1 y el vecino de arriba mide 4. Sin recorte el
        // ancho seria 4, pero el techo es 2.0 * 1 = 2.
        var otraNave = new Vessel("Techo");
        var angosta = otraNave.AddPart(PartCatalog.Require("strut_1x4"), 0, 0);
        otraNave.AddPart(PartCatalog.Require("tank_4x8"), 0, 4);

        Assert.Equal(2.0, AdaptationRules.AdaptedWidth(otraNave, angosta), 9);
    }

    [Fact]
    public void SinVecinaArriba_ConservaSuAncho()
    {
        // Una estructura sola: no hay vecina de arriba con la que encontrarse,
        // asi que el ancho adaptado es el propio.
        var vessel = new Vessel("Sola");
        var estructura = vessel.AddPart(PartCatalog.Require("strut_1x4"), 0, 0);

        Assert.True(AdaptationRules.CanAdapt(vessel, estructura, out _));
        Assert.Equal(1.0, AdaptationRules.AdaptedWidth(vessel, estructura), 9);

        // Un vecino al costado tampoco cuenta: la adaptacion mira hacia arriba.
        vessel.AddPart(PartCatalog.Require("tank_4x8"), 1, 0);

        Assert.Equal(1.0, AdaptationRules.AdaptedWidth(vessel, estructura), 9);
    }
}
