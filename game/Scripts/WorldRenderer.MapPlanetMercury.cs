using Godot;

namespace Ors.Game;

public partial class WorldRenderer
{
    private static readonly MapPlanetPaint MercuryPaint = new("res://Shaders/map_planet_mercury.gdshader",
        "res://Assets/PlanetMaps/mercury-map.jpg", "res://Assets/PlanetMaps/mercury-dem.jpg",
        new Color(.024f, .022f, .020f));

}
