using Ors.Core.Parts;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica la validacion estructural de una nave: conexion entre piezas,
/// solapamientos, modulo de mando y construccion simetrica.
/// </summary>
public class StructureTests
{
    [Fact]
    public void CoheteApilado_EsValido()
    {
        var vessel = TestVessels.TwoStage();

        var report = vessel.Validate();

        Assert.True(report.IsValid, report.ToString());
        Assert.True(report.HasCommandModule);
        Assert.Empty(report.DisconnectedPartIds);
    }

    [Fact]
    public void PiezaFlotante_SeReportaComoDesconectada()
    {
        var vessel = TestVessels.SingleStage();
        var suelta = vessel.AddPart(PartCatalog.Require("tank_1x2"), 8, 0);

        var report = vessel.Validate();

        Assert.False(report.IsValid);
        Assert.Contains(suelta.Id, report.DisconnectedPartIds);
    }

    [Fact]
    public void PiezasSolapadas_InhabilitanLaNave()
    {
        var vessel = new Vessel("Solapada");
        vessel.AddPart(PartCatalog.Require("probe_core"), 0, 0);
        vessel.AddPart(PartCatalog.Require("tank_2x4"), 0, 0);

        var report = vessel.Validate();

        Assert.False(report.IsValid);
        Assert.NotEmpty(report.OverlappingPairs);
    }

    [Fact]
    public void SinModuloDeMando_NoEsVuelable()
    {
        var vessel = new Vessel("Sin mando");
        vessel.AddPart(PartCatalog.Require("tank_2x4"), 0, 0);
        vessel.AddPart(PartCatalog.Require("engine_hawk"), 0, -2);

        var report = vessel.Validate();

        Assert.False(report.HasCommandModule);
        Assert.False(report.IsValid);
    }

    [Fact]
    public void NaveVacia_EsInvalida()
    {
        var report = new Vessel("Vacia").Validate();

        Assert.False(report.IsValid);
        Assert.NotEmpty(report.Errors);
    }

    [Fact]
    public void PiezasApiladasCompartiendoArista_CuentanComoConectadas()
    {
        // Dos tanques que se tocan en y = 4 no se solapan, pero si se conectan.
        var vessel = new Vessel("Torre");
        vessel.AddPart(PartCatalog.Require("probe_core"), 0.5, 8);
        vessel.AddPart(PartCatalog.Require("tank_2x4"), 0, 4);
        vessel.AddPart(PartCatalog.Require("tank_2x4"), 0, 0);

        var report = vessel.Validate();

        Assert.True(report.IsValid, report.ToString());
    }

    [Fact]
    public void Simetria_ColocaElReflejoAlOtroLadoDelEje()
    {
        var vessel = new Vessel("Simetrica");
        vessel.AddPart(PartCatalog.Require("tank_2x4"), 0, 0);

        var (left, right) = vessel.AddMirrored(PartCatalog.Require("strut_1x4"), 0, 4, 0, axisX: 1.0);

        // La pieza ocupa 0..1; su reflejo sobre x=1 ocupa 1..2.
        Assert.Equal(0.0, left.GridX, 9);
        Assert.Equal(1.0, right.GridX, 9);
        Assert.Equal(3, vessel.Parts.Count); // tanque + dos estructuras
        Assert.Equal(2, vessel.Parts.Count(p => p.Definition.Id == "strut_1x4"));
    }

    [Fact]
    public void Simetria_ConLaPiezaCentradaEnElEje_NoDuplica()
    {
        var vessel = new Vessel("Centrada");

        var (first, second) = vessel.AddMirrored(PartCatalog.Require("tank_2x4"), 0, 0, 0, axisX: 1.0);

        Assert.Same(first, second);
        Assert.Single(vessel.Parts);
    }
}
