using Godot;

namespace Ors.Game;

public partial class WorldRenderer
{
    private const string GiantShaderDirectory = "res://Shaders/Giants/";
    private const string GiantMapDirectory = "res://Assets/PlanetMaps/Giants/";

    private static readonly MapPlanetPaint JupiterPaint = GiantPaint("jupiter", new Color(.095f, .067f, .058f));

    private static MapPlanetPaint GiantPaint(string fileName, Color night)
        => new(GiantShaderDirectory + fileName + ".gdshader",
            GiantMapDirectory + fileName + "-nubes.webp", null, night);

    static partial void GetGiantPlanetPaint(string bodyCode, ref MapPlanetPaint? paint)
        => paint = bodyCode switch
        {
            "Jupiter" => JupiterPaint,
            _ => paint,
        };
}
