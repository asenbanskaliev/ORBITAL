using Godot;
using Ors.Core.Parts;

namespace Ors.Game;

/// <summary>
/// Colores de las piezas por categoria. Vive en un solo lugar para que el
/// editor y la vista de vuelo muestren la misma nave con los mismos colores.
/// </summary>
public static class PartColors
{
    public static Color For(PartCategory category) => category switch
    {
        PartCategory.Command => new Color(0.80f, 0.84f, 0.90f),
        PartCategory.Engine => new Color(0.30f, 0.31f, 0.34f),
        PartCategory.FuelTank => new Color(0.62f, 0.66f, 0.70f),
        PartCategory.Structural => new Color(0.45f, 0.46f, 0.48f),
        PartCategory.Aerodynamic => new Color(0.75f, 0.70f, 0.62f),
        PartCategory.Utility => new Color(0.85f, 0.75f, 0.35f),
        PartCategory.Separator => new Color(0.90f, 0.55f, 0.25f),
        PartCategory.Rcs => new Color(0.35f, 0.80f, 0.85f),
        PartCategory.Docking => new Color(0.40f, 0.75f, 0.70f),
        _ => new Color(0.6f, 0.6f, 0.6f),
    };

    /// <summary>
    /// Color con el que se pinta una pieza: manda el color propio de la
    /// instancia; si la pieza no tiene, se usa el del catalogo, el mismo que
    /// pinta la categoria. El color propio se lleva desde sus 8 bits por canal,
    /// que es lo que guardan el diseno y la partida.
    ///
    /// Es la unica traduccion de color propio a color de pantalla: el editor y
    /// la vista de vuelo la consultan, asi que una pieza pintada de rojo en el
    /// editor sale roja en el vuelo sin que haya dos formulas que se separen.
    /// </summary>
    public static Color Of(PartInstance part)
        => part.CustomColor is PartColor own
            ? new Color(own.R / 255f, own.G / 255f, own.B / 255f)
            : For(part.Definition.Category);
}
