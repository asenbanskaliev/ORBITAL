namespace Ors.Core.Parts;

/// <summary>
/// Identidad de un recurso almacenable en una pieza.
///
/// Un valor se agrega solo cuando existe un consumidor real que lo usa. Hoy
/// unicamente existe <see cref="Fuel"/>: la energia electrica tiene su propio
/// camino y todavia no hay un segundo recurso que transferir.
/// </summary>
public enum ResourceId
{
    /// <summary>Combustible liquido, medido en toneladas.</summary>
    Fuel = 0,
}

/// <summary>
/// Propiedades comunes de los recursos. El indice de cada recurso es denso y
/// constante, para que las cantidades de una pieza se guarden en un arreglo.
/// </summary>
public static class Resources
{
    /// <summary>
    /// Cantidad de recursos definidos. Es el tamano del arreglo de cantidades de
    /// cada pieza; se calcula del enum para no desincronizarse al agregar valores.
    /// </summary>
    public static readonly int Count = Enum.GetValues<ResourceId>().Length;

    /// <summary>Masa de una unidad de recurso, en toneladas.</summary>
    public static double UnitMass(ResourceId resource) => resource switch
    {
        ResourceId.Fuel => 1.0,
        _ => throw new ArgumentOutOfRangeException(nameof(resource), resource, "Recurso desconocido."),
    };
}
