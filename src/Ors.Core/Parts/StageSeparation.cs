namespace Ors.Core.Parts;

/// <summary>
/// Resultado de separar una etapa.
///
/// El separador comunica impulsos lineales opuestos. SeparationSpeed es
/// la rapidez que gana hacia atrás la etapa descartada; DeltaV es la rapidez
/// hacia delante que gana la nave restante. Se conserva el momento lineal.
/// </summary>
public readonly record struct StageSeparation(
    IReadOnlyList<PartInstance> Parts,
    double SeparatedMass,
    double RemainingMass,
    double SeparationSpeed,
    double DeltaV)
{
    /// <summary>Separacion vacia: no habia etapa que descartar.</summary>
    public static readonly StageSeparation None = new(Array.Empty<PartInstance>(), 0, 0, 0, 0);

    /// <summary>
    /// Indica si efectivamente se descarto una etapa. No dice si hubo impulso:
    /// una etapa sin separador se descarta igual, con <see cref="SeparationSpeed"/>
    /// en cero.
    /// </summary>
    public bool Separated => Parts.Count > 0;
}
