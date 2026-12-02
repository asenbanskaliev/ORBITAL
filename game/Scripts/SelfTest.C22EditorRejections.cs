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

public partial class Menu
{
    private async void RunC22EditorRejections()
    {
        SceneTree tree = GetTree();
        try
        {
            Editor.C22ValidateProfile(fresh: true);
            string profile = System.Environment.GetEnvironmentVariable("ORS_CI_C22_PROFILE")!;
            string? mode = System.Environment.GetEnvironmentVariable("ORS_CI_C22_EDITOR_CASE");
            C22RequireReopen(mode is "structure" or "locked", "Caso del editor invalido");
            C22RequireReopen(Main.C22ProfileSnapshot(profile).Length == 0,
                "El caso del editor requiere un perfil nuevo");

            // N3 solamente: un plano legitimo, pero de una carrera diferente.
            // Se prepara en disco; _Ready del editor lo lee como al jugador.
            if (mode == "locked")
            {
                var fixture = new Vessel("Plano externo");
                fixture.AddPart(PartCatalog.Require("engine_hawk"), 0, -1);
                fixture.AddPart(PartCatalog.Require("tank_1x2"), 0, 1);
                fixture.AddPart(PartCatalog.Require("capsule_small"), 0, 3);
                C22RequireReopen(fixture.Validate().IsValid, "El plano N3 debe ser estructuralmente valido");
                VesselDesignStore.Save(fixture, GameFlow.DesignPath);
            }

            string[] before = Main.C22ProfileSnapshot(profile);
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            C22ClickMenuButton("menu.continue");
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            C22RequireReopen(tree.CurrentScene == this && _status.Text == Localization.Get("menu.noSave"),
                "Continuar sin partida no mostro el aviso real");
            var build = _texts.Single(entry => entry.Key == "menu.build").Control;
            var column = (Control)build.GetParent();
            Rect2 status = SelfTest.OccupiedRect(_status);
            Rect2 buttons = SelfTest.OccupiedRect(column);
            int gap = SelfTest.Measure(status.Position.Y - (buttons.Position.Y + buttons.Size.Y));
            C22RequireReopen(gap >= 16 && !status.Intersects(buttons),
                $"El aviso quedo a {gap}px del menu");
            C22ClickMenuButton("menu.build");
            for (int frames = 0; frames < 180 && tree.CurrentScene is not Editor; frames++)
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);

            C22RequireReopen(tree.CurrentScene is Editor editor && editor.SceneFilePath == "res://Scenes/Editor.tscn"
                && before.SequenceEqual(Main.C22ProfileSnapshot(profile)),
                "Construir no entro por la escena real o escribio archivos");
            GD.Print($"C22EDITGATETST MENU C0 OK mode={mode} gap={gap} files={before.Length}");
            await ((Editor)tree.CurrentScene!).C22ExerciseRejections(tree, mode!, profile, before);
            tree.Quit(0);
        }
        catch (Exception error)
        {
            GD.PrintErr("C22BUILDTST FAILED editor rejection: " + error.Message);
            tree.Quit(1);
        }
    }
}

public partial class Editor
{
    internal async Task C22ExerciseRejections(SceneTree tree, string mode, string profile, string[] before)
    {
        if (mode == "locked")
        {
            const string locked = "engine_hawk";
            C22Assert(_vessel.Validate().IsValid && _vessel.Parts.Count == 3
                && _vessel.Parts.Any(part => part.Definition.Id == locked)
                && !CareerRules.IsUnlocked(_career, locked),
                "El editor no leyo el plano valido con el motor bloqueado");
            await C22ExpectLaunchRejection(tree, profile, before);
            C22Assert(_notice.Contains(locked, StringComparison.Ordinal)
                && _notice.Contains("no está desbloqueada", StringComparison.Ordinal)
                && _status.Text.Contains(_notice, StringComparison.Ordinal),
                $"El rechazo no identifica la pieza bloqueada: {_notice}");
            GD.Print($"C22EDITGATETST LOCKED OK id={locked} notice={_notice}");
            return;
        }

        C22Assert(_vessel.Parts.Count == 0, "El editor N2 no arranco vacio");
        if (_symmetry)
            C22Key(Key.X);
        C22Assert(!_symmetry, "La simetria debe quedar desactivada");
        await C22PlaceByInput(tree, "engine_kolibri", 0, 0, 1);
        await C22PlaceByInput(tree, "capsule_small", 0, 1, 2);
        // Primero una pieza aislada, sin ningun solapamiento.
        await C22PlaceByInput(tree, "tank_1x2", 4, 1, 3);
        StructureReport disconnected = _vessel.Validate();
        C22Assert(disconnected.DisconnectedPartIds.Count == 1
            && disconnected.OverlappingPairs.Count == 0, "El montaje no aislo una sola pieza");
        await C22ExpectLaunchRejection(tree, profile, before);
        string disconnectedNotice = string.Format(Localization.Get("editor.structure.disconnected"), 1);
        C22Assert(_status.Text.Contains(disconnectedNotice, StringComparison.Ordinal),
            $"El editor no mostro la pieza desconectada: {_status.Text}");
        GD.Print($"C22EDITGATETST DISCONNECTED OK notice={disconnectedNotice}");

        C22Key(Key.Delete);
        C22Assert(_vessel.Parts.Count == 0, "Delete no limpio el plano");
        await C22PlaceByInput(tree, "engine_kolibri", 0, 0, 1);
        await C22PlaceByInput(tree, "capsule_small", 0, 1, 2);
        // El editor permite colocar la segunda pieza en la misma celda;
        // Enter debe rechazar el plano real que queda en pantalla.
        await C22PlaceByInput(tree, "engine_kolibri", 0, 0, 3);
        StructureReport overlap = _vessel.Validate();
        C22Assert(overlap.OverlappingPairs.Count == 1 && overlap.DisconnectedPartIds.Count == 0,
            "El montaje no genero exactamente un solapamiento conectado");
        await C22ExpectLaunchRejection(tree, profile, before);
        string overlapNotice = string.Format(Localization.Get("editor.structure.overlap"), 1);
        C22Assert(_status.Text.Contains(overlapNotice, StringComparison.Ordinal),
            $"El editor no mostro el solapamiento: {_status.Text}");
        GD.Print($"C22EDITGATETST OVERLAP OK notice={overlapNotice}");
    }

    private async Task C22ExpectLaunchRejection(SceneTree tree, string profile, string[] before)
    {
        // Verificar que Enter llega al editor; quedar en la escena por un
        // evento ignorado no seria evidencia de rechazo.
        _c22ObservedEnter = 0;
        double funds = _career.Funds;
        C22Key(Key.Enter);
        for (int frames = 0; frames < 4; frames++)
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        C22Assert(tree.CurrentScene == this && _c22ObservedEnter == 1
            && GameFlow.PendingVessel is null && funds == _career.Funds
            && before.SequenceEqual(Main.C22ProfileSnapshot(profile)),
            "Enter no llego, lanzo un vuelo, cobro o escribio el perfil");
    }
}
