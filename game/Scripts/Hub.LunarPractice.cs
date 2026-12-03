using Godot;

namespace Ors.Game;

public partial class Hub
{
    private Button _lunarPractice = null!;
    private ScrollContainer _lunarPracticeDetails = null!;
    private Label _lunarPracticeText = null!;

    private void BuildLunarPracticeCard()
    {
        _lunarPractice = Action(string.Empty, () =>
        {
            LunarPracticeGuide.SetEnabled(!LunarPracticeGuide.Enabled);
            RefreshLunarPracticeCard();
        });
        _lunarPractice.Name = "LunarPracticeToggle";
        _challenges.AddChild(_lunarPractice);

        _lunarPracticeDetails = new ScrollContainer
        {
            Name = "LunarPracticeDetails",
            CustomMinimumSize = new Vector2(510, 204),
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };
        _lunarPracticeText = Line(string.Empty, 14);
        _lunarPracticeText.Name = "LunarPracticeRecipe";
        _lunarPracticeText.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _lunarPracticeText.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _lunarPracticeDetails.AddChild(_lunarPracticeText);
        _challenges.AddChild(_lunarPracticeDetails);
    }

    private void RefreshLunarPracticeCard()
    {
        bool enabled = LunarPracticeGuide.Enabled;
        _lunarPractice.Text = enabled
            ? LunarPracticeGuide.Text("Ocultar práctica lunar", "Hide lunar practice")
            : LunarPracticeGuide.Text("Práctica lunar", "Lunar practice");
        _lunarPracticeDetails.Visible = enabled;
        _lunarPracticeText.Text = enabled ? LunarPracticeGuide.Recipe(Career) : string.Empty;
    }
}
