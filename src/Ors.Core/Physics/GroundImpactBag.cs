using Ors.Core.Numerics;

namespace Ors.Core.Physics;

internal enum GroundImpactBagState { Armed, Deployed, Spent }

/// <summary>Hipótesis de balance del juego, no dispositivo real. Sin fuerzas ni flotación.</summary>
internal sealed class GroundImpactBag
{
    internal GroundImpactBagState State { get; private set; }
    internal bool TryDeploy()
    {
        if (State != GroundImpactBagState.Armed) return false;
        State = GroundImpactBagState.Deployed;
        return true;
    }

    internal bool TryConsume(bool isWater, Vec2d normal, Vec2d nose, Vec2d relativeVelocity)
    {
        if (State != GroundImpactBagState.Deployed || isWater
            || Vec2d.Dot(nose, normal) < .85 || Vec2d.Dot(relativeVelocity, normal) >= -.05)
            return false;
        State = GroundImpactBagState.Spent;
        return true;
    }

    // Reducir sólo la componente entrante para el cálculo local de daño.
    // La tangencial, la trayectoria y el informe de velocidad real no cambian.
    internal static Vec2d CushionedVelocity(Vec2d velocity, Vec2d normal)
        => velocity - normal * (Math.Min(0, Vec2d.Dot(velocity, normal)) * .4);
}
