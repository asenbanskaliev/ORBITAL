using System.Runtime.CompilerServices;
using Ors.Core.Parts;

namespace Ors.Core.Crew;

/// <summary>
/// Tripulación de una nave.
///
/// El roster vive fuera de <see cref="Vessel"/> porque esta fase no modifica la
/// nave: se guarda en una tabla débil por nave, de modo que la tripulación
/// acompaña a la nave mientras exista y un diseño descartado no deja basura.
///
/// Es compartido por todas las operaciones que crean o leen tripulación, así que
/// es el único lugar donde se enrola a un tripulante. Cuando la nave pase a
/// llevar su tripulación como estado propio, esta tabla se reemplaza sin cambiar
/// las reglas.
/// </summary>
public sealed class CrewRoster
{
    private static readonly ConditionalWeakTable<Vessel, CrewRoster> Rosters = new();

    private readonly List<CrewMember> _members = new();

    private CrewRoster()
    {
    }

    /// <summary>Tripulantes enrolados, en orden de alta.</summary>
    public IReadOnlyList<CrewMember> Members => _members;

    /// <summary>Cantidad de tripulantes enrolados.</summary>
    public int Count => _members.Count;

    /// <summary>Cantidad de tripulantes que siguen adentro.</summary>
    public int CountInside => _members.Count(m => m.State == CrewState.Inside);

    /// <summary>Indica si la nave no tiene tripulación enrolada.</summary>
    public bool IsEmpty => _members.Count == 0;

    /// <summary>
    /// Tripulante que está afuera, o nulo si no hay ninguno. Un tripulante
    /// perdido no cuenta: ya no ocupa la escotilla.
    /// </summary>
    public CrewMember? Outside => _members.FirstOrDefault(m => m.State == CrewState.OnEva);

    /// <summary>Roster de una nave. Se crea vacío la primera vez que se consulta.</summary>
    public static CrewRoster Of(Vessel vessel)
    {
        ArgumentNullException.ThrowIfNull(vessel);
        return Rosters.GetValue(vessel, _ => new CrewRoster());
    }

    /// <summary>
    /// Roster de una nave si ya existe, sin crearlo.
    ///
    /// Es la forma de leer la tripulación sin dejar una entrada vacía en la
    /// tabla: el guardado de partida la usa para copiar sólo lo que hay.
    /// </summary>
    internal static CrewRoster? Find(Vessel vessel)
    {
        ArgumentNullException.ThrowIfNull(vessel);
        return Rosters.TryGetValue(vessel, out CrewRoster? roster) ? roster : null;
    }

    /// <summary>Enrola a un tripulante en esta nave. Repetirlo no lo duplica.</summary>
    public void Add(CrewMember member)
    {
        ArgumentNullException.ThrowIfNull(member);

        if (!_members.Contains(member))
        {
            _members.Add(member);
        }
    }

    public override string ToString() => $"{Count} tripulantes ({CountInside} adentro)";
}
