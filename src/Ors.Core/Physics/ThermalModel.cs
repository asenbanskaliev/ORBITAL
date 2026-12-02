using Ors.Core.Numerics;
using Ors.Core.Parts;

namespace Ors.Core.Physics;

/// <summary>
/// Modelo térmico de reingreso.
///
/// Es la fórmula dla obra de referencia (analisis/AERO-TERMICA.md, filas
/// 7, 8, 9, 11 y 17), no una calibración propia:
/// - la temperatura de equilibrio crece como <c>v^1,85 · rho^(1/2,2) / 1,47</c>;
/// - el término constante <c>−500·(0,2 + bonus)</c> RESTA hasta 300 grados, y
///   el bonus solo aparece al ascender;
/// - el techo es lineal en la velocidad por encima de la velocidad mínima de
///   calentamiento (250 m/s) y el suavizado reparte lo que pase de 2000 grados;
/// - la absorción ACUMULA <c>0,02·(1 + log10(L+1))·g(dT)</c> por segundo, con
///   <c>g(dT) = dT</c> hasta 1000 grados y <c>dT²/1000</c> por encima. No es
///   una exponencial: para <c>dT</c> por debajo de 1000 la constante de tiempo
///   vale 34-38 s con una superficie expuesta de 1 a 2 m, ocho veces más lenta
///   que la exponencial de 4 s del modelo anterior.
///
/// La superficie que absorbe es una longitud de contorno, no un área (fila 10):
/// la referencia suma tramos de contorno expuestos. ORS la aproxima con la unión
/// de las siluetas que el aire ve, proyectadas de costado al flujo
/// (<see cref="ExposedLength"/>). La superficie mueve el reloj del calor, no la
/// asíntota: en la referencia el equilibrio no depende de ella.
///
/// Enfriar con aire es la exponencial de <see cref="CoolingTau"/> más el término
/// <c>10 + 1 %/s</c> de la referencia. En el vacío queda sólo ese término, porque el
/// original llama a <c>DissipateHeat</c> en todos los cuadros, con aire o sin él
/// (fila 13). La fila 12 —la exponencial que la referencia no tiene— es otro ítem.
/// </summary>
public static class ThermalModel
{
    /// <summary>
    /// Exponente de la velocidad: <c>velPow = 1,85</c>, serializado en el prefab
    /// <c>TemperatureTest</c> (fila 7; el referencia lo da porque no es una
    /// constante del ensamblado).
    /// </summary>
    public const double VelocityExponent = 1.85;

    /// <summary>
    /// Exponente de la densidad: entra como raíz 2,2, es decir
    /// <c>rho^(1/2,2)</c>. <c>densityPow = 2,2</c>, serializado (fila 7).
    /// </summary>
    public const double DensityExponent = 2.2;

    /// <summary>
    /// Divisor que convierte la potencia cruda en grados: <c>m = 1,47</c>,
    /// serializado (fila 7; <c>formula aerodinamica::GetTemperature</c>, ).
    /// </summary>
    public const double HeatingScale = 1.47;

    /// <summary>
    /// Término constante de la fórmula: <c>tempOffset = −500</c>, serializado
    /// (fila 8). Es NEGATIVO: resta, no suma. En la referencia la pieza arranca
    /// 100 grados por debajo de lo que dicta la potencia.
    /// </summary>
    public const double OffsetFactor = -500.0;

    /// <summary>
    /// Acompañante del término constante: 0,2 (fila 8, 
    /// ). Con <see cref="OffsetFactor"/> son los 100 grados que
    /// se restan siempre.
    /// </summary>
    public const double OffsetBase = 0.2;

    /// <summary>
    /// Factor del bonus de ascenso: <c>v_y/v · 2</c> (fila 8, ). Ascender
    /// baja el calor porque el aire entra por la cola.
    /// </summary>
    public const double AscentBonusFactor = 2.0;

    /// <summary>Tope del bonus de ascenso: 0,4 grados por unidad (fila 8).</summary>
    public const double AscentBonusCap = 0.4;

    /// <summary>
    /// Velocidad por debajo de la cual no hay calentamiento, en m/s: 250 (fila
    /// 17, <c>formula aerodinamica::GetEverything</c>  ).
    /// </summary>
    public const double MinHeatVelocity = 250.0;

    /// <summary>
    /// Pendiente del techo: <c>(v − v_mín)·6</c> (fila 9, 
    /// ).
    /// </summary>
    public const double CeilingFactor = 6.0;

    /// <summary>
    /// Umbral a partir del cual la temperatura se suaviza: 2000 (fila 9, CIL
    /// 214 ).
    /// </summary>
    public const double SofteningThreshold = 2000.0;

    /// <summary>
    /// Divisor del suavizado: <c>2000 + (T−2000)/1,5</c> (fila 9, 
    /// ).
    /// </summary>
    public const double SofteningDivisor = 1.5;

    /// <summary>
    /// Coeficiente de absorción por segundo: <c>AbsorptionRate = 0,02</c>
    /// (fila 11; <c>gestor termico::ApplyHeat</c>,   y la
    /// tabla <c>Constant</c> del ensamblado).
    /// </summary>
    public const double AbsorptionScale = 0.02;

    /// <summary>
    /// Umbral del régimen cuadrático de la absorción: 1000 grados (fila 11,
    ///  ). Por debajo el incremento es proporcional a
    /// <c>dT</c>; por encima, a <c>dT²/1000</c>.
    /// </summary>
    public const double AbsorptionQuadraticThreshold = 1000.0;

    /// <summary>Constante de tiempo de enfriamiento, en segundos.</summary>
    public const double CoolingTau = 30.0;

    /// <summary>
    /// Grados por segundo que pierde una pieza por el solo hecho de estar
    /// caliente. Es el término constante del <c>10 + 1 %</c> de la referencia
    /// (fila 12; <c>gestor termico::DissipateHeat</c>,   y
    /// la tabla <c>Constant</c> del ensamblado).
    /// </summary>
    public const double DissipationBase = 10.0;

    /// <summary>
    /// Fracción de la temperatura actual que se pierde por segundo. Es el 1 %
    /// de la referencia: cuanto más caliente está la pieza, más rápido pierde.
    /// </summary>
    public const double DissipationRate = 0.01;

    /// <summary>
    /// Longitud de contorno expuesta, en metros, que la nave ofrece al aire que
    /// llega desde <paramref name="airflowDirection"/>. Es la magnitud que el
    /// original pasa al logaritmo de la absorción (fila 11), no un área.
    ///
    /// Aproximación: cada pieza unida aporta su rectángulo de rejilla proyectado
    /// sobre el eje lateral al flujo, y lo que cuenta es la UNION de esos
    /// intervalos, no la suma de las piezas destapadas. Dos piezas en fila
    /// comparten el intervalo y aportan una sola vez; una pieza desplazada
    /// aporta solo la franja que asoma, que es lo que su silueta agrega. Para un
    /// tanque 2×4 de frente son 2 m; de costado, sus 4 m.
    ///
    /// La unión es la silueta geométrica de los rectángulos: no hace falta
    /// ordenar las piezas por profundidad, porque la proyección lateral de dos
    /// rectángulos solapados ya cuenta una sola vez el tramo compartido.
    ///
    /// Simplificaciones, a propósito, para que el cálculo sea barato y
    /// explicable:
    /// - el ancho se estima con el rectángulo completo de la pieza proyectado
    ///   sobre el eje lateral, no con su silueta real;
    /// - no hay forma por pieza: una aleta de 1×2 aporta su rectángulo aunque
    ///   de canto su espesor sea mucho menor;
    /// - las piezas desprendidas no aportan superficie.
    ///
    /// Alcanza para lo que importa: distinguir un escudo que protege al resto
    /// de la nave de un casco que recibe el aire de lleno, sin inflar el área
    /// cuando la nave se inclina unos grados: el tramo que dos piezas comparten
    /// sigue contando una sola vez.
    /// </summary>
    /// <param name="vessel">Nave evaluada.</param>
    /// <param name="airflowDirection">
    /// Dirección del aire en coordenadas locales de la nave, apuntando desde la
    /// cola hacia el frente.
    /// </param>
    public static double ExposedLength(Vessel vessel, Vec2d airflowDirection)
    {
        ArgumentNullException.ThrowIfNull(vessel);

        Vec2d axis = airflowDirection.SqrMagnitude > 1e-12
            ? airflowDirection.Normalized
            : Vec2d.Up;

        var spans = new List<Span>();
        foreach (var part in vessel.Parts)
        {
            if (part.Attached)
            {
                spans.Add(LateralSpanOf(GridRect.Of(part), axis));
            }
        }

        return UnionLength(spans);
    }

    /// <summary>
    /// Fracción de la franja lateral de cada pieza que el aire alcanza: el tramo
    /// de su silueta que ninguna pieza unida situada más adelante en el eje del
    /// flujo tapa. Es la exposición geométrica que reemplaza a la banda fija de
    /// medio metro alrededor de la punta.
    ///
    /// La referencia calienta por tramos de contorno con sombra geométrica (fila
    /// 10): una pieza detrás de un escudo que la cubre no recibe aire, y una que
    /// asoma de costado recibe el tramo que asoma. Acá el cálculo es por pieza:
    /// la franja es su rectángulo proyectado de costado al flujo y se le resta
    /// la unión de las franjas de las piezas que están adelante. Una pieza
    /// cubierta a medias se calienta entera a esa fracción del equilibrio, no
    /// por tramos: sin polígonos por prefab, la pieza no puede partirse.
    ///
    /// Dos piezas lado a lado que llegan al mismo plano frontal no se tapan
    /// entre sí: las dos ven el aire.
    /// </summary>
    /// <param name="vessel">Nave evaluada.</param>
    /// <param name="airflowDirection">
    /// Dirección del aire en coordenadas locales de la nave, apuntando desde la
    /// cola hacia el frente.
    /// </param>
    /// <returns>
    /// Un valor de 0 a 1 por pieza, en el orden de <see cref="Vessel.Parts"/>.
    /// Las piezas desprendidas quedan en 0.
    /// </returns>
    public static double[] ExposureFractions(Vessel vessel, Vec2d airflowDirection)
    {
        ArgumentNullException.ThrowIfNull(vessel);

        Vec2d axis = airflowDirection.SqrMagnitude > 1e-12
            ? airflowDirection.Normalized
            : Vec2d.Up;

        IReadOnlyList<PartInstance> parts = vessel.Parts;

        // Las proyecciones se calculan una sola vez por paso: una fila por
        // pieza unida, con su plano frontal y su franja lateral.
        var rows = new List<Row>(parts.Count);
        for (int index = 0; index < parts.Count; index++)
        {
            if (!parts[index].Attached)
            {
                continue;
            }

            GridRect rect = GridRect.Of(parts[index]);
            rows.Add(new Row(FrontSupportOf(rect, axis), LateralSpanOf(rect, axis), index));
        }

        // De adelante hacia atrás. Un grupo con el mismo plano frontal no tapa
        // a sus iguales: se calculan los del grupo contra lo que tienen delante
        // y recién después el grupo entra en la silueta tapada.
        rows.Sort(static (left, right) => right.Front.CompareTo(left.Front));

        var fractions = new double[parts.Count];
        var covered = new List<Span>(rows.Count);

        int cursor = 0;
        while (cursor < rows.Count)
        {
            int groupStart = cursor;
            double front = rows[cursor].Front;
            cursor++;

            while (cursor < rows.Count && System.Math.Abs(rows[cursor].Front - front) <= SpanEpsilon)
            {
                cursor++;
            }

            for (int index = groupStart; index < cursor; index++)
            {
                Span span = rows[index].Span;
                double width = span.Max - span.Min;
                if (width <= 0.0)
                {
                    continue;
                }

                double hidden = IntersectionLength(covered, span);
                double exposed = System.Math.Max(width - hidden, 0.0);

                // La fracción es una proporción: nunca pasa de 1 ni de 0.
                fractions[rows[index].Index] = System.Math.Min(exposed / width, 1.0);
            }

            for (int index = groupStart; index < cursor; index++)
            {
                Span span = rows[index].Span;
                if (span.Max > span.Min)
                {
                    AddSpan(covered, span);
                }
            }
        }

        return fractions;
    }

    /// <summary>
    /// Tasa de absorción por segundo para una longitud expuesta dada:
    /// <c>0,02·(1 + log10(L+1))</c> (fila 11). Con 1 a 2 m de contorno vale
    /// 0,026 a 0,030 por segundo, es decir una constante de tiempo de 34 a 38 s.
    /// </summary>
    /// <param name="exposedLength">Longitud de contorno expuesta, en metros.</param>
    public static double AbsorptionRate(double exposedLength)
    {
        // Una longitud inválida no puede amplificar el calor: cae al mínimo, y
        // el mínimo de la referencia es el factor 1, no cero.
        double length = double.IsFinite(exposedLength)
            ? System.Math.Max(exposedLength, 0.0)
            : 0.0;

        return AbsorptionScale * (1.0 + System.Math.Log10(1.0 + length));
    }

    /// <summary>
    /// Temperatura de equilibrio para un estado de vuelo dado.
    /// Devuelve 0 si no hay atmósfera o si la nave va demasiado lenta.
    ///
    /// La superficie expuesta no entra: en la referencia mueve la tasa de
    /// absorción (<see cref="AbsorptionRate"/>), no la asíntota.
    /// </summary>
    /// <param name="airVelocity">Velocidad relativa al aire.</param>
    /// <param name="position">Posición relativa al centro del cuerpo.</param>
    /// <param name="density">Densidad del aire en ese punto.</param>
    /// <param name="minHeatingVelocityMultiplier">Multiplicador de la atmósfera.</param>
    public static double Equilibrium(
        Vec2d airVelocity,
        Vec2d position,
        double density,
        double minHeatingVelocityMultiplier = 1.0)
    {
        if (density <= 0 || airVelocity.SqrMagnitude < 1e-12)
        {
            return 0.0;
        }

        double speed = airVelocity.Magnitude;

        // Componente vertical: positiva al ascender.
        double vertical = position.SqrMagnitude > 1e-12
            ? Vec2d.Dot(airVelocity, position.Normalized)
            : 0.0;

        // Ascender "enfría": el aire entra por la cola, no de frente.
        double effective = speed;
        if (vertical > 0)
        {
            effective -= System.Math.Min(vertical * 2.5, speed * 0.5);
        }

        effective = System.Math.Max(effective, 0.0);

        double minimum = MinHeatVelocity * System.Math.Max(minHeatingVelocityMultiplier, 0.01);

        double raw = System.Math.Pow(effective, VelocityExponent)
                     * System.Math.Pow(density, 1.0 / DensityExponent)
                     / HeatingScale;

        double ascentBonus = vertical > 0 && effective > 1e-9
            ? System.Math.Min(vertical / effective * AscentBonusFactor, AscentBonusCap)
            : 0.0;

        // El término constante resta: −500·(0,2 + bonus), hasta 300 grados.
        raw += OffsetFactor * (OffsetBase + ascentBonus);

        // Techo lineal: por encima de la velocidad mínima, la temperatura no
        // puede crecer más rápido que esto. Por debajo de esa velocidad el
        // techo es negativo y deja el equilibrio en cero.
        double ceiling = (effective - minimum) * CeilingFactor;
        if (raw > ceiling)
        {
            raw = ceiling;
        }

        if (raw > SofteningThreshold)
        {
            raw = SofteningThreshold + (raw - SofteningThreshold) / SofteningDivisor;
        }

        return System.Math.Max(raw, 0.0);
    }

    /// <summary>
    /// Avanza una temperatura hacia su objetivo.
    ///
    /// Calentar ACUMULA, como la referencia: el incremento del paso es
    /// <c>0,02·(1 + log10(L+1))·g(dT)·dt</c>, con <c>g(dT) = dT</c> hasta 1000
    /// grados y <c>dT²/1000</c> por encima (fila 11). No es una exponencial con
    /// constante de tiempo fija: la tasa depende de la longitud expuesta y el
    /// tramo cuadrático se acelera con la distancia al objetivo.
    ///
    /// Enfriar sigue siendo la exponencial de <see cref="CoolingTau"/> más el
    /// término aditivo de la referencia, <see cref="Dissipation"/>: la pérdida crece
    /// con la temperatura actual, igual que en la obra de referencia.
    /// </summary>
    /// <param name="current">Temperatura actual, en grados sobre el ambiente.</param>
    /// <param name="target">Temperatura de equilibrio del aire.</param>
    /// <param name="exposedLength">
    /// Longitud de contorno expuesta, en metros. Solo interviene al calentar.
    /// </param>
    /// <param name="deltaTime">Duración del paso, en segundos.</param>
    public static double Approach(double current, double target, double exposedLength, double deltaTime)
    {
        if (deltaTime <= 0)
        {
            return current;
        }

        if (target > current)
        {
            double difference = target - current;

            // Por debajo del umbral el incremento es proporcional a dT; por
            // encima crece con el cuadrado y el paso se acelera.
            double gain = difference < AbsorptionQuadraticThreshold
                ? difference
                : difference * difference / AbsorptionQuadraticThreshold;

            double heated = current + AbsorptionRate(exposedLength) * gain * deltaTime;

            // El equilibrio es un techo: la referencia integra a 50 Hz y no puede
            // pasarse, pero ORS admite pasos de segundos en las pruebas y con
            // el tramo cuadrático un paso grande se pasaría de largo.
            if (heated > target)
            {
                heated = target;
            }

            // Sin piso de "ambiente": la referencia acumula desde cero y, con la
            // tasa de 34-38 s, un piso de un grado dejaría la pieza congelada
            // en 0 (0,02·(1+log10 3)·1000·0,02 son 0,6 grados por paso).
            return heated;
        }

        double coolFactor = 1.0 - System.Math.Exp(-deltaTime / CoolingTau);
        double cooled = current + (target - current) * coolFactor;
        cooled -= Dissipation(current) * deltaTime;

        // El objetivo es un piso: el término aditivo adelanta el enfriamiento
        // pero no puede llevar la pieza por debajo de lo que dicta el aire.
        if (cooled < target)
        {
            cooled = target;
        }

        // Por debajo de un grado se considera ambiente: evita arrastrar
        // decimales eternamente después de un reingreso.
        return cooled < 1.0 ? 0.0 : cooled;
    }

    /// <summary>
    /// Grados por segundo que pierde una pieza caliente: los 10 grados fijos
    /// más un 1 % de su temperatura actual, como en la referencia. Es el mismo
    /// término con aire (<see cref="Approach"/>) y en el vacío
    /// (<see cref="CoolInVacuum"/>): la referencia no tiene una ley aparte para
    /// el vacío.
    /// </summary>
    private static double Dissipation(double temperature)
        => DissipationBase + DissipationRate * System.Math.Max(temperature, 0.0);

    /// <summary>
    /// Enfría en el vacío una pieza que quedó caliente, con la ley de la referencia.
    ///
    /// La referencia no distingue el vacío del aire en esta parte: <c>DissipateHeat</c>
    /// se llama en todos los cuadros, con atmósfera o sin ella (fila 13;
    /// <c>modulo aerodynamic::FixedUpdate</c>,   y 370-382), y
    /// pierde <c>Δt·(10 + 0,01·T)</c> (fila 12;, 12
    /// , 86-92). Es una recta, no una exponencial: a 800 °C son
    /// 18 °C/s, y desde 900 °C la pieza llega al ambiente en
    /// <c>100·ln(1,9) = 64,2 s</c>.
    ///
    /// Sólo se aplica fuera de la atmósfera, porque dentro de ella
    /// <see cref="Approach"/> ya suma el mismo término y contarlo dos veces
    /// enfriaría de más.
    /// </summary>
    /// <param name="current">Temperatura actual, en grados sobre el ambiente.</param>
    /// <param name="deltaTime">Duración del paso, en segundos.</param>
    public static double CoolInVacuum(double current, double deltaTime)
    {
        // Una temperatura inválida no tiene calor que disipar.
        if (!double.IsFinite(current) || current <= 0)
        {
            return 0.0;
        }

        if (deltaTime <= 0)
        {
            return current;
        }

        double cooled = current - Dissipation(current) * deltaTime;

        // Por debajo de un grado se considera ambiente, igual que en Approach:
        // la referencia saca la pieza de la lista al cruzar el cero (
        // el valor -Infinity) y acá el ambiente es cero, nunca negativo.
        return cooled < 1.0 ? 0.0 : cooled;
    }

    /// <summary>
    /// Extremo de una pieza sobre el eje lateral al flujo: su intervalo
    /// proyectado, del borde de un lado al del otro.
    /// </summary>
    private readonly record struct Span(double Min, double Max);

    /// <summary>
    /// Proyección de una pieza en el marco del flujo: su plano frontal y su
    /// franja lateral, con el índice que ocupa en la nave.
    /// </summary>
    private readonly record struct Row(double Front, Span Span, int Index);

    /// <summary>
    /// Tolerancia de las comparaciones sobre las proyecciones, en metros. Las
    /// coordenadas de rejilla son enteras o medias unidades, así que un
    /// nanómetro separa "la misma cara frontal" de "una cara adelante".
    /// </summary>
    private const double SpanEpsilon = 1e-9;

    /// <summary>
    /// Proyección máxima del rectángulo sobre el eje del flujo: el plano
    /// frontal de la pieza.
    /// </summary>
    private static double FrontSupportOf(GridRect rect, Vec2d axis)
    {
        double support = double.NegativeInfinity;
        foreach (var corner in new[]
        {
            new Vec2d(rect.MinX, rect.MinY),
            new Vec2d(rect.MaxX, rect.MinY),
            new Vec2d(rect.MaxX, rect.MaxY),
            new Vec2d(rect.MinX, rect.MaxY),
        })
        {
            support = System.Math.Max(support, Vec2d.Dot(corner, axis));
        }

        return support;
    }

    /// <summary>
    /// Longitud de una franja que cubre una unión de intervalos ya disjuntos y
    /// ordenados: suma solo los tramos que se superponen con la franja.
    /// </summary>
    private static double IntersectionLength(List<Span> covered, Span span)
    {
        double total = 0.0;
        foreach (var blocker in covered)
        {
            if (blocker.Min >= span.Max)
            {
                break;
            }

            if (blocker.Max <= span.Min)
            {
                continue;
            }

            total += System.Math.Min(blocker.Max, span.Max)
                     - System.Math.Max(blocker.Min, span.Min);
        }

        return total;
    }

    /// <summary>
    /// Agrega una franja a la unión de intervalos disjuntos y ordenados,
    /// fundiendo los que toca. La lista queda lista para consultar cobertura
    /// sin volver a ordenar.
    /// </summary>
    private static void AddSpan(List<Span> covered, Span span)
    {
        double min = span.Min;
        double max = span.Max;
        int index = 0;

        while (index < covered.Count && covered[index].Max < min - SpanEpsilon)
        {
            index++;
        }

        int insertAt = index;
        while (index < covered.Count && covered[index].Min <= max + SpanEpsilon)
        {
            min = System.Math.Min(min, covered[index].Min);
            max = System.Math.Max(max, covered[index].Max);
            covered.RemoveAt(index);
        }

        covered.Insert(insertAt, new Span(min, max));
    }

    /// <summary>
    /// Proyecta el rectángulo de una pieza sobre el eje lateral al flujo y
    /// devuelve el intervalo que ocupa.
    /// </summary>
    private static Span LateralSpanOf(GridRect rect, Vec2d axis)
    {
        Vec2d lateral = axis.Perpendicular;

        double min = double.PositiveInfinity;
        double max = double.NegativeInfinity;

        foreach (var corner in new[]
        {
            new Vec2d(rect.MinX, rect.MinY),
            new Vec2d(rect.MaxX, rect.MinY),
            new Vec2d(rect.MaxX, rect.MaxY),
            new Vec2d(rect.MinX, rect.MaxY),
        })
        {
            double across = Vec2d.Dot(corner, lateral);
            min = System.Math.Min(min, across);
            max = System.Math.Max(max, across);
        }

        return new Span(min, max);
    }

    /// <summary>
    /// Longitud de la unión de los intervalos: el tramo compartido por dos
    /// piezas cuenta una sola vez. Los intervalos que solo se tocan también se
    /// unen, para que una arista compartida no deje una ranura de redondeo.
    /// </summary>
    private static double UnionLength(List<Span> spans)
    {
        if (spans.Count == 0)
        {
            return 0.0;
        }

        spans.Sort(static (left, right) => left.Min.CompareTo(right.Min));

        const double epsilon = 1e-9;

        double total = 0.0;
        double min = spans[0].Min;
        double max = spans[0].Max;

        for (int index = 1; index < spans.Count; index++)
        {
            Span span = spans[index];

            if (span.Min <= max + epsilon)
            {
                max = System.Math.Max(max, span.Max);
                continue;
            }

            total += max - min;
            min = span.Min;
            max = span.Max;
        }

        return total + (max - min);
    }
}
