namespace Ors.Core.Parts;

/// <summary>
/// Motivo por el que una pieza se desprende de la nave.
///
/// La causa no cambia la mecanica del desprendimiento: marca la pieza como
/// suelta, recorta la nave al componente conexo del modulo de mando y
/// recalcula la masa. La agrupacion de etapas no se rehace: solo se avanza el
/// indice activo si la etapa quedo vacia. La pieza que cede la elige quien
/// llama; la causa solo decide si el desprendimiento cuenta como perdida
/// termica.
/// </summary>
public enum DetachCause
{
    /// <summary>Sobrecalentamiento, como en un reingreso sin escudo.</summary>
    Overheat,

    /// <summary>Golpe contra el terreno o el agua.</summary>
    Impact,

    /// <summary>Sobrecarga estructural en la union.</summary>
    Overload,
}
