using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.Settings;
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

        bool fineCheck = System.Environment.GetEnvironmentVariable("ORS_ATLAS_FINE") == "1";
        bool ownership = state == "fresh" && System.Environment.GetEnvironmentVariable("ORS_ATLAS_OWNERSHIP") == "1";
        bool endpoints = System.Environment.GetEnvironmentVariable("ORS_ATLAS_ENDPOINTS") == "1";
        bool staleFine = System.Environment.GetEnvironmentVariable("ORS_ATLAS_STALE_FINE") == "1";
        bool expiry = staleFine || System.Environment.GetEnvironmentVariable("ORS_ATLAS_EXPIRY") == "1";
        bool feedback = System.Environment.GetEnvironmentVariable("ORS_ATLAS_FEEDBACK") == "1";
        // El banco declara un aparcamiento lunar de juego, y no cambia el estado
        // después de comenzar la interacción.
        var moon = _system.Require("Moon");
        var vessel = new Vessel("Banco interfaz Atlas");
        vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
        vessel.AddPart(PartCatalog.Require("tank_1x2"), 0, 2);
        vessel.AddPart(PartCatalog.Require("engine_kolibri"), 0, 4);
        if (endpoints || ownership)
            vessel.SetEngines(false);
        var fixture = new FlightSimulator(_system, vessel, moon, ConicOrbit.Circular(moon.Radius + (feedback || fineCheck || expiry ? 30_000 : 4_500), moon.Mass, 0, .3).Origin);
        var vessels = new List<FlightSimulator> { fixture };
        FlightSimulator? alternate = null;
        if (ownership || (expiry && !es))
        {
            // Un cuerpo distinto aísla el ciclo de propiedad de Atlas del render
            // de naves lejanas del mismo cuerpo (error independiente en el primer ensayo).
            var earth = _system.Require("Earth");
            alternate = new FlightSimulator(_system, vessel.Clone("Segunda nave Atlas"), earth,
                ConicOrbit.Circular(earth.Radius + 300_000, earth.Mass, 0, .7).Origin);
            vessels.Add(alternate);
        }
        ApplyLoadedFlight(new LoadedSave(vessels, _system, _world, null, 0, GameFlow.Tutorials));
        // Orden de banco declarada antes del primer fotograma medido. Motor apagado.
        if (endpoints)
            _throttle = es ? .003 : .997;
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
        if (ownership)
        {
            await VerifyPointerOwnership(alternate!);
            return;
        }
        if (endpoints)
        {
            await VerifyThrottleEndpoints();
            return;
        }
        if (feedback || fineCheck || expiry)
        {
            await Feedback();
            return;
        }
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

        async Task VerifyPointerOwnership(FlightSimulator second)
        {
            Vector2 left = atlas.Left.GetGlobalRect().GetCenter();
            Vector2 more = atlas.ThrustMore.GetGlobalRect().GetCenter();
            NeedMapUi(!atlas.Left.GetGlobalRect().HasPoint(more) && !atlas.ThrustMore.GetGlobalRect().HasPoint(left),
                "el banco no distingue los controles");
            int warp = fixture.Warp.Index;
            double initialFuel = fixture.Vessel.FuelMass;

            // Salir del blanco cancela el giro sin iniciar empuje en el blanco vecino.
            await MovePoint(left, false);
            await AtlasButton(left, true, alt: false);
            NeedMapUi(fixture.TurnAxis > 0 && manual.HeldOnAtlas, "la pulsación no inició giro");
            await MovePoint(more, true);
            await MapUiFrames(tree, 5);
            NeedMapUi(fixture.TurnAxis == 0 && fixture.Throttle == 0 && manual.ReadHeld() is null,
                "arrastrar a empuje dejó giro o cambió el acelerador");
            await MovePoint(left, true);
            NeedMapUi(fixture.TurnAxis == 0, "volver sin soltar reanudó el giro cancelado");
            await AtlasButton(left, false, alt: false);

            // Abrir y cerrar el mapa sin soltar no transfiere el gesto ni lo rearma.
            await MovePoint(more, false);
            await AtlasButton(more, true, alt: false);
            double retained = fixture.Throttle;
            NeedMapUi(retained > 0 && retained < 1, "no hubo ajuste de empuje antes del mapa");
            C22TapFlightKey(Key.M);
            await MapUiFrames(tree, 6);
            NeedMapUi(!atlas.IsVisibleInTree() && manual.ReadHeld() is null && fixture.Throttle == retained,
                "el mapa no canceló el cambio de empuje al abrir");
            C22TapFlightKey(Key.M);
            await MapUiFrames(tree, 8);
            NeedMapUi(atlas.IsVisibleInTree() && fixture.Throttle == retained && fixture.TurnAxis == 0,
                "cerrar el mapa reactivó el gesto");
            await AtlasButton(more, false, alt: false);
            NeedMapUi(fixture.Throttle == retained, "la liberación tardía cambió el ajuste");

            // Propagamos la notificación de aplicación a la escena, sin llamar Cancel.
            await MovePoint(more, false);
            await AtlasButton(more, true, alt: false);
            double beforeFocus = fixture.Throttle;
            NeedMapUi(beforeFocus > retained && beforeFocus < 1, "no se rearmó el acelerador con una pulsación nueva");
            tree.Root.PropagateNotification((int)NotificationApplicationFocusOut);
            await MapUiFrames(tree, 8);
            NeedMapUi(fixture.Throttle == beforeFocus && fixture.TurnAxis == 0 && manual.ReadHeld() is null,
                "al perder foco el acelerador siguió variando");
            await AtlasButton(more, false, alt: false);

            // Se cambia de nave mediante el control del juego sin soltar el dial.
            await MovePoint(left, false);
            await AtlasButton(left, true, alt: false);
            NeedMapUi(fixture.TurnAxis > 0, "no se rearmó giro tras recuperar foco");
            C22TapFlightKey(KeyMap.KeyFor(KeyAction.Fleet));
            await MapUiFrames(tree, 8);
            NeedMapUi(ReferenceEquals(_sim, second) && fixture.TurnAxis == 0 && fixture.Throttle == 0 &&
                second.TurnAxis == 0 && second.Throttle == 0 && manual.ReadHeld() is null,
                "la nave anterior o la nueva conservaron mandos de la anterior");
            C22TapFlightKey(KeyMap.KeyFor(KeyAction.Fleet));
            await MapUiFrames(tree, 8);
            NeedMapUi(ReferenceEquals(_sim, fixture) && atlas.IsVisibleInTree() && fixture.TurnAxis == 0 &&
                fixture.Throttle == 0 && fixture.Warp.Index == warp && fixture.Vessel.FuelMass == initialFuel,
                "volver antes de soltar alteró giro, empuje, reloj o combustible");
            await AtlasButton(left, false, alt: false);
            await MovePoint(left, false);
            await AtlasButton(left, true, alt: false);
            NeedMapUi(fixture.TurnAxis > 0, "la liberación tardía bloqueó una pulsación posterior");
            await AtlasButton(left, false, alt: false);
            NeedMapUi(fixture.TurnAxis == 0 && !manual.HeldOnAtlas, "el nuevo giro no se libera");
            GD.Print($"ATLASOWNERSHIP OK {h}p {lang} drag=True map=True focus=True fleet=True rearm=True");
        }

        async Task VerifyThrottleEndpoints()
        {
            string prefix = es ? "EMPUJE " : "THRUST ";
            string near = prefix + (es ? "1%" : "99%");
            string reached = prefix + (es ? "0%" : "100%");
            var readout = atlas.GetChildren().OfType<Label>().SingleOrDefault(l =>
                l.IsVisibleInTree() && l.Text.StartsWith(prefix, StringComparison.Ordinal))
                ?? throw new InvalidOperationException("no hay lectura visible de empuje");
            double fuel = fixture.Vessel.FuelMass;
            int speed = fixture.Warp.Index;
            await Capture("endpoint-near");
            NeedMapUi(readout.Text == near && _throttle == (es ? .003 : .997) && (fixture.Throttle == _throttle)
                && fixture.Vessel.ActiveThrust == 0 && _turn == 0,
                $"la lectura redondeó un valor parcial al extremo: {readout.Text}");
            Button button = es ? atlas.ThrustLess : atlas.ThrustMore;
            Vector2 position = button.GetGlobalRect().GetCenter();
            await MovePoint(position, false);
            await AtlasButton(position, true, alt: false);
            for (int frames = 0; frames < 30 && readout.Text != reached; frames++)
                await MapUiFrames(tree, 1);
            await AtlasButton(position, false, alt: false);
            await Capture("endpoint-reached");
            NeedMapUi(readout.Text == reached && _throttle == (es ? 0 : 1) && fixture.Throttle == _throttle
                && fixture.Vessel.ActiveThrust == 0 && fixture.Vessel.FuelMass == fuel
                && fixture.Warp.Index == speed && ReferenceEquals(_sim, fixture) && _turn == 0,
                $"el extremo mostrado no coincide con lo que dejó el mando nativo: {readout.Text}");
            GD.Print($"ATLASENDPOINT OK {h}p {lang} near={near} exact={reached} native=True noThrust=True");
        }

        async Task Feedback()
        {
            if (fineCheck)
                NeedMapUi(!atlas.FineTurn.IsVisibleInTree(), "el modo fino no debe aparecer fuera de una propuesta");
            string visibleEarth = es ? "Sigue hacia Tierra" : "Continues to Earth";
            var card = _mapBrowser.PracticeCard;
            await Tap(_mapBrowser.ToggleButton);
            await MapUiFrames(tree, 6);
            NeedMapUi(card.PreviewBegin.IsVisibleInTree(), "la propuesta lunar no está visible");
            await Tap(card.PreviewBegin);
            for (int i = 0; i < 14 && !card.Proposal.Text.Contains(visibleEarth, StringComparison.Ordinal); i++)
                await Tap(card.PreviewMore);
            NeedMapUi(card.Proposal.Text.Contains(visibleEarth, StringComparison.Ordinal), "no hay propuesta visible");
            await Tap(_mapBrowser.ToggleButton);
            await MapUiFrames(tree, 6);
            if (expiry)
            {
                await Expiry();
                return;
            }
            if (fineCheck)
            {
                await Fine();
                return;
            }
            var beforeCue = await Cue("preview", " s");
            double fuelBefore = fixture.Vessel.FuelMass, throttleBefore = fixture.Throttle, timeBefore = fixture.Time;
            var turnPoint = atlas.Left.GetGlobalRect().GetCenter();
            await MovePoint(turnPoint, false);
            await AtlasButton(turnPoint, true, alt: false);
            await MapUiFrames(tree, 24);
            var heldCue = await Cue("held", es ? "Giro pulsado" : "Turn held");
            double heldCommand = _turn, heldSpin = fixture.RigidBody.AngularVelocity;
            await AtlasButton(turnPoint, false, alt: false);
            var releasedCue = await Cue("released", es ? "Suelto, gira" : "Released, turns");
            double releasedCommand = _turn, releasedSpin = fixture.RigidBody.AngularVelocity;
            NeedMapUi(heldCommand != 0 && releasedCommand == 0
                && heldSpin != 0 && releasedSpin != 0 && beforeCue != heldCue
                && cueMatches(heldCue) && cueMatches(releasedCue),
                "el dial no distinguió cambio del indicador, mando y giro tras soltar");
            GD.Print($"ATLASFEEDBACK SAMPLES {h}p {lang} held={heldCommand:F3}/{heldSpin:F6} released={releasedCommand:F3}/{releasedSpin:F6} preview={beforeCue:F4}/{heldCue:F4}/{releasedCue:F4}");
            await Tap(_mapBrowser.ToggleButton);
            await MapUiFrames(tree, 6);
            string expired = es ? "nodo vencido" : "node expired";
            for (int i = 0; i < 8 && !card.AdvanceTime.Disabled && !card.Proposal.Text.Contains(expired, StringComparison.Ordinal); i++)
                await Tap(card.AdvanceTime);
            for (int i = 0; i < 900 && !card.Proposal.Text.Contains(expired, StringComparison.Ordinal); i += 15)
                await MapUiFrames(tree, 15);
            NeedMapUi(card.Proposal.Text.Contains(expired, StringComparison.Ordinal), "el reloj visible no venció la vista previa");
            await Tap(card.RealTime);
            await Tap(_mapBrowser.ToggleButton);
            var gone = await Cue("expired", es ? "Referencia vencida · no aplicada" : "Expired reference · not applied");
            NeedMapUi(gone is not null && fixture.Time > timeBefore && ReferenceEquals(fixture, _sim)
                && fixture.Throttle == throttleBefore && fixture.Vessel.FuelMass == fuelBefore
                && _turn == 0 && _burnPilot is null && _transferPilot is null,
                "vencimiento retuvo el indicador, o se alteró la nave o el empuje");
            GD.Print($"ATLASFEEDBACK OK {h}p {lang} preview=True held=True residual=True expiry=True noThrust=True");

            bool cueMatches(double? sample) => sample is double value && double.IsFinite(value);

            async Task<double?> Cue(string capture, string fragment)
            {
                await Capture(capture);
                var hint = atlas.Hint;
                string line = hint.Text;
                var hintRect = hint.GetGlobalRect();
                float width = hint.GetThemeFont("font").GetStringSize(line, HorizontalAlignment.Left, -1,
                    hint.GetThemeFontSize("font_size")).X;
                NeedMapUi(hint.IsVisibleInTree() && line.Contains(fragment, StringComparison.Ordinal)
                    && bounds.Encloses(hintRect) && width <= hintRect.Size.X,
                    $"línea contextual ausente o recortada: {line}");
                double? arrow = atlas.VisiblePreview;
                var pixels = tree.Root.GetTexture().GetImage();
                int marker = 0;
                bool historic = capture == "expired";
                var ink = historic ? new Color("#817a8a") : new Color("#c3a6ef");
                for (int y = (int)bounds.Position.Y + 24; y < (int)bounds.Position.Y + 72; y++)
                for (int x = (int)bounds.Position.X + 84; x < (int)bounds.Position.X + 220; x++)
                {
                    Color px = pixels.GetPixel(x, y);
                    if (Math.Abs(px.R - ink.R) < .02f && Math.Abs(px.G - ink.G) < .02f && Math.Abs(px.B - ink.B) < .02f)
                        marker++;
                }
                NeedMapUi(arrow is null ? marker == 0 : marker > 2, $"la marca en pantalla no coincide: {marker} / {line}");
                if (!historic && arrow is double bearing)
                {
                    bool aligned = PracticePreviewBearing.AlignedDot((float)Math.Cos(bearing));
                    string token = aligned ? (es ? "Alineado" : "Aligned") : (es ? "Sin alinear" : "Not aligned");
                    NeedMapUi(line.StartsWith(token, StringComparison.Ordinal) && line.EndsWith(" s", StringComparison.Ordinal),
                        $"la muestra de la marca y su lectura no coinciden: {line}");
                }
                return arrow;
            }
        }

        async Task Expiry()
        {
            var map = _mapBrowser;
            var card = map.PracticeCard;
            var caption = atlas.Hint;
            string historical = es ? "Referencia vencida · no aplicada" : "Expired reference · not applied";
            string held = es ? "Giro pulsado" : "Turn held";
            string on = es ? "Fino: sí" : "Fine: on";
            string off = es ? "Fino: no" : "Fine: off";
            double activeAxis = staleFine ? -.25 : -1;
            string prefix = es ? "Ritmo aplicado: " : "Applied rate: ";
            string timer = es ? @"Nodo en (-?\d+) s" : @"Node in (-?\d+) s";
            double fuelBefore = fixture.Vessel.FuelMass, throttleBefore = fixture.Throttle;
            bool down = false;
            Vector2 point = atlas.Right.GetGlobalRect().GetCenter();
            await Capture("live");
            NeedMapUi(CountColor("#c3a6ef") > 2 && CountColor("#817a8a") == 0
                && caption.Text.EndsWith(" s", StringComparison.Ordinal), "faltó la marca vigente");
            try
            {
                await Tap(map.ToggleButton);
                await MapUiFrames(tree, 6);
                NeedMapUi(!atlas.IsVisibleInTree() && Seconds() > 25, "el mapa no oculta el dial o falta contador");
                if (Seconds() > 220)
                {
                    await Select("×500");
                    for (int i = 0; i < 450 && Seconds() > 220; i++)
                        await MapUiFrames(tree, 1);
                    NeedMapUi(Seconds() is > 25 and <= 220, $"el contador visible no alcanzó tramo de espera: {Seconds()}");
                    await Tap(card.RealTime);
                }
                await Select("×25");
                for (int i = 0; i < 650 && Seconds() > 10; i++)
                    await MapUiFrames(tree, 1);
                NeedMapUi(Seconds() is > 5 and <= 10, $"falta un intervalo antes de caducar: {Seconds()}");
                await Tap(card.RealTime);
                await Tap(map.ToggleButton);
                await MapUiFrames(tree, 6);
                NeedMapUi(atlas.IsVisibleInTree() && caption.Text.EndsWith(" s", StringComparison.Ordinal), "no volvió la marca vigente");
                NeedMapUi(atlas.FineTurn.IsVisibleInTree() && atlas.FineTurn.Text == off, "faltó el modo normal de inicio");
                if (staleFine)
                {
                    await Tap(atlas.FineTurn);
                    NeedMapUi(atlas.FineTurn.Text == on && fixture.TurnAxis == 0, "activar Fino aplicó una orden");
                }
                point = atlas.Right.GetGlobalRect().GetCenter();
                await MovePoint(point, false);
                await AtlasButton(point, true, alt: false);
                down = true;
                NeedMapUi(caption.Text.Contains(held, StringComparison.Ordinal) && fixture.TurnAxis == activeAxis,
                    "no se observa la orden de giro elegida antes de vencer");
                double first = atlas.VisiblePreview ?? double.NaN;
                for (int i = 0; i < 730 && caption.Text != historical; i++)
                    await MapUiFrames(tree, 1);
                await Capture("historic-held");
                float width = caption.GetThemeFont("font").GetStringSize(caption.Text,
                    HorizontalAlignment.Left, -1, caption.GetThemeFontSize("font_size")).X;
                NeedMapUi(caption.Text == historical && bounds.Encloses(caption.GetGlobalRect())
                    && width <= caption.Size.X && atlas.FineTurn.IsVisibleInTree()
                    && atlas.FineTurn.Text == (staleFine ? on : off)
                    && !caption.Text.EndsWith(" s", StringComparison.Ordinal)
                    && CountColor("#817a8a") > 2 && CountColor("#c3a6ef") == 0
                    && atlas.VisiblePreview is double expired && double.IsFinite(first) && first != expired
                    && fixture.TurnAxis == activeAxis && ReferenceEquals(_sim, fixture),
                    $"la marca histórica no se distingue durante el mismo gesto: {caption.Text}");
                await AtlasButton(point, false, alt: false);
                down = false;
                await Capture("historic-released");
                string zero = es ? "EMPUJE 0%" : "THRUST 0%";
                NeedMapUi(fixture.TurnAxis == 0 && fixture.Vessel.FuelMass == fuelBefore
                    && fixture.Throttle == throttleBefore && fixture.Warp.Index == 0
                    && atlas.GetChildren().OfType<Label>().Any(label => label.IsVisibleInTree() && label.Text == zero)
                    && _burnPilot is null && _transferPilot is null,
                    "el rótulo histórico alteró la orden, reloj o empuje");
                if (staleFine)
                {
                    await Tap(atlas.FineTurn);
                    NeedMapUi(atlas.FineTurn.Text == off && fixture.TurnAxis == 0, "desactivar Fino aplicó giro");
                    await MovePoint(point, false);
                    await AtlasButton(point, true, alt: false);
                    down = true;
                    NeedMapUi(fixture.TurnAxis == -1, "el giro normal no se puede recuperar viendo la referencia vencida");
                    await AtlasButton(point, false, alt: false);
                    down = false;
                    await Tap(atlas.FineTurn);
                    await MovePoint(point, false);
                    await AtlasButton(point, true, alt: false);
                    down = true;
                    NeedMapUi(fixture.TurnAxis == -.25, "no se pudo volver a elegir Fino con la referencia histórica");
                    // Notificación real del ciclo de Godot inyectada por la prueba; no afirma un cambio real de ventana de Windows.
                    map.ManualControls.Notification((int)NotificationApplicationFocusOut);
                    atlas.Notification((int)NotificationApplicationFocusOut);
                    await MapUiFrames(tree, 4);
                    NeedMapUi(fixture.TurnAxis == 0 && atlas.FineTurn.Text == off && caption.Text == historical,
                        "la pérdida de foco conservó una orden o el modo fino");
                    await AtlasButton(point, false, alt: false);
                    down = false;
                    await Tap(atlas.FineTurn); // Verificar que limpiar/cambiar descarta un modo efectivamente activo.
                    NeedMapUi(atlas.FineTurn.Text == on && fixture.TurnAxis == 0
                        && fixture.Vessel.FuelMass == fuelBefore && fixture.Throttle == throttleBefore,
                        "el modo histórico dejó una orden o gasto no solicitado");
                }
                if (es)
                {
                    await Tap(map.ToggleButton);
                    NeedMapUi(!atlas.IsVisibleInTree() && card.PreviewClear.IsVisibleInTree(), "el mapa no retiró el dial");
                    await Tap(card.PreviewClear);
                    await Tap(map.ToggleButton);
                    NeedMapUi(ReferenceEquals(_sim, fixture), "borrar cambió la nave");
                }
                else
                {
                    C22TapFlightKey(KeyMap.KeyFor(KeyAction.Fleet));
                    await MapUiFrames(tree, 6);
                    NeedMapUi(ReferenceEquals(_sim, alternate) && !atlas.IsVisibleInTree(),
                        "el cambio nativo no retiró el dial en la nave del otro cuerpo");
                    C22TapFlightKey(KeyMap.KeyFor(KeyAction.Fleet));
                    await MapUiFrames(tree, 6);
                    NeedMapUi(ReferenceEquals(_sim, fixture) && atlas.IsVisibleInTree(),
                        "el cambio nativo no devolvió el dial a la nave original");
                }
                await Capture("cleared");
                NeedMapUi(!caption.Visible && !atlas.FineTurn.Visible && atlas.VisiblePreview is null && CountColor("#817a8a") == 0,
                    "la referencia vencida sobrevivió a su contexto");
                if (staleFine)
                    GD.Print($"ATLASSTALEFINE OK {h}p {lang} ownedFineThroughExpiry=True returnedNormal=True focusCancels=True historicalOnly=True noThrust=True");
                GD.Print($"ATLASEXPIRY OK {h}p {lang} live=True expiredDuringHeld=True sameCraft=True mode={ (es ? "clear" : "switch") } noThrust=True");
            }
            finally
            {
                if (down)
                    await AtlasButton(point, false, alt: false);
            }

            int? Seconds()
            {
                foreach (var label in _hud.FindChildren("*", "Label", true, false).OfType<Label>())
                {
                    if (!label.IsVisibleInTree()) continue;
                    var match = Regex.Match(label.Text, timer);
                    if (match.Success && int.TryParse(match.Groups[1].Value, out int seen)) return seen;
                }
                return null;
            }

            async Task Select(string tier)
            {
                for (int i = 0; i < 12 && !Applied() && !card.AdvanceTime.Disabled; i++)
                    await Tap(card.AdvanceTime);
                NeedMapUi(Applied(), $"no se seleccionó el ritmo visible {tier}: {card.Clock.Text}");
                bool Applied() => card.Clock.Text.Split('\n').Any(line => Regex.IsMatch(line.Trim(),
                    "^" + Regex.Escape(prefix + tier) + @"(?: \((?:rieles|física|rails|physics)\))?$"));
            }

            int CountColor(string value)
            {
                var image = tree.Root.GetTexture().GetImage();
                var ink = new Color(value);
                int count = 0;
                for (int y = (int)bounds.Position.Y + 24; y < (int)bounds.Position.Y + 72; y++)
                for (int x = (int)bounds.Position.X + 84; x < (int)bounds.Position.X + 220; x++)
                {
                    var pixel = image.GetPixel(x, y);
                    if (Math.Abs(pixel.R - ink.R) < .016f && Math.Abs(pixel.G - ink.G) < .016f
                        && Math.Abs(pixel.B - ink.B) < .016f) count++;
                }
                return count;
            }
        }

        async Task Fine()
        {
            string off = es ? "Fino: no" : "Fine: off", on = es ? "Fino: sí" : "Fine: on";
            string align = es ? "Alineado" : "Aligned";
            var mode = atlas.FineTurn;
            var status = atlas.Hint;
            NeedMapUi(mode.IsVisibleInTree() && mode.Text == off && bounds.Encloses(mode.GetGlobalRect())
                && !status.GetGlobalRect().Intersects(mode.GetGlobalRect()), "el control fino no cabe en el mismo dial");
            double fuel = fixture.Vessel.FuelMass, throttle = fixture.Throttle;
            int rate = fixture.Warp.Index;
            Button? held = null;
            try
            {
                await Capture("before");
                await Hold(Toward());
                double coarseAxis = Math.Abs(fixture.TurnAxis);
                await MapUiFrames(tree, 44);
                await Release();
                await Tap(mode);
                NeedMapUi(mode.Text == on && fixture.TurnAxis == 0, "activar el modo fino aplicó giro sin pulsar un lado");
                await Capture("armed");
                await Hold(Spin() is int sign ? Opposite(sign) : Toward());
                double fineAxis = Math.Abs(fixture.TurnAxis);
                await Release();
                NeedMapUi(coarseAxis == 1 && fineAxis == .25, "la misma pulsación no distinguió los dos modos");
                bool sustained = false;
                int passes = 0;
                for (; passes < 10 && !sustained; passes++)
                {
                    await Brake();
                    if (!IsAligned())
                    {
                        await Hold(Toward());
                        await MapUiFrames(tree, Math.Clamp((int)(18 * Math.Sqrt(Math.Abs(MarkerDegrees()))), 16, 125));
                        await Release();
                        await Brake();
                    }
                    if (!IsAligned())
                        continue;
                    sustained = true;
                    for (int frame = 0; frame < 120; frame++)
                    {
                        await MapUiFrames(tree, 1);
                        if (!IsAligned()) { sustained = false; break; }
                        if (frame % 12 == 0)
                        {
                            // Detect that the actual lilac cue is still rendered alongside the unchanged alignment test.
                            _ = MarkerDegrees();
                        }
                    }
                }
                NeedMapUi(sustained && fixture.TurnAxis == 0 && fixture.Throttle == throttle
                    && fixture.Vessel.FuelMass == fuel && ReferenceEquals(_sim, fixture) && fixture.Warp.Index == rate
                    && _burnPilot is null && _transferPilot is null,
                    $"el giro fino no sostuvo el margen original: {status.Text}, intentos={passes}");
                await Capture("aligned-released");
                await Tap(_mapBrowser.ToggleButton);
                await MapUiFrames(tree, 6);
                NeedMapUi(!mode.IsVisibleInTree() && fixture.TurnAxis == 0, "el modo quedó activo en el mapa");
                await Tap(_mapBrowser.ToggleButton);
                await MapUiFrames(tree, 6);
                NeedMapUi(mode.IsVisibleInTree() && mode.Text == off && fixture.TurnAxis == 0,
                    "volver del mapa no restableció el modo normal");
                await Capture("normal-restored");
                GD.Print($"ATLASFINE OK {h}p {lang} normal={coarseAxis:F2} fine={fineAxis:F2} aligned120=True modeReset=True noThrust=True");
            }
            finally
            {
                await Release();
            }

            bool IsAligned() => status.Text.StartsWith(align + " ·", StringComparison.Ordinal);

            async Task Hold(Button button)
            {
                held = button;
                Vector2 center = button.GetGlobalRect().GetCenter();
                await MovePoint(center, false);
                await AtlasButton(center, true, alt: false);
            }

            async Task Release()
            {
                if (held is not { } button) return;
                held = null;
                await AtlasButton(button.GetGlobalRect().GetCenter(), false, alt: false);
            }

            int? Spin() => status.Text.Contains("↻", StringComparison.Ordinal) ? 1
                : status.Text.Contains("↺", StringComparison.Ordinal) ? -1 : null;
            Button Opposite(int sign) => sign > 0 ? atlas.Right : atlas.Left;
            Button Toward() => MarkerDegrees() >= 0 ? atlas.Left : atlas.Right;

            async Task Brake()
            {
                if (Spin() is not int sign) return;
                await Hold(Opposite(sign));
                for (int i = 0; i < 240 && Spin() == sign; i++)
                    await MapUiFrames(tree, 1);
                await Release();
            }

            double MarkerDegrees()
            {
                var pixels = tree.Root.GetTexture().GetImage();
                double n = 0, sx = 0, sy = 0;
                for (int y = (int)bounds.Position.Y + 24; y < (int)bounds.Position.Y + 72; y++)
                for (int x = (int)bounds.Position.X + 84; x < (int)bounds.Position.X + 220; x++)
                {
                    Color px = pixels.GetPixel(x, y);
                    if (Math.Abs(px.R - .765f) >= .02f || Math.Abs(px.G - .651f) >= .02f || Math.Abs(px.B - .937f) >= .02f)
                        continue;
                    n++;
                    sx += x + .5;
                    sy += y + .5;
                }
                NeedMapUi(n > 2, "la marca de propuesta desapareció de la pantalla");
                return Math.Atan2((sx / n - bounds.Position.X - 152) / 55,
                    (bounds.Position.Y + 48 - sy / n) / 13) * 180 / Math.PI;
            }
        }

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
