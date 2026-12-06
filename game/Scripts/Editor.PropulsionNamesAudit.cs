using System;
using System.Linq;
using Godot;
using Ors.Core.Career;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Text;
using Ors.Core.World;

namespace Ors.Game;

public partial class Editor
{
    private async void RunPropulsionNamesAudit()
    {
        try
        {
            bool english = System.Environment.GetEnvironmentVariable("ORS_EDITOR_ART_ENGLISH") == "1";
            Language language = english ? Language.English : Language.Spanish;
            var size = english ? new Vector2I(1920, 1080) : new Vector2I(1280, 720);
            GetWindow().ContentScaleSize = size;
            GetWindow().Size = size;
            Localization.SetLanguage(language);
            RefreshEditorPaletteLanguage();
            _onlyFavorites = false;
            _career = CareerRules.NewCareer();
            CareerRules.Award(_career, 10_000_000);
            const string plan = """
                {"Version":1,"Name":"Mi nave Hawk","Parts":[
                    {"DefinitionId":"capsule_small","GridX":0,"GridY":2},
                    {"DefinitionId":"engine_hawk","GridX":0,"GridY":0}]}
                """;
            const string flight = """
                {"Version":2,"BodyCodeName":"Earth","PositionX":7000000,"PositionY":0,"Mode":"Physics",
                 "Vessel":{"Name":"Mi nave Hawk","Parts":[
                    {"DefinitionId":"capsule_small","GridY":2},{"DefinitionId":"engine_hawk"}]}}
                """;
            _vessel = VesselDesignStore.FromJson(plan);
            var prior = SaveGameService.Load(flight, DefaultSolarSystem.Create());
            string original = VesselDesignStore.ToJson(_vessel);
            string originalFlight = SaveGameService.ToJson(SaveGameService.Capture(prior));
            Need(_vessel.Name == "Mi nave Hawk" && prior.Vessel.Name == "Mi nave Hawk"
                && _vessel.Parts[1].Definition.Id == "engine_hawk"
                && prior.Vessel.Parts[1].Definition.Id == "engine_hawk", "Falló la reapertura antigua.");
            string name = english ? "ORB-A120 · Medium ascent" : "ORB-A120 · Ascenso medio";
            Need(PartDisplayNames.InCurrentLanguage(prior.Vessel.Parts[1].Definition) == name,
                "El rótulo antiguo no se resolvió en el vuelo reabierto.");

            string fullCapsule = english ? "Small capsule" : "Cápsula pequeña";
            string compactCapsule = english ? "Capsule" : "Cápsula";
            _catalogSearch.Text = fullCapsule;
            RefreshEditorSearch();
            for (int i = 0; i < 10; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            var capsule = _editorPartLabels.Single(pair => pair.Value.Id == "capsule_small").Key;
            Rect2 capsuleRect = capsule.GetGlobalRect();
            Rect2 scrollRect = _paletteScroll.GetGlobalRect();
            Need(capsule.IsVisibleInTree() && capsule.Text == compactCapsule
                && capsule.TooltipText == fullCapsule && capsule.AccessibilityName == fullCapsule
                && Fits(capsule) && capsuleRect.Position.X >= scrollRect.Position.X - 0.5f
                && capsuleRect.End.X <= scrollRect.End.X + 0.5f,
                "La cápsula no cabe dentro del catálogo o pierde su nombre íntegro.");
            GD.Print($"PALETACAPSULA OK size={size.X}x{size.Y} nombreCompleto=True dentro=True");

            _catalogSearch.Text = "ORB";
            RefreshEditorSearch();
            for (int i = 0; i < 10; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            var labels = _editorPartLabels.Where(p => p.Key.Visible).ToArray();
            Need(GetWindow().Size == size && GetViewportRect().Size == (Vector2)size && labels.Length == 6
                && labels.All(pair => pair.Value.Category == PartCategory.Engine && pair.Key.Text.StartsWith("ORB-")
                    && pair.Key.TooltipText == PartDisplayNames.InCurrentLanguage(pair.Value)
                    && pair.Key.AccessibilityName == pair.Key.TooltipText
                    && Fits(pair.Key))
                && labels.Select(pair => pair.Key.Text.Split(' ')[0]).Order().SequenceEqual(
                    new[] { "ORB-A120", "ORB-D400", "ORB-I40", "ORB-M15", "ORB-S60", "ORB-V100" }),
                "El catálogo no muestra las seis familias legibles.");
            _paletteScroll.EnsureControlVisible(labels[^1].Key);
            MoveMouse(new Vector2(size.X - 12, size.Y - 12));
            using var catalogue = await CaptureEditorPieceArt("catalogo-orb");
            Need(catalogue.GetSize() == size, "La captura no tiene el tamaño esperado.");

            _catalogSearch.Text = "Hawk engine";
            RefreshEditorSearch();
            var matches = _editorPartLabels.Where(p => p.Key.Visible).ToArray();
            Need(matches.Length == 1 && matches[0].Value.Id == "engine_hawk",
                "La búsqueda histórica no llevó a la denominación nueva.");
            var sentinel = new Vessel("Centinela");
            GameFlow.PendingVessel = sentinel;
            double funds = _career.Funds;
            Need(_vessel.Validate().IsValid, "El plano histórico no es válido como montaje.");
            Launch();
            Need(ReferenceEquals(sentinel, GameFlow.PendingVessel) && funds == _career.Funds
                && _notice.Contains(name) && !_notice.Contains("engine_hawk"), "El aviso cambió de regla o filtró el ID.");
            matches[0].Key.EmitSignal(BaseButton.SignalName.Pressed);
            Need(_selected.Id == "engine_hawk" && _notice.Contains(name)
                && _career.Funds == funds - CareerRules.PriceOf("engine_hawk")
                && StatusText().Contains(name), "La compra y la ficha no usan el nombre esperado.");
            ToggleEditorDetails(false);
            using var detail = await CaptureEditorPieceArt("ficha-orb");
            Need(detail.GetSize() == size && GetViewportRect().Encloses(_editorDetails.GetGlobalRect()),
                "La ficha se recortó.");
            Need(original == VesselDesignStore.ToJson(_vessel)
                && originalFlight == SaveGameService.ToJson(SaveGameService.Capture(prior))
                && !original.Contains("ORB-A120") && !originalFlight.Contains("ORB-A120"),
                "El cambio de nombre alteró un guardado.");
            GD.Print($"ROTULOSPROPULSION OK size={size.X}x{size.Y} idioma={language} catalogo=6 alias=True compra=True aviso=True ficha=True plano=True vuelo=True");
            GetTree().Quit();
        }
        catch (Exception error)
        {
            GD.PushError($"ROTULOSPROPULSION FALLIDO: {error.Message}");
            GetTree().Quit(1);
        }

        static bool Fits(Button button)
        {
            float text = button.GetThemeFont("font").GetStringSize(button.Text,
                fontSize: button.GetThemeFontSize("font_size")).X;
            float margins = button.GetThemeStylebox("normal").GetMinimumSize().X;
            return text + margins + (button.Icon is null ? 0 : 20) <= button.Size.X + .5;
        }
        static void Need(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
