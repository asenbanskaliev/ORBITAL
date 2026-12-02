using Ors.Core.Parts;

namespace Ors.Core.Physics;

/// <summary>
/// Pieza desprendida convertida en cuerpo propio.
///
/// Al arrancarse de la nave deja de ser parte de ella y pasa a ser un objeto del
/// mundo: conserva la pieza (masa e inercia), su posicion y la velocidad que
/// tenia en el instante del impacto, y desde ahi cae por su cuenta.
/// </summary>
public sealed class Debris
{
    public Debris(PartInstance part, RigidBody2D body)
    {
        Part = part;
        Body = body;
    }

    /// <summary>Pieza desprendida que da masa e inercia al cuerpo.</summary>
    public PartInstance Part { get; }

    /// <summary>Cuerpo rigido libre del escombro, con su propia trayectoria.</summary>
    public RigidBody2D Body { get; }
}
