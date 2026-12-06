using Godot;

namespace Ors.Game;

public partial class SettingsPanel
{
    internal Label EntryTitleForAudit { get; private set; } = null!;
    internal Tween? EntryTweenForAudit { get; private set; }

    private void PlaySettingsEntry(Label title)
    {
        EntryTitleForAudit = title;

        // Piloto voluntario: no cambia las preferencias ni arranca en una sesión normal.
        if (System.Environment.GetEnvironmentVariable("ORS_SETTINGS_OFFSET_PILOT") != "1"
            || System.Environment.GetEnvironmentVariable("ORS_SETTINGS_OFFSET_REDUCED") == "1")
            return;

        // El título no recibe entrada. Su rectángulo y los controles quedan en su sitio.
        title.OffsetTransformVisualOnly = true;
        title.OffsetTransformPosition = new Vector2(0, -10);
        title.OffsetTransformEnabled = true;

        Tween tween = title.CreateTween();
        tween.TweenProperty(title, "offset_transform_position", Vector2.Zero, .16)
            .SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        tween.TweenCallback(Callable.From(() => title.OffsetTransformEnabled = false));
        // Al cerrar, el Tween ligado al título se elimina con él.
        if (SelfTest.HasFlag("--settings-offset-audit"))
        {
            EntryTweenForAudit = tween;
            tween.Pause();
        }
    }
}
