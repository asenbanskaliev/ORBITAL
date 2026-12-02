using Ors.Core.Career;
using Ors.Core.Parts;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica los presets de dificultad: que Normal sea neutro, que Realista
/// aplique los multiplicadores transcriptos de la referencia y que aplicar un preset
/// no altere el catálogo compartido.
/// </summary>
public class DifficultyTests
{
    [Fact]
    public void Normal_NoCambiaNingunValor()
    {
        DifficultyPreset preset = DifficultyPresets.For(Difficulty.Normal);

        Assert.Equal(1.0, preset.IspMultiplier, 9);
        Assert.Equal(1.0, preset.DryMassMultiplier, 9);
        Assert.Equal(1.0, preset.EngineMassMultiplier, 9);
        Assert.Equal(1.0, preset.HeatVelocityMultiplier, 9);
        Assert.Equal(1.0, preset.ParachuteMultiplier, 9);

        // Con todos los multiplicadores en 1.0 la definición escalada debe ser
        // idéntica a la del catálogo, pieza por pieza.
        foreach (PartDefinition part in PartCatalog.All)
        {
            Assert.Equal(part, preset.Apply(part));
        }
    }

    [Fact]
    public void Realista_AplicaElIspYLasMasasDelOriginal()
    {
        DifficultyPreset preset = DifficultyPresets.For(Difficulty.Realistic);

        Assert.Equal(1.5, preset.IspMultiplier, 9);
        Assert.Equal(0.25, preset.DryMassMultiplier, 9);
        Assert.Equal(0.5, preset.EngineMassMultiplier, 9);

        // Tanque: se escala la masa seca del tanque y nada más.
        PartDefinition tank = PartCatalog.Require("tank_1x2");
        PartDefinition scaledTank = preset.Apply(tank);

        Assert.Equal(0.50 * 0.25, scaledTank.DryMass, 9);
        Assert.Equal(0.0, scaledTank.Isp, 9);
        Assert.Equal(tank.FuelCapacity, scaledTank.FuelCapacity, 9);

        // Motor: se escalan ISP y masa seca del motor.
        PartDefinition engine = PartCatalog.Require("engine_kolibri");
        PartDefinition scaledEngine = preset.Apply(engine);

        Assert.Equal(260.0 * 1.5, scaledEngine.Isp, 9);
        Assert.Equal(0.5 * 0.5, scaledEngine.DryMass, 9);
        Assert.Equal(engine.Thrust, scaledEngine.Thrust, 9);
    }

    [Fact]
    public void AplicarUnPreset_NoModificaElCatalogo()
    {
        PartDefinition[] before = PartCatalog.All.ToArray();

        DifficultyPreset preset = DifficultyPresets.For(Difficulty.Realistic);
        foreach (PartDefinition part in PartCatalog.All)
        {
            preset.Apply(part);
        }

        Assert.Equal(before.Length, PartCatalog.All.Count);
        for (int index = 0; index < before.Length; index++)
        {
            Assert.Same(before[index], PartCatalog.All[index]);
            Assert.Equal(before[index].DryMass, PartCatalog.All[index].DryMass, 9);
            Assert.Equal(before[index].Isp, PartCatalog.All[index].Isp, 9);
        }

        // El valor del dato crudo sigue intacto después de haberlo escalado.
        Assert.Equal(0.50, PartCatalog.Require("tank_1x2").DryMass, 9);
    }

    [Fact]
    public void TodasLasDificultades_TienenMultiplicadoresPositivos()
    {
        foreach (Difficulty difficulty in Enum.GetValues<Difficulty>())
        {
            DifficultyPreset preset = DifficultyPresets.For(difficulty);
            Assert.NotNull(preset);
            Assert.Equal(difficulty, preset.Difficulty);

            double[] values =
            {
                preset.IspMultiplier,
                preset.DryMassMultiplier,
                preset.EngineMassMultiplier,
                preset.HeatVelocityMultiplier,
                preset.ParachuteMultiplier,
            };

            foreach (double value in values)
            {
                Assert.False(double.IsNaN(value) || double.IsInfinity(value));
                Assert.True(value > 0.0, $"{difficulty} tiene un multiplicador no positivo: {value}");
            }
        }
    }
}
