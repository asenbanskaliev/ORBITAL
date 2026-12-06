using System.Globalization;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Xunit;

namespace Ors.Core.Tests;

public sealed class DesignPropertyPilotTests
{
    // El guardado del editor es un plano, no una partida ni un certificado de lanzamiento.
    // Se inspeccionan campos del objeto reabierto; comparar solo JSON con JSON ocultaría
    // una pareja de errores complementarios en el escritor y el lector.
    [Theory]
    [InlineData(1729)]
    [InlineData(32749)]
    [InlineData(65521)]
    public void DesignRoundtripPreservesPartFieldsAndFootprints(int seed)
    {
        var rng = new Random(seed);
        var catalog = PartCatalog.All.OrderBy(p => p.Id, StringComparer.Ordinal).ToArray();
        for (int sample = 0; sample < catalog.Length * 4; sample++)
        {
            var parts = Enumerable.Range(0, 1 + rng.Next(8)).Select(i =>
            {
                var definition = i == 0 ? catalog[sample / 4] : catalog[rng.Next(catalog.Length)];
                bool overrides = (sample & 2) != 0;
                if (overrides)
                    definition = definition with { DryMass = definition.DryMass + .125, Isp = definition.Isp + .5 };
                return new Probe(definition, rng.Next(-48, 48) / 4.0, rng.Next(-16, 104) / 4.0,
                    i == 0 ? sample % 4 : rng.Next(4), i % 2 == 0
                        ? new PartColor((byte)rng.Next(256), (byte)rng.Next(256), (byte)rng.Next(256))
                        : null);
            }).ToArray();

            string name = $"Órbita «{seed}» 🚀 {sample}";
            string? mismatch = RoundtripError(name, parts);
            if (mismatch is null) continue;
            var smaller = Minimize(parts, remaining => RoundtripError(name, remaining) is not null);
            Assert.Fail($"semilla={seed}, caso={sample}, original={mismatch}; " +
                $"mínimo por eliminación={RoundtripError(name, smaller)}; plano={ToJson(name, smaller)}");
        }
    }

    [Theory]
    [InlineData(1447)]
    [InlineData(10501)]
    [InlineData(91229)]
    public void PlacementAgreesWithClosedPointAndOpenCellOracle(int seed)
    {
        var rng = new Random(seed);
        var covered = new HashSet<DesignPlacementReason>();
        for (int sample = 0; sample < 120; sample++)
        {
            // Coordenadas enteras en cuartos de celda: bordes y esquinas exactos, sin
            // números casi iguales. No se pretende caracterizar la tolerancia flotante.
            int w = rng.Next(1, 10), h = rng.Next(1, 10);
            var p = new GridRect(0, 0, w, h);
            var edge = new GridRect(-2, 0, 0, h);
            var corner = new GridRect(-2, -2, 0, 0);
            var far = new GridRect(-5, -4, -3, -2);
            var mirror = new GridRect(-w, 0, 0, h);
            (GridRect[] Occupied, GridRect? Pair) input = (sample % 12) switch
            {
                0 => ([], null),
                1 => ([edge, far], null),
                2 => ([corner], null),
                3 => ([far], null),
                4 => ([p, far], null),
                5 => ([far], new GridRect(-1, 0, w, h)),
                6 => ([new GridRect(w, 0, w + 2, h), far], mirror),
                7 => ([mirror, far], mirror),
                8 => ([new GridRect(w, 0, w + 2, h), far], new GridRect(-w - 4, 0, -4, h)),
                9 => ([], new GridRect(-w - 4, 0, -4, h)),
                10 => ([], mirror),
                _ => ([edge], p),
            };
            var dx = rng.Next(-20, 21);
            var dy = rng.Next(-20, 21);
            p = Shift(p);
            var paired = input.Pair is { } m ? Shift(m) : (GridRect?)null;
            var occupied = input.Occupied.Select(Shift).ToArray();
            if ((sample & 8) != 0) Array.Reverse(occupied);

            DesignPlacementReason expected = IndependentPlacement(occupied, p, paired);
            covered.Add(expected);
            if (!Different(occupied)) continue;
            var smaller = Minimize(occupied, Different, allowEmpty: true);
            Assert.Fail($"semilla={seed}, caso={sample}, candidato={p}, espejo={paired}; " +
                $"vecinos mínimos por eliminación: [{string.Join(", ", smaller.AsEnumerable())}]; " +
                $"esperado={IndependentPlacement(smaller, p, paired)}, " +
                $"observado={DesignPlacement.Assess(smaller.Select(Quarter).ToArray(), Quarter(p), paired is { } q ? Quarter(q) : null)}");

            GridRect Shift(GridRect r) => new(r.MinX + dx, r.MinY + dy, r.MaxX + dx, r.MaxY + dy);
            bool Different(GridRect[] before) => IndependentPlacement(before, p, paired) !=
                DesignPlacement.Assess(before.Select(Quarter).ToArray(), Quarter(p), paired is { } q ? Quarter(q) : null);
        }
        Assert.Equal(Enum.GetValues<DesignPlacementReason>().Length, covered.Count);
    }

    private static GridRect Quarter(GridRect r) => new(r.MinX / 4, r.MinY / 4, r.MaxX / 4, r.MaxY / 4);

    private static DesignPlacementReason IndependentPlacement(GridRect[] occupied, GridRect first, GridRect? second)
    {
        GridRect[] pending = second is { } m ? [first, m] : [first];
        if (pending.Length == 2 && Cells(pending[0], false).Overlaps(Cells(pending[1], false)))
            return DesignPlacementReason.OverlapMirror;
        var occupiedCells = new HashSet<(int, int)>(occupied.SelectMany(r => Cells(r, false)));
        if (pending.Any(r => occupiedCells.Overlaps(Cells(r, false))))
            return DesignPlacementReason.OverlapExisting;

        // Sembrar desde la estructura anterior (o el primer candidato si estaba vacía).
        // El alcance se calcula uniendo puntos de cada borde, no con GridRect.Touches.
        var connected = new HashSet<(int, int)>(occupied.Length == 0
            ? Cells(first, true) : occupied.SelectMany(r => Cells(r, true)));
        int previous;
        do
        {
            previous = connected.Count;
            foreach (var r in pending)
            {
                var points = Cells(r, true);
                if (connected.Overlaps(points)) connected.UnionWith(points);
            }
        } while (previous != connected.Count);
        return pending.All(r => connected.Overlaps(Cells(r, true)))
            ? DesignPlacementReason.Fits : DesignPlacementReason.Unjoined;

        static HashSet<(int, int)> Cells(GridRect r, bool closed)
        {
            var result = new HashSet<(int, int)>();
            int add = closed ? 1 : 0;
            for (int x = (int)r.MinX; x < (int)r.MaxX + add; x++)
            for (int y = (int)r.MinY; y < (int)r.MaxY + add; y++)
                result.Add((x, y));
            return result;
        }
    }

    private sealed record Probe(PartDefinition Definition, double X, double Y, int Rotation, PartColor? Color);

    private static string ToJson(string name, Probe[] probes)
    {
        var vessel = new Vessel(name);
        foreach (var p in probes)
            vessel.AddPart(p.Definition, p.X, p.Y, p.Rotation).CustomColor = p.Color;
        return VesselDesignStore.ToJson(vessel);
    }

    private static string? RoundtripError(string name, Probe[] probes)
    {
        Vessel loaded;
        try { loaded = VesselDesignStore.FromJson(ToJson(name, probes)); }
        catch (DesignException ex) { return $"no reabre: {ex.Message}"; }

        if (loaded.Name != name || loaded.Parts.Count != probes.Length)
            return "nombre o número de piezas distinto";

        for (int i = 0; i < probes.Length; i++)
        {
            var p = probes[i];
            var part = loaded.Parts[i];
            double width = (p.Rotation & 1) == 0 ? p.Definition.Width : p.Definition.Height;
            double height = (p.Rotation & 1) == 0 ? p.Definition.Height : p.Definition.Width;
            if (part.Definition.Id != p.Definition.Id || part.GridX != p.X || part.GridY != p.Y
                || part.Rotation != p.Rotation || part.CustomColor != p.Color
                || part.Definition.DryMass != p.Definition.DryMass || part.Definition.Isp != p.Definition.Isp
                || GridRect.Of(part) != new GridRect(p.X, p.Y, p.X + width, p.Y + height))
                return string.Create(CultureInfo.InvariantCulture,
                    $"pieza {i} ({p.Definition.Id}) en ({p.X}, {p.Y}), giro {p.Rotation}: campos o huella distintos");
        }
        return null;
    }

    // Reducción determinista por eliminación; no afirma un mínimo global ni reduce coordenadas.
    private static T[] Minimize<T>(T[] input, Func<T[], bool> fails, bool allowEmpty = false)
    {
        var best = input;
        for (int i = 0; i < best.Length && (allowEmpty || best.Length > 1);)
        {
            var smaller = best.Where((_, j) => i != j).ToArray();
            if (fails(smaller)) { best = smaller; i = 0; }
            else i++;
        }
        return best;
    }
}
