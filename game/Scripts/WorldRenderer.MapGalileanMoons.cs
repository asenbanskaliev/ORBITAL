using Godot;

namespace Ors.Game;

public partial class WorldRenderer
{
    static partial void GetGalileanMoonPaint(string bodyCode, ref MapPlanetPaint? paint)
    {
        paint = bodyCode switch
        {
            "Io" => new("res://Shaders/map_planet_io.gdshader",
                "res://Assets/PlanetMaps/io-usgs-color.webp", null, new Color(.036f, .028f, .020f)),
            "Europa" => new("res://Shaders/map_planet_europa.gdshader",
                "res://Assets/PlanetMaps/europa-usgs-clear.webp", null, new Color(.042f, .038f, .035f)),
            _ => null,
        };
    }
}
