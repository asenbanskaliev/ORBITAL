using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Career;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Editor
{
    // Reproducción del comportamiento vigente, no ampliación de la zona.
    private async void RunEditorLimitsAudit()
    {
        string previous = _designPath;
        string folder = Path.Combine(Path.GetTempPath(), "ors-limites-" + Guid.NewGuid().ToString("N"));
        bool success = false;
        try
        {
            Directory.CreateDirectory(folder);
            _designPath = Path.Combine(folder, "plano.json");
            var mode = OS.GetEnvironment("ORS_EDITOR_LIMITES_MODO");
            var physical = mode == "720" ? new Vector2I(1280, 720) : new Vector2I(1920, 1080);
            var expectedLogical = mode == "1080-logico" ? physical : new Vector2I(1280, 720);
            GetWindow().ContentScaleSize = expectedLogical;
            GetWindow().Size = physical;
            Localization.SetLanguage(Language.Spanish);
            _career = CareerRules.NewCareer();
            CareerRules.Award(_career, 10_000_000);
            foreach (var piece in PartCatalog.All) CareerRules.Buy(_career, piece.Id);
            _shop.Initialize(_career);
            await PauseFrames();
            Need(GetWindow().Size == physical && GetViewportRect().Size == (Vector2)expectedLogical,
                "No coincide la ventana real con su lienzo lógico.");
            var maxY = ToGrid(Vector2.Zero).Y;
            var top18 = ToScreen(0, 18).Y;
            var top19 = ToScreen(0, 19).Y;
            var top26 = ToScreen(0, GridTop).Y;
            GD.Print(FormattableString.Invariant(
                $"LIMITE geometria fisica={physical.X}x{physical.Y} logica={expectedLogical.X}x{expectedLogical.Y} escalaY={GetViewport().GetFinalTransform().Y.Y:F3} maxYVisible={maxY:F3} y18px={top18:F2} y19px={top19:F2} bordeNominalPx={top26:F2}"));
            Need(mode == "1080-logico" ? top26 > 0 : top18 > 0 && top19 < 0 && top26 < 0,
                "La proyección no reproduce el alcance esperado.");

            ResetLimitsFixture();
            ClickAt(6.25, 4.25);
            Need(_vessel.Parts.Count == 0, "Clic exterior derecho aceptado.");
            ClickAt(-6.25, 4.25);
            Need(_vessel.Parts.Count == 0, "Clic exterior izquierdo aceptado.");
            ClickAt(0.25, -2.25);
            Need(_vessel.Parts.Count == 0, "Clic por debajo de Y=-2 aceptado.");
            ClickAt(-5.75, 4.25);
            Need(_vessel.Parts.Count == 1 && GridRect.Of(_vessel.Parts.Single()).MinX == -6, "Primer ancla izquierda no alcanzable.");
            ResetLimitsFixture();
            ClickAt(5.25, 4.25);
            Need(_vessel.Parts.Count == 1 && GridRect.Of(_vessel.Parts.Single()).MaxX == 9, "El clic axial no reprodujo el desborde del tanque 4×8.");
            GD.Print("LIMITE clic exteriorX=False exteriorY=False primeraIzquierda=-6 tanque4x8X=5..9");

            ResetLimitsFixture();
            await KeyInput(Key.R);
            ClickAt(5.25, 4.25);
            var turned = _vessel.Parts.Single();
            var tr = GridRect.Of(turned);
            Need(turned.Rotation == 1 && tr.MaxX == 13 && tr.MaxY - tr.MinY == 4,
                "El tanque girado no conserva ancla dentro y huella fuera.");
            ResetLimitsFixture();
            await KeyInput(Key.X);
            ClickAt(5.25, 4.25);
            var mirror = _vessel.Parts.Select(GridRect.Of).OrderBy(r => r.MinX).ToArray();
            Need(mirror.Length == 2 && mirror[0].MinX == -9 && mirror[1].MaxX == 9,
                "No se reprodujo el desborde de los dos reflejos.");
            GD.Print("LIMITE huellas giro90=5..13 espejo=-9..9");

            ResetLimitsFixture();
            int lastReachable = mode == "1080-logico" ? 25 : 18;
            if (mode == "1080-logico")
            {
                ClickAt(0.25, 26.1);
                Need(_vessel.Parts.Count == 0, "El clic visible Y>=26 debe seguir fuera de la regla.");
            }
            ClickAt(0.25, lastReachable + .05);
            var highRect = GridRect.Of(_vessel.Parts.Single());
            Need(highRect.MinY == lastReachable && highRect.MaxY == lastReachable + 8
                && ToScreen(0, highRect.MaxY).Y < 0,
                "El ancla visible y la parte recortada del tanque no se reprodujeron.");
            GD.Print($"LIMITE altura ancla={lastReachable} extremo={highRect.MaxY} recortado=True");
            await Capture("limite-superior");

            ResetLimitsFixture();
            ClickAt(-3.25, 3.25);
            MoveMouse(ToScreen(-2.75, 4.25));
            await KeyInput(Key.C, ctrl: true);
            Need(_groupClipboard?.Count == 1, "No se copió desde el puntero físico convertido a lienzo.");
            await KeyInput(Key.M);
            await KeyInput(Key.M);
            Need(_placementMode == DesignPlacementMode.Free, "No se activó Libre.");
            MoveMouse(ToScreen(2.75, 3.60));
            await KeyInput(Key.V, ctrl: true);
            var pasted = _vessel.Parts.Single(p => p.GridX > 0);
            var pastedRect = GridRect.Of(pasted);
            Need(pasted.GridX == 2 && pasted.GridY == 3 && pastedRect.MaxX == 6,
                "Libre no reprodujo el redondeo del pegado o su frontera inclusiva.");
            string boundary = VesselDesignStore.ToJson(_vessel);
            MoveMouse(ToScreen(3.25, 12.60));
            await KeyInput(Key.V, ctrl: true);
            Need(boundary == VesselDesignStore.ToJson(_vessel) && _notice == "Grupo fuera de la zona.",
                "Pegar con ancla dentro y huella fuera no se rechazó.");
            await Capture("pegado-rechazado");
            ClickAt(3.25, 12.60);
            var free = _vessel.Parts.Single(p => p.GridX > 3);
            Need(Math.Abs(free.GridX - 3.25) < .02 && Math.Abs(free.GridY - 12.60) < .02
                 && GridRect.Of(free).MaxX > 7,
                "El clic Libre no conservó la fracción ni reprodujo el desborde.");
            GD.Print("LIMITE libre clicFraccion=True pegarFraccion=False bordeExacto=True pegarDesborde=False");
            await Capture("clic-libre-desborda");
 
            // Documento deliberadamente fuera de la zona del editor, pero válido
            // para el servicio de diseños. No se toca el perfil del jugador.
            ResetLimitsFixture();
            _vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 29);
            _vessel.AddPart(PartCatalog.Require("tank_4x8"), 0, 21);
            _vessel.AddPart(PartCatalog.Require("engine_hawk"), 0, 19);
            UpdateStatus(allowTutorialRecord: false);
            var external = VesselDesignStore.ToJson(_vessel);
            await KeyInput(Key.F5);
            Need(File.Exists(_designPath) && VesselDesignStore.ToJson(VesselDesignStore.LoadFile(_designPath)) == external,
                "El guardado no conservó la huella fuera del editor.");
            ResetLimitsFixture();
            await KeyInput(Key.F9);
            Need(external == VesselDesignStore.ToJson(_vessel), "F9 recortó o rechazó el plano externo.");
            var library = Path.Combine(folder, "biblioteca");
            var imported = NamedVesselDesignStore.Import(library, _designPath);
            Need(VesselDesignStore.ToJson(NamedVesselDesignStore.OpenCopy(library, imported.Id)) == external,
                "El importador de planos no conservó el plano fuera de límites.");
            GD.Print("LIMITE archivos f5=True f9=True servicioImportar=True cotaMaxY=31 conservaCoordenadas=True");
            await Capture("plano-fuera");
            GD.Print($"LIMITECONSTRUCCION OK modo={mode} clic=True giro=True espejo=True libre=True guardado=True importador=True");
            success = true;
        }
        catch (Exception error)
        {
            GD.Print($"LIMITECONSTRUCCION FALLIDO {error}");
        }
        finally
        {
            _designPath = previous;
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
            GetTree().Quit(success ? 0 : 1);
        }

        void ClickAt(double x, double y)
        {
            var point = ToScreen(x, y);
            Need(GetViewportRect().HasPoint(point), FormattableString.Invariant($"El banco no inyecta clic fuera del viewport: {x:F2},{y:F2}."));
            Click(point);
        }
        void ResetLimitsFixture()
        {
            _vessel = new Vessel("Banco de límites");
            _designHistory.Clear();
            _groupClipboard = null;
            RefreshGroupSelection();
            _rotation = 0;
            _symmetry = false;
            _placementMode = DesignPlacementMode.Grid;
            RefreshPlacementMode();
            _selected = PartCatalog.Require("tank_4x8");
            UpdateStatus(allowTutorialRecord: false);
            QueueRedraw();
        }
        async Task KeyInput(Key key, bool ctrl = false)
        {
            foreach (bool down in new[] { true, false })
            {
                Input.ParseInputEvent(new InputEventKey { Keycode = key, CtrlPressed = ctrl, Pressed = down });
                Input.FlushBufferedEvents();
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            }
        }
        async Task PauseFrames()
        {
            for (int i = 0; i < 10; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        async Task Capture(string title)
        {
            var output = OS.GetEnvironment("ORS_EDITOR_LIMITES_CAPTURAS");
            Need(!string.IsNullOrWhiteSpace(output), "Falta carpeta de evidencia.");
            await PauseFrames();
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            using var png = GetViewport().GetTexture().GetImage();
            Need(!png.IsEmpty() && png.GetSize() == GetWindow().Size && png.SavePng(Path.Combine(output, title + ".png")) == Error.Ok,
                "No se pudo capturar el editor en su raster físico.");
        }
        static void Need(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    }
}
