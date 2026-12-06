namespace Ors.Core.Parts;

/// <summary>Una pieza de catálogo con tres velas físicas equivalentes y una sola unión al morro.</summary>
public static class CentralRecoveryModule
{
    public const string Id = "recovery_cluster_central_2x1";
    public const int Canopies = 3;

    internal static PartDefinition FromStandard(PartDefinition standard) => standard with
    {
        Id = Id,
        DisplayName = "Módulo central · 3 velas",
        DryMass = standard.DryMass * Canopies,
        ParachuteArea = standard.ParachuteArea * Canopies,
    };

    public static bool Fits(double x, double y, int rotation, PartInstance capsule)
        => PartCapabilities.Has(capsule.Definition, PartCapability.CentralRecoveryMount) && capsule.Attached
        && rotation == 0 && capsule.Rotation == 0
        && System.Math.Abs(x - capsule.GridX) < 1e-8
        && System.Math.Abs(y - (capsule.GridY + capsule.Definition.Height)) < 1e-8;

    public static bool Fits(PartInstance module, PartInstance capsule)
        => module.Attached && module.Definition.Id == Id
        && Fits(module.GridX, module.GridY, module.Rotation, capsule);
}
