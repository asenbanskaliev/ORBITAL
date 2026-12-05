namespace Ors.Core.Parts;

/// <summary>
/// Paquete central experimental del simulador. No se registra en el catálogo
/// ni modifica precios, desbloqueos, tutoriales o planos existentes.
/// </summary>
public static class RecoveryClusterPrototype
{
    public const string Id = "recovery_cluster_central_2x1";
    public const int Canopies = 3;

    public static PartDefinition Create()
    {
        PartDefinition standard = PartCatalog.Require("parachute_2x1");
        return standard with
        {
            Id = Id,
            DisplayName = "Módulo central de tres paracaídas",
            DryMass = standard.DryMass * Canopies,
            ParachuteArea = standard.ParachuteArea * Canopies
        };
    }
}
