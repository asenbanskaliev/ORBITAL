using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Numerics;
using Ors.Core.Physics;
using Ors.Core.Settings;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Main
{
    private async void RunMapFlightControlsTest()
    {
        try
        {
            SceneTree tree = GetTree();
            bool english = System.Environment.GetEnvironmentVariable("ORS_MAP_PILOT_ENGLISH") == "1";
            string? directory = System.Environment.GetEnvironmentVariable("ORS_MAP_PILOT_CAPTURES");
            Localization.SetLanguage(english ? Language.English : Language.Spanish);
            var expected = english ? new Vector2I(1920, 1080) : new Vector2I(1280, 720);
            tree.Root.ContentScaleSize = expected;
            tree.Root.Size = expected;
            tree.Root.GrabFocus();
            await Frames(8);

            await KeyPress(FixedKey(KeyBindings.Fixed.OrbitJump));
            await KeyPress(FixedKey(KeyBindings.Fixed.Map));
            var flight = _sim;
            var target = _target;
            var node = _node;
            Need(flight.Mode == FlightMode.Physics && _renderer.MapMode && !_renderer.SystemView,
                "el escenario no quedó en vuelo orbital");
            _vessel.SetEngines(false); // sólo preparación explícita del banco
            var futureEngines = _vessel.Parts.Where(p => p.Attached && p.IsEngine
                && p.StageIndex > _vessel.ActiveStageIndex).ToArray();
            Need(futureEngines.Length > 0 && futureEngines.All(p => !p.EngineOn),
                "el banco no tiene un motor futuro apagado");
            var fold = Find<Button>("MapPilotFold");
            var left = Find<Button>("MapPilotLeft");
            var right = Find<Button>("MapPilotRight");
            var more = Find<Button>("MapPilotMore");
            var less = Find<Button>("MapPilotLess");
            var motor = Find<Button>("MapPilotMotor");
            var motorRowAnchor = MapFlightControls.LeverSkin ? (Control)motor.GetParent() : motor;
            var stateIcon = MapFlightControls.LeverSkin ? Find<TextureRect>("MapPilotMotorStatusIcon") : null;
            var motorReading = MapFlightControls.LeverSkin ? Find<Label>("MapPilotMotorReading") : null;
            var status = Find<Label>("MapPilotStatus");
            var menu = Find<PanelContainer>("MapMenu");
            var options = Find<Button>("MapOptions");
            var clockMore = Find<Button>("MapWarpIncrease");
            var clockLess = Find<Button>("MapWarpDecrease");
            var realTime = Find<Button>("MapRealTime");
            var size = new Vector2(expected.X, expected.Y);
            await Frames();
            Need(GetViewport().GetVisibleRect().Size == size && tree.Root.HasFocus(), "la ventana nativa no obtuvo tamaño/foco");
            Need(fold.IsVisibleInTree() && !left.IsVisibleInTree() && _throttle == 0 && !EngineOn(),
                "el panel no abre plegado o cambió el motor");
            Need(!ReferenceEquals(fold, clockMore), "pilotaje y reloj comparten acción");
            await Capture("plegado");
            await Click(fold);
            var idleActionIcon = motor.Icon;
            var idleStateIcon = stateIcon?.Texture;
            Need(left.IsVisibleInTree() && !left.Disabled && !motor.Disabled && _sim.Throttle == 0 && !EngineOn()
                && Find<Label>("MapPilotThrottle").Text.StartsWith(english ? "Throttle " : "Acelerador ", StringComparison.Ordinal)
                && motor.Text == (english ? "Switch engine on" : "Encender motor"),
                "abrir Pilotar cambió el motor o confunde consigna y acción");
            Need(MapPilotReservedSpace is { } rect && GetViewport().GetVisibleRect().Encloses(rect)
                && rect.GetCenter().Y >= size.Y - 100 && Math.Abs(rect.GetCenter().X - size.X / 2) <= 1
                && !rect.HasPoint(size / 2), "el panel deja de ser inferior/centrado");
            Need(MapPilotReservedSpace!.Value.Size.Y <= (MapFlightControls.AtlasSkin ? 74 : MapFlightControls.ConsoleSkin ? 66 : 48)
                && SameRow(fold, left) && SameRow(left, right) && SameRow(right, more) && SameRow(more, motorRowAnchor)
                && left.Size.X >= 44 && more.Size.X >= 44 && motor.Size.X >= 102
                && left.Size.Y >= 36 && more.Size.Y >= 36 && motor.Size.Y >= 36,
                "la tira ordinaria ocupa más de una fila o reduce los mandos");
            var reservations = new System.Collections.Generic.List<Rect2>();
            _renderer.MapLabelReservations?.Invoke(reservations);
            Need(reservations.Contains(MapPilotReservedSpace!.Value), "las etiquetas no reservan el panel inferior");
            await Click(options);
            Need(menu.IsVisibleInTree() && !menu.GetGlobalRect().Intersects(MapPilotReservedSpace!.Value),
                "el pilotaje pisa el menú superior");
            await Capture("desplegado-y-menu");
            await Click(options);

            if (MapFlightControls.ConsoleSkin)
            {
                var track = Find<MapPilotThrottleTrack>("MapPilotThrottleTrack");
                var rail = track.GetGlobalRect();
                var start = rail.Position + new Vector2(track.PointX(0), track.RailY);
                var desired = rail.Position + new Vector2(track.PointX(.6), track.RailY);
                if (MapFlightControls.LeverSkin)
                    Need(idleActionIcon is not null && idleStateIcon is not null && idleActionIcon != idleStateIcon
                        && motorReading is { Visible: true } && motorReading.Text == (english ? "Engine off" : "Motor apagado")
                        && motor.AccessibilityName.Contains(motorReading.Text, StringComparison.Ordinal)
                        && rail.Size.Y >= 39 && track.RailY + 22 <= rail.Size.Y,
                        "Faltan calibración, lectura actual o glifos accesibles distintos");
                Need(track.IsVisibleInTree() && rail.Size.Y >= 24
                    && !string.IsNullOrWhiteSpace(left.AccessibilityName), "La consola no ofrece el mando y su etiqueta");
                await Move(desired);
                SendMouse(desired, true);
                await Frames();
                SendMouse(desired, false);
                await Frames();
                Need(_throttle == 0 && !EngineOn() && Warp.Index == 0, "Clicar en el carril cambió el motor o el reloj");
                await Move(start);
                SendMouse(start, true);
                await Frames();
                Need(_throttle == 0 && !EngineOn(), "Tocar la empuñadura desplazó el acelerador sin arrastrar");
                await Move(desired);
                Need(Math.Abs(_throttle - .6) < .06 && !EngineOn() && motor.Disabled && Warp.Index == 0,
                    $"El arrastre no preparó empuje sin encendido: {_throttle:F3}");
                SendMouse(desired, false);
                await Frames();
                await Move(rail.Position);
                Need(Math.Abs(_throttle - .6) < .06, "Mover el ratón después de soltar siguió acelerando");
                await Down(less);
                await Frames(85);
                await Release(less);
                Need(_throttle == 0 && !EngineOn(), "El mando de precisión no volvió a cero");
                if (MapFlightControls.AtlasSkin)
                {
                    float gap = VerifySeparated();
                    Vector2 toRight = right.GetGlobalRect().GetCenter();
                    Vector2 toLeft = left.GetGlobalRect().GetCenter();
                    await Down(left);
                    await Frames(5);
                    Need(_sim.TurnAxis > 0, "Falta respuesta en la flecha izquierda del par");
                    await Move(toRight);
                    await Frames();
                    Need(_sim.TurnAxis == 0 && _throttle == 0 && !EngineOn(),
                        "La flecha quedó girando al cruzar sin pulsar la otra");
                    await Move(toLeft);
                    await Frames();
                    Need(_sim.TurnAxis == 0, "Volver al primer botón sin pulsar reinició el giro");
                    SendMouse(toLeft, false);
                    await Frames();
                    await Down(right);
                    await Frames(5);
                    Need(_sim.TurnAxis < 0 && _throttle == 0 && !EngineOn(), "La flecha vecina no invierte por clic explícito");
                    await Move(start);
                    await Frames();
                    Need(_sim.TurnAxis == 0 && _throttle == 0 && !EngineOn(),
                        "Cruzar del giro a la palanca transfirió una orden");
                    SendMouse(start, false);
                    await Frames();
                    await Move(start);
                    SendMouse(start, true);
                    await Frames();
                    await Move(desired);
                    Need(Math.Abs(_throttle - .6) < .06, "La palanca no regula al arrastrar dentro de su módulo");
                    double kept = _throttle;
                    await Move(toRight);
                    await Frames();
                    await Move(start);
                    await Frames();
                    Need(Math.Abs(_throttle - kept) < .01 && _sim.TurnAxis == 0 && !EngineOn(),
                        "El arrastre salió del acelerador, se reanudó o arrancó el giro");
                    SendMouse(start, false);
                    await Frames();
                    await Down(less);
                    await Frames(85);
                    await Release(less);
                    Need(_throttle == 0, "El ajuste fino separado no devolvió el acelerador a cero");
                    GD.Print($"MAPFLIGHTATLAS OK gap={gap:F1} turnPair=True separateControls=True dragCancel=True");
                    ReportDeckGeometry("main");
                }
                left.GrabFocus();
                Input.ParseInputEvent(new InputEventKey { Keycode = Key.Enter, Pressed = true });
                Input.FlushBufferedEvents();
                await Frames(8);
                Need(left.HasFocus() && _sim.TurnAxis > 0 && !EngineOn(), "El giro no respondió al teclado con foco");
                Input.ParseInputEvent(new InputEventKey { Keycode = Key.Enter, Pressed = false });
                Input.FlushBufferedEvents();
                await Frames();
                Need(_sim.TurnAxis == 0 && !EngineOn(), "Soltar Enter conservó una orden");
                fold.GrabFocus();
                GD.Print("MAPFLIGHTCONSOLE OK drag=True trackClickSafe=True keyboard=True focus=True motorSeparate=True");
            }

            var witness = new MapPilotInputWitness();
            AddChild(witness);
            double angle = _sim.RigidBody.Angle;
            await Down(left);
            await Frames(22);
            Need(_sim.TurnAxis > 0 && MathUtil.AngleDifference(angle, _sim.RigidBody.Angle) > 0,
                "el mando izquierdo no cambió la actitud real");
            await Release(left);
            Need(_sim.TurnAxis == 0 && _throttle == 0 && !EngineOn(), "soltar dejó el giro o encendió el motor");

            await Down(right);
            await Frames(8);
            Need(_sim.TurnAxis < 0, "el mando derecho no aplica el giro opuesto");
            tree.Root.EmitSignal(Window.SignalName.FocusExited);
            await Frames();
            Need(_sim.TurnAxis == 0 && right.Disabled && status.Visible, "perder foco no liberó el mando");
            await Release(right);
            tree.Root.EmitSignal(Window.SignalName.FocusEntered);
            await Frames();
            Need(!right.Disabled && _sim.TurnAxis == 0, "volver al foco reanudó una orden vieja");

            await Down(right);
            await Frames(6);
            Need(_sim.TurnAxis < 0, "faltó gesto antes de probar liberación exterior");
            Vector2 outside = size / 2;
            await Move(outside);
            SendMouse(outside, false);
            await Frames();
            Need(_sim.TurnAxis == 0 && witness.Unhandled == 0, "salir del panel propagó el clic o dejó el giro");

            await Down(more);
            await Frames(24);
            await Release(more);
            double preset = _throttle;
            Need(preset > 0 && !EngineOn() && motor.Disabled && Warp.Index == 0,
                "subir acelerador encendió el motor, alteró el reloj o habilitó el encendido con empuje");
            await Click(clockMore);
            Need(_sim.Warp.Index == 1 && Math.Abs(_throttle - preset) < 1e-8 && !EngineOn(),
                "el botón de reloj cambió el acelerador del motor");
            await Click(clockLess);
            Need(_sim.Warp.Index == 0 && Math.Abs(_throttle - preset) < 1e-8, "bajar el reloj tocó el acelerador");
            await Down(less);
            await Frames(85);
            await Release(less);
            Need(_throttle == 0 && !motor.Disabled && !EngineOn(), "bajar a cero no desbloqueó el control explícito");
            await Click(motor);
            Need(futureEngines.All(p => !p.EngineOn), "el panel encendió un motor de una etapa futura");
            if (MapFlightControls.LeverSkin)
            {
                Need(motor.Icon is not null && motor.Icon != idleActionIcon && stateIcon?.Texture is { } liveStateIcon
                    && liveStateIcon != idleStateIcon && motor.Icon != liveStateIcon
                    && motorReading?.Text == (english ? "Engine on" : "Motor encendido"),
                    "Los pictogramas de corte y de motor encendido no son estados distintos");
                GD.Print("MAPFLIGHTLEVER OK calibration=True powerOff=True powerOn=True iconsDistinct=True");
            }
            Need(EngineOn() && _sim.Throttle == 0 && motor.Text == (english ? "Switch engine off" : "Apagar motor")
                && motor.TooltipText.Contains(english ? "Engine on" : "Motor encendido", StringComparison.Ordinal),
                "el motor no se encendió explícitamente a cero o no explica estado/acción");
            double fuel0 = _vessel.FuelMass;
            await Down(more);
            await Frames(17);
            await Release(more);
            Need(_sim.Throttle > 0 && _vessel.FuelMass < fuel0 && ReferenceEquals(_sim, flight) && _renderer.MapMode,
                "no se observó empuje y consumo reales desde el mapa");
            await Capture("empuje");
            double retained = _throttle;
            await Down(left);
            await Frames();
            await KeyPress(Key.Escape);
            Need(_paused && _sim.TurnAxis == 0 && _throttle == retained && left.Disabled,
                "pausar no soltó el giro o alteró el acelerador retenido");
            await Release(left);
            await KeyPress(Key.Escape);
            Need(!_paused && _sim.TurnAxis == 0 && _throttle == retained, "reanudar el mapa reaplicó una orden");
            await Down(less);
            await Frames(85);
            await Release(less);
            await Click(motor);
            Need(futureEngines.All(p => !p.EngineOn), "el panel encendió un motor de una etapa futura");
            Need(!EngineOn() && _throttle == 0, "apagar el motor no siguió la orden explícita");

            for (int step = 0; step < 7 && _sim.Warp.IsPhysicsMode; step++)
                await Click(clockMore);
            Need(!_sim.Warp.IsPhysicsMode && left.Disabled && more.Disabled && motor.Disabled
                && status.Text.Contains(english ? "rails" : "rieles", StringComparison.OrdinalIgnoreCase),
                "en rieles el mapa ofrece pilotaje o no explica por qué");
            int railIndex = _sim.Warp.Index;
            await Click(left);
            Need(_sim.Warp.Index == railIndex && _throttle == 0 && _sim.TurnAxis == 0 && !EngineOn(),
                "un mando en rieles cambió modo, giro o motor");
            await Capture("rieles");
            await Click(realTime);
            Need(_sim.Warp.Index == 0 && !left.Disabled, "Tiempo real no recuperó los mandos explícitamente");

            // Modo activo de control: prepara un piloto estándar en espera
            // para probar el bloqueo por ratón, sin cambiar sus condiciones.
            var fixturePilot = new AscentGuidance { TargetAltitude = 1_000_000 };
            _guidance = fixturePilot;
            _hud.Guidance = fixturePilot;
            await Frames();
            Need(left.Disabled && more.Disabled && motor.Disabled
                && status.Text.Contains(english ? "Autopilot" : "piloto automático", StringComparison.OrdinalIgnoreCase),
                "el piloto activo no bloqueó y explicó los mandos");
            await Click(left);
            Need(ReferenceEquals(_guidance, fixturePilot) && Warp.Index == 0,
                "el mando bloqueado canceló el piloto o cambió el reloj");
            _guidance = null;
            _hud.Guidance = null;
            await Frames();

            await Click(options);
            var system = Find<Button>("MapSwitchView");
            await Click(system);
            var systemCard = Find<Control>("SystemSelection");
            Need(_renderer.SystemView && !_renderer.MapMode && left.Disabled && !fold.IsVisibleInTree()
                && systemCard.IsVisibleInTree() && MapPilotReservedSpace is null && _sim.TurnAxis == 0,
                $"la tira de pilotaje no se ocultó sin tapar la carta del sistema: sistema={_renderer.SystemView} mapa={_renderer.MapMode} bloqueado={left.Disabled} tira={fold.IsVisibleInTree()} carta={systemCard.IsVisibleInTree()} reserva={MapPilotReservedSpace.HasValue} giro={_sim.TurnAxis}");
            await Click(system);
            if (!left.IsVisibleInTree()) await Click(fold);
            Need(_renderer.MapMode && !_renderer.SystemView && !left.Disabled, "no se recuperó el mapa orbital");
            var close = Find<Button>("MapClose");
            await Down(left);
            await Frames();
            await KeyPress(FixedKey(KeyBindings.Fixed.Map));
            await Release(left);
            Need(!_renderer.MapMode && !fold.IsVisibleInTree() && _sim.TurnAxis == 0
                && ReferenceEquals(_sim, flight) && ReferenceEquals(_target, target) && ReferenceEquals(_node, node),
                "cerrar vista dejó órdenes, sustituyó la nave o cambió objetivo/nodo");
            await KeyPress(FixedKey(KeyBindings.Fixed.Map));
            Need(close.IsVisibleInTree() && !left.IsVisibleInTree() && !EngineOn(),
                "reabrir no empieza plegado o prende el motor");
            var compact = new Vector2I(960, 540);
            tree.Root.ContentScaleSize = compact;
            tree.Root.Size = compact;
            await Frames(12);
            Need(GetViewport().GetVisibleRect().Size == new Vector2(compact.X, compact.Y),
                "la ventana compacta no alcanzó 960x540");
            await Click(fold);
            Need(MapPilotReservedSpace is { } compactRect && GetViewport().GetVisibleRect().Encloses(compactRect)
                && !compactRect.HasPoint(new Vector2(480, 270)),
                "el panel se recorta o cubre la nave a 960x540");
            if (MapFlightControls.AtlasSkin)
            {
                GD.Print($"MAPFLIGHTATLAS960 OK gap={VerifySeparated():F1} turnPair=True separateControls=True");
                ReportDeckGeometry("960");
            }
            await Down(right);
            await Frames(8);
            Need(_sim.TurnAxis < 0 && !EngineOn(), "el giro a 960x540 no responde o prende el motor");
            await Release(right);
            Need(_sim.TurnAxis == 0, "la ventana compacta dejó un giro activo");
            await Capture("compacto-960", compact);
            await Click(fold);
            GD.Print("MAPFLIGHTCOMPACT OK 960x540 mouse=True");
            var narrow = new Vector2I(480, 540);
            tree.Root.ContentScaleSize = narrow;
            tree.Root.Size = narrow;
            await Frames(12);
            Need(GetViewport().GetVisibleRect().Size == new Vector2(narrow.X, narrow.Y),
                "la ventana estrecha no alcanzó el tamaño pedido");
            await Click(fold);
            Need(MapPilotReservedSpace is { } narrowRect && GetViewport().GetVisibleRect().Encloses(narrowRect)
                && !narrowRect.HasPoint(new Vector2(narrow.X / 2f, narrow.Y / 2f))
                && !SameRow(fold, motor) && left.Size.X >= 44 && left.Size.Y >= 36 && more.Size.Y >= 36,
                "la salida estrecha recorta el panel, cubre la nave o encoge un mando");
            if (MapFlightControls.AtlasSkin)
            {
                float gap = VerifySeparated();
                GD.Print($"MAPFLIGHTATLAS480 OK gap={gap:F1} turnPair=True separateControls=True");
                ReportDeckGeometry("480");
            }
            if (MapFlightControls.LeverSkin)
            {
                var railControl = Find<MapPilotThrottleTrack>("MapPilotThrottleTrack");
                var rail = railControl.GetGlobalRect();
                var pct = Find<Label>("MapPilotThrottle");
                var panel = MapPilotReservedSpace!.Value;
                Need(motorReading is not null && stateIcon is not null && panel.Encloses(rail)
                    && panel.Encloses(motorReading.GetGlobalRect()) && panel.Encloses(motor.GetGlobalRect())
                    && panel.Encloses(stateIcon.GetGlobalRect()) && Fits(motorReading)
                    && !motor.GetGlobalRect().Intersects(motorReading.GetGlobalRect()),
                    "La lectura, el icono o el mando de motor se recortan en 480");
                Vector2 zero = rail.Position + new Vector2(railControl.PointX(0), railControl.RailY);
                Vector2 full = rail.Position + new Vector2(railControl.PointX(1), railControl.RailY);
                int clockBefore = Warp.Index;
                await Move(zero);
                SendMouse(zero, true);
                await Frames();
                await Move(full);
                SendMouse(full, false);
                await Frames();
                Need(_throttle >= .995 && pct.Text.Contains("100", StringComparison.Ordinal) && Fits(pct)
                    && !EngineOn() && Warp.Index == clockBefore && motor.Disabled,
                    "La palanca o el porcentaje de 100 % no caben o afectan al reloj o al motor en 480");
                await Capture("estrecho-100", narrow);
                await Move(full);
                SendMouse(full, true);
                await Frames();
                await Move(zero);
                SendMouse(zero, false);
                await Frames();
                Need(_throttle <= .005 && !EngineOn() && Warp.Index == clockBefore,
                    "La palanca estrecha no regresa a cero independientemente del motor y el reloj");
                GD.Print("MAPFLIGHTLEVER480 OK rail=True percentage=True state=True noOverflow=True");
            }
            await Down(right);
            await Frames(8);
            Need(_sim.TurnAxis < 0 && !EngineOn(), "el giro estrecho no responde o prende el motor");
            await Release(right);
            Need(_sim.TurnAxis == 0, "la ventana estrecha dejó un giro activo");
            await Capture("estrecho", narrow);
            GD.Print("MAPFLIGHTSTRIP OK oneRow=True narrow=480x540 narrowMouse=True targets=True");
            GD.Print($"MAPFLIGHTCONTROL OK {expected.X}x{expected.Y} lang={(english ? "en" : "es")} sameShip=True mouse=True turn=True throttle=True motorZeroGuard=True clockSeparate=True focusRelease=True pauseRelease=True railsLock=True autopilotLock=True systemLock=True noClickThrough=True");
            tree.Quit(0);

            void ReportDeckGeometry(string phase)
            {
                string R(Control control)
                {
                    var r = control.GetGlobalRect();
                    return FormattableString.Invariant($"{r.Position.X:F2},{r.Position.Y:F2},{r.Size.X:F2},{r.Size.Y:F2}");
                }
                GD.Print($"MAPFLIGHTDECK {phase} izquierda={R(left)} derecha={R(right)} palanca={R(Find<MapPilotThrottleTrack>("MapPilotThrottleTrack"))} motor={R(motor)}");
            }

            float VerifySeparated()
            {
                Rect2 l = left.GetGlobalRect(), r = right.GetGlobalRect();
                var instrument = Find<Label>("MapPilotHeading").GetGlobalRect();
                var power = ((Control)more.GetParent()).GetGlobalRect();
                var turn = ((Control)left.GetParent()).GetGlobalRect();
                float gap = r.Position.X - l.End.X;
                Need(gap >= 2 && gap <= 6 && l.Size.X >= 46 && r.Size.X >= 46 && SameRow(left, right)
                    && instrument.End.X <= l.Position.X && !turn.Intersects(power)
                    && !l.Intersects(r) && less.Text == "−" && more.Text == "+"
                    && !string.IsNullOrWhiteSpace(left.AccessibilityName) && !string.IsNullOrWhiteSpace(right.AccessibilityName),
                    $"Las flechas de giro no están pegadas o se confunden con el acelerador: hueco {gap:F1}px.");
                return gap;
            }

            static bool Fits(Label label) => label.GetThemeFont("font")
                .GetStringSize(label.Text, fontSize: label.GetThemeFontSize("font_size")).X <= label.Size.X + .5f;

            static bool SameRow(Control a, Control b) =>
                Math.Abs(a.GetGlobalRect().GetCenter().Y - b.GetGlobalRect().GetCenter().Y) <= 1;

            bool EngineOn() => _vessel.Parts.Any(p => p.Attached && p.StageIndex == _vessel.ActiveStageIndex
                && p.IsEngine && !p.Definition.SolidFuel && p.EngineOn);
            T Find<T>(string name) where T : Control => _hud.FindChild(name, true, false) as T
                ?? throw new InvalidOperationException($"Control no encontrado: {name}");
            static void Need(bool condition, string message)
            {
                if (!condition) throw new InvalidOperationException(message);
            }
            async Task Frames(int count = 4)
            {
                for (int i = 0; i < count; i++) await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            }
            async Task KeyPress(Key key)
            {
                foreach (bool pressed in new[] { true, false })
                {
                    Input.ParseInputEvent(new InputEventKey { Keycode = key, Pressed = pressed });
                    Input.FlushBufferedEvents();
                    await Frames();
                }
            }
            async Task Move(Vector2 local)
            {
                var point = GetViewport().GetFinalTransform() * local;
                Input.ParseInputEvent(new InputEventMouseMotion { Position = point, GlobalPosition = point });
                Input.FlushBufferedEvents();
                await Frames(2);
            }
            void SendMouse(Vector2 local, bool pressed)
            {
                var point = GetViewport().GetFinalTransform() * local;
                Input.ParseInputEvent(new InputEventMouseButton
                { Position = point, GlobalPosition = point, ButtonIndex = MouseButton.Left, Pressed = pressed });
                Input.FlushBufferedEvents();
            }
            async Task Down(Control button)
            {
                Need(button.IsVisibleInTree() && GetViewport().GetVisibleRect().Encloses(button.GetGlobalRect()),
                    $"mando fuera de la vista: {button.Name} {button.GetGlobalRect()}");
                var point = button.GetGlobalRect().GetCenter();
                await Move(point);
                SendMouse(point, true);
                await Frames();
            }
            async Task Release(Control button)
            {
                var point = button.GetGlobalRect().GetCenter();
                SendMouse(point, false);
                await Frames();
            }
            async Task Click(Control button)
            {
                await Down(button);
                await Release(button);
            }
            async Task Capture(string name, Vector2I? captureSize = null)
            {
                if (string.IsNullOrWhiteSpace(directory)) return;
                await Frames();
                await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                var image = tree.Root.GetTexture().GetImage();
                var path = Path.Combine(directory, (english ? "1080-en-" : "720-es-") + name + ".png");
                Need(image is not null && image.GetSize() == (captureSize ?? expected) && image.SavePng(path) == Error.Ok,
                    "no se obtuvo una captura nativa de tamaño correcto");
            }
        }
        catch (Exception ex)
        {
            GD.PushError($"MAPFLIGHTCONTROL FAIL {ex.Message}");
            GetTree().Quit(1);
        }
    }
}

internal sealed partial class MapPilotInputWitness : Node
{
    internal int Unhandled { get; private set; }

    public override void _UnhandledInput(InputEvent input)
    {
        if (input is InputEventMouseButton { ButtonIndex: MouseButton.Left })
            Unhandled++;
    }
}
