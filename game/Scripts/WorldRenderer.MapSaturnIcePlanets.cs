using Godot;

namespace Ors.Game;

public partial class WorldRenderer
{
    static partial void GetSaturnIcePlanetPaint(string bodyCode, ref MapPlanetPaint? paint)
    {
        paint = bodyCode switch
        {
            "Enceladus" => new("res://Shaders/map_planet_enceladus.gdshader",
                "res://Assets/PlanetMaps/SaturnMoons/enceladus-iss.webp", null, new Color(.035f, .046f, .059f)),
            "Dione" => new("res://Shaders/map_planet_dione.gdshader",
                "res://Assets/PlanetMaps/SaturnMoons/dione-iss.webp", null, new Color(.035f, .036f, .044f)),
            _ => null,
        };
    }
}
