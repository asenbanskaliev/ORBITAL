using Godot;
using Ors.Core.World;

namespace Ors.Game;

public partial class WorldRenderer
{
    private readonly Texture2D?[] _mapMarsMoonPortrait = new Texture2D?[2];
    private readonly bool[] _mapMarsMoonPortraitTried = new bool[2];
    internal int MapMarsMoonPortraitLoads { get; private set; }

    private void DrawMapBodyDisc(CelestialBody body, Vector2 center, float radius, Vector2 viewport)
    {
        if (DrawMapMarsMoonPortrait(body.CodeName, center, radius, viewport)) return;
        DrawCircle(center, radius, Color(body.MapColor));
        DrawMapPlanetVolume(body, center, radius, viewport);
    }

    private bool DrawMapMarsMoonPortrait(string code, Vector2 center, float radius, Vector2 viewport)
    {
        int slot = code switch { "Phobos" => 0, "Deimos" => 1, _ => -1 };
        if (slot < 0 || !MapPlanetVolumeEnabled || _mapPlanetLegacyLook || MapPlanetVolumeForceUnavailableForTest
            || !center.IsFinite() || !float.IsFinite(radius) || radius < MapPlanetVolumeMinRadius
            || center.X + radius < 0 || center.X - radius > viewport.X
            || center.Y + radius < 0 || center.Y - radius > viewport.Y)
            return false;

        if (!_mapMarsMoonPortraitTried[slot] && MayBakeMapPlanet())
        {
            _mapMarsMoonPortraitTried[slot] = true;
            string name = slot == 0 ? "phobos" : "deimos";
            _mapMarsMoonPortrait[slot] = GD.Load<Texture2D>($"res://Assets/PlanetMaps/{name}-portrait.png");
            if (_mapMarsMoonPortrait[slot] is not null) MapMarsMoonPortraitLoads++;
        }

        if (_mapMarsMoonPortrait[slot] is not { } texture) return false;

        // El retrato tiene alfa y un margen transparente dentro del radio nominal.
        // Selección, gravedad, órbitas y etiquetas conservan el disco original.
        float inner = radius - Mathf.Max(1f, radius * .006f);
        var half = Vector2.One * inner;
        DrawTextureRect(texture, new Rect2(center - half, half * 2f), false);
        return true;
    }
}
