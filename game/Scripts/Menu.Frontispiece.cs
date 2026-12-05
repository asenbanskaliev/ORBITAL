using System.Linq;
using Godot;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Menu
{
    private ShaderMaterial? _heroMaterial;
    private Button? _exampleToggle;
    private Button? _motionToggle;
    private System.Action? _refreshExampleText;
    private float _heroPhase;
    private double _heroStep;
    private bool _heroPaused;

    private static HBoxContainer MakeWordmark()
    {
        var brand = new HBoxContainer { Name = "OrbitalWordmark", MouseFilter = MouseFilterEnum.Ignore };
        brand.AddThemeConstantOverride("separation", 1);
        bool drawLogo = DisplayServer.GetName() != "headless";
        // No crear un CanvasItem que quedaría huérfano en modo sin ventana.
        if (drawLogo)
        {
            var mark = new TextureRect
            {
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                CustomMinimumSize = new Vector2(77, 72),
                MouseFilter = MouseFilterEnum.Ignore,
                Texture = GD.Load<Texture2D>("res://Assets/UI/orbital-marca.svg"),
            };
            brand.AddChild(mark);
        }
        var word = new Label
        {
            Text = drawLogo ? "RBITAL" : "ORBITAL",
            VerticalAlignment = VerticalAlignment.Center,
            AccessibilityName = "ORBITAL",
        };
        MenuTheme.Heading(word, 57);
        brand.AddChild(word);
        return brand;
    }

    private Button MakeMotionToggle()
    {
        _heroPaused = _heroMaterial is null || OS.GetCmdlineUserArgs().Contains("--menu-screen-audit");
        var motion = new Button
        {
            Name = "MenuMotionToggle", Alignment = HorizontalAlignment.Left,
            ToggleMode = true, CustomMinimumSize = new Vector2(168, MenuTheme.TargetHeight),
        };
        MenuTheme.ApplyButton(motion);
        motion.SetPressedNoSignal(_heroPaused);
        motion.Toggled += paused => { _heroPaused = paused; RefreshMotionText(); };
        _motionToggle = motion;
        RefreshMotionText();
        return motion;
    }

    private void RefreshMotionText()
    {
        if (_motionToggle is null) return;
        _motionToggle.Text = Localization.Get(_heroPaused ? "menu.motion.resume" : "menu.motion.pause");
    }

    public override void _Process(double delta)
    {
        if (_heroPaused || _heroMaterial is null || !GetWindow().HasFocus()) return;
        foreach (Node child in GetChildren())
            if (child is SettingsPanel or DifficultySelector) return;
        _heroStep += delta;
        // Sólo actualiza la capa ambiental; a 15 Hz basta para un fondo lento.
        if (_heroStep < 1.0 / 15.0) return;
        _heroPhase = (_heroPhase + (float)_heroStep) % 600f;
        _heroStep = 0;
        _heroMaterial.SetShaderParameter("ambient_phase", _heroPhase);
    }

    public override void _UnhandledKeyInput(InputEvent input)
    {
        if (input is InputEventKey { Keycode: Key.Escape, Pressed: true, Echo: false }
            && _exampleToggle?.ButtonPressed == true && !_exampleToggle.Disabled)
        {
            _exampleToggle.ButtonPressed = false;
            _exampleToggle.GrabFocus();
            GetViewport().SetInputAsHandled();
        }
    }
}
