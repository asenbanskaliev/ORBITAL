using Godot;

namespace Ors.Game;

public partial class Editor
{
    internal bool ConicProbeShadowForAudit { get; set; }
    private ImageTexture? _conicProbeTexture;

    private Texture2D EditorProbeConicShadow(Texture2D original)
    {
        if (_conicProbeTexture is not null) return _conicProbeTexture;
        using var skin = original.GetImage();
        if (skin is null || skin.IsEmpty()) return original;
        skin.Convert(Image.Format.Rgba8);
        using var falloff = new Gradient
        {
            Offsets = [0f, .20f, .46f, .75f, 1f],
            Colors = [Colors.White, new Color(.86f, .86f, .86f), new Color(.75f, .75f, .75f),
                new Color(.92f, .92f, .92f), Colors.White]
        };
        using var angular = new GradientTexture2D
        {
            Fill = GradientTexture2D.FillEnum.Conic,
            FillFrom = new Vector2(.64f, .53f),
            FillTo = new Vector2(.95f, .53f),
            Width = skin.GetWidth(), Height = skin.GetHeight(), Gradient = falloff
        };
        using var conic = angular.GetImage();
        if (conic is null || conic.IsEmpty()) return original;
        // Sólo la chapa interior del costado. No se altera alfa, borde, panel ni luces.
        for (int y = 0; y < skin.GetHeight(); y++)
        for (int x = 0; x < skin.GetWidth(); x++)
        {
            float u = (x + .5f) / skin.GetWidth(), v = (y + .5f) / skin.GetHeight();
            float material = Mathf.SmoothStep(.58f, .69f, u) * (1f - Mathf.SmoothStep(.77f, .81f, u))
                * Mathf.SmoothStep(.33f, .41f, v) * (1f - Mathf.SmoothStep(.69f, .76f, v));
            if (material <= 0f) continue;
            Color source = skin.GetPixel(x, y);
            if (source.A < .999f) continue;
            float shade = Mathf.Lerp(1f, conic.GetPixel(x, y).R, material * .76f);
            skin.SetPixel(x, y, new Color(source.R * shade, source.G * shade, source.B * shade, source.A));
        }
        // Una textura por editor, sin volver a generar gradientes en cada frame.
        return _conicProbeTexture = ImageTexture.CreateFromImage(skin);
    }
}
