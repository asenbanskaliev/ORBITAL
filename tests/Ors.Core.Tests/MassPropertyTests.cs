using FsCheck.Xunit;
using Ors.Core.Parts;
using Xunit;

namespace Ors.Core.Tests;

public sealed class MassPropertyTests
{
    private readonly record struct Block(int Id, int Width, int Height, int Rotation, decimal X, decimal Y, decimal Mass)
    {
        public int Across => (Rotation & 1) == 0 ? Width : Height;
        public int Up => (Rotation & 1) == 0 ? Height : Width;
    }

    [Property(MaxTest = 200, Replay = "123,457")]
    public void MassCenterAndInertiaAgreeWithIndependentOracle(byte[] choices, short offsetX, short offsetY)
    {
        // Formas sintéticas: una columna conectada por construcción, sin cifras del catálogo.
        var blocks = Generate(choices, offsetX % 64 / 4m, offsetY % 64 / 4m);
        var expected = Integrate(blocks);
        Check(Build(blocks), expected);
        Check(Build(blocks.Reverse()), expected);
        Check(Build(blocks.OrderBy(b => b.Width).ThenByDescending(b => b.Id)), expected);
    }

    private static Block[] Generate(byte[] choices, decimal x, decimal y)
    {
        // Incluso el contraejemplo vacío conserva un módulo de mando.
        var blocks = new List<Block> { new(0, 2, 1, 0, x, y, 0.75m) };
        y += 1;
        foreach (byte value in choices.Take(20))
        {
            var block = new Block(blocks.Count, 1 + (value & 3), 1 + ((value >> 2) & 3),
                (value >> 4) & 3, x + ((value >> 6) & 3) / 4m, y, (value + 1) / 8m);
            blocks.Add(block);
            y += block.Up;
        }
        return blocks.ToArray();
    }

    private static Vessel Build(IEnumerable<Block> blocks)
    {
        var vessel = new Vessel("Banco de placas sintéticas");
        foreach (Block block in blocks)
        {
            vessel.AddPart(new PartDefinition
            {
                Id = $"test_block_{block.Id}",
                DisplayName = "Placa de prueba",
                Category = block.Id == 0 ? PartCategory.Command : PartCategory.Structural,
                Width = block.Width,
                Height = block.Height,
                DryMass = (double)block.Mass,
            }, (double)block.X, (double)block.Y, block.Rotation);
        }
        Assert.True(vessel.Validate().IsValid);
        return vessel;
    }

    private static (double Mass, double X, double Y, double Inertia) Integrate(Block[] blocks)
    {
        // Integramos x, y, x² e y² desde los bordes, en decimal. Trasladamos
        // el momento bruto una vez; no usamos centros ni masas de PartInstance.
        decimal mass = 0, mx = 0, my = 0, j = 0;
        foreach (Block block in blocks)
        {
            decimal x = block.X, y = block.Y;
            decimal right = x + block.Across, top = y + block.Up;
            mass += block.Mass;
            mx += block.Mass * (right * right - x * x) / (2 * block.Across);
            my += block.Mass * (top * top - y * y) / (2 * block.Up);
            j += block.Mass * ((Cube(right) - Cube(x)) / (3 * block.Across)
                               + (Cube(top) - Cube(y)) / (3 * block.Up));
        }
        decimal centerX = mx / mass, centerY = my / mass;
        return ((double)mass, (double)centerX, (double)centerY,
            (double)(j - mass * (centerX * centerX + centerY * centerY)));
    }

    private static decimal Cube(decimal x) => x * x * x;

    private static void Check(Vessel vessel, (double Mass, double X, double Y, double Inertia) expected)
    {
        Nearly(expected.Mass, vessel.TotalMass, "masa (t)");
        Nearly(expected.X, vessel.CenterOfMass.X, "centro X (m)");
        Nearly(expected.Y, vessel.CenterOfMass.Y, "centro Y (m)");
        Nearly(expected.Inertia, vessel.Inertia, "inercia (t·m²)");
    }

    private static void Nearly(double expected, double observed, string metric)
    {
        double tolerance = 1e-10 + 1e-12 * Math.Abs(expected);
        Assert.True(double.IsFinite(observed) && Math.Abs(expected - observed) <= tolerance,
            $"{metric}: esperado {expected:R}, obtenido {observed:R}, tolerancia {tolerance:R}");
    }
}
