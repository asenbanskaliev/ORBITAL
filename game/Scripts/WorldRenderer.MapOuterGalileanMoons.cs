using Godot;

namespace Ors.Game;

public partial class WorldRenderer
{
    static partial void GetOuterGalileanMoonPaint(string bodyCode, ref MapPlanetPaint? paint)
    {
        paint = bodyCode switch
        {
            "Ganymede" => new("res://Shaders/map_planet_ganymede.gdshader",
                "res://Assets/PlanetMaps/ganymede-usgs-clear.webp", null, new Color(.033f, .035f, .037f)),
            "Callisto" => new("res://Shaders/map_planet_callisto.gdshader",
                "res://Assets/PlanetMaps/callisto-usgs-clear.webp", null, new Color(.026f, .023f, .020f)),
            _ => null,
        };
    }
}
