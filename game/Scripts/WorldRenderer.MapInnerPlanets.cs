using Godot;

namespace Ors.Game;

public partial class WorldRenderer
{
    // Apariencia exclusiva del mapa; no registra cuerpos ni cambia atmósferas reales.
    static partial void GetInnerPlanetPaint(string bodyCode, ref MapPlanetPaint? paint)
    {
        paint = bodyCode switch
        {
            "Venus" => new("res://Shaders/map_planet_venus.gdshader",
                "res://Assets/PlanetMaps/venus-clouds-map.jpg", null, new Color(.044f, .033f, .025f), MotionPhaseOffset: -.15f),
            _ => null,
        };
    }
}
