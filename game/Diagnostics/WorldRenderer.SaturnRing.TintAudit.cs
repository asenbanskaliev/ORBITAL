using Godot;

namespace Ors.Game;

// Sólo lo invoca SaturnOrbitContrastAudit: no se añade una rama al dibujado
// ni se incluyen las imágenes del control anterior en una exportación normal.
public partial class WorldRenderer
{
    internal (Texture2D Far, Texture2D Near) SwapSaturnRingTintsForAudit(Texture2D far, Texture2D near)
    {
        var old = _saturnRingLayers ?? throw new System.InvalidOperationException("Capas de Saturno sin preparar.");
        if (far.GetSize() != old.Far.GetSize() || near.GetSize() != old.Near.GetSize())
            throw new System.InvalidOperationException("Dimensiones incompatibles en el banco.");
        _saturnRingLayers = new(far, near, old.Shadow);
        QueueRedraw();
        return (old.Far, old.Near);
    }
}
