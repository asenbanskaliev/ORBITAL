using Ors.Core.Numerics;
using Ors.Core.Parts;

namespace Ors.Core.Physics;

/// <summary>
/// Flotabilidad en el agua.
///
/// El agua empuja hacia arriba con el peso del volumen que la nave desaloja
/// (principio de Arquimedes): <c>empuje = volumen sumergido * densidad del
/// agua * gravedad</c>. La consecuencia buscada es la dla obra de referencia:
/// una nave menos densa que el agua sube hasta quedar sostenida en la
/// superficie, y una mas densa se hunde porque el empuje nunca alcanza a
/// igualar su peso.
///
/// Unidades del dominio: masa en toneladas y longitud en metros. Con esas
/// unidades la densidad del agua vale 1 t/m3 y la fuerza sale en kN, que es lo
/// que espera <see cref="RigidBody2D"/>: la aceleracion se obtiene dividiendo
/// la fuerza por la masa en toneladas.
///
/// La sustentacion en el aire NO vive aca: es una regla de pieza y esta en
/// <see cref="Ors.Core.Parts.BalloonRules"/>, que el paso de fisica consulta
/// aparte. Este archivo queda dedicado al agua para que la rama atmosferica no
/// tenga forma de alterar el comportamiento que ya fijan las pruebas de
/// flotacion: <see cref="Force"/> sigue siendo puro empuje de Arquimedes sobre
/// el volumen sumergido del casco.
/// </summary>
public static class Buoyancy
{
    /// <summary>Densidad del agua de mar, en toneladas por metro cubico.</summary>
    public const double SeaWaterDensity = 1.0;

    /// <summary>
    /// Espesor de casco nominal, en metros: la tercera dimension que un juego
    /// bidimensional no tiene.
    ///
    /// El volumen desalojado por pieza se estima como
    /// <c>ancho * alto * espesor</c>. Se descarto estimarlo como
    /// <c>masa / densidad de la pieza</c> porque el catalogo no declara una
    /// densidad por pieza: con una densidad fija el volumen quedaria
    /// proporcional a la masa y ninguna nave podria ser mas densa que el agua,
    /// que es justo lo que hay que poder modelar. Con el espesor fijo la
    /// densidad media si depende del contenido: un tanque lleno pesa mas que el
    /// agua que desplaza y uno vacio no.
    ///
    /// Dos metros es la perilla de balance del mar. Con un metro (el area tal
    /// cual) el cohete de prueba cargado quedaria en 1,39 t/m3 y se hundiria
    /// siempre, sin margen para distinguir una nave liviana de una pesada.
    /// </summary>
    public const double HullDepth = 2.0;

    /// <summary>
    /// Amortiguamiento del agua, en 1/s. Es el freno del medio, no una ley
    /// fisica: es lo que impide que una nave que entra al mar rebote como una
    /// pelota y lo que la deja quieta en la superficie.
    /// </summary>
    public const double DragDamping = 1.5;

    /// <summary>
    /// Volumen total desalojado por el casco, en metros cubicos. Solo cuenta
    /// las piezas que siguen unidas a la nave.
    /// </summary>
    public static double DisplacedVolume(Vessel vessel)
    {
        double volume = 0.0;

        foreach (PartInstance part in vessel.Parts)
        {
            if (part.Attached)
            {
                volume += PartVolume(part);
            }
        }

        return volume;
    }

    /// <summary>
    /// Densidad media de la nave, en toneladas por metro cubico: masa cargada
    /// dividida por el volumen desalojado. Es infinita si no queda casco, de
    /// modo que una nave sin piezas nunca flota.
    /// </summary>
    public static double MeanDensity(Vessel vessel)
    {
        double volume = DisplacedVolume(vessel);
        return volume > 0.0 ? vessel.TotalMass / volume : double.PositiveInfinity;
    }

    /// <summary>
    /// Indica si la nave flota: su densidad media es menor que la del agua, o
    /// sea que el peso del agua que desaloja entera supera al suyo.
    /// </summary>
    public static bool CanFloat(Vessel vessel, double density = SeaWaterDensity)
        => density > 0.0 && MathUtil.IsFinite(density) && MeanDensity(vessel) < density;

    /// <summary>
    /// Fraccion del volumen de la nave que queda bajo la superficie del agua,
    /// de 0 (seca) a 1 (sumergida entera).
    ///
    /// El nucleo es bidimensional, asi que no hay una geometria de casco real
    /// que recortar: cada pieza se aproxima por su rectangulo y la fraccion se
    /// pondera por el volumen desalojado. Una pieza cuyo centro queda por
    /// debajo de la superficie desplaza agua; una que queda por encima, no, y
    /// el borde entre las dos se interpola con el alto de la pieza, como se
    /// recortaria una caja contra una superficie plana. La superficie del agua
    /// es concentrica al cuerpo, de modo que la profundidad de cada pieza se
    /// mide sobre la direccion radial.
    /// </summary>
    /// <param name="vessel">Nave cuyo casco se mide.</param>
    /// <param name="worldCenter">Centro de masa de la nave, en el marco del cuerpo central.</param>
    /// <param name="surfaceRadius">Radio de la superficie del agua del cuerpo.</param>
    /// <param name="bodyRadius">
    /// Radio del cuerpo celeste. El agua solo existe por encima de el: si la
    /// superficie no supera ese radio no hay columna de agua y la fraccion es
    /// cero.
    /// </param>
    public static double SubmergedFraction(
        Vessel vessel,
        Vec2d worldCenter,
        double surfaceRadius,
        double bodyRadius)
    {
        if (!(surfaceRadius > bodyRadius) || !MathUtil.IsFinite(surfaceRadius))
        {
            return 0.0;
        }

        return SubmergedFraction(vessel, worldCenter, worldCenter.Normalized, surfaceRadius, 0.0);
    }

    /// <summary>
    /// Empuje de Arquimedes que el agua ejerce sobre la nave, en kN, listo
    /// para aplicarse en el centro de masa: <c>volumen sumergido * densidad *
    /// gravedad</c> en la direccion <paramref name="up"/>.
    ///
    /// Devuelve el vector cero cuando no hay agua donde esta la nave, cuando
    /// la densidad o la gravedad no son positivas o cuando el resultado no es
    /// un numero finito.
    /// </summary>
    /// <param name="vessel">Nave sumergida.</param>
    /// <param name="position">Centro de masa de la nave, en el marco del cuerpo central.</param>
    /// <param name="up">Direccion de la gravedad hacia arriba (la radial del cuerpo).</param>
    /// <param name="surfaceRadius">Radio de la superficie del agua.</param>
    /// <param name="density">Densidad del agua, en t/m3.</param>
    /// <param name="gravity">Magnitud de la gravedad local, en m/s2.</param>
    /// <param name="angleRadians">
    /// Angulo de giro de la nave, para ubicar cada pieza en el mundo. Sin el,
    /// la nave se mide como si estuviera alineada con el eje del mundo.
    /// </param>
    public static Vec2d Force(
        Vessel vessel,
        Vec2d position,
        Vec2d up,
        double surfaceRadius,
        double density,
        double gravity,
        double angleRadians = 0.0)
    {
        if (density <= 0.0 || gravity <= 0.0 || !MathUtil.IsFinite(density) || !MathUtil.IsFinite(gravity))
        {
            return Vec2d.Zero;
        }

        Vec2d direction = up.Normalized;
        if (direction == Vec2d.Zero)
        {
            return Vec2d.Zero;
        }

        double fraction = SubmergedFraction(vessel, position, direction, surfaceRadius, angleRadians);
        if (fraction <= 0.0)
        {
            return Vec2d.Zero;
        }

        double magnitude = DisplacedVolume(vessel) * fraction * density * gravity;
        return MathUtil.IsFinite(magnitude) ? direction * magnitude : Vec2d.Zero;
    }

    /// <summary>Volumen desalojado por una pieza, en metros cubicos.</summary>
    private static double PartVolume(PartInstance part)
        => part.Definition.Volume * HullDepth;

    /// <summary>Alto de la pieza en el mundo, con la rotacion aplicada.</summary>
    private static double PartHeight(PartInstance part)
        => part.Rotation % 2 == 1 ? part.Definition.Width : part.Definition.Height;

    private static double SubmergedFraction(
        Vessel vessel,
        Vec2d worldCenter,
        Vec2d up,
        double surfaceRadius,
        double angleRadians)
    {
        if (!MathUtil.IsFinite(worldCenter) || !MathUtil.IsFinite(surfaceRadius) || !MathUtil.IsFinite(angleRadians))
        {
            return 0.0;
        }

        double total = 0.0;
        double submerged = 0.0;

        foreach (PartInstance part in vessel.Parts)
        {
            if (!part.Attached)
            {
                continue;
            }

            double volume = PartVolume(part);
            if (volume <= 0.0)
            {
                continue;
            }

            total += volume;
            submerged += volume * PartSubmergedFraction(
                part,
                vessel.CenterOfMass,
                worldCenter,
                up,
                surfaceRadius,
                angleRadians);
        }

        return total > 0.0 ? submerged / total : 0.0;
    }

    /// <summary>
    /// Fraccion de una pieza que queda bajo el agua: se lleva su centro al
    /// mundo, se mide la profundidad sobre la direccion radial y se recorta
    /// contra el alto de la pieza. Centro justo en la superficie, media pieza
    /// sumergida; una pieza entera por debajo, entera.
    /// </summary>
    private static double PartSubmergedFraction(
        PartInstance part,
        Vec2d centerOfMass,
        Vec2d worldCenter,
        Vec2d up,
        double surfaceRadius,
        double angleRadians)
    {
        Vec2d offset = (part.LocalCenter - centerOfMass).Rotate(angleRadians);
        Vec2d partCenter = worldCenter + offset;

        double depth = surfaceRadius - Vec2d.Dot(partCenter, up);
        double height = PartHeight(part);

        return height > 0.0 ? MathUtil.Clamp01(0.5 + depth / height) : 0.0;
    }
}
