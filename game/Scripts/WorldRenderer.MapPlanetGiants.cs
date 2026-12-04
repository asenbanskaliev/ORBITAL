using Godot;

namespace Ors.Game;

public partial class WorldRenderer
{
    private const string GiantShaderDirectory = "res://Shaders/Giants/";
    private const string GiantMapDirectory = "res://Assets/PlanetMaps/Giants/";

    private static readonly MapPlanetPaint JupiterPaint = GiantPaint("jupiter", new Color(.095f, .067f, .058f));
    private static readonly MapPlanetPaint SaturnPaint = GiantPaint("saturn", new Color(.099f, .077f, .058f));
    private static readonly MapPlanetPaint UranusPaint = GiantPaint("uranus", new Color(.048f, .097f, .111f));
    private static readonly MapPlanetPaint NeptunePaint = GiantPaint("neptune", new Color(.038f, .078f, .113f));

    private static MapPlanetPaint GiantPaint(string fileName, Color night)
        => new(GiantShaderDirectory + fileName + ".gdshader",
            GiantMapDirectory + fileName + "-nubes.webp", null, night);

    static partial void GetGiantPlanetPaint(string bodyCode, ref MapPlanetPaint? paint)
        => paint = bodyCode switch
        {
            "Jupiter" => JupiterPaint,
            "Saturn" => SaturnPaint,
            "Uranus" => UranusPaint,
            "Neptune" => NeptunePaint,
            _ => paint,
        };
}
