using Godot;

namespace Ors.Game;

public partial class Editor
{
    private const string EditorHangarTexture = "res://Assets/Editor/atlas-high-bay.webp";
    // Ajuste de exposición solo para el decorado; la UI y la rejilla se dibujan encima.
    private static readonly Color HangarExposure = new(.9f, .9f, .9f);
    private static readonly Color FlatEditorBackdrop = new(.05f, .07f, .11f);
    private Texture2D? _editorHangar;
    private bool _hangarTextureRequested;
    private bool _suppressHangarBackdropForTest;

    private bool UseEditorHangar(Vector2 viewportSize)
    {
        var physical = GetWindow().Size;
        if (_suppressHangarBackdropForTest || physical.X < 1120 || physical.Y < 630 ||
            viewportSize.X <= 0f || viewportSize.Y <= 0f)
            return false;

        // The illustration is composed for wide desktop windows. Do not deform it
        // or compete with the controls in a reduced or unusually shaped window.
        return IsWide(viewportSize.X / viewportSize.Y) &&
            IsWide((float)physical.X / physical.Y);

        static bool IsWide(float aspect) => aspect is >= 1.60f and <= 2.00f;
    }

    private void DrawEditorBackdrop(Vector2 viewportSize)
    {
        Rect2 destination = new(Vector2.Zero, viewportSize);
        if (UseEditorHangar(viewportSize))
        {
            if (!_hangarTextureRequested)
            {
                _hangarTextureRequested = true;
                _editorHangar = GD.Load<Texture2D>(EditorHangarTexture);
            }
            if (_editorHangar is not null)
            {
                DrawTextureRect(_editorHangar, destination, false, HangarExposure);
                return;
            }
        }

        // All grid and input paths draw exactly as before, above one opaque backdrop.
        DrawRect(destination, FlatEditorBackdrop);
    }
}
