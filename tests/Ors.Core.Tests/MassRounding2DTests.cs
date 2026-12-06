using FsCheck.Xunit;
using Ors.Core.Parts;
using Xunit;

namespace Ors.Core.Tests;

public sealed class MassRounding2DTests
{
    private readonly record struct Block(int Id, int X, int Y, int Width, int Height, int Rotation, decimal Mass)
    {
        public int Across => Rotation % 2 == 0 ? Width : Height;
        public int Up => Rotation % 2 == 0 ? Height : Width;
        public decimal CenterX => X + Across / 2m;
        public decimal CenterY => Y + Up / 2m;
    }

    [Property(MaxTest = 200, Replay = "907,1259")]
    public void DecimalMassAndInertiaAgreeForBranchedAssemblies(byte[] choices, short offsetX, short offsetY)
    {
        var blocks = Generate(choices, offsetX % 257, offsetY % 257);
        var expected = Integrate(blocks);
        Check(blocks, expected);
        Check(blocks.Reverse(), expected);
        Check(blocks.OrderBy(b => b.Mass).ThenBy(b => b.Id), expected);
        Check(blocks.OrderByDescending(b => b.Mass).ThenByDescending(b => b.Id), expected);
    }

    private static Block[] Generate(byte[] choices, int x, int y)
    {
        // La T mínima sobrevive a la reducción: un mando y dos ramas
        // laterales asimétricas. Son masas ficticias no diádicas.
        var blocks = new List<Block>
        {
            new(0, x, y, 3, 1, 0, 0.1m),
            new(1, x - 1, y, 1, 1, 0, 0.2m),
            new(2, x + 3, y, 1, 2, 1, 0.3m)
        };
        foreach (byte value in choices.Take(16))
        {
            y++;
            blocks.Add(new(blocks.Count, x, y, 3, 1, 0, (1 + value) / 1000m));
            int length = 1 + (value & 3);
            int rotation = (value >> 2) & 3;
            int edge = (value & 16) == 0 ? x - length : x + 3;
            // Una sola fila por brazo, incluso al girarlo: no puede solapar.
            blocks.Add(new(blocks.Count, edge, y,
                (rotation & 1) == 0 ? length : 1,
                (rotation & 1) == 0 ? 1 : length,
                rotation, (1 + value) / ((value & 32) == 0 ? 10m : 10000m)));
        }
        return blocks.ToArray();
    }

    private static (double Mass, double X, double Y, double Inertia) Integrate(Block[] blocks)
    {
        // Trasladamos el centro con la identidad por pares:
        // Σ(i<j) mi*mj*|ci-cj|² / Σm. No resta momentos brutos ni usa la
        // implementación de Vessel o el centro que entrega PartInstance.
        decimal mass = 0, mx = 0, my = 0, own = 0, pairs = 0;
        for (int i = 0; i < blocks.Length; i++)
        {
            Block b = blocks[i];
            mass += b.Mass;
            mx += b.Mass * b.CenterX;
            my += b.Mass * b.CenterY;
            own += b.Mass * (b.Across * b.Across + b.Up * b.Up) / 12;
            for (int j = 0; j < i; j++)
            {
                Block a = blocks[j];
                decimal dx = a.CenterX - b.CenterX, dy = a.CenterY - b.CenterY;
                pairs += a.Mass * b.Mass * (dx * dx + dy * dy);
            }
        }
        return ((double)mass, (double)(mx / mass), (double)(my / mass), (double)(own + pairs / mass));
    }

    private static void Check(IEnumerable<Block> blocks, (double Mass, double X, double Y, double Inertia) expected)
    {
        var vessel = new Vessel("Banco sintético 2D");
        foreach (Block block in blocks)
        {
            vessel.AddPart(new PartDefinition
            {
                Id = $"test_brace_{block.Id}",
                DisplayName = "Placa de prueba",
                Category = block.Id == 0 ? PartCategory.Command : PartCategory.Structural,
                Width = block.Width,
                Height = block.Height,
                DryMass = (double)block.Mass
            }, block.X, block.Y, block.Rotation);
        }
        Assert.True(vessel.Validate().IsValid);
        Nearly(expected.Mass, vessel.TotalMass, expected.Mass, "masa (t)");
        Nearly(expected.X, vessel.CenterOfMass.X, 280, "centro X (m)");
        Nearly(expected.Y, vessel.CenterOfMass.Y, 280, "centro Y (m)");
        Nearly(expected.Inertia, vessel.Inertia, expected.Inertia, "inercia (t·m²)");
    }

    private static void Nearly(double expected, double observed, double scale, string metric)
    {
        // Para hasta 35 sumandos y cuatro órdenes, 512 épsilon de máquina
        // dejan margen a conversiones, productos y cancelación del centro.
        // La escala en m acota las coordenadas incluso cuando el centro es cero.
        double tolerance = 512 * (Math.BitIncrement(1.0) - 1.0) * Math.Max(1, scale);
        Assert.True(double.IsFinite(observed) && Math.Abs(expected - observed) <= tolerance,
            $"{metric}: esperado {expected:R}, obtenido {observed:R}, tolerancia {tolerance:R}");
    }
}
