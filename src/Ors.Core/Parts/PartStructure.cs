namespace Ors.Core.Parts;

using Ors.Core.Text;

/// <summary>
/// Rectangulo en coordenadas de rejilla. Se usa para decidir si dos piezas se
/// tocan o se solapan, que es la base de la validacion estructural.
/// </summary>
public readonly record struct GridRect(double MinX, double MinY, double MaxX, double MaxY)
{
    /// <summary>Rectangulo que ocupa una pieza, ya descontada su rotacion.</summary>
    public static GridRect Of(PartInstance part)
    {
        double width = part.Definition.Width;
        double height = part.Definition.Height;
        if (part.Rotation % 2 == 1)
        {
            (width, height) = (height, width);
        }

        return new GridRect(part.GridX, part.GridY, part.GridX + width, part.GridY + height);
    }

    public double Area => System.Math.Max(0, MaxX - MinX) * System.Math.Max(0, MaxY - MinY);

    /// <summary>
    /// Se solapan cuando comparten area. Tocar en el borde no es solaparse:
    /// dos tanques apilados comparten una arista y eso es correcto.
    /// </summary>
    public bool Overlaps(GridRect other, double epsilon = 1e-6)
        => MinX < other.MaxX - epsilon
           && MaxX > other.MinX + epsilon
           && MinY < other.MaxY - epsilon
           && MaxY > other.MinY + epsilon;

    /// <summary>
    /// Se tocan cuando sus areas se intersectan o se rozan en una arista.
    /// </summary>
    public bool Touches(GridRect other, double epsilon = 1e-6)
        => MinX <= other.MaxX + epsilon
           && MaxX >= other.MinX - epsilon
           && MinY <= other.MaxY + epsilon
           && MaxY >= other.MinY - epsilon;
}

/// <summary>
/// Resultado de validar la estructura de una nave.
/// </summary>
public sealed class StructureReport
{
    /// <summary>Indica si la nave se puede usar tal cual.</summary>
    public bool IsValid => Errors.Count == 0;

    /// <summary>Motivos por los que la nave no es valida, en lenguaje del jugador.</summary>
    public List<string> Errors { get; } = new();

    /// <summary>Piezas que no estan unidas al resto de la nave.</summary>
    public List<int> DisconnectedPartIds { get; } = new();

    /// <summary>Pares de piezas que ocupan el mismo espacio.</summary>
    public List<(int First, int Second)> OverlappingPairs { get; } = new();

    /// <summary>Indica si hay al menos un modulo de mando.</summary>
    public bool HasCommandModule { get; set; }

    public override string ToString()
        => IsValid ? "estructura valida" : string.Join("; ", Errors);
}

/// <summary>
/// Validacion estructural de una nave.
///
/// Reglas:
/// 1. La nave necesita al menos una pieza.
/// 2. Dos piezas no pueden ocupar el mismo espacio.
/// 3. Todas las piezas tienen que formar un unico grupo conectado.
/// 4. Hace falta un modulo de mando para poder volar.
///
/// La regla 3 es la importante: sin ella se pueden construir naves con tanques
/// flotando al costado que igual despegan, y eso rompe la ilusion de construir
/// algo real.
/// </summary>
public static class PartStructure
{
    /// <summary>
    /// Valida la estructura y devuelve los motivos ya en el idioma activo.
    /// </summary>
    /// <remarks>
    /// Los motivos salen de la tabla (<c>editor.structure.*</c>) y no de
    /// literales de este archivo: la barra del editor los imprime tal cual, asi
    /// que con la interfaz en ingles el jugador los seguia leyendo en castellano
    /// (item 572, defecto 3 de la tercera pasada de C08). El porque del texto en
    /// el nucleo es el mismo que el de <see cref="AbortRules"/>: el motivo se
    /// arma donde se decide el rechazo y la frase la pone la tabla.
    /// </remarks>
    public static StructureReport Validate(IEnumerable<PartInstance> parts)
    {
        var report = new StructureReport();
        var list = parts.Where(p => p.Attached).ToList();

        if (list.Count == 0)
        {
            report.Errors.Add(Localization.Get("editor.structure.empty"));
            return report;
        }

        report.HasCommandModule = list.Any(p => p.Definition.Category == PartCategory.Command);
        if (!report.HasCommandModule)
        {
            report.Errors.Add(Localization.Get("editor.structure.noCommand"));
        }

        if (list.Any(module => module.Definition.Id == CentralRecoveryModule.Id
            && !list.Any(capsule => CentralRecoveryModule.Fits(module, capsule))))
        {
            report.Errors.Add(Localization.Get("editor.structure.centralRecovery"));
        }

        var bounds = list.Select(ToPair).ToList();

        // Solapamientos.
        for (int i = 0; i < bounds.Count; i++)
        {
            for (int j = i + 1; j < bounds.Count; j++)
            {
                if (bounds[i].Rect.Overlaps(bounds[j].Rect))
                {
                    report.OverlappingPairs.Add((bounds[i].Part.Id, bounds[j].Part.Id));
                }
            }
        }

        if (report.OverlappingPairs.Count > 0)
        {
            report.Errors.Add(string.Format(
                Localization.Get("editor.structure.overlap"),
                report.OverlappingPairs.Count));
        }

        // Conectividad: recorrido desde la primera pieza.
        var visited = new HashSet<int> { 0 };
        var queue = new Queue<int>();
        queue.Enqueue(0);

        while (queue.Count > 0)
        {
            int current = queue.Dequeue();
            for (int i = 0; i < bounds.Count; i++)
            {
                if (visited.Contains(i))
                {
                    continue;
                }

                if (bounds[current].Rect.Touches(bounds[i].Rect))
                {
                    visited.Add(i);
                    queue.Enqueue(i);
                }
            }
        }

        if (visited.Count != bounds.Count)
        {
            for (int i = 0; i < bounds.Count; i++)
            {
                if (!visited.Contains(i))
                {
                    report.DisconnectedPartIds.Add(bounds[i].Part.Id);
                }
            }

            report.Errors.Add(string.Format(
                Localization.Get("editor.structure.disconnected"),
                report.DisconnectedPartIds.Count));
        }

        return report;
    }

    /// <summary>
    /// Identificadores de las piezas conectadas a la indicada, siguiendo la
    /// cadena de contactos. Se usa para saber que queda unido a la nave cuando
    /// una pieza se desprende.
    /// </summary>
    public static HashSet<int> ConnectedTo(IEnumerable<PartInstance> parts, PartInstance root)
    {
        var list = parts.Where(p => p.Attached).ToList();
        var bounds = list.Select(p => (Part: p, Rect: GridRect.Of(p))).ToList();

        var connected = new HashSet<int> { root.Id };
        var queue = new Queue<PartInstance>();
        queue.Enqueue(root);

        while (queue.Count > 0)
        {
            PartInstance current = queue.Dequeue();
            GridRect currentRect = GridRect.Of(current);

            foreach (var candidate in bounds)
            {
                if (connected.Contains(candidate.Part.Id))
                {
                    continue;
                }

                if (currentRect.Touches(candidate.Rect))
                {
                    connected.Add(candidate.Part.Id);
                    queue.Enqueue(candidate.Part);
                }
            }
        }

        return connected;
    }

    private static (PartInstance Part, GridRect Rect) ToPair(PartInstance part)
        => (part, GridRect.Of(part));
}
