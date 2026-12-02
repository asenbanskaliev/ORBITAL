namespace Ors.Core.Career;

/// <summary>
/// Capacidad que desbloquea una mejora, más allá de las piezas sueltas.
///
/// La obra de referencia expone un <c>HasFeature</c> sobre su estado de
/// carrera; acá la capacidad se declara en la mejora y se consulta con
/// <see cref="UpgradeRules.HasFeature"/>, de modo que las funciones del juego
/// (atraque, control de actitud, energía, aterrizaje de precisión) dependan de
/// una compra y no de una pieza en particular.
/// </summary>
public enum UpgradeFeature
{
    /// <summary>Atraque y acople entre naves.</summary>
    Docking,

    /// <summary>Control de actitud por propulsores.</summary>
    Rcs,

    /// <summary>Generación y administración de energía solar.</summary>
    SolarPower,

    /// <summary>Aterrizaje controlado con velocidad de contacto baja.</summary>
    PrecisionLanding,
}

/// <summary>
/// Una mejora de carrera: se compra una sola vez y desbloquea un conjunto de
/// piezas, una capacidad o ambas cosas.
///
/// <see cref="Requires"/> modela la dependencia entre mejoras: una mejora con
/// requisito no se puede comprar hasta tener la anterior, que es lo que da
/// forma de árbol al catálogo. El identificador es estable porque viaja en los
/// archivos guardados; el nombre y la descripción son sólo presentación.
/// </summary>
public sealed class CareerUpgrade
{
    /// <summary>Identificador estable, en minúsculas y sin espacios.</summary>
    public required string Id { get; init; }

    /// <summary>Nombre visible para el jugador.</summary>
    public required string Name { get; init; }

    /// <summary>Descripción breve de lo que habilita.</summary>
    public required string Description { get; init; }

    /// <summary>Costo en créditos. Nunca negativo.</summary>
    public int Cost { get; init; }

    /// <summary>
    /// Piezas que la mejora desbloquea al comprarse. Se validan contra
    /// <see cref="Parts.PartCatalog"/> al construir el árbol.
    /// </summary>
    public IReadOnlyList<string> UnlockedParts { get; init; } = Array.Empty<string>();

    /// <summary>Capacidad que habilita la mejora; nula si sólo entrega piezas.</summary>
    public UpgradeFeature? Feature { get; init; }

    /// <summary>Identificador de la mejora que hay que tener antes; nulo si es raíz.</summary>
    public string? Requires { get; init; }
}
