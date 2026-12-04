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

        bool sortie = System.Environment.GetEnvironmentVariable("ORS_ATLAS_SORTIE") == "1";
        bool fineCheck = sortie || System.Environment.GetEnvironmentVariable("ORS_ATLAS_FINE") == "1";
        bool feedback = System.Environment.GetEnvironmentVariable("ORS_ATLAS_FEEDBACK") == "1";
        // El banco declara un aparcamiento lunar de juego, y no cambia el estado
        // después de comenzar la interacción.
        var moon = _system.Require("Moon");
        var vessel = new Vessel("Banco interfaz Atlas");
        vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
        vessel.AddPart(PartCatalog.Require("tank_1x2"), 0, 2);
        vessel.AddPart(PartCatalog.Require("engine_kolibri"), 0, 4);
        var fixture = new FlightSimulator(_system, vessel, moon, ConicOrbit.Circular(moon.Radius + (feedback || fineCheck ? 30_000 : 4_500), moon.Mass, 0, .3).Origin);
        if (sortie)
            fixture.Vessel.SetEngines(true); // Estado declarado del banco, antes del recorrido medido.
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
        if (feedback || fineCheck)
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
            var gone = await Cue("expired", es ? "Vista previa vencida" : "Preview expired");
            NeedMapUi(gone is null && fixture.Time > timeBefore && ReferenceEquals(fixture, _sim)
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
                for (int y = (int)bounds.Position.Y + 24; y < (int)bounds.Position.Y + 72; y++)
                for (int x = (int)bounds.Position.X + 84; x < (int)bounds.Position.X + 220; x++)
                {
                    Color px = pixels.GetPixel(x, y);
                    if (Math.Abs(px.R - .765f) < .02f && Math.Abs(px.G - .651f) < .02f && Math.Abs(px.B - .937f) < .02f)
                        marker++;
                }
                NeedMapUi(arrow is null ? marker == 0 : marker > 2, $"la marca en pantalla no coincide: {marker} / {line}");
                if (arrow is double bearing)
                {
                    bool aligned = PracticePreviewBearing.AlignedDot((float)Math.Cos(bearing));
                    string token = aligned ? (es ? "Alineado" : "Aligned") : (es ? "Sin alinear" : "Not aligned");
                    NeedMapUi(line.StartsWith(token, StringComparison.Ordinal) && line.EndsWith(" s", StringComparison.Ordinal),
                        $"la muestra de la marca y su lectura no coinciden: {line}");
                }
                return arrow;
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
            string step = "alineación inicial";
            bool enteredFine = false;
            try
            {
                await Capture("before");
                await Hold(Toward());
                double coarseAxis = Math.Abs(fixture.TurnAxis);
                await MapUiFrames(tree, 44);
                await Release();
                await Tap(mode);
                NeedMapUi(mode.Text == on && fixture.TurnAxis == 0, "activar el modo fino aplicó giro sin pulsar un lado");
                enteredFine = true;
                await Capture("armed");
                await Hold(Spin() is int sign ? Opposite(sign) : Toward());
                double fineAxis = Math.Abs(fixture.TurnAxis);
                await Release();
                NeedMapUi(coarseAxis == 1 && fineAxis == .25, "la misma pulsación no distinguió los dos modos");
                bool sustained = await Align();
                NeedMapUi(sustained && fixture.TurnAxis == 0 && fixture.Throttle == throttle
                    && fixture.Vessel.FuelMass == fuel && ReferenceEquals(_sim, fixture) && fixture.Warp.Index == rate
                    && _burnPilot is null && _transferPilot is null,
                    $"el giro fino no sostuvo el margen original: {status.Text}");
                await Capture("aligned-released");
                if (sortie)
                {
                    await Sortie();
                    return;
                }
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
            catch when (sortie)
            {
                GD.Print($"ATLASSORTIE STOP stage={step} fineEntered={enteredFine} cue={status.Text} clock={_mapBrowser.PracticeCard.Clock.Text.Replace('\n', '|')} forecast={_mapBrowser.PracticeCard.Forecast.Text.Replace('\n', '|')} same={ReferenceEquals(fixture, _sim)} body={fixture.CurrentBody.CodeName} fuelUsed={fixture.Vessel.FuelMass < fuel}");
                await Capture("sortie-stop");
                throw;
            }
            finally
            {
                await Release();
            }

            async Task<bool> Align()
            {
                bool sustained = false;
                for (int passes = 0; passes < 10 && !sustained; passes++)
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
                return sustained;
            }

            async Task Sortie()
            {
                var card = _mapBrowser.PracticeCard;
                const string escape = "PRONÓSTICO · Escape a Tierra";
                const string earthBody = "Cuerpo actual: Tierra";
                step = "espera por contador visible";
                NeedMapUi(Seconds() > 0, "Atlas no mostró un contador vigente");
                await Tap(_mapBrowser.ToggleButton);
                await MapUiFrames(tree, 6);
                for (int clicks = 0; clicks < 7 && Seconds() > 45 && !Rate("×25"); clicks++)
                {
                    NeedMapUi(!card.AdvanceTime.Disabled, "el reloj visible no permite avanzar");
                    await Tap(card.AdvanceTime);
                }
                NeedMapUi(Rate("×25") || Seconds() is > 1 and <= 45,
                    $"el reloj no aplica el ritmo visible: {card.Clock.Text} / {Seconds()}");
                for (int i = 0; i < 3000 && Seconds() > 45; i += 3)
                    await MapUiFrames(tree, 3);
                NeedMapUi(Seconds() is > 1 and <= 45, $"no se pudo esperar con el contador visible: {Seconds()}");
                await Tap(card.RealTime);
                NeedMapUi(Rate("×1"), "no volvió a tiempo real antes del manejo manual");
                await Tap(_mapBrowser.ToggleButton);
                await MapUiFrames(tree, 6);
                NeedMapUi(atlas.IsVisibleInTree() && Seconds() is > 1 and <= 45, "el dial no recuperó la referencia en tiempo real");
                step = "alineación final visible";
                if (!IsAligned())
                {
                    NeedMapUi(mode.IsVisibleInTree() && mode.Text == off, "fino no estaba disponible tras volver del mapa");
                    await Tap(mode);
                    NeedMapUi(mode.Text == on, "no se pudo activar fino tras la espera");
                    NeedMapUi(await Align(), "el dial no conservó la alineación al recuperar la ventana");
                }
                bool corrected = false;
                for (int frames = 0; frames < 3600 && Seconds() > 1; frames += 6)
                {
                    if (!IsAligned())
                    {
                        NeedMapUi(!corrected, "la marca volvió a perder la alineación antes de la acción");
                        corrected = true;
                        if (mode.Text == off)
                            await Tap(mode);
                        NeedMapUi(await Align(), "el aviso de alineación perdida no pudo corregirse con el dial");
                    }
                    await MapUiFrames(tree, 6);
                }
                NeedMapUi(Seconds() is >= 0 and <= 1 && IsAligned(), "el contador y la alineación visible no coincidieron");
                await Capture("sortie-ready");
                NeedMapUi(Seconds() is >= 0 and <= 1 && IsAligned(), "la indicación cambió antes del gesto");
                step = "mando manual de empuje";
                await Thrust(atlas.ThrustMore, "EMPUJE 100");
                await Tap(_mapBrowser.ToggleButton);
                await MapUiFrames(tree, 6);
                NeedMapUi(card.PreviewClear.IsVisibleInTree(), "no se pudo distinguir resultado real de propuesta");
                await Tap(card.PreviewClear);
                step = "traza actual tras empuje";
                for (int i = 0; i < 1800 && !Actual() && !ReadsEarth(); i += 15)
                    await MapUiFrames(tree, 15);
                bool routeShown = Actual() || ReadsEarth();
                await Tap(_mapBrowser.ToggleButton);
                await MapUiFrames(tree, 6);
                NeedMapUi(atlas.IsVisibleInTree(), "faltó mando para cortar el empuje antes de continuar");
                await Thrust(atlas.ThrustLess, "EMPUJE 0");
                await Tap(_mapBrowser.ToggleButton);
                await MapUiFrames(tree, 6);
                NeedMapUi(routeShown && (Actual() || ReadsEarth()),
                    $"no apareció escape en traza actual: {card.Forecast.Text}");
                await Capture("sortie-actual-route");
                step = "cambio de región de la misma nave";
                for (int clicks = 0; clicks < 13 && !ReadsEarth() && !Rate("×2500") && !card.AdvanceTime.Disabled; clicks++)
                    await Tap(card.AdvanceTime);
                for (int frames = 0; frames < 1200 && !ReadsEarth(); frames += 15)
                    await MapUiFrames(tree, 15);
                bool seenEarth = ReadsEarth();
                await Tap(card.RealTime);
                NeedMapUi(seenEarth && fixture.CurrentBody.CodeName == "Earth"
                    && ReferenceEquals(_sim, fixture) && fixture.Vessel.FuelMass < fuel && fixture.Throttle == 0
                    && fixture.Warp.Index == rate && _burnPilot is null && _transferPilot is null,
                    "no se comprobó el cambio de región de la nave real");
                await Capture("sortie-earth");
                GD.Print($"ATLASSORTIE DEPARTURE actualEarth=True sameCraft=True spentFuel=True fineEntered={enteredFine}");
                step = "entrada y recuperación observables";
                // La nave del banco de salida es la misma de Atlas; no se
                // equipa retroactivamente para acreditar una recuperación.
                await Tap(_mapBrowser.ToggleButton);
                await MapUiFrames(tree, 6);
                string[] approach = _hud.FindChildren("*", "Label", true, false).OfType<Label>()
                    .Where(l => l.IsVisibleInTree() && (l.Text.Contains("atmósfera", StringComparison.OrdinalIgnoreCase)
                        || l.Text.Contains("escudo", StringComparison.OrdinalIgnoreCase)))
                    .Select(l => l.Text.Replace('\n', '|')).ToArray();
                bool observedEntry = approach.Any(line => line == "TIERRA · EN ATMÓSFERA")
                    && fixture.AirDensity > 0 && ReferenceEquals(_sim, fixture);
                await Capture("sortie-earth-handoff");
                GD.Print($"ATLASSORTIE END body={fixture.CurrentBody.CodeName} view={string.Join(" / ", approach)} enteringObserved={observedEntry} waterObserved=False");
                bool Actual() => card.Forecast.Text.StartsWith(escape, StringComparison.Ordinal);
                bool Rate(string rateText) => card.Clock.Text.Split('\n').Any(line => Regex.IsMatch(
                    line.Trim(), "^Ritmo aplicado: " + Regex.Escape(rateText) + @"(?: \((?:rieles|física)\))?$"));
                bool ReadsEarth() => _mapBrowser.Surface.FindChildren("*", "Label", true, false).OfType<Label>()
                    .Any(label => label.IsVisibleInTree() && label.Text.Contains(earthBody, StringComparison.Ordinal));

                int? Seconds()
                {
                    if (atlas.IsVisibleInTree() && status.IsVisibleInTree())
                    {
                        var timer = Regex.Match(status.Text, @"· (\d+) s$");
                        if (timer.Success && int.TryParse(timer.Groups[1].Value, out int shown))
                            return shown;
                    }
                    foreach (var caption in _hud.FindChildren("*", "Label", true, false).OfType<Label>())
                    {
                        if (!caption.IsVisibleInTree()) continue;
                        var timer = Regex.Match(caption.Text, @"Nodo en (-?\d+) s");
                        if (timer.Success && int.TryParse(timer.Groups[1].Value, out int shown))
                            return shown;
                    }
                    return null;
                }

                async Task Thrust(Button button, string prefix)
                {
                    await Hold(button);
                    for (int frame = 0; frame < 120 && !Shown(); frame++)
                        await MapUiFrames(tree, 1);
                    await Release();
                    NeedMapUi(Shown(), "el mando no llegó al nivel indicado por el dial");
                    bool Shown() => atlas.GetChildren().OfType<Label>().Any(l => l.IsVisibleInTree()
                        && l.Text.StartsWith(prefix, StringComparison.Ordinal));
                }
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
