using System.Text.Json.Serialization;
using Ors.Core.Parts;

namespace Ors.Core.Persistence;

/// <summary>Pieza dentro de un disenio guardado.</summary>
public sealed class DesignPart
{
    public string DefinitionId { get; set; } = string.Empty;

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? BlueprintPartId { get; set; }

    public double GridX { get; set; }

    public double GridY { get; set; }

    public int Rotation { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? VisualReflection { get; set; }

    /// <summary>
    /// Color propio de la pieza en el plano, como <c>#RRGGBB</c>.
    ///
    /// Es opcional y aditivo: un plano escrito antes de que el color existiera no
    /// trae el campo y la pieza se pinta con el del catalogo, y una pieza sin
    /// color propio tampoco lo escribe.
    ///
    /// Criterio unico de version del formato, el mismo para el plano y para la
    /// partida: un campo nuevo sube el numero cuando un lector de una version
    /// anterior acepta el archivo -el rango se lo permite- y al volver a guardar
    /// lo reescribe sin el, de modo que el dato se pierde sin aviso. Un campo que
    /// ya viajaba en la version mas vieja del rango no sube nada, porque no hay
    /// lector que lo descarte.
    ///
    /// El color no sube la version del plano por esa segunda mitad: esta en el
    /// plano desde la version 1, que es la mas vieja que
    /// <see cref="VesselDesignStore.FirstSupportedVersion"/> acepta, asi que el
    /// lector v1 ya lo lee y lo vuelve a escribir. En la partida el color entro
    /// con la version 3, cuando ese archivo ya tenia lector, y por eso ahi no
    /// queda exento; lo declara el comentario de <see cref="PartSave.CustomColor"/>.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? CustomColor { get; set; }

    /// <summary>
    /// ISP propio de la pieza, en segundos, cuando difiere del catalogo.
    ///
    /// El editor coloca cada pieza como una copia escalada por el preset de la
    /// dificultad, esa copia vive en la instancia y sin este campo al releer el
    /// ISP volvia del catalogo (item 494). Una pieza sin cifras propias no lo
    /// escribe, asi que un plano de Normal o Dificil ocupa los mismos bytes que
    /// antes.
    ///
    /// Este campo y <see cref="DryMass"/> suben la version del plano a 2 (item
    /// 502) por el criterio escrito en <see cref="CustomColor"/>: un lector
    /// anterior no los ignora, los descarta, y al volver a guardar reescribe el
    /// plano sin ellos. Lo que separa estos campos del color no es el trato sino
    /// la historia: el color ya estaba en la version 1 y las cifras no.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? Isp { get; set; }

    /// <summary>
    /// Masa seca propia de la pieza, en toneladas, cuando difiere del catalogo.
    /// Es el otro numero que un preset de dificultad cambia, y sube la version del
    /// plano por el mismo motivo que <see cref="Isp"/> (item 502).
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? DryMass { get; set; }
}

/// <summary>
/// Disenio de un cohete: el plano, no el vuelo.
///
/// Guarda que pieza va en cada celda. No guarda combustible, motores encendidos
/// ni piezas separadas: un disenio es una intencion, y al cargarlo se materializa
/// con los tanques llenos. Lo unico que viaja ademas del identificador es la
/// copia escalada por la dificultad, porque esa copia vive en la instancia y el
/// catalogo no la puede reconstruir (item 494).
/// </summary>
public sealed class VesselDesign
{
    public int Version { get; set; } = VesselDesignStore.CurrentVersion;

    public string Name { get; set; } = "Nave";

    public List<DesignPart> Parts { get; set; } = new();

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? NextBlueprintPartId { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<BlueprintStageAssignment>? StageDraft { get; set; }
}

/// <summary>Causa por la que un disenio no se puede cargar.</summary>
public sealed class DesignException : Exception
{
    public DesignException(string message) : base(message)
    {
    }

    public DesignException(string message, Exception inner) : base(message, inner)
    {
    }
}
