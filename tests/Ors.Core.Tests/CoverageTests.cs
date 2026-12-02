using Ors.Core.Parts;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica la cobertura de piezas: una pieza tapada por otra no se puede
/// activar. Es la ausencia numero uno frente al juego de referencia, donde un
/// carenado deja al motor sin encender hasta que la tapa se retira.
///
/// La regla es de rejilla: tapa la pieza que ocupa la celda inmediatamente
/// encima y que no forma parte de la pila de trabajo (tanque, motor o
/// separador), porque esas piezas son el montaje normal y no bloquean nada.
/// </summary>
public class CoverageTests
{
    [Fact]
    public void UnaPiezaSinNadaEncima_NoEstaCubierta()
    {
        var vessel = new Vessel("Descubierta");
        var tanque = vessel.AddPart(PartCatalog.Require("tank_2x4"), 0, 0);

        Assert.False(CoverageRules.IsCovered(vessel, tanque));
        Assert.Null(CoverageRules.WhyCovered(vessel, tanque));
        Assert.Empty(CoverageRules.CoveredEngines(vessel));
    }

    [Fact]
    public void UnMotorConUnaPiezaEncima_EstaCubierto()
    {
        var vessel = new Vessel("Tapada");
        var motor = vessel.AddPart(PartCatalog.Require("engine_hawk"), 0, 0);
        var tapa = vessel.AddPart(PartCatalog.Require("nose_cone_2x2"), 0, 2);

        Assert.True(CoverageRules.IsCovered(vessel, motor));
        Assert.Same(motor, Assert.Single(CoverageRules.CoveredEngines(vessel)));

        // El motivo sirve para avisar en pantalla: nombra la pieza tapada y la
        // que la tapa.
        string? motivo = CoverageRules.WhyCovered(vessel, motor);
        Assert.NotNull(motivo);
        Assert.Contains(motor.Definition.DisplayName, motivo);
        Assert.Contains(tapa.Definition.DisplayName, motivo);
    }

    [Fact]
    public void UnMotorCubierto_NoEnciende()
    {
        var vessel = new Vessel("Tapada");
        var motor = vessel.AddPart(PartCatalog.Require("engine_hawk"), 0, 0);
        vessel.AddPart(PartCatalog.Require("nose_cone_2x2"), 0, 2);

        // Es el unico motor de la etapa: si queda tapado, la nave no enciende
        // ninguno.
        vessel.SetEngines(true);

        Assert.False(motor.EngineOn);
        Assert.Equal(0.0, motor.EffectiveThrust(1.0), 9);
    }

    /// <summary>
    /// Cohete de dos etapas con la etapa superior lista para avanzar: la etapa 0
    /// cierra en el separador, la etapa 1 lleva un Kolibri y, si se pide, una
    /// tapa justo encima del motor.
    /// </summary>
    private static (Vessel Vessel, PartInstance Engine) TwoStagesWithTopEngine(bool capped)
    {
        var vessel = new Vessel("Dos etapas");
        vessel.AddPart(PartCatalog.Require("engine_hawk"), 0, -6);
        vessel.AddPart(PartCatalog.Require("tank_2x4"), 0, -4);
        vessel.AddPart(PartCatalog.Require("decoupler_2x1"), 0, 0);

        var engine = vessel.AddPart(PartCatalog.Require("engine_kolibri"), 0, 1);
        if (capped)
        {
            vessel.AddPart(PartCatalog.Require("nose_cone_2x2"), 0, 2);
        }

        return (vessel, engine);
    }

    [Fact]
    public void AlAvanzarDeEtapa_NoSeEnciendeUnMotorTapado()
    {
        var (vessel, motor) = TwoStagesWithTopEngine(capped: true);
        Assert.True(CoverageRules.IsCovered(vessel, motor));

        vessel.AdvanceStage();

        // El cambio de etapa no es una puerta trasera: la tapa sigue valiendo.
        Assert.Equal(1, vessel.ActiveStageIndex);
        Assert.False(motor.EngineOn);
        Assert.Equal(0.0, motor.EffectiveThrust(1.0), 9);
    }

    [Fact]
    public void AlAvanzarDeEtapa_UnMotorDescubiertoSiEnciende()
    {
        var (vessel, motor) = TwoStagesWithTopEngine(capped: false);
        Assert.False(CoverageRules.IsCovered(vessel, motor));

        vessel.AdvanceStage();

        // La contracara: la regla de cobertura no apaga una etapa sana.
        Assert.Equal(1, vessel.ActiveStageIndex);
        Assert.True(motor.EngineOn);
        Assert.Equal(15.0, motor.EffectiveThrust(1.0), 6);
    }

    [Fact]
    public void QuitarLaTapa_DejaEncenderElMotor()
    {
        var vessel = new Vessel("Destapada");
        var motor = vessel.AddPart(PartCatalog.Require("engine_hawk"), 0, 0);
        var tapa = vessel.AddPart(PartCatalog.Require("nose_cone_2x2"), 0, 2);

        vessel.SetEngines(true);
        Assert.False(motor.EngineOn);

        Assert.True(vessel.RemovePart(tapa.Id));

        Assert.False(CoverageRules.IsCovered(vessel, motor));
        Assert.Null(CoverageRules.WhyCovered(vessel, motor));
        Assert.Empty(CoverageRules.CoveredEngines(vessel));

        vessel.SetEngines(true);
        Assert.True(motor.EngineOn);
    }
}
