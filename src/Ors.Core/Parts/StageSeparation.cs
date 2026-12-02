namespace Ors.Core.Parts;

/// <summary>
/// Resultado de separar una etapa.
///
/// El impulso del separador se aplica a lo que queda de la nave; la etapa
/// descartada conserva la velocidad que tenia, asi que la distancia entre las
/// dos crece a la velocidad de separacion. Es lo que hace un separador
/// pirotecnico.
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
