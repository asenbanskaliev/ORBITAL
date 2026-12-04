using Godot;

namespace Ors.Game;

public partial class WorldRenderer
{
    private static readonly MapPlanetPaint MarsPlanetPaint = new(
        "res://Shaders/map_planet_mars.gdshader",
        "res://Assets/PlanetMaps/mars-surface.jpg", null, new Color(.104f, .049f, .035f));

    static partial void GetMarsPlanetPaint(string bodyCode, ref MapPlanetPaint? paint)
        => paint = bodyCode == "Mars" ? MarsPlanetPaint : null;
}
