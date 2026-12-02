using Ors.Core.Parts;
using Ors.Core.Physics;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Fija contra el referencia los valores del catálogo que antes eran calibración
/// propia. Cada caso cita la fila de <c>
/// el dato se pueda auditar sin abrir el catálogo.
///
/// El objetivo es que un cambio accidental de una masa o de un límite de
/// despliegue se vea como una prueba en rojo, no como un ajuste silencioso de
/// balance.
/// </summary>
public class PartCatalogDataTests
{
    /// <summary>
    /// El RCS del catálogo usa el empuje y el ISP que el referencia transcribe para
    /// la fila 783: 1,5 tf y 120 s.
    /// </summary>
    [Fact]
    public void ElRcs_UsaElEmpujeYElIspDeLaFila783()
    {
        PartDefinition rcs = PartCatalog.Require("rcs_thruster");

        Assert.Equal(1.5, rcs.Thrust, 9);
        Assert.Equal(120.0, rcs.Isp, 9);
    }

    /// <summary>
    /// La cápsula pesa las 4 t secas que declaran las filas 712 y 715. El
    /// la referencia no le asigna masa húmeda, así que el combustible queda en cero.
    /// </summary>
    [Fact]
    public void LaCapsula_PesaLasCuatroToneladasDeLaFila712()
    {
        PartDefinition capsule = PartCatalog.Require("capsule_small");

        Assert.Equal(4.0, capsule.DryMass, 9);
        Assert.Equal(0.0, capsule.FuelCapacity, 9);
    }

    /// <summary>
    /// Las cinco masas secas de motor son las de la referencia: Kolibri #225 0,5 t,
    /// Hawk #155 3,5 t, Valiant #224 2 t, Frontier #198 6 t y Titan #165 12 t.
    /// </summary>
    [Theory]
    [InlineData("engine_kolibri", 0.5)]
    [InlineData("engine_hawk", 3.5)]
    [InlineData("engine_valiant", 2.0)]
    [InlineData("engine_frontier", 6.0)]
    [InlineData("engine_titan", 12.0)]
    public void LosMotores_TienenLaMasaSecaDelVolcado(string id, double expected)
    {
        Assert.Equal(expected, PartCatalog.Require(id).DryMass, 9);
    }

    /// <summary>
    /// El despliegue del paracaídas se corta a los 250 m/s que serializa el
    /// original en las filas 487 y 488, no a los 400 m/s de la calibración
    /// anterior.
    /// </summary>
    [Fact]
    public void ElParacaidas_DespliegaHastaLos250MetrosPorSegundoDeLasFilas487y488()
    {
        Assert.Equal(250.0, ParachuteRules.MaxDeploySpeed, 9);
    }

    /// <summary>
    /// El tanque 2×8 tiene las 50 t húmedas y las 45 t netas de combustible
    /// de la referencia: 5 t secas más 45 t de combustible (fila 112, #904;
    ///.
    ///
    /// La pieza tenía 40 t húmedas y 36 t netas, la calibración por densidad
    /// implícita de 2,5 t por celda que el ítem 398 dejó pendiente con la
    /// propuesta #12 de
    /// de tanque divergente del catálogo, así que la prueba fija las dos
    /// cifras literales: la neta que declara el catálogo y la húmeda que sale
    /// de sumarle la masa seca.
    /// </summary>
    [Fact]
    public void ElTanque2x8_TieneLasCincuentaToneladasHumedasYLasCuarentaYCincoNetasDeLaFila904()
    {
        PartDefinition tank = PartCatalog.Require("tank_2x8");

        // 45 t de combustible + 5 t secas = 50 t húmedas (PR:79, PC:112).
        Assert.Equal(45.0, tank.FuelCapacity, 9);
        Assert.Equal(50.0, tank.WetMass, 9);
    }

    // ---------------------------------------------------------------------
    // Masas secas corregidas contra el referencia (item 398). Las once cifras
    // salen de
    // no lee la constante del catalogo, la contrasta. Cuando la masa es una
    // expresion se anota la evaluacion con la dimension serializada del
    // original, que es la que resolvio
    // ---------------------------------------------------------------------

    /// <summary>
    /// La sonda pesa las 3 t del #713. La masa de la referencia es la expresion
    /// `width * 1.5` (PR:58) con el ancho serializado 2, que
    ///. El catalogo tenia
    /// 0,2 t: quince veces menos.
    /// </summary>
    [Fact]
    public void LaSondaPesaLasTresToneladasDeLaFila713()
    {
        // width * 1.5 = 2 * 1.5 = 3,0 t (PC:91, #713).
        Assert.Equal(3.0, PartCatalog.Require("probe_core").DryMass, 9);
    }

    /// <summary>
    /// El tanque 2×8 pesa las 5 t secas de la fila 112 (#904): el 10 % de las
    /// 50 t humedas de la referencia. El catalogo tenia 4 t.
    /// </summary>
    [Fact]
    public void ElTanque2x8PesaLasCincoToneladasSecasDeLaFila904()
    {
        Assert.Equal(5.0, PartCatalog.Require("tank_2x8").DryMass, 9);
    }

    /// <summary>
    /// La estructura 1×4 pesa las 1,6 t de la fila 129 (#719). La masa del
    /// original es la expresion `size * 0.2` (PR:96) con el `size` serializado
    /// 8, que
    /// ocho veces menos.
    /// </summary>
    [Fact]
    public void LaEstructura1x4PesaLasDieciseisDecimasDeLaFila719()
    {
        // size * 0.2 = 8 * 0.2 = 1,6 t (PC:129, #719).
        Assert.Equal(1.6, PartCatalog.Require("strut_1x4").DryMass, 9);
    }

    /// <summary>
    /// La bateria pesa las 0,5 t de la fila 78 (#828; #827 tambien 0,5). La
    /// masa de la referencia es la expresion `width * 0.5` (PR:108) con el ancho
    /// serializado 1. El catalogo tenia 0,08 t: seis veces menos.
    /// </summary>
    [Fact]
    public void LaBateriaPesaLasMediaToneladaDeLaFila828()
    {
        // width * 0.5 = 1 * 0.5 = 0,5 t (PC:78, #828).
        Assert.Equal(0.5, PartCatalog.Require("battery_1x1").DryMass, 9);
    }

    /// <summary>
    /// La pata de aterrizaje pesa las 0,5 t de la fila 116 (#481). El catalogo
    /// tenia 0,10 t: cinco veces menos. La gemela #482 de 0,75 t queda fuera
    /// porque el catalogo cita la #481 para las tolerancias.
    /// </summary>
    [Fact]
    public void LaPataDeAterrizajePesaLaMediaToneladaDeLaFila481()
    {
        Assert.Equal(0.5, PartCatalog.Require("landing_leg").DryMass, 9);
    }

    /// <summary>
    /// El paracaidas pesa las 0,4 t de la fila 118 (#487; #488 tambien 0,4).
    /// El catalogo tenia 0,12 t: 3,33 veces menos.
    /// </summary>
    [Fact]
    public void ElParacaidasPesaLasCuatroDecimasDeLaFila487()
    {
        Assert.Equal(0.4, PartCatalog.Require("parachute_2x1").DryMass, 9);
    }

    /// <summary>
    /// El escudo termico pesa las 0,5 t de la fila 114 (#716). La masa del
    /// original es la expresion `width * 0.25` (PR:81) con el ancho serializado
    /// 2. El catalogo tenia 0,35 t.
    /// </summary>
    [Fact]
    public void ElEscudoTermicoPesaLaMediaToneladaDeLaFila716()
    {
        // width * 0.25 = 2 * 0.25 = 0,5 t (PC:114, #716).
        Assert.Equal(0.5, PartCatalog.Require("heat_shield_2x1").DryMass, 9);
    }

    /// <summary>
    /// El separador pesa las 0,4 t de la fila 127 (#980). La masa de la referencia
    /// es la expresion `width * 0.2` (PR:94) con el ancho serializado 2. El
    /// catalogo tenia 0,18 t.
    /// </summary>
    [Fact]
    public void ElSeparadorPesaLasCuatroDecimasDeLaFila980()
    {
        // width * 0.2 = 2 * 0.2 = 0,4 t (PC:127, #980).
        Assert.Equal(0.4, PartCatalog.Require("decoupler_2x1").DryMass, 9);
    }

    /// <summary>
    /// El puerto de atraque pesa las 0,2 t de la fila 94 (#132). La masa del
    /// original es la expresion `width * 0.2` (PR:61) con el ancho serializado
    /// 1. El catalogo tenia 0,10 t.
    /// </summary>
    [Fact]
    public void ElPuertoDeAtraquePesaLasDosDecimasDeLaFila132()
    {
        // width * 0.2 = 1 * 0.2 = 0,2 t (PC:94, #132).
        Assert.Equal(0.2, PartCatalog.Require("docking_port_1x1").DryMass, 9);
    }

    /// <summary>
    /// El carenado pesa las 0,1057 t de la fila 109 (#739), el mas cercano de
    /// los tres carenados de la referencia (0,3719 / 0,07 / 0,1057 t). El catalogo
    /// tenia 0,15 t, que no coincide con ninguno.
    /// </summary>
    [Fact]
    public void ElCarenadoPesaLaMasaDeLaFila739()
    {
        Assert.Equal(0.1057, PartCatalog.Require("fairing_2x2").DryMass, 9);
    }

    /// <summary>
    /// La estructura 1×1 pesa las 0,05 t de la fila 128 (#714). La masa del
    /// original es la expresion `size * 0.1` (PR:95) con el `size` serializado
    /// 0,5. El catalogo tenia 0,06 t: la unica deriva en la que ORS pesaba mas
    /// que la referencia.
    /// </summary>
    [Fact]
    public void LaEstructura1x1PesaLasCincoCentesimasDeLaFila714()
    {
        // size * 0.1 = 0.5 * 0.1 = 0,05 t (PC:128, #714).
        Assert.Equal(0.05, PartCatalog.Require("strut_1x1").DryMass, 9);
    }
}
