using System;
using System.IO;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Orbital;
using Ors.Core.Physics;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Main
{
    private async Task AuditMapObjectives()
    {
        var tree = GetTree();
        string mode = System.Environment.GetEnvironmentVariable("ORS_QA_MAP_OBJECTIVES") ?? "720es";
        string output = System.Environment.GetEnvironmentVariable("ORS_QA_MAP_OBJECTIVES_OUT")
            ?? throw new InvalidOperationException("Falta directorio de capturas.");
        bool es = mode != "1080en";
        Vector2I size = mode switch
        {
            "480es" => new(480, 540), "960es" => new(960, 540), "1080en" => new(1920, 1080), _ => new(1280, 720)
        };
        Localization.SetLanguage(es ? Language.Spanish : Language.English);
        tree.Root.ContentScaleSize = size;
        tree.Root.Size = size;
        tree.Root.GrabFocus();
        SetProcess(false);
        _sim.SetOrbit(200_000);
        await Frames();
        await Click(Find<Button>("FlightOpenMap"));

        var notice = Find<Button>("MapObjectiveNotice");
        var menu = Find<Control>("MapMenu");
        var options = Find<Button>("MapOptions");
        var unread = Find<Control>("MapObjectiveUnread");
        var objective = Find<Button>("MapObjectives");
        var card = Find<Control>("MapObjectivesCard");
        var back = Find<Button>("MapObjectivesBack");
        var flight = _sim;
        var body = _sim.CurrentBody;
        double time = _sim.Time;
        string done = es ? "Desafío: Poner una nave en órbita. Completado." : "Challenge: Put a vessel in orbit. Completed.";
        string next = es ? "Desafío: llegar a la Luna. Paso 1: entra en su zona de influencia."
            : "Challenge: Reach the Moon. Step 1: enter its sphere of influence.";
        string alert = es ? "Alarma de prueba: daño en la nave." : "Test alarm: vessel damage.";
        if (mode == "720legacy")
        {
            PutShipOnSlot();
            await Frames();
            _hud.ShowChallengeProgress(done, next, done + " " + next, orbital: true);
            await Click(options);
            Need(menu.Visible && _hud.MessageText == done + " " + next && !unread.Visible,
                "El control anterior no muestra la línea amarilla concatenada en el mismo escenario.");
            await Capture("marca-con-menu");
            GD.Print("MAPOBJECTIVES LEGACY 720es sameFixture=True concatenated=True");
            tree.Quit(0);
            return;
        }

        _hud.ShowMessage(alert);
        _hud.ShowChallengeProgress(done, next, done + " " + next, orbital: true);
        await Frames();
        Need(_hud.MessageText == alert && !notice.Visible && unread.Visible && !card.Visible,
            "El progreso tapó un aviso operativo o abrió detalles solo.");
        _hud.ShowMessage("");
        _renderer.Zoom = .5;
        _renderer.QueueRedraw();
        await Frames();
        Need(notice.Visible == (size.X >= 720) && unread.Visible && _hud.MessageText.Length == 0,
            "El aviso no se limita al hueco libre o la línea larga reapareció.");
        if (notice.Visible) await Capture("aviso-breve");

        // Mismo mapa pero con una órbita y la nave pasando por la ranura breve.
        // Se ajustan los datos del banco; el mapa decide por el trazado real.
        PutShipOnSlot();
        await Frames();
        Need(!_renderer.MapObjectiveSlotClear(notice.GetGlobalRect(), size) && !notice.Visible && unread.Visible,
            "El aviso breve se dibujó sobre la órbita o la nave.");
        await Click(options);
        Need(menu.Visible && objective.IsVisibleInTree() && !notice.Visible
            && options.Text == (es ? "⋯ Mapa" : "⋯ Map") && options.AccessibilityName == (es ? "Mapa" : "Map")
            && options.AccessibilityDescription.Contains(objective.Text, StringComparison.OrdinalIgnoreCase),
            "No se puede consultar el detalle cuando queda sólo la marca.");
        await Capture("marca-con-menu");
        await Click(objective);
        Need(card.Visible && !menu.Visible && !unread.Visible && back.HasFocus()
            && Find<Label>("MapObjectivesMilestone").Text == done && Find<Label>("MapObjectivesNext").Text == next,
            $"El detalle no separa hito y siguiente objetivo o perdió el foco: tarjeta={card.Visible} menú={menu.Visible} novedad={unread.Visible} foco={back.HasFocus()} hito={Find<Label>("MapObjectivesMilestone").Text} siguiente={Find<Label>("MapObjectivesNext").Text}");
        Need(GetViewport().GetVisibleRect().Encloses(card.GetGlobalRect())
            && !card.GetGlobalRect().Intersects(options.GetGlobalRect())
            && !card.GetGlobalRect().Intersects(Find<Button>("MapClose").GetGlobalRect())
            && !card.GetGlobalRect().Intersects(Find<Button>("MapRealTime").GetGlobalRect())
            && ReferenceEquals(flight, _sim) && time == _sim.Time && body == _sim.CurrentBody,
            "La tarjeta tapa mandos o cambia el vuelo.");
        // Desactivar Main mantiene el vuelo y la foto comparables; el HUD
        // debe solicitar por sí mismo el repintado al reservar la tarjeta.
        await Capture("objetivos-separados");
        Need(System.Linq.Enumerable.All(_renderer.MapLabels, label => !label.Rect.Grow(3).Intersects(card.GetGlobalRect())),
            "La tarjeta de objetivos no recolocó un rótulo de la nave o del mapa.");
        GD.Print($"MAPOBJECTIVES LABELS {mode} card=True noOverlap=True");
        foreach (bool pressed in new[] { true, false })
        {
            Input.ParseInputEvent(new InputEventKey { Keycode = Key.Enter, Pressed = pressed });
            Input.FlushBufferedEvents();
            await Frames();
        }
        Need(!card.Visible && menu.Visible && objective.HasFocus(), "Enter no volvió al menú con foco en Objetivos.");
        await Click(options);
        Need(!menu.Visible && !card.Visible && !unread.Visible && !notice.Visible,
            "Cerrar el menú reabrió el aviso leído o dejó la tarjeta.");
        GD.Print($"MAPOBJECTIVES OK {mode} size={size.X}x{size.Y} double=True marker=True orbit=True zoom=True menu=True mouse=True keyboard=True alert=True flightUnchanged=True");
        tree.Quit(0);

        void PutShipOnSlot()
        {
            Vector2 point = notice.GetGlobalRect().GetCenter();
            Vector2 center = (Vector2)size * .5f;
            // En el mapa +Y del mundo se proyecta a derecha y +X arriba.
            double radialAngle = Math.Atan2(point.X - center.X, center.Y - point.Y);
            var orbit = ConicOrbit.Circular(body.Radius + 200_000, body.Mass, time, radialAngle);
            _sim.RestoreState(time, orbit.PositionAt(time), orbit.VelocityAt(time), 0, FlightMode.Physics, 0);
            _renderer.Zoom = 1;
            double projectedRadius = _renderer.MapPointFor(size, orbit.PositionAt(time)).DistanceTo(center);
            _renderer.Zoom = center.DistanceTo(point) / projectedRadius;
            Need(_renderer.MapPointFor(size, _sim.RigidBody.Position).DistanceTo(point) < 1,
                "La nave del banco no cayó sobre la ranura superior.");
            _renderer.QueueRedraw();
        }

        T Find<T>(string name) where T : Control => _hud.FindChild(name, true, false) as T
            ?? throw new InvalidOperationException($"Control no encontrado: {name}");
        static void Need(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
        async Task Frames() { for (int i = 0; i < 6; i++) await ToSignal(tree, SceneTree.SignalName.ProcessFrame); }
        async Task Click(Button button)
        {
            Need(button.IsVisibleInTree() && !button.Disabled, "Control no pulsable: " + button.Name);
            Vector2 point = GetViewport().GetFinalTransform() * button.GetGlobalRect().GetCenter();
            foreach (bool pressed in new[] { true, false })
            {
                Input.ParseInputEvent(new InputEventMouseButton
                    { ButtonIndex = MouseButton.Left, Pressed = pressed, Position = point, GlobalPosition = point });
                Input.FlushBufferedEvents();
                await Frames();
            }
        }
        async Task Capture(string name)
        {
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            using var png = GetViewport().GetTexture().GetImage();
            Need(png.GetSize() == size && png.SavePng(Path.Combine(output, $"{mode}-{name}.png")) == Error.Ok,
                "No se guardó la captura real.");
        }
    }
}
