namespace Ors.Core.Parts;

/// <summary>
/// Regla compartida de la celda de rejilla de una pieza guardada.
///
/// La celda es la posicion de la pieza en la rejilla y entra en el centro de
/// masa y en la inercia: <see cref="Vessel.RecalculateMassProperties"/> promedia
/// esas posiciones y suma el termino de ejes paralelos <c>m * d^2</c>, donde
/// <c>d</c> es la distancia entre la pieza y el centro de masa. Una celda no
/// finita deja la nave con centro de masa e inercia en NaN y ya no se puede
/// volar. El desbordamiento <c>1e400</c> es un numero JSON valido y el lector lo
/// convierte en infinito, de modo que el unico punto donde se puede rechazar es
/// la puerta de cada lector.
///
/// Que la celda sea finita no alcanza (H2 de la validacion C18, item 597):
/// <c>1e160</c> es un numero finito cuyo cuadrado ya no es representable, asi
/// que la inercia queda en infinito. La partida se carga y se vuelve a guardar,
/// pero todo par dividido por infinito da cero y la nave pierde la autoridad de
/// giro. Por eso la regla mira el resultado que la celda produce, no solo la
/// celda: el cuadrado de la coordenada tiene que caber en un <c>double</c> y el
/// producto de ese cuadrado por la masa de la pieza tambien.
///
/// Es un unico duenio para las dos rutas que leen una celda (el diseno y la
/// partida): si la regla viviera en cada una, un cambio en una dejaria a la otra
/// aceptando la misma celda. Cada lector convierte el motivo a su propia
/// excepcion, igual que <c>ScaledNumbers</c> con las cifras propias.
/// </summary>
internal static class PartCell
{
    /// <summary>
    /// Mayor coordenada de rejilla cuyo cuadrado sigue siendo representable.
    ///
    /// No es un numero elegido a mano: sale del rango de <c>double</c>. El mayor
    /// valor es 1,7976931348623157e308 y su raiz cuadrada es
    /// 1,3407807929942596e154, asi que ninguna coordenada de 1,341e154 o mas se
    /// puede elevar al cuadrado sin desbordar. <c>1e150</c> es la mayor potencia
    /// de diez que queda por debajo, con cuatro ordenes de margen: su cuadrado
    /// es 1e300. Una celda mide un metro y la pieza mas grande del catalogo mide
    /// ocho, asi que el limite equivale a una nave de 1e150 m, catorce ordenes de
    /// magnitud por encima de cualquier diseno real: nace de la representacion,
    /// no de un tope de juego.
    /// </summary>
    public const double MaxCoordinate = 1e150;

    /// <summary>
    /// Motivo por el que la celda no describe una pieza, o cadena vacia cuando
    /// la coordenada y lo que la inercia hace con ella quedan representables.
    /// </summary>
    /// <param name="mass">
    /// Masa de la pieza en toneladas: la misma que
    /// <see cref="Vessel.RecalculateMassProperties"/> multiplica por la distancia
    /// al cuadrado, no solo la masa seca del catalogo.
    /// </param>
    public static string ErrorOf(double gridX, double gridY, double mass)
    {
        if (!double.IsFinite(gridX) || !double.IsFinite(gridY))
        {
            return "tiene una celda que no es un numero finito";
        }

        if (System.Math.Abs(gridX) > MaxCoordinate || System.Math.Abs(gridY) > MaxCoordinate)
        {
            return "tiene una celda cuyo cuadrado ya no es un numero finito";
        }

        // Con la cota de arriba el cuadrado no desborda; falta el otro factor del
        // termino de ejes paralelos, que es la masa de la pieza.
        double distanceSquared = (gridX * gridX) + (gridY * gridY);

        if (!double.IsFinite(mass * distanceSquared))
        {
            return "tiene una celda que, con la masa de la pieza, desborda la inercia";
        }

        return string.Empty;
    }
}
