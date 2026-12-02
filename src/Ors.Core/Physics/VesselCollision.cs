using Ors.Core.Numerics;
using Ors.Core.Parts;

namespace Ors.Core.Physics;

/// <summary>
/// Resultado de resolver el contacto entre dos naves.
/// <see cref="Penetration"/> es la minima distancia para separarlas a lo largo
/// de <see cref="Normal"/>, que apunta de la primera nave hacia la segunda y
/// esta normalizada. Si no hubo contacto, <see cref="Collided"/> es falso y la
/// normal es el vector cero.
/// </summary>
public readonly record struct CollisionOutcome(bool Collided, double Penetration, Vec2d Normal);

/// <summary>
/// Choques entre naves de la flota.
///
/// La deteccion va en dos fases: primero dos circulos envolventes, que descartan
/// casi todos los pares en una sola comparacion, y despues los rectangulos de
/// pieza, porque una nave no es un circulo y dos naves pueden tener los centros
/// cerca sin que ninguna pieza se toque.
///
/// El choque solo se resuelve si ambos simuladores estan en
/// <see cref="FlightMode.Physics"/>. En rieles la posicion es analitica: si se
/// aplicara un impulso, la orbita congelada quedaria describiendo un vuelo que
/// la nave ya no tiene. Sin esa guarda, dos naves se atravesarian durante el
/// salto y el contacto se detectaria cuando ya estuvieran superpuestas.
/// </summary>
public static class VesselCollision
{
    /// <summary>
    /// Margen por debajo del cual dos piezas se consideran tangentes y no
    /// solapadas. En posiciones del orden de 1e5 m la resolucion del doble deja
    /// residuos de 1e-11 m; sin el margen, una correccion de posicion que deja
    /// las piezas exactamente tocandose seguiria contando como solape y el
    /// impulso se repetiria en cada paso.
    /// </summary>
    private const double ContactSlop = 1e-9;

    /// <summary>
    /// Radio del circulo envolvente de la nave, medido desde su centro de masa
    /// hasta la esquina mas lejana de la pieza mas lejana. Es el radio propio:
    /// la deteccion entre dos naves suma el radio de ambas.
    /// </summary>
    public static double BoundingRadius(Vessel vessel)
    {
        if (vessel is null)
        {
            return 0.0;
        }

        Vec2d centerOfMass = vessel.CenterOfMass;
        double radius = 0.0;

        foreach (PartInstance part in vessel.Parts)
        {
            if (!part.Attached)
            {
                continue;
            }

            // Las esquinas de la pieza en coordenadas locales de la nave. Con
            // rotacion impar el ancho y el alto se intercambian, igual que en
            // PartInstance.LocalCenter.
            Vec2d axisX = Vec2d.FromAngle(part.Rotation * System.Math.PI / 2.0);
            Vec2d axisY = axisX.Perpendicular;
            double halfWidth = part.Definition.Width / 2.0;
            double halfHeight = part.Definition.Height / 2.0;

            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sy = -1; sy <= 1; sy += 2)
                {
                    Vec2d corner = part.LocalCenter
                                   + axisX * (sx * halfWidth)
                                   + axisY * (sy * halfHeight);

                    double distance = (corner - centerOfMass).Magnitude;
                    if (distance > radius)
                    {
                        radius = distance;
                    }
                }
            }
        }

        return radius;
    }

    /// <summary>
    /// Indica si las dos naves se solapan. Exige que ambas esten en fisica y en
    /// el mismo cuerpo central, que los circulos envolventes se toquen y que al
    /// menos un par de piezas unidas se solape.
    /// </summary>
    public static bool Overlaps(FlightSimulator a, FlightSimulator b)
    {
        return CanCollide(a, b) && TryFindContact(a, b, out _, out _);
    }

    /// <summary>
    /// Resuelve el choque entre dos naves: aplica un impulso inelastico que
    /// conserva el momento y separa los cuerpos la penetracion medida.
    ///
    /// Si van en fisica y se estan separando, el contacto se informa pero no se
    /// toca ninguna velocidad: solo se corrige la posicion para que no queden
    /// encimadas. Un choque no es un error, asi que este metodo no lanza
    /// excepciones.
    /// </summary>
    public static CollisionOutcome Resolve(FlightSimulator a, FlightSimulator b)
    {
        if (!CanCollide(a, b) || !TryFindContact(a, b, out Vec2d normal, out double penetration))
        {
            return new CollisionOutcome(false, 0.0, Vec2d.Zero);
        }

        RigidBody2D bodyA = a.RigidBody;
        RigidBody2D bodyB = b.RigidBody;

        // Masa inversa: una masa no positiva actua como infinita y no recibe
        // impulso ni correccion, en vez de dividir por cero.
        double inverseMassA = bodyA.Mass > 0.0 ? 1.0 / bodyA.Mass : 0.0;
        double inverseMassB = bodyB.Mass > 0.0 ? 1.0 / bodyB.Mass : 0.0;
        double inverseMassSum = inverseMassA + inverseMassB;

        if (inverseMassSum <= 0.0 || !double.IsFinite(inverseMassSum))
        {
            return new CollisionOutcome(true, penetration, normal);
        }

        // Impulso inelastico (e = 0). Con velocidad relativa positiva sobre la
        // normal las naves ya se separan y el impulso solo las frenaria.
        double relativeNormalSpeed = Vec2d.Dot(bodyB.Velocity - bodyA.Velocity, normal);

        if (relativeNormalSpeed < 0.0)
        {
            double impulse = -relativeNormalSpeed / inverseMassSum;
            bodyA.Velocity -= normal * (impulse * inverseMassA);
            bodyB.Velocity += normal * (impulse * inverseMassB);
        }

        // Correccion de posicion proporcional a la masa inversa: la nave liviana
        // cede mas. Sin esto quedan encimadas y el impulso se repite cada paso.
        double share = penetration / inverseMassSum;
        bodyA.Position -= normal * (share * inverseMassA);
        bodyB.Position += normal * (share * inverseMassB);

        return new CollisionOutcome(true, penetration, normal);
    }

    /// <summary>
    /// Guarda comun a <see cref="Overlaps"/> y <see cref="Resolve"/>: solo hay
    /// contacto entre dos simuladores distintos, ambos en fisica y sobre el
    /// mismo cuerpo central.
    /// </summary>
    private static bool CanCollide(FlightSimulator a, FlightSimulator b)
    {
        if (a is null || b is null || ReferenceEquals(a, b))
        {
            return false;
        }

        if (a.Mode != FlightMode.Physics || b.Mode != FlightMode.Physics)
        {
            return false;
        }

        // Las posiciones son relativas al cuerpo central: sin el mismo cuerpo no
        // se pueden comparar.
        return ReferenceEquals(a.CurrentBody, b.CurrentBody);
    }

    /// <summary>
    /// Busca el contacto de menor penetracion entre algun par de piezas unidas
    /// de las dos naves. Antes de recorrer los pares descarta el caso comun con
    /// los circulos envolventes.
    /// </summary>
    private static bool TryFindContact(
        FlightSimulator a,
        FlightSimulator b,
        out Vec2d normal,
        out double penetration)
    {
        normal = Vec2d.Zero;
        penetration = 0.0;

        Vec2d centerA = a.RigidBody.Position;
        Vec2d centerB = b.RigidBody.Position;
        double boundingSum = BoundingRadius(a.Vessel) + BoundingRadius(b.Vessel);

        // Fase 1: circulos envolventes. Comparar al cuadrado evita la raiz.
        if ((centerB - centerA).SqrMagnitude > boundingSum * boundingSum)
        {
            return false;
        }

        IReadOnlyList<PartInstance> partsA = a.Vessel.Parts;
        IReadOnlyList<PartInstance> partsB = b.Vessel.Parts;

        double best = double.MaxValue;
        Vec2d bestNormal = Vec2d.Zero;
        Vec2d closestPairDirection = Vec2d.Zero;

        // Fase 2: rectangulos de pieza. Se queda con el par de menor
        // penetracion, que es el contacto por el que empezaria a separarse el
        // conjunto.
        for (int i = 0; i < partsA.Count; i++)
        {
            if (!partsA[i].Attached)
            {
                continue;
            }

            Box boxA = WorldBox(a.RigidBody, partsA[i]);

            for (int j = 0; j < partsB.Count; j++)
            {
                if (!partsB[j].Attached)
                {
                    continue;
                }

                Box boxB = WorldBox(b.RigidBody, partsB[j]);

                if (!BoxesContact(boxA, boxB, out Vec2d candidate, out double candidatePenetration)
                    || candidatePenetration >= best)
                {
                    continue;
                }

                best = candidatePenetration;
                bestNormal = candidate;
                closestPairDirection = boxB.Center - boxA.Center;
            }
        }

        if (best == double.MaxValue)
        {
            return false;
        }

        // La normal tiene que apuntar de a hacia b. El eje del par de piezas da
        // la direccion del contacto; si los centros de masa indican lo
        // contrario se invierte, que sigue siendo una direccion valida para
        // separarlas. La recta entre centros de masa es el dato de respaldo.
        Vec2d towardB = centerB - centerA;
        Vec2d reference = towardB.SqrMagnitude > 1e-12 ? towardB : closestPairDirection;

        if (reference.SqrMagnitude > 1e-12 && Vec2d.Dot(bestNormal, reference) < 0.0)
        {
            bestNormal = -bestNormal;
        }

        normal = bestNormal;
        penetration = best;
        return true;
    }

    /// <summary>
    /// Rectangulo orientado de una pieza en el mundo: centro, eje local X y
    /// semianchos. El eje local Y se deriva como perpendicular, asi que solo se
    /// guarda un eje.
    /// </summary>
    private readonly struct Box
    {
        public Box(Vec2d center, Vec2d axisX, double halfWidth, double halfHeight)
        {
            Center = center;
            AxisX = axisX;
            HalfWidth = halfWidth;
            HalfHeight = halfHeight;
        }

        public Vec2d Center { get; }

        public Vec2d AxisX { get; }

        public Vec2d AxisY => AxisX.Perpendicular;

        public double HalfWidth { get; }

        public double HalfHeight { get; }

        /// <summary>Semiancho de la proyeccion del rectangulo sobre un eje unitario.</summary>
        public double RadiusOnAxis(Vec2d axis)
            => System.Math.Abs(Vec2d.Dot(AxisX, axis)) * HalfWidth
               + System.Math.Abs(Vec2d.Dot(AxisY, axis)) * HalfHeight;
    }

    /// <summary>
    /// Rectangulo de una pieza en coordenadas del mundo. El centro es el de la
    /// pieza llevado al mundo desde el centro de masa del cuerpo y el eje local
    /// X acumula la actitud de la nave y la rotacion de cuarto de vuelta.
    /// </summary>
    private static Box WorldBox(RigidBody2D body, PartInstance part)
    {
        Vec2d center = body.LocalPointToWorld(part.LocalCenter - body.LocalCenterOfMass);
        double angle = body.Angle + part.Rotation * System.Math.PI / 2.0;

        return new Box(
            center,
            Vec2d.FromAngle(angle),
            part.Definition.Width / 2.0,
            part.Definition.Height / 2.0);
    }

    /// <summary>
    /// Prueba de separacion por ejes: si los cuatro ejes de las caras de los dos
    /// rectangulos no separan, entonces los rectangulos se solapan. Devuelve la
    /// menor superposicion, que es la distancia minima para separarlos.
    /// </summary>
    private static bool BoxesContact(Box first, Box second, out Vec2d normal, out double penetration)
    {
        double best = double.MaxValue;
        Vec2d bestAxis = Vec2d.Right;

        if (!AxisOverlap(first, second, first.AxisX, ref best, ref bestAxis)
            || !AxisOverlap(first, second, first.AxisY, ref best, ref bestAxis)
            || !AxisOverlap(first, second, second.AxisX, ref best, ref bestAxis)
            || !AxisOverlap(first, second, second.AxisY, ref best, ref bestAxis))
        {
            normal = Vec2d.Zero;
            penetration = 0.0;
            return false;
        }

        normal = bestAxis;
        penetration = best;
        return true;
    }

    /// <summary>
    /// Superposicion de los dos rectangulos sobre un eje. Devuelve falso cuando
    /// ese eje ya los separa. El eje que da la menor superposicion se guarda
    /// apuntando de la primera pieza hacia la segunda.
    /// </summary>
    private static bool AxisOverlap(
        Box first,
        Box second,
        Vec2d axis,
        ref double best,
        ref Vec2d bestAxis)
    {
        double projection = Vec2d.Dot(second.Center - first.Center, axis);
        double overlap = first.RadiusOnAxis(axis)
                         + second.RadiusOnAxis(axis)
                         - System.Math.Abs(projection);

        if (overlap <= ContactSlop)
        {
            return false;
        }

        if (overlap < best)
        {
            best = overlap;
            bestAxis = projection < 0.0 ? -axis : axis;
        }

        return true;
    }
}
