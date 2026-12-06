using Ors.Core.Numerics;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Regresión del modelo de juego, no calibración de un vehículo real.
/// Combina geometría, arrastre, mando y exposición en un mismo montaje.
/// </summary>
public sealed class AerodinamicaMontajeTests
{
    private const double DensidadJuego = 0.0002;
    private const double VelocidadJuego = 120.0;

    private static Vessel Montaje(double aletaX, int giroAleta = 0)
    {
        var nave = new Vessel("Banco aerodinámico");
        nave.AddPart(PartCatalog.Require("fairing_2x2"), -1, -2);
        nave.AddPart(PartCatalog.Require("tank_2x4"), -1, 0);
        nave.AddPart(PartCatalog.Require("capsule_small"), -1, 4);
        nave.AddPart(PartCatalog.Require("fin_small"), aletaX, 1, giroAleta);
        Assert.True(nave.Validate().IsValid);
        return nave;
    }

    [Fact]
    public void MismasPiezasYGiroDeAleta_SeparanSiluetaFuerzaYControl()
    {
        var normal = Montaje(1);
        var girada = Montaje(1, giroAleta: 1);
        Assert.Equal(normal.TotalMass, girada.TotalMass, 9);
        // Frontal: el casco cubre 2; la aleta añade 1 o 2 al rotar.
        // Lateral: las dos aletas caben dentro del tramo longitudinal del casco.
        Assert.Equal(1.5, normal.FrontalArea(Vec2d.Up), 9);
        Assert.Equal(2.0, girada.FrontalArea(Vec2d.Up), 9);
        Assert.Equal(4.0, normal.FrontalArea(Vec2d.Right), 9);
        Assert.Equal(4.0, girada.FrontalArea(Vec2d.Right), 9);

        Vec2d velocidad = Vec2d.Up * VelocidadJuego;
        var antes = DragModel.Compute(velocidad, DensidadJuego, normal.FrontalArea(Vec2d.Up));
        var despues = DragModel.Compute(velocidad, DensidadJuego, girada.FrontalArea(Vec2d.Up));
        Assert.Equal(antes.DynamicPressure, despues.DynamicPressure, 9);
        Assert.True(despues.Force.Y < antes.Force.Y && antes.Force.Y < 0);
        Assert.Equal(4.0 / 3.0, despues.Force.Magnitude / antes.Force.Magnitude, 9);

        double par = ControlSurfaceRules.Torque(normal, DensidadJuego, VelocidadJuego, 1);
        Assert.True(par > 0);
        // La regla actual calcula par por tamaño y orden, no a partir del
        // arrastre, ni de la orientación individual de la aleta.
        Assert.Equal(par, ControlSurfaceRules.Torque(girada, DensidadJuego, VelocidadJuego, 1), 9);
    }

    [Fact]
    public void MontajesEspejados_ConservanAreaYExposicionYNoArrastranEnElVacio()
    {
        var derecha = Montaje(1);
        var izquierda = Montaje(-2);
        Assert.Equal(derecha.TotalMass, izquierda.TotalMass, 9);
        var ejeD = new Vec2d(0.6, 0.8);
        var ejeI = new Vec2d(-0.6, 0.8);
        double areaD = derecha.FrontalArea(ejeD);
        double areaI = izquierda.FrontalArea(ejeI);
        Assert.True(areaD > 0);
        Assert.Equal(areaD, areaI, 9);

        var exposicionD = ThermalModel.ExposureFractions(derecha, ejeD);
        var exposicionI = ThermalModel.ExposureFractions(izquierda, ejeI);
        for (int i = 0; i < derecha.Parts.Count; i++)
            Assert.Equal(exposicionD[i], exposicionI[i], 9);

        var arrastreD = DragModel.Compute(ejeD * VelocidadJuego, DensidadJuego, areaD);
        var arrastreI = DragModel.Compute(ejeI * VelocidadJuego, DensidadJuego, areaI);
        Assert.Equal(-arrastreD.Force.X, arrastreI.Force.X, 9);
        Assert.Equal(arrastreD.Force.Y, arrastreI.Force.Y, 9);
        Assert.Equal(Vec2d.Zero, DragModel.Compute(ejeD * VelocidadJuego, 0, areaD).Force);
        Assert.Equal(0.0, ControlSurfaceRules.Torque(derecha, 0, VelocidadJuego, 1), 9);
        Assert.Equal(0.0, ThermalModel.Equilibrium(ejeD * VelocidadJuego, Vec2d.Up, 0), 9);
    }

    [Fact]
    public void ElCarenadoAdaptadoEnElDibujo_NoOcultaUnaFranjaTermicaNueva()
    {
        var nave = new Vessel("Banco de cobertura");
        var carenado = nave.AddPart(PartCatalog.Require("fairing_2x2"), -1, -2);
        nave.AddPart(PartCatalog.Require("tank_4x8"), -2, 0);
        var capsula = nave.AddPart(PartCatalog.Require("capsule_small"), -1, 8);
        var testigo = nave.AddPart(PartCatalog.Require("strut_1x1"), -2, -1);
        Assert.True(nave.Validate().IsValid);
        Assert.Equal(4.0, AdaptationRules.AdaptedWidth(nave, carenado), 9);
        var huella = GridRect.Of(carenado);
        Assert.Equal(2.0, huella.MaxX - huella.MinX, 9);

        Vec2d haciaCola = -Vec2d.Up;
        var exposicion = ThermalModel.ExposureFractions(nave, haciaCola);
        Assert.Equal(1.0, exposicion[0], 9);
        Assert.Equal(0.0, exposicion[2], 9);
        Assert.Equal(1.0, exposicion[3], 9);
        Assert.Equal(2.0, nave.FrontalArea(haciaCola), 9);
        // El testigo está en la franja que taparía un carenado ensanchado
        // de verdad. Una textura más ancha no debe alterar estas cuentas.
        nave.ApplyHeating(500, haciaCola, ThermalModel.ExposedLength(nave, haciaCola), 1);
        Assert.True(testigo.Temperature > 0);
        Assert.Equal(0.0, capsula.Temperature, 9);
    }
}
