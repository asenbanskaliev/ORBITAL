namespace Ors.Core.Parts;

/// <summary>
/// Cobertura entre piezas: una pieza tapada por otra no se puede activar.
///
/// La regla es de rejilla y se explica en una frase: una pieza esta cubierta
/// cuando otra pieza unida ocupa la celda inmediatamente encima de la suya, en
/// la direccion de empuje, y esa pieza no es ella misma. Un motor tapado no
/// enciende, y si todas las tapas se retiran puede volver a encender.
///
/// Cualquier pieza puede tapar salvo las que forman la pila de trabajo: un
/// tanque, otro motor o un separador encima de un motor son el montaje normal
/// del cohete y no bloquean nada. Lo que tapa es la envoltura: el cono, la
/// aleta, la estructura, el escudo.
///
/// Diferencia con la obra de referencia: la referencia trabaja con superficies
/// y poligonos (<c>SurfaceData.IsSurfaceCovered</c>) y decide la cobertura
/// superficie por superficie, incluso del lado lateral. Aca no hay mallas: la
/// nave ya vive en una rejilla de un metro y alcanza con mirar la celda de
/// arriba. Es una simplificacion a proposito, suficiente para el mismo
/// comportamiento observable (un carenado deja al motor sin encender) y mucho
/// mas facil de explicar en pantalla.
///
/// Solo tapan las piezas unidas: un carenado desprendido ya no cubre nada.
/// </summary>
public static class CoverageRules
{
    /// <summary>Ancho de la banda que se mira encima de la pieza, en rejilla.</summary>
    private const double CellHeight = 1.0;

    private const double Epsilon = 1e-6;

    /// <summary>
    /// Indica si la pieza esta cubierta por otra pieza unida de la nave.
    /// </summary>
    /// <param name="vessel">Nave a la que pertenece la pieza.</param>
    /// <param name="part">Pieza que se consulta.</param>
    public static bool IsCovered(Vessel vessel, PartInstance part) => WhyCovered(vessel, part) is not null;

    /// <summary>
    /// Motivo de la cobertura, en lenguaje del jugador, o nulo si la pieza no
    /// esta cubierta. <see cref="ActivationZones"/> lo devuelve como rechazo
    /// cuando la pieza activada es un motor tapado.
    /// </summary>
    /// <param name="vessel">Nave a la que pertenece la pieza.</param>
    /// <param name="part">Pieza que se consulta.</param>
    public static string? WhyCovered(Vessel vessel, PartInstance part)
    {
        ArgumentNullException.ThrowIfNull(vessel);
        ArgumentNullException.ThrowIfNull(part);

        PartInstance? lid = FindLid(vessel, part);
        if (lid is null)
        {
            return null;
        }

        return $"{Name(part)} tiene encima {Name(lid)}: una pieza tapada no se puede activar.";
    }

    /// <summary>
    /// Motores unidos que hoy estan cubiertos, en el orden en que fueron
    /// agregados a la nave.
    /// </summary>
    /// <param name="vessel">Nave que se revisa.</param>
    /// <remarks>Se queda: el panel de la nave debe listar los motores tapados; el rechazo al encender ya lo cubre <see cref="WhyCovered"/>.</remarks>
    public static IReadOnlyList<PartInstance> CoveredEngines(Vessel vessel)
    {
        ArgumentNullException.ThrowIfNull(vessel);

        var covered = new List<PartInstance>();
        foreach (var part in vessel.Parts)
        {
            if (part.Attached && part.IsEngine && IsCovered(vessel, part))
            {
                covered.Add(part);
            }
        }

        return covered;
    }

    /// <summary>Pieza que tapa a la indicada, o nula si no hay ninguna.</summary>
    private static PartInstance? FindLid(Vessel vessel, PartInstance part)
    {
        GridRect piece = GridRect.Of(part);

        PartInstance? lid = null;
        foreach (var candidate in vessel.Parts)
        {
            if (candidate.Id == part.Id || !candidate.Attached || !IsShroud(candidate.Definition))
            {
                continue;
            }

            if (!OccupiesCellAbove(candidate, piece))
            {
                continue;
            }

            // Con varias tapas se informa la mas baja, que es la que esta
            // pegada a la pieza.
            if (lid is null || candidate.GridY < lid.GridY)
            {
                lid = candidate;
            }
        }

        return lid;
    }

    /// <summary>
    /// Indica si la pieza ocupa parte de la celda inmediatamente encima del
    /// rectangulo indicado. Se reusa <see cref="GridRect.Overlaps"/>: dos
    /// rectangulos que solo comparten una arista no se solapan, que es
    /// justamente lo que separa "esta arriba" de "esta al lado".
    /// </summary>
    private static bool OccupiesCellAbove(PartInstance candidate, GridRect piece)
    {
        var cell = new GridRect(piece.MinX, piece.MaxY, piece.MaxX, piece.MaxY + CellHeight);
        return cell.Overlaps(GridRect.Of(candidate), Epsilon);
    }

    /// <summary>
    /// Indica si la pieza puede tapar a otra. No tapan las piezas que forman la
    /// pila de trabajo: un tanque, otro motor o un separador encima de un motor
    /// son la union normal y tienen que dejar encender.
    /// </summary>
    private static bool IsShroud(PartDefinition definition)
        => definition.Category is not (PartCategory.FuelTank or PartCategory.Engine or PartCategory.Separator);

    private static string Name(PartInstance part) => $"{part.Definition.DisplayName}#{part.Id}";
}
