using Ors.Core.Numerics;

namespace Ors.Core.Parts;

/// <summary>
/// Adaptacion geometrica entre piezas: una pieza de envoltura ajusta su ancho
/// al de la vecina que tiene encima, en vez de exigir una pieza dedicada por
/// cada diametro.
///
/// La regla se explica en una frase: el ancho adaptado es el ancho horizontal
/// de la vecina inmediata de arriba, recortado al rango
/// [<see cref="MinScale"/>, <see cref="MaxScale"/>] veces el ancho original de
/// la pieza; si no hay vecina arriba, o si la pieza no adapta, conserva su
/// ancho.
///
/// Solo adaptan las categorias estructural y aerodinamica: la envoltura es lo
/// que puede estirarse para encontrarse con el tanque. Un motor, un tanque o el
/// mando tienen un diametro propio que no se negocia, y una pieza utilitaria
/// (paracaidas, escudo, bateria, pata) tampoco se reescala, porque su dibujo y
/// su area dependen de su tamaño de catalogo.
///
/// Diferencia con la obra de referencia: la referencia da a cada pieza un
/// <c>AdaptModule</c> con su propio <c>adaptRange</c> (minimo y maximo) y
/// calcula las salidas <c>width_a</c>/<c>width_b</c> desde <c>width_original</c>
/// contra el tanque vecino (<c>adapt_to_tank</c>). Aca el rango no se declara
/// por pieza: se usa uno solo para todo el catalogo, <see cref="MinScale"/> y
/// <see cref="MaxScale"/>, que es una eleccion propia (el referencia de la referencia
/// no trae los rangos de cada pieza). Con 0.5 la pieza puede reducirse a la
/// mitad y con 2.0 puede duplicarse: alcanza para unir un cono de 1 m con un
/// tanque de 2 m y para que un carenado de 2 m cubra un tanque de 4 m, sin
/// permitir deformaciones que rompan el dibujo.
///
/// Las reglas calculan el ancho; no tocan la geometria de la nave. El dibujo
/// del editor es quien aplica el ancho; el modelo de colisiones sigue usando el
/// ancho de catalogo de cada pieza.
/// </summary>
public static class AdaptationRules
{
    /// <summary>
    /// Piso del ancho adaptado, como fraccion del ancho original. Elegido
    /// aca: media pieza es lo mas angosto que se puede dibujar sin que la
    /// pieza desaparezca.
    /// </summary>
    public const double MinScale = 0.5;

    /// <summary>
    /// Techo del ancho adaptado, como multiplo del ancho original. Elegido
    /// aca: duplicar alcanza para cubrir el tanque mas ancho del catalogo.
    /// </summary>
    public const double MaxScale = 2.0;

    private const double Epsilon = 1e-6;

    /// <summary>
    /// Ancho que deberia tener la pieza para encontrarse con su vecina de
    /// arriba, acotado al rango permitido respecto de su ancho original.
    ///
    /// Devuelve el ancho propio cuando la pieza no adapta o cuando no tiene
    /// vecina arriba: en los dos casos no hay nada que ajustar.
    /// </summary>
    /// <param name="vessel">Nave a la que pertenece la pieza.</param>
    /// <param name="part">Pieza que se consulta.</param>
    public static double AdaptedWidth(Vessel vessel, PartInstance part)
    {
        ArgumentNullException.ThrowIfNull(vessel);
        ArgumentNullException.ThrowIfNull(part);

        double own = HorizontalWidth(part);

        if (!CanAdapt(vessel, part, out _))
        {
            return own;
        }

        PartInstance? neighbor = FindNeighborAbove(vessel, part);
        if (neighbor is null)
        {
            return own;
        }

        double wanted = HorizontalWidth(neighbor);
        double floor = own * MinScale;
        double ceiling = own * MaxScale;

        // Una definicion sin ancho no tiene rango que respetar: se devuelve tal
        // cual en vez de recortar contra un rango vacio.
        if (!(ceiling > floor))
        {
            return own;
        }

        return System.Math.Clamp(wanted, floor, ceiling);
    }

    /// <summary>
    /// Indica si la pieza puede adaptar su ancho. Solo adaptan las categorias
    /// estructural y aerodinamica; el motivo del rechazo se devuelve en
    /// <paramref name="reason"/> y queda vacio cuando si puede.
    ///
    /// La respuesta depende solo de la categoria, no de la nave: es la
    /// capacidad de la pieza. Si ademas hay o no vecina arriba lo resuelve
    /// <see cref="AdaptedWidth"/>.
    /// </summary>
    /// <param name="vessel">Nave a la que pertenece la pieza.</param>
    /// <param name="part">Pieza que se consulta.</param>
    /// <param name="reason">Motivo del rechazo; vacio si la pieza adapta.</param>
    public static bool CanAdapt(Vessel vessel, PartInstance part, out string reason)
    {
        ArgumentNullException.ThrowIfNull(vessel);
        ArgumentNullException.ThrowIfNull(part);

        reason = WhyNotAdaptable(vessel, part) ?? string.Empty;
        return reason.Length == 0;
    }

    /// <summary>
    /// Piezas unidas de la nave que pueden adaptar su ancho, en el orden en que
    /// fueron agregadas. Es la lista que el editor usa para saber a que piezas
    /// dibujar con ancho variable.
    /// </summary>
    /// <param name="vessel">Nave que se revisa.</param>
    public static IReadOnlyList<PartInstance> AdaptablePieces(Vessel vessel)
    {
        ArgumentNullException.ThrowIfNull(vessel);

        var adaptable = new List<PartInstance>();
        foreach (var part in vessel.Parts)
        {
            if (part.Attached && CanAdapt(vessel, part, out _))
            {
                adaptable.Add(part);
            }
        }

        return adaptable;
    }

    /// <summary>
    /// Motivo, en lenguaje del jugador, por el que la pieza no adapta su ancho,
    /// o nulo si si adapta. Es el texto que <see cref="CanAdapt"/> entrega en
    /// su motivo de rechazo cuando el ancho no se puede ajustar.
    /// </summary>
    /// <param name="vessel">Nave a la que pertenece la pieza.</param>
    /// <param name="part">Pieza que se consulta.</param>
    public static string? WhyNotAdaptable(Vessel vessel, PartInstance part)
    {
        ArgumentNullException.ThrowIfNull(vessel);
        ArgumentNullException.ThrowIfNull(part);

        return part.Definition.Category switch
        {
            PartCategory.Structural or PartCategory.Aerodynamic => null,
            PartCategory.Engine
                => $"{Name(part)} es un motor: no adapta su ancho, se monta con el diámetro de su campana.",
            PartCategory.FuelTank
                => $"{Name(part)} es un tanque: no adapta su ancho, el tanque conserva su diámetro.",
            PartCategory.Command
                => $"{Name(part)} es el módulo de mando: no adapta su ancho.",
            _ => $"{Name(part)} es {CategoryName(part.Definition.Category)}: "
                 + "sólo la estructura y la aerodinámica adaptan su ancho.",
        };
    }

    /// <summary>
    /// Vecina inmediata de arriba: la pieza unida que apoya sobre la cara
    /// superior de la pieza y comparte ancho con ella. Con varias encima se
    /// toma la que comparte mas ancho, que es la que define el diámetro de la
    /// union; a igual ancho, la de identificador mas bajo, para que la
    /// respuesta no dependa del orden de la lista.
    /// </summary>
    private static PartInstance? FindNeighborAbove(Vessel vessel, PartInstance part)
    {
        GridRect piece = GridRect.Of(part);

        PartInstance? neighbor = null;
        double neighborOverlap = 0;

        foreach (var candidate in vessel.Parts)
        {
            if (candidate.Id == part.Id || !candidate.Attached)
            {
                continue;
            }

            GridRect rect = GridRect.Of(candidate);

            // Apoyar arriba es arrancar donde termina la pieza: compartir la
            // altura no alcanza, eso es una pieza al costado.
            if (System.Math.Abs(rect.MinY - piece.MaxY) > Epsilon)
            {
                continue;
            }

            double overlap = System.Math.Min(piece.MaxX, rect.MaxX)
                             - System.Math.Max(piece.MinX, rect.MinX);

            if (overlap <= Epsilon)
            {
                continue;
            }

            bool wider = overlap > neighborOverlap + Epsilon;
            bool tied = System.Math.Abs(overlap - neighborOverlap) <= Epsilon;

            if (neighbor is null || wider || (tied && candidate.Id < neighbor.Id))
            {
                neighbor = candidate;
                neighborOverlap = overlap;
            }
        }

        return neighbor;
    }

    /// <summary>
    /// Ancho horizontal de la pieza, ya descontada su rotacion: con un cuarto
    /// de vuelta impar el ancho y el alto se intercambian. Es la misma medida
    /// que usan <see cref="GridRect"/> y el area frontal de la nave.
    /// </summary>
    private static double HorizontalWidth(PartInstance part)
        => part.Rotation % 2 == 0 ? part.Definition.Width : part.Definition.Height;

    private static string Name(PartInstance part) => $"{part.Definition.DisplayName}#{part.Id}";

    private static string CategoryName(PartCategory category) => category switch
    {
        PartCategory.Command => "el módulo de mando",
        PartCategory.FuelTank => "un tanque",
        PartCategory.Engine => "un motor",
        PartCategory.Structural => "una pieza estructural",
        PartCategory.Aerodynamic => "una pieza aerodinámica",
        PartCategory.Utility => "una pieza utilitaria",
        PartCategory.Separator => "un separador",
        PartCategory.Docking => "un puerto de atraque",
        PartCategory.Rcs => "un propulsor RCS",
        _ => "una pieza de categoría desconocida",
    };
}
