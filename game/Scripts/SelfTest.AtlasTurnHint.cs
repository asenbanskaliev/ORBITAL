using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Main
{
    private async Task VerifyAtlasTurnHint(string state)
    {
        var tree = GetTree();
        int h = System.Environment.GetEnvironmentVariable("ORS_ATLAS_HEIGHT") switch { "1080" => 1080, "576" => 576, _ => 720 };
        bool es = System.Environment.GetEnvironmentVariable("ORS_ATLAS_LANG") != "en";
        string lang = es ? "es" : "en";
        string folder = System.Environment.GetEnvironmentVariable("ORS_ATLAS_EVIDENCE")
            ?? throw new InvalidOperationException("falta destino de la evidencia Atlas");
        tree.Root.ContentScaleSize = new Vector2I(h * 16 / 9, h);
        tree.Root.Size = tree.Root.ContentScaleSize;
        Localization.SetLanguage(es ? Language.Spanish : Language.English);

        // El banco declara un aparcamiento lunar de juego, y no cambia el estado
        // después de comenzar la interacción.
        var moon = _system.Require("Moon");
        var vessel = new Vessel("Banco interfaz Atlas");
        vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
        vessel.AddPart(PartCatalog.Require("tank_1x2"), 0, 2);
        vessel.AddPart(PartCatalog.Require("engine_kolibri"), 0, 4);
        var fixture = new FlightSimulator(_system, vessel, moon, ConicOrbit.Circular(moon.Radius + 4_500, moon.Mass, 0, .3).Origin);
        ApplyLoadedFlight(new LoadedSave(new List<FlightSimulator> { fixture }, _system, _world, null, 0, GameFlow.Tutorials));
        LunarPracticeGuide.SetEnabled(true);
        await MapUiFrames(tree, 8);
        // Solo el control público de acercar cambia la cámara tras cargar el banco.
        for (int i = 0; i < 19; i++)
            C22TapFlightKey(Key.Equal);
        await MapUiFrames(tree, 4);
        NeedMapUi(_renderer.Zoom >= 48 && !_hud.AtlasLegacyVisible && _hud.AtlasDetails.IsVisibleInTree(),
            "el acercamiento del jugador o el HUD compacto no se aplicaron");
        var atlas = _atlasFlightDial;
        var manual = _mapBrowser.ManualControls;
        var bounds = atlas.GetGlobalRect();
        NeedMapUi(atlas.IsVisibleInTree() && GetViewportRect().Encloses(bounds) && bounds.Size.Y == 103
            && Math.Abs(bounds.GetCenter().X - GetViewportRect().Size.X / 2) < 1
            && atlas.Left.Size.X >= 44 && atlas.Left.Size.Y >= 44 && atlas.Right.Size == atlas.Left.Size,
            "el dial de juego no cabe o no tiene dos blancos amplios");
        NeedMapUi(!manual.ButtonFor(PracticeManualCommand.Left).Visible && !manual.ButtonFor(PracticeManualCommand.Right).Visible,
            "persisten los dos botones antiguos en el dial");
        if (state == "reopen")
        {
            NeedMapUi(GameFlow.Settings.AtlasDialUsed && !atlas.Hint.Visible, "la reapertura muestra otra vez la ayuda");
            await Capture("reopen");
            GD.Print($"ATLASTURN OK {h}p {lang} reopen=True dialVisible=True hintHidden=True");
            return;
        }

        NeedMapUi(!GameFlow.Settings.AtlasDialUsed && atlas.Hint.IsVisibleInTree(), "perfil nuevo sin la ayuda inicial");
        await Capture("before");
        Vector2 p = (es ? atlas.Left : atlas.Right).GetGlobalRect().GetCenter();
        await MovePoint(p, false);
        NeedMapUi(atlas.Hint.Visible && !GameFlow.Settings.AtlasDialUsed && _turn == 0,
            "sobrevolar el dial retiró la ayuda");
        await AtlasButton(p, true, alt: true);
        await AtlasButton(p, false, alt: true);
        NeedMapUi(atlas.Hint.Visible && !GameFlow.Settings.AtlasDialUsed && _turn == 0,
            "clic rechazado retiró la ayuda");
        double startAngle = fixture.RigidBody.Angle;
        double throttle = fixture.Throttle;
        double fuel = fixture.Vessel.FuelMass;
        int clock = fixture.Warp.Index;
        await AtlasButton(p, true, alt: false);
        await MapUiFrames(tree, 12);
        NeedMapUi((es ? _turn > 0 : _turn < 0) && manual.HeldOnAtlas && GameFlow.Settings.AtlasDialUsed
            && !atlas.Hint.Visible && Math.Abs(fixture.RigidBody.Angle - startAngle) > 1e-7,
            "el giro desde el dial no se aplicó o no retiró su ayuda");
        await AtlasButton(p, false, alt: false);
        await MapUiFrames(tree, 4);
        NeedMapUi(_turn == 0 && !manual.HeldOnAtlas && !atlas.Hint.Visible
            && ReferenceEquals(_sim, fixture) && fixture.Throttle == throttle && fixture.Vessel.FuelMass == fuel
            && fixture.Warp.Index == clock, "soltar cambió giro, empuje, nave o reloj");
        var clockPanel = _flightClock;
        NeedMapUi(clockPanel.IsVisibleInTree() && GetViewportRect().Encloses(clockPanel.GetGlobalRect())
            && !clockPanel.GetGlobalRect().Intersects(bounds) && clockPanel.Up.Size.Y >= 44
            && atlas.ThrustMore.Size.Y >= 44 && !manual.IsVisibleInTree(),
            "reloj, empuje o dial no caben juntos, o quedan mandos duplicados");
        await Tap(_hud.AtlasDetails);
        NeedMapUi(_hud.AtlasLegacyVisible && _hud.AtlasDetails.HasFocus(), "no se puede abrir el HUD completo");
        await Tap(_hud.AtlasDetails);
        NeedMapUi(!_hud.AtlasLegacyVisible, "el HUD completo no volvió a plegarse");
        var clockText = clockPanel.Details;
        float clockTextWidth = clockText.GetThemeFont("font").GetStringSize(clockText.Text,
            HorizontalAlignment.Left, -1, clockText.GetThemeFontSize("font_size")).X;
        NeedMapUi(clockTextWidth <= clockText.Size.X, "el rótulo exacto de límite del reloj no cabe");
        int before = Warp.Index;
        await Tap(clockPanel.Up);
        NeedMapUi(Warp.Index > before && fixture.Throttle == throttle, "subir tiempo no usa el mando nativo");
        await Tap(clockPanel.Down);
        NeedMapUi(Warp.Index == before && fixture.Throttle == throttle, "bajar tiempo alteró empuje o no redujo ritmo");
        await Tap(clockPanel.Up);
        await Tap(clockPanel.RealTime);
        NeedMapUi(Warp.Index == before && clockPanel.RealTime.Disabled, "×1 no vuelve al mínimo");
        var control = atlas.ThrustMore.GetGlobalRect().GetCenter();
        await MovePoint(control, false);
        await AtlasButton(control, true, alt: false);
        await MapUiFrames(tree, 7);
        await AtlasButton(control, false, alt: false);
        NeedMapUi(fixture.Throttle > throttle && Warp.Index == before && _turn == 0,
            "el empuje no respondió o alteró giro/reloj");
        await Capture("after");
        C22TapFlightKey(Key.M);
        await MapUiFrames(tree, 5);
        NeedMapUi(!atlas.IsVisibleInTree() && _hud.AtlasLegacyVisible && manual.ButtonFor(PracticeManualCommand.Left).Visible,
            "abrir mapa retuvo el dial o no restituyó el mando antiguo");
        C22TapFlightKey(Key.M);
        await MapUiFrames(tree, 6);
        NeedMapUi(atlas.IsVisibleInTree() && !atlas.Hint.Visible && _turn == 0,
            "al volver, la ayuda insistió o quedó un giro activo");
        GD.Print($"ATLASTURN OK {h}p {lang} hoverKept=True rejectedKept=True accepted=True released=True hintHidden=True mapCancel=True intact=True");

        async Task Capture(string name)
        {
            await MapUiFrames(tree, 3);
            var image = tree.Root.GetTexture().GetImage();
            NeedMapUi(image is not null && image.GetHeight() == h
                && image.SavePng(Path.Combine(folder, $"{h}p-{lang}-{name}.png")) == Error.Ok,
                "no hay captura nativa de Atlas");
        }

        async Task Tap(Button button)
        {
            Vector2 target = button.GetGlobalRect().GetCenter();
            await MovePoint(target, false);
            await AtlasButton(target, true, alt: false);
            await AtlasButton(target, false, alt: false);
        }

        async Task MovePoint(Vector2 center, bool held)
        {
            Vector2 p0 = tree.Root.GetFinalTransform() * center;
            Input.ParseInputEvent(new InputEventMouseMotion { Position = p0, GlobalPosition = p0,
                ButtonMask = held ? MouseButtonMask.Left : 0 });
            Input.FlushBufferedEvents();
            await MapUiFrames(tree, 3);
        }

        async Task AtlasButton(Vector2 center, bool pressed, bool alt)
        {
            Vector2 p0 = tree.Root.GetFinalTransform() * center;
            Input.ParseInputEvent(new InputEventMouseButton { Position = p0, GlobalPosition = p0,
                Pressed = pressed, AltPressed = alt, ButtonIndex = MouseButton.Left,
                ButtonMask = pressed ? MouseButtonMask.Left : 0 });
            Input.FlushBufferedEvents();
            await MapUiFrames(tree, 3);
        }
    }
}
