using Ors.Core.Parts;
using Ors.Core.Physics;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Campana C-11 (item 668, tercera tanda de C19-B): el trasvase inter-nave de
/// <see cref="DockedTransfer.Move"/>.
///
/// **Riesgo al que sirve.** No es una fila propia de <c>pre19-matriz.csv</c>:
/// cierra el hueco "trasvase inter-nave" de <c>PRE19-F.md</c> 2.3 (<c>:103</c>),
/// que <c>PRE19-F.md:82-87</c> (M-14) ata a la fila R07 de la matriz y a
/// <c>
/// <c>Vessel.TransferBetweenTanks</c> (<c>PropertyTransferTests.cs:67</c>), no
/// esta primitiva. La tarjeta es <c>C19-CAMPANAS.md:669-709</c> y declara que no
/// depende de ninguna decision del propietario.
///
/// **Oraculo independiente.** La ley del trasvase, escrita con los numeros del
/// fixture:
///
/// <code>
/// movido  = min(pedido, disponible en el origen, hueco en el destino)
/// m_final = m_inicial +/- movido            (conservacion)
/// </code>
///
/// y la regla de seleccion, que la conservacion sola no distingue: con dos
/// tanques en el destino se usa el de menor <c>GridY</c> con hueco
/// (<c>DockedTransfer.cs:106-110</c>).
///
/// **Fixture.** Base con <c>tank_2x4</c> lleno (18,0 t de capacidad,
/// <c>PartCatalog.cs:131-138</c>) y <c>docking_port_1x1</c> (<c>:648-659</c>);
/// visitante con <c>tank_1x2</c> vacio (4,5 t, <c>:120-128</c>) y su puerto. No
/// se ejerce <c>TryTransfer</c> a proposito: su guarda de atraque depende de los
/// umbrales que la campana C-13 deja bloqueados por decision del propietario, y
/// <c>Move</c> no valida atraque (<c>DockedTransfer.cs:73-75</c>).
///
/// **Tolerancia.** <c>1e-12</c> relativa (<c>C19-CAMPANAS.md:702-704</c>): una
/// resta y una suma sobre magnitudes de orden 10 t, con los mismos <c>double</c>
/// a los dos lados. Los rechazos se contrastan exactos porque no mutan nada: la
/// foto se compara campo por campo.
/// </summary>
public class CampaignC11Tests
{
    /// <summary>Combustible que declara el tanque de la base, en toneladas.</summary>
    private const double BaseFuel = 18.0;

    /// <summary>Hueco que declara el tanque del visitante, en toneladas.</summary>
    private const double VisitorFuel = 4.5;

    /// <summary>
    /// Tolerancia relativa de las magnitudes de masa: 1e-12, la de
    /// <c>PropertyTransferTests.cs:79-84</c> para la misma magnitud.
    /// </summary>
    private const double Tolerance = 1e-12;

    /// <summary>
    /// Nave base: un tanque 2x4 con el combustible indicado y su puerto de
    /// atraque.
    /// </summary>
    private static Vessel Base(double fuel)
    {
        var vessel = new Vessel("Base");
        PartInstance tank = vessel.AddPart(PartCatalog.Require("tank_2x4"), 0, 0);
        vessel.AddPart(PartCatalog.Require("docking_port_1x1"), 2, 0);

        tank.SetAmount(ResourceId.Fuel, fuel);
        vessel.RecalculateMassProperties();
        return vessel;
    }

    /// <summary>
    /// Nave visitante: un tanque 1x2 con el combustible indicado y su puerto.
    /// </summary>
    private static Vessel Visitor(double fuel)
    {
        var vessel = new Vessel("Visitante");
        PartInstance tank = vessel.AddPart(PartCatalog.Require("tank_1x2"), 0, 0);
        vessel.AddPart(PartCatalog.Require("docking_port_1x1"), 1, 0);

        tank.SetAmount(ResourceId.Fuel, fuel);
        vessel.RecalculateMassProperties();
        return vessel;
    }

    /// <summary>
    /// Foto de los observables de una nave: masa total, masa seca, combustible,
    /// centro de masa, inercia y la cantidad de cada recurso de cada pieza. Se
    /// compara con igualdad exacta porque un rechazo no puede tocar ninguno.
    /// </summary>
    private static string Photo(Vessel vessel)
    {
        var parts = vessel.Parts.Select(part =>
            $"{part.Id}:{part.Definition.Id}:{part.Attached}:{part.Amount(ResourceId.Fuel):R}");

        return string.Join(
            "|",
            vessel.TotalMass.ToString("R"),
            vessel.DryMass.ToString("R"),
            vessel.FuelMass.ToString("R"),
            vessel.CenterOfMass.X.ToString("R"),
            vessel.CenterOfMass.Y.ToString("R"),
            vessel.Inertia.ToString("R"),
            string.Join(";", parts));
    }

    /// <summary>Contrasta una magnitud medida contra la de la ley, en relativo.</summary>
    private static void AssertClose(double measured, double expected, string magnitude)
    {
        Assert.True(
            System.Math.Abs(measured - expected) <= Tolerance * System.Math.Abs(expected),
            $"{magnitude} {measured:0.############} contra {expected:0.############} de la ley " +
            $"(tolerancia {Tolerance:E1} relativa)");
    }

    /// <summary>
    /// La regla: el trasvase mueve el minimo de pedido, disponible y hueco, deja
    /// igual el total de las dos naves, rechaza sin mutar cuando no hay nada que
    /// mover y elige el tanque de menor <c>GridY</c> con hueco.
    /// </summary>
    [Fact]
    public void TrasvaseEntreNaves_MueveElMinimoConservaLaMasaYRechazaSinMutar()
    {
        Vessel baseShip = Base(BaseFuel);
        Vessel visitor = Visitor(0.0);

        // Guardas del fixture: los numeros de la campana, no los del objeto.
        AssertClose(baseShip.FuelMass, BaseFuel, "combustible de la base");
        Assert.Equal(0.0, visitor.FuelMass);

        // Masa seca del visitante: tanque 1x2 (0,5 t) mas su puerto (0,2 t).
        AssertClose(visitor.DryMass, 0.5 + 0.2, "masa seca del visitante");

        double fuelBefore = baseShip.FuelMass + visitor.FuelMass;
        double massBefore = baseShip.TotalMass + visitor.TotalMass;

        AssertClose(fuelBefore, BaseFuel, "combustible de las dos naves");

        // 1. Cantidad no positiva: rechazo sin tocar ninguna de las dos naves.
        string basePhoto = Photo(baseShip);
        string visitorPhoto = Photo(visitor);

        TransferResult zero = DockedTransfer.Move(baseShip, visitor, ResourceId.Fuel, 0.0);

        Assert.Equal(0.0, zero.Moved);
        Assert.False(string.IsNullOrWhiteSpace(zero.Rejection), "un rechazo tiene que decir por que");
        Assert.Equal(basePhoto, Photo(baseShip));
        Assert.Equal(visitorPhoto, Photo(visitor));

        // 2. El minimo: se piden 20 t, el origen tiene 18 y el destino 4,5 de
        // hueco, asi que se mueven 4,5.
        TransferResult moved = DockedTransfer.Move(baseShip, visitor, ResourceId.Fuel, 20.0);

        Assert.False(moved.Moved <= 0.0, moved.Rejection);
        AssertClose(moved.Moved, VisitorFuel, "cantidad movida");
        AssertClose(baseShip.FuelMass, BaseFuel - VisitorFuel, "combustible de la base despues");
        AssertClose(visitor.FuelMass, VisitorFuel, "combustible del visitante despues");

        // 3. Conservacion: ni el combustible ni la masa de las dos naves cambian.
        AssertClose(baseShip.FuelMass + visitor.FuelMass, fuelBefore, "combustible total");
        AssertClose(baseShip.TotalMass + visitor.TotalMass, massBefore, "masa total de las dos naves");

        // 4. Destino lleno: pedir 99 t no mueve nada y deja las dos naves igual.
        basePhoto = Photo(baseShip);
        visitorPhoto = Photo(visitor);

        TransferResult full = DockedTransfer.Move(baseShip, visitor, ResourceId.Fuel, 99.0);

        Assert.Equal(0.0, full.Moved);
        Assert.False(string.IsNullOrWhiteSpace(full.Rejection), "un rechazo tiene que decir por que");
        Assert.Equal(basePhoto, Photo(baseShip));
        Assert.Equal(visitorPhoto, Photo(visitor));

        // 5. Seleccion: dos tanques en el destino, el de menor GridY tiene 1 t de
        // hueco y el siguiente 4,5. Se mueve el minimo, o sea 1 t, y el segundo
        // queda intacto.
        Vessel giver = Base(BaseFuel);
        var receiver = new Vessel("Dos tanques");
        PartInstance lower = receiver.AddPart(PartCatalog.Require("tank_1x2"), 0, 0);
        PartInstance upper = receiver.AddPart(PartCatalog.Require("tank_1x2"), 0, 2);
        receiver.AddPart(PartCatalog.Require("docking_port_1x1"), 1, 0);

        lower.SetAmount(ResourceId.Fuel, VisitorFuel - 1.0);
        upper.SetAmount(ResourceId.Fuel, 0.0);
        receiver.RecalculateMassProperties();

        TransferResult selected = DockedTransfer.Move(giver, receiver, ResourceId.Fuel, 20.0);

        AssertClose(selected.Moved, 1.0, "cantidad movida al tanque de menor GridY");
        AssertClose(lower.Amount(ResourceId.Fuel), VisitorFuel, "tanque de menor GridY lleno");
        Assert.Equal(0.0, upper.Amount(ResourceId.Fuel));
        AssertClose(giver.FuelMass, BaseFuel - 1.0, "combustible del origen");
    }
}
