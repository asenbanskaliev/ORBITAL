using System;
using Godot;
using Ors.Core.Physics;
using Ors.Core.Text;

namespace Ors.Game;

internal partial class PracticeParachuteControls : PanelContainer
{
    internal Func<FlightSimulator?> ReadFlight { get; set; } = null!;
    internal Action<FlightSimulator> Deploy { get; set; } = null!;
    internal Button DeployButton { get; private set; } = null!;
    internal Label Status { get; private set; } = null!;
    private FlightSimulator? _pressedFlight;

    private static string Text(string es, string en) => LunarPracticeGuide.Text(es, en);

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Stop;
        MouseForcePassScrollEvents = false;
        AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color(0.06f, 0.10f, 0.15f),
            BorderColor = new Color(0.31f, 0.52f, 0.67f),
            BorderWidthLeft = 2,
            ContentMarginLeft = 9,
            ContentMarginRight = 9,
            ContentMarginTop = 6,
            ContentMarginBottom = 7,
        });
        var col = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        col.AddThemeConstantOverride("separation", 4);
        AddChild(col);
        DeployButton = new Button
        {
            Name = "PracticeDeployParachutes",
            FocusMode = FocusModeEnum.None,
            MouseFilter = MouseFilterEnum.Stop,
            MouseForcePassScrollEvents = false,
            CustomMinimumSize = new Vector2(0, 34),
        };
        DeployButton.ButtonDown += () => _pressedFlight = ReadFlight();
        DeployButton.Pressed += () =>
        {
            var flight = ReadFlight();
            if (flight is not null && ReferenceEquals(flight, _pressedFlight) && ParachuteRules.CanDeploy(flight).CanDeploy)
                Deploy(flight);
            _pressedFlight = null;
        };
        col.AddChild(DeployButton);
        Status = new Label
        {
            MouseFilter = MouseFilterEnum.Ignore,
            AutowrapMode = TextServer.AutowrapMode.Off,
        };
        Status.AddThemeColorOverride("font_color", new Color(0.72f, 0.87f, 1));
        Status.AddThemeFontSizeOverride("font_size", 14);
        col.AddChild(Status);
    }

    internal void Refresh()
    {
        var flight = ReadFlight();
        Visible = flight is not null;
        if (flight is null)
        {
            _pressedFlight = null;
            return;
        }

        var check = ParachuteRules.CanDeploy(flight);
        if (!check.CanDeploy || !ReferenceEquals(_pressedFlight, flight))
            _pressedFlight = null;
        DeployButton.Disabled = !check.CanDeploy;
        DeployButton.Text = Text("Desplegar paracaídas", "Deploy parachutes");
        DeployButton.TooltipText = Localization.Current == Language.Spanish && !check.CanDeploy ? check.Reason : string.Empty;
        Status.Text = check.CanDeploy ? Text("Paracaídas listos.", "Parachutes ready.") : ReasonText(check.Reason);
    }

    // El motivo ya lo decide el núcleo. Estos rótulos sólo lo abrevian para
    // el panel; si el núcleo añade otro, seguimos mostrando «no disponible».
    private static string ReasonText(string reason) => reason switch
    {
        "la nave está destruida" => Text("No disponible: nave destruida.", "Unavailable: vessel destroyed."),
        "la nave está apoyada en el suelo" => Text("No disponible en superficie.", "Unavailable on the surface."),
        "no hay ningún paracaídas unido sin desplegar" => Text("No quedan paracaídas cerrados.", "No packed parachutes remain."),
        "el cuerpo actual no tiene atmósfera" => Text("No disponible: sin atmósfera.", "Unavailable: no atmosphere."),
        "el aire es demasiado tenue para desplegar el paracaídas" =>
            Text("No disponible: aire demasiado tenue.", "Unavailable: air too thin."),
        _ when reason.Contains("supera el máximo", StringComparison.Ordinal) =>
            Text("No disponible: demasiada velocidad.", "Unavailable: too fast."),
        _ when reason.Contains("por debajo del mínimo", StringComparison.Ordinal) =>
            Text("No disponible: velocidad insuficiente.", "Unavailable: too slow."),
        _ => Text("Paracaídas no disponibles.", "Parachutes unavailable."),
    };
}
