using Godot;

namespace Ors.Game;

public partial class WorldRenderer
{
    static partial void GetEncounterMoonPaint(string bodyCode, ref MapPlanetPaint? paint)
    {
        paint = bodyCode switch
        {
            "Triton" => new("res://Shaders/map_planet_encounter_moon.gdshader",
                "res://Assets/PlanetMaps/triton-encounter.webp", null, new Color(.028f, .029f, .032f)),
            "Charon" => new("res://Shaders/map_planet_encounter_moon.gdshader",
                "res://Assets/PlanetMaps/charon-encounter.webp", null, new Color(.028f, .029f, .032f)),
            _ => null,
        };
    }
}
