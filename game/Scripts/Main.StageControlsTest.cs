using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.Settings;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Main
{
    private async void RunManualFlightStagingTest()
    {
        try
        {
            if (System.Environment.GetEnvironmentVariable("ORS_STAGE_FAIRING_AUDIT") == "1")
            {
                await RunFairingVisualAudit();
                GetTree().Quit();
                return;
            }

            bool english = System.Environment.GetEnvironmentVariable("ORS_STAGE_ENGLISH") == "1";
            string? evidence = System.Environment.GetEnvironmentVariable("ORS_STAGE_EVIDENCE");
            var root = GetTree().Root;
            var size = english ? new Vector2I(1920, 1080) : new Vector2I(1280, 720);
            root.ContentScaleSize = size;
            root.Size = size;
            root.GrabFocus();
            Localization.SetLanguage(english ? Language.English : Language.Spanish);

            FlightSimulator flight = await InstallAtPad(DemoRocket.Build());
            NeedStage(!_manualStageIgnition && !_stageAwaitingIgnition, "el modo inicial dejó de ser automático");
            await StageKey(Key.Escape);
            NeedStage(!_stageMousePanel.Visible && !_paused, "Escape no plegó Etapas sin accionar la pausa");
            await StageKey(Key.F3);
            NeedStage(_stageMousePanel.Visible && GetViewport().GuiGetFocusOwner() == _stageManualChoice
                && flight.Mode == FlightMode.Landed && !flight.Vessel.Parts.Any(p => p.IsEngine && p.EngineOn),
                "el acceso con teclado no enfoca la casilla de forma segura");
            await StageKey(Key.Escape);
            await StageClick(_stageShelfToggle.GetGlobalRect().GetCenter());
            await StageClick(_stageManualChoice.GetGlobalRect().GetCenter());
            NeedStage(_manualStageIgnition && flight.Mode == FlightMode.Landed,
                "la casilla no seleccionó el modo o despegó por error");
            CheckViewport();
            await StageCapture("plataforma", evidence);

            var lower = flight.Vessel.Parts.First(p => p.StageIndex == 0 && p.IsEngine);
            var upper = flight.Vessel.Parts.First(p => p.StageIndex == 1 && p.IsEngine);
            var nextTank = flight.Vessel.Parts.First(p => p.StageIndex == 1 && p.Definition.IsTank);
            await LiftSameFlight(flight);
            NeedStage(lower.EngineOn && !upper.EngineOn && flight.Vessel.ActiveThrust > 0,
                "el lanzamiento no encendió solo el motor inferior");
            double beforeSeparation = nextTank.Fuel;
            Vector2 staleSeparation = _stageSeparate.GetGlobalRect().GetCenter();
            ShowCompletedFlightTutorialNotice(TutorialLaunchTitleKey, Hud.StepDoneNotice(Localization.Get(TutorialLaunchTitleKey)));
            string oldLaunchNotice = _hud.MeasureMessage().Text;
            NeedStage(oldLaunchNotice.Length > 0, "no se preparó el aviso de despegue");
            await StageClick(staleSeparation);
            NeedStage(_hud.MeasureMessage().Text != oldLaunchNotice, "el aviso de despegue sigue tras separar");
            NeedStage(ReferenceEquals(flight, _sim) && flight.Vessel.ActiveStageIndex == 1
                && !lower.Attached && _stageAwaitingIgnition && !upper.EngineOn
                && nextTank.Fuel == beforeSeparation && flight.Vessel.ActiveThrust == 0,
                "separar encendió antes de tiempo o cambió la nave");
            NeedStage(!_stageIgnite.Disabled && _stageSeparate.Disabled, "los mandos no distinguen encendido y separación");
            await StageCapture("segunda-apagada", evidence);

            // Un clic repetido no se recicla como otro comando. Los controles no toman el foco.
            await StageClick(staleSeparation);
            NeedStage(GetViewport().GuiGetFocusOwner() is null && !upper.EngineOn && flight.Vessel.ActiveStageIndex == 1,
                "el doble clic o foco activó otro mando");

            Vector2 staleIgnition = _stageIgnite.GetGlobalRect().GetCenter();
            PauseGame();
            await StageFrames(4);
            NeedStage(!_stageMousePanel.Visible, "mandos visibles durante pausa");
            // Clic inerte sobre una esquina del HUD; no modificar la selección ni disparar el motor.
            await StageClick(staleIgnition);
            NeedStage(!upper.EngineOn && _stageAwaitingIgnition, "la pausa dejó accionar el encendido");
            ResumeGame();
            await StageFrames(4);
            HandleViewKey(FixedKey(KeyBindings.Fixed.Map));
            await StageFrames(6);
            NeedStage(_renderer.MapMode && !_stageMousePanel.Visible, "los mandos de etapa invadieron el mapa");
            await StageClick(staleIgnition);
            NeedStage(!upper.EngineOn && nextTank.Fuel == beforeSeparation && _stageAwaitingIgnition,
                "esperar durante el paso por el mapa consumió o encendió");
            var pilotFold = _hud.FindChild("MapPilotFold", true, false) as Button
                ?? throw new InvalidOperationException("falta la franja de pilotaje del mapa");
            var pilotMotor = _hud.FindChild("MapPilotMotor", true, false) as Button
                ?? throw new InvalidOperationException("falta el mando de motor en Pilotar");
            await StageClick(pilotFold.GetGlobalRect().GetCenter());
            await StageFrames(4);
            NeedStage(pilotMotor.IsVisibleInTree() && pilotMotor.Disabled
                && pilotMotor.TooltipText == MapStageIgnitionInstruction(),
                "Pilotar no explica el requisito de encender la siguiente etapa");
            await StageClick(pilotMotor.GetGlobalRect().GetCenter());
            SetMapPilotEngine(flight, true);
            NeedStage(!upper.EngineOn && nextTank.Fuel == beforeSeparation && _stageAwaitingIgnition,
                "Pilotar encendió el motor superior sin pasar por el mando de la etapa");
            await StageClick(pilotFold.GetGlobalRect().GetCenter());
            GD.Print("ETAPAS PILOTAR OK bloquea=True conservaCombustible=True");
            // Ningún atajo de motor o piloto reemplaza el clic deliberado.
            await StageKey(KeyMap.KeyFor(KeyAction.Launch));
            await StageKey(KeyMap.KeyFor(KeyAction.Manoeuvre));
            await StageKey(KeyMap.KeyFor(KeyAction.Transfer));
            NeedStage(!upper.EngineOn && nextTank.Fuel == beforeSeparation && _stageAwaitingIgnition
                && _burnPilot is null && _transferPilot is null && _guidance is null,
                "un atajo encendió o arrancó un piloto en el mapa");
            HandleViewKey(FixedKey(KeyBindings.Fixed.Map));
            await StageFrames(6);
            NeedStage(!_renderer.MapMode && !_stageIgnite.Disabled, "el retorno de mapa no devolvió el mando pendiente");

            await StageKey(KeyMap.KeyFor(KeyAction.Launch));
            await StageKey(KeyMap.KeyFor(KeyAction.Separate));
            await StageKey(KeyMap.KeyFor(KeyAction.Manoeuvre));
            await StageKey(KeyMap.KeyFor(KeyAction.Transfer));
            await StageKey(FixedKey(KeyBindings.Fixed.Ascent));
            NeedStage(_stageAwaitingIgnition && !upper.EngineOn && nextTank.Fuel == beforeSeparation
                && _burnPilot is null && _transferPilot is null && _guidance is null
                && BlockUnscheduledEngineClick(upper),
                "un atajo, piloto o acceso directo ignoró el encendido explícito");
            NeedStage(_hud.MeasureMessage().Text == StageIgnitionHint(inMap: false),
                "el atajo bloqueado no mostró un aviso útil");
            await StageClick(_stageIgnite.GetGlobalRect().GetCenter());
            await StageFrames(20);
            NeedStage(ReferenceEquals(flight, _sim) && upper.EngineOn && !_stageAwaitingIgnition
                && nextTank.Fuel < beforeSeparation && flight.Vessel.ActiveThrust > 0,
                "el clic de encendido no produjo empuje y consumo en la misma nave");
            NeedStage(_hud.MeasureMessage().Text == StageText("Motores de la etapa encendidos.", "Stage engines started."),
                "el aviso de la etapa pendiente sobrevivió al encendido");
            await StageCapture("segunda-encendida", evidence);

            // Negativo de cobertura: se introduce una obstrucción en la etapa de arriba,
            // no en la nave anterior. La separación real deja el motor cubierto.
            var obstruction = new Vessel("Banco con motor cubierto");
            void Add(string id, double x, double y) => obstruction.AddPart(PartCatalog.Require(id), x, y);
            Add("engine_hawk", 0, -6);
            Add("tank_2x4", 0, -4);
            Add("tank_2x4", 0, 0);
            Add("decoupler_2x1", 0, 4);
            Add("engine_kolibri", 0.5, 5);
            Add("strut_1x1", 0.5, 6);
            Add("tank_2x4", 0, 7);
            Add("capsule_small", 0, 11);
            FlightSimulator coveredFlight = await InstallAtPad(obstruction);
            await StageClick(_stageManualChoice.GetGlobalRect().GetCenter());
            await LiftSameFlight(coveredFlight);
            await StageClick(_stageSeparate.GetGlobalRect().GetCenter());
            var covered = coveredFlight.Vessel.Parts.First(p => p.StageIndex == 1 && p.IsEngine);
            NeedStage(_stageAwaitingIgnition && _stageIgnite.Disabled && CoverageRules.IsCovered(coveredFlight.Vessel, covered)
                && _stageMouseStatus.Text.Contains(english ? "obstructed" : "tapado", StringComparison.Ordinal),
                "el motor cubierto no se bloqueó con motivo visible");
            await StageClick(_stageIgnite.GetGlobalRect().GetCenter());
            NeedStage(!covered.EngineOn && coveredFlight.Vessel.ActiveThrust == 0,
                "un clic encendió un motor cubierto");
            NeedStage(_stageMouseStatus.Text.Contains(english ? "obstructed" : "tapado", StringComparison.Ordinal),
                "el error legítimo desapareció al pulsar el mando bloqueado");

            FlightSimulator automatic = await InstallAtPad(DemoRocket.Build());
            NeedStage(!_manualStageIgnition && !_stageAwaitingIgnition, "un vuelo nuevo no volvió a automático");
            await LiftSameFlight(automatic);
            ShowCompletedFlightTutorialNotice(TutorialLaunchTitleKey, Hud.StepDoneNotice(Localization.Get(TutorialLaunchTitleKey)));
            string critical = StageText("Aviso crítico de prueba.", "Critical test notice.");
            _hud.ShowMessage(critical);
            await StageClick(_stageSeparate.GetGlobalRect().GetCenter());
            NeedStage(_hud.MeasureMessage().Text == critical, "la separación borró un aviso crítico vigente");
            GD.Print("ETAPAS AVISOS OK sinDespegueViejo=True conservaCritico=True");
            NeedStage(automatic.Vessel.Parts.Any(p => p.StageIndex == 1 && p.IsEngine && p.EngineOn)
                && !_stageAwaitingIgnition && automatic.Vessel.ActiveThrust > 0,
                "el modo de separación automática perdió el encendido anterior");

            GD.Print($"MANUALSTAGING OK size={size.X}x{size.Y} lang={(english ? "en" : "es")} contact=True lift=True same=True coastDry=True explicitIgnition=True covered=True automatic=True mapPauseFocus=True keyboardMenu=True shortcutsBlocked=True");
            GetTree().Quit();
        }
        catch (Exception ex)
        {
            GD.PushError($"MANUALSTAGING FAIL {ex}");
            GetTree().Quit(1);
        }
    }

    private async Task<FlightSimulator> InstallAtPad(Vessel vessel)
    {
        var earth = _system.Require("Earth");
        var flight = new FlightSimulator(_system, vessel, earth, SpawnState(vessel));
        flight.RigidBody.Angle = flight.RigidBody.Position.AngleRadians - Math.PI / 2.0;
        _fleet!.Clear();
        _fleet.Adopt(flight);
        ActivateFlight(flight);
        Warp.Reset();
        for (int i = 0; i < 180 && flight.Mode != FlightMode.Landed; i++)
            await StageFrames(1);
        await StageFrames(5);
        NeedStage(flight.Mode == FlightMode.Landed,
            $"la nave no llegó a contacto con la plataforma: {flight.Mode}");
        NeedStage(_stageShelfToggle.Visible && !_stageMousePanel.Visible, "el acceso no está plegado al llegar a plataforma");
        await StageClick(_stageShelfToggle.GetGlobalRect().GetCenter());
        NeedStage(flight.Mode == FlightMode.Landed && _stageMousePanel.Visible && !_stageLiftoff.Disabled
            && !flight.Vessel.Parts.Any(p => p.IsEngine && p.EngineOn),
            $"el acceso no abrió o alteró la nave: {_stageMouseStatus.Text}");
        return flight;
    }

    private async Task LiftSameFlight(FlightSimulator flight)
    {
        double before = flight.AltitudeAboveSeaLevel;
        await StageClick(_stageLiftoff.GetGlobalRect().GetCenter());
        for (int i = 0; i < 240 && flight.AltitudeAboveSeaLevel < before + 18; i++)
            await StageFrames(1);
        NeedStage(ReferenceEquals(flight, _sim) && flight.Mode == FlightMode.Physics
            && flight.AltitudeAboveSeaLevel >= before + 18 && !_stageSeparate.Disabled,
            $"Despegar no levantó la misma nave 18 m: {flight.Mode}, delta={flight.AltitudeAboveSeaLevel - before:0.00}");
    }

    private void CheckViewport()
    {
        Rect2 actual = GetViewport().GetVisibleRect();
        NeedStage(actual.Encloses(_stageMousePanel.GetGlobalRect()) && _stageMousePanel.Visible
            && actual.Encloses(_stageShelfToggle.GetGlobalRect()) && !_stageMousePanel.GetGlobalRect().Intersects(_stageShelfToggle.GetGlobalRect())
            && _stageLiftoff.Text == StageText("Despegar", "Lift off"), "geometría o traducción de mandos incorrecta");
    }

    private async Task StageClick(Vector2 center)
    {
        Vector2 position = GetViewport().GetFinalTransform() * center;
        Input.ParseInputEvent(new InputEventMouseMotion { Position = position, GlobalPosition = position });
        foreach (bool pressed in new[] { true, false })
        {
            Input.ParseInputEvent(new InputEventMouseButton
            {
                ButtonIndex = MouseButton.Left, Pressed = pressed, Position = position, GlobalPosition = position,
            });
        }
        Input.FlushBufferedEvents();
        await StageFrames(6);
    }

    private async Task StageCapture(string name, string? output)
    {
        if (string.IsNullOrEmpty(output)) return;
        Directory.CreateDirectory(output);
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        using var img = GetViewport().GetTexture().GetImage();
        NeedStage(img is not null && !img.IsEmpty() && img.GetSize() == GetTree().Root.Size
            && img.SavePng(Path.Combine(output, name + ".png")) == Error.Ok,
            "no se pudo guardar la captura nativa");
    }

    private async Task StageKey(Key key)
    {
        foreach (bool pressed in new[] { true, false })
            Input.ParseInputEvent(new InputEventKey { Keycode = key, Pressed = pressed });
        Input.FlushBufferedEvents();
        await StageFrames(6);
    }

    private async Task StageFrames(int count)
    {
        for (int i = 0; i < count; i++)
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    }

    private static void NeedStage(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
