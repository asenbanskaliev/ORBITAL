namespace Ors.Core.Parts;

/// <summary>
/// Despliegue de un carenado por fragmentos.
///
/// La obra de referencia modela el carenado con un SplitModule: al accionarlo
/// se separa en fragmentos y cada fragmento declara qué piezas se encienden o
/// apagan y con qué fuerza sale. Acá el modelo es más simple: un carenado es una
/// pieza <see cref="PartCategory.Aerodynamic"/> y sus fragmentos son las piezas
/// de la misma categoría que toca. <see cref="Split"/> las desprende todas de
/// una vez y deja intacto el resto de la nave.
///
/// Esta clase es la regla pura de la nave: no conoce el cuerpo rígido ni los
/// escombros. Quien convierte los fragmentos en cuerpos libres es el simulador
/// (FlightSimulator.SeparateFairing), que aplica la velocidad de
/// <see cref="SeparationSpeed"/>: los fragmentos no desaparecen.
/// </summary>
public static class FairingSplit
{
    /// <summary>
    /// Velocidad de separación base de un fragmento, en m/s.
    ///
    /// En la referencia la fuerza sale del asset del SplitModule. Acá no hay
    /// assets: se toma el mismo valor por defecto que un separador
    /// (<see cref="PartDefinition.SeparationImpulse"/>) y se escala con
    /// <c>forceMultiplier</c>. Elegir la constante es una decisión propia; el
    /// valor por fragmento de la referencia no se reproduce.
    /// </summary>
    private const double BaseSeparationSpeed = 2.0;

    /// <summary>
    /// Desprende los fragmentos del carenado indicado.
    ///
    /// Solo actúa sobre una pieza <see cref="PartCategory.Aerodynamic"/> unida a
    /// la nave. La categoría es la condición para partir, no la identidad del
    /// carenado: la pieza que puede partirse es más ancha que
    /// <see cref="PartDefinition.IsFairing"/>, que además exige el prefijo del
    /// id. Devuelve los fragmentos desprendidos: el propio carenado y las
    /// piezas aerodinámicas conectadas a él. Si la pieza no es un carenado, no
    /// pertenece a la nave o ya fue desplegada, no toca nada y devuelve una
    /// lista vacía.
    ///
    /// Recalcula la masa de la nave pero no la del cuerpo rígido ni crea
    /// escombros: el llamador tiene que convertirlos en cuerpos libres antes de
    /// resincronizar la masa del cuerpo, porque la geometría de ubicación usa el
    /// centro de masa previo. Es el mismo orden que usan la separación de etapa y
    /// el aborto.
    /// </summary>
    public static IReadOnlyList<PartInstance> Split(Vessel vessel, PartInstance fairing)
    {
        ArgumentNullException.ThrowIfNull(vessel);

        if (fairing is null
            || !fairing.Attached
            || fairing.Definition.Category != PartCategory.Aerodynamic
            || !ReferenceEquals(vessel.FindPart(fairing.Id), fairing))
        {
            return Array.Empty<PartInstance>();
        }

        List<PartInstance> fragments = CollectFragments(vessel, fairing);
        if (fragments.Count == 0)
        {
            return Array.Empty<PartInstance>();
        }

        foreach (PartInstance fragment in fragments)
        {
            // Mismo camino que el resto de los desprendimientos: la pieza deja
            // de estar unida y su motor no puede quedar encendido.
            fragment.Attached = false;
            fragment.EngineOn = false;
        }

        // La nave pierde esas piezas: se rehacen masa, centro de masa, inercia y
        // etapas. Se usan los recalculadores existentes para no duplicar reglas.
        vessel.RecalculateStages();
        vessel.RecalculateMassProperties();

        return fragments;
    }

    /// <summary>
    /// Velocidad de separación de un fragmento para la fuerza pedida, en m/s.
    ///
    /// Usa <see cref="StageSeparation"/> como modelo: la velocidad es el impulso
    /// del separador. Acá el impulso base es una elección propia (la referencia lo
    /// lee del asset) y <paramref name="forceMultiplier"/> lo escala. Un valor no
    /// positivo no separa nada.
    /// </summary>
    public static double SeparationSpeed(double forceMultiplier)
        => forceMultiplier > 0.0 ? BaseSeparationSpeed * forceMultiplier : 0.0;

    /// <summary>
    /// Fragmentos del carenado: la pieza indicada y las piezas aerodinámicas que
    /// se tocan con ella, sin cruzar por piezas de otra categoría. Un carenado no
    /// se lleva un tanque ni una cápsula que solo lo rozan.
    /// </summary>
    private static List<PartInstance> CollectFragments(Vessel vessel, PartInstance fairing)
    {
        List<PartInstance> attached = vessel.Parts.Where(p => p.Attached).ToList();
        var fragments = new List<PartInstance>();
        var visited = new HashSet<int> { fairing.Id };
        var queue = new Queue<PartInstance>();
        queue.Enqueue(fairing);

        while (queue.Count > 0)
        {
            PartInstance current = queue.Dequeue();
            fragments.Add(current);
            GridRect currentRect = GridRect.Of(current);

            foreach (PartInstance candidate in attached)
            {
                if (visited.Contains(candidate.Id)
                    || candidate.Definition.Category != PartCategory.Aerodynamic)
                {
                    continue;
                }

                if (currentRect.Touches(GridRect.Of(candidate)))
                {
                    visited.Add(candidate.Id);
                    queue.Enqueue(candidate);
                }
            }
        }

        return fragments;
    }
}
