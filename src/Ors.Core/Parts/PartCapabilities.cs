namespace Ors.Core.Parts;

internal enum PartCapability
{
    CentralRecoveryMount,
}

/// <summary>Capacidades explícitas del catálogo, resueltas desde el identificador estable.</summary>
/// <remarks>No se persisten: los planos y partidas siguen guardando la identidad de la pieza.</remarks>
internal static class PartCapabilities
{
    public static bool Has(PartDefinition definition, PartCapability capability)
        => capability switch
        {
            // Conserva la comparación ordinal del montaje histórico: no es un prefijo
            // ni una propiedad de todas las piezas de mando.
            PartCapability.CentralRecoveryMount => definition.Id is "capsule_small",
            _ => false,
        };
}
