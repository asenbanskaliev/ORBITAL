using Ors.Core.Numerics;

namespace Ors.Core.Parts;

/// <summary>
/// Una etapa de la nave: el conjunto de piezas que se descarta de una vez.
/// </summary>
public sealed class VesselStage
{
    public VesselStage(int index)
    {
        Index = index;
    }

    public int Index { get; }

    public List<PartInstance> Parts { get; } = new();

    /// <summary>Indica si la etapa ya fue separada.</summary>
    public bool Jettisoned { get; set; }

    public double DryMass => Parts.Where(p => p.Attached).Sum(p => p.Definition.DryMass);

    public double FuelMass => Parts.Where(p => p.Attached).Sum(p => p.Fuel);

    public double WetMass => DryMass + FuelMass;

    public override string ToString() => $"Etapa {Index}: {Parts.Count} piezas, {WetMass:0.##} t";
}
