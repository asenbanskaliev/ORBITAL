namespace Ors.Core.Parts;

/// <summary>Comprobación de espacio en la cuadrícula del piloto civil, no controla la liberación.</summary>
public static class PayloadBayClearance
{
    /// <summary>
    /// Puerta derecha abierta. Recorre la distancia de salida completa sin girar el robot.
    /// Los obstáculos y la carga se expresan en las coordenadas locales de la bahía.
    /// </summary>
    public static bool CanExitToRight(
        Vessel cargo, GridRect interior, double openingMinY, double openingMaxY,
        IReadOnlyList<GridRect> obstacles)
    {
        if (cargo.Parts.Count == 0 || !IsValid(interior) ||
            !double.IsFinite(openingMinY) || !double.IsFinite(openingMaxY) ||
            openingMinY < interior.MinY || openingMaxY > interior.MaxY ||
            openingMinY >= openingMaxY || obstacles.Any(rect => !IsValid(rect)))
            return false;

        var footprints = cargo.Parts.Select(GridRect.Of).ToArray();
        if (footprints.Any(rect => !IsValid(rect) || rect.MinX < interior.MinX ||
            rect.MaxX > interior.MaxX || rect.MinY < openingMinY || rect.MaxY > openingMaxY))
            return false;

        // La última pieza del lado izquierdo debe cruzar el plano de la puerta.
        double distance = interior.MaxX - footprints.Min(rect => rect.MinX);
        return footprints.All(rect =>
        {
            // Al trasladar un rectángulo horizontalmente su barrido es rectangular.
            var swept = rect with { MaxX = rect.MaxX + distance };
            return IsValid(swept) && !obstacles.Any(obstacle => swept.Overlaps(obstacle, epsilon: 0));
        });
    }

    private static bool IsValid(GridRect rect)
        => double.IsFinite(rect.MinX) && double.IsFinite(rect.MinY) &&
           double.IsFinite(rect.MaxX) && double.IsFinite(rect.MaxY) &&
           rect.MinX < rect.MaxX && rect.MinY < rect.MaxY;
}
