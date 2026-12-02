namespace Ors.Core.Parts;

/// <summary>
/// Reglas de la tubería de combustible: la pieza que une dos puntos de la
/// estructura de forma explícita. Su propósito declarado es que el combustible
/// cruce un hueco; hoy sólo reordena el drenaje (ver el último párrafo).
///
/// Diferencia con la obra de referencia: la referencia resuelve la fuente con
/// <c>FlowModule</c> (que busca por superficies y uniones) y deja que
/// <c>FuelPipeModule</c> cruce las uniones que la superficie no alcanza; el
/// módulo guarda una superficie de entrada y otra de salida y camina la cadena
/// de tuberías vecinas. Acá no hay superficies ni mallas: la tubería conduce
/// entre las piezas que toca en la rejilla, y con eso alcanza para calcular qué
/// tanques quedan fuera del alcance de la unión y entran al alcance de la
/// tubería. Ese cálculo es una consulta, no una vía de alimentación.
///
/// Hoy la tubería sólo reordena el drenaje: <see cref="Vessel.DrainFuelTanks"/>
/// arma la lista con todo tanque unido, así que el tanque que la unión no puede
/// tocar ya alimenta igual, y el conjunto que devuelve
/// <see cref="ReachableThroughPipes"/> sólo manda esos tanques al final del
/// orden. Volver la pieza obligatoria entre etapas exige estrechar la
/// conectividad a «contacto desde el motor» y arrastra al RCS y al flujo
/// másico: es una decisión de producto no tomada (TODO.md, ítem 52), no un
/// detalle de implementación.
/// </summary>
public static class FuelPipeRules
{
    /// <summary>
    /// Prefijo de los identificadores de tubería del catálogo. La pieza se
    /// reconoce por su id porque <see cref="PartDefinition"/> no declara hoy un
    /// campo propio para marcarla: el id es el dato que viaja al archivo de
    /// piezas y al guardado sin agregar formato.
    /// </summary>
    public const string IdPrefix = "fuel_pipe_";

    /// <summary>Indica si la definición es una tubería de combustible.</summary>
    /// <remarks>
    /// Se exige además la categoría <see cref="PartCategory.Structural"/>: un
    /// id que empiece con el prefijo en otra categoría no es una pieza de
    /// estructura y no se toma por tubería.
    /// </remarks>
    public static bool IsPipe(PartDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);

        return definition.Category == PartCategory.Structural
               && definition.Id.StartsWith(IdPrefix, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Tanques que el motor indicado alcanza sólo porque una tubería conduce
    /// entre medio: los que quedan fuera del alcance de la unión y entran al
    /// alcance de la tubería.
    /// </summary>
    /// <remarks>
    /// La lista viene en el orden de las piezas de la nave, así que es
    /// determinista. Un tanque que el motor ya alcanza por la unión no aparece
    /// acá: lo alcanza sin la tubería y no hay nada que reordenar. Un tanque
    /// desprendido tampoco aparece, aunque una tubería lo toque: dejó de ser
    /// parte de la nave.
    ///
    /// El conjunto describe el alcance de la tubería, no su efecto: hoy
    /// <see cref="Vessel.DrainFuelTanks"/> ya drena todo tanque unido y usa esta
    /// lista sólo para desempatar el orden.
    /// </remarks>
    /// <param name="vessel">Nave a la que pertenecen las dos piezas.</param>
    /// <param name="engine">Pieza que se quiere alimentar.</param>
    public static IReadOnlyList<PartInstance> ReachableThroughPipes(Vessel vessel, PartInstance engine)
    {
        ArgumentNullException.ThrowIfNull(vessel);
        ArgumentNullException.ThrowIfNull(engine);

        var reached = new List<PartInstance>();
        if (!engine.Attached)
        {
            return reached;
        }

        var attached = vessel.Parts.Where(p => p.Attached).ToList();

        // Sin una tubería unida los dos recorridos son el mismo, así que el
        // resultado es vacío por construcción: se corta antes de recorrer.
        // Es la garantía de que una nave sin tubería drena exactamente igual
        // que antes de que existiera la pieza.
        if (!attached.Any(p => IsPipe(p.Definition)))
        {
            return reached;
        }

        HashSet<int> throughPipes = Reach(engine, attached, pipesConduct: true);
        HashSet<int> byUnion = Reach(engine, attached, pipesConduct: false);

        foreach (var part in attached)
        {
            if (throughPipes.Contains(part.Id)
                && !byUnion.Contains(part.Id)
                && part.Definition.IsTank
                && !part.Definition.SolidFuel
                && part.Amount(ResourceId.Fuel) > 0)
            {
                reached.Add(part);
            }
        }

        return reached;
    }

    /// <summary>
    /// Identificadores de las piezas unidas por contacto desde la de origen.
    ///
    /// Con <paramref name="pipesConduct"/> en falso la tubería es una pared: se
    /// puede empezar en ella, pero no se la usa como puente. Esa es la
    /// diferencia entre el alcance de la unión y el alcance con tubería.
    /// </summary>
    private static HashSet<int> Reach(PartInstance origin, List<PartInstance> parts, bool pipesConduct)
    {
        var reached = new HashSet<int> { origin.Id };
        var queue = new Queue<PartInstance>();
        queue.Enqueue(origin);

        while (queue.Count > 0)
        {
            PartInstance current = queue.Dequeue();
            GridRect currentRect = GridRect.Of(current);

            foreach (var candidate in parts)
            {
                if (reached.Contains(candidate.Id))
                {
                    continue;
                }

                if (!pipesConduct && IsPipe(candidate.Definition))
                {
                    continue;
                }

                if (!currentRect.Touches(GridRect.Of(candidate)))
                {
                    continue;
                }

                reached.Add(candidate.Id);
                queue.Enqueue(candidate);
            }
        }

        return reached;
    }
}
