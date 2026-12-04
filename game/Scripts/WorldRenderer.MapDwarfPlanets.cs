using Godot;

namespace Ors.Game;

public partial class WorldRenderer
{
    static partial void GetDwarfPlanetPaint(string bodyCode, ref MapPlanetPaint? paint)
    {
        paint = bodyCode switch
        {
            "Ceres" => new("res://Shaders/map_planet_ceres.gdshader",
                "res://Assets/PlanetMaps/ceres-dawn-clear.webp", null, new Color(.030f, .029f, .028f)),
            "Pluto" => new("res://Shaders/map_planet_pluto_observed.gdshader",
                "res://Assets/PlanetMaps/pluto-encounter.webp", null, new Color(.10f, .077f, .059f)),
            _ => null,
        };
    }
}
