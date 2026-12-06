using Ors.Core.Parts;
using Xunit;
using Xunit.Abstractions;

namespace Ors.Core.Tests;

/// <summary>Escenario aislado de balance jugable: no participa en el catálogo, los guardados ni el vuelo.</summary>
public sealed class TankGridBalancePilotTests(ITestOutputHelper output)
{
    private readonly record struct GridBalance(decimal Empty, decimal Reserve)
    {
        public decimal Full => Empty + Reserve;
    }

    private readonly record struct GridBalanceScenario(decimal FullPerCell, decimal EmptyFraction)
    {
        public GridBalance ForFootprint(int width, int height)
        {
            if (width <= 0 || height <= 0 || FullPerCell <= 0 || EmptyFraction is <= 0 or >= 1)
                throw new ArgumentOutOfRangeException(nameof(width), "La huella y la política de juego deben ser válidas.");

            decimal full = (decimal)width * height * FullPerCell;
            decimal empty = full * EmptyFraction;
            return new GridBalance(empty, full - empty);
        }
    }

    // Hipótesis de línea base del editor, no estimación física ni rebalanceo aprobado.
    private static readonly GridBalanceScenario NormalizedScenario = new(2.5m, 0.1m);

    [Theory]
    [InlineData("tank_1x2", 1, 2)]
    [InlineData("tank_2x4", 2, 4)]
    [InlineData("tank_2x8", 2, 8)]
    [InlineData("tank_4x8", 4, 8)]
    public void NominalAndNormalizedBalanceCanBeComparedPerFootprint(string id, int width, int height)
    {
        var grid = PartCatalog.Require(id);
        Assert.Equal((double)width, grid.Width);
        Assert.Equal((double)height, grid.Height);

        var current = new GridBalance((decimal)grid.DryMass, (decimal)grid.FuelCapacity);
        var candidate = NormalizedScenario.ForFootprint(width, height);
        decimal cells = width * height;

        Assert.True(current.Empty > 0 && current.Reserve > 0, id);
        Assert.Equal(NormalizedScenario.FullPerCell, candidate.Full / cells);
        Assert.Equal(NormalizedScenario.EmptyFraction, candidate.Empty / candidate.Full);
        Assert.Equal(candidate, NormalizedScenario.ForFootprint(height, width));

        // Registrar desviaciones no las convierte en fallos ni en correcciones automáticas.
        decimal reserveAboveCandidate = (current.Reserve / candidate.Reserve - 1) * 100;
        decimal changeFromCurrent = (candidate.Reserve / current.Reserve - 1) * 100;
        output.WriteLine(FormattableString.Invariant(
            $"BALANCE_JUEGO {id} celdas={cells} masa_llena_actual={current.Full:F4} masa_llena_propuesta={candidate.Full:F4} reserva_celda_actual={current.Reserve / cells:F4} reserva_celda_propuesta={candidate.Reserve / cells:F4} exceso_frente_propuesta_pct={reserveAboveCandidate:F2} cambio_frente_actual_pct={changeFromCurrent:F2}"));
    }

    [Fact]
    public void SameFootprintSumsToSameGameBudget()
    {
        var left = NormalizedScenario.ForFootprint(2, 4);
        var right = NormalizedScenario.ForFootprint(2, 8);
        Assert.Equal(right, new GridBalance(left.Empty * 2, left.Reserve * 2));
    }

    [Theory]
    [InlineData(0, 2, 25, 10)]
    [InlineData(1, -2, 25, 10)]
    [InlineData(1, 2, 0, 10)]
    [InlineData(1, 2, 25, 0)]
    [InlineData(1, 2, 25, 100)]
    public void InvalidScenarioIsRejected(int width, int height, int densityTenths, int emptyPercent)
    {
        var scenario = new GridBalanceScenario(densityTenths / 10m, emptyPercent / 100m);
        Assert.Throws<ArgumentOutOfRangeException>(() => scenario.ForFootprint(width, height));
    }
}
