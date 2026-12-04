using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.World;

namespace Ors.Game;

public partial class Menu
{
    private async void RunWorldLabProbe()
    {
        SceneTree tree = GetTree();
        const string customCode = "lab_escama";
        const string json = """
            {"Version":1,"Name":"Mapa de prueba","Bodies":[
              {"Code":"lab_brasa","DisplayName":"Brasa","Radius":8500,"Gravity":4.2,"Color":"#f5a45c"},
              {"Code":"lab_escama","DisplayName":"Escama CI","Parent":"lab_brasa","Radius":720,"Gravity":0.4,"SemiMajorAxis":45000,"Color":"#83daff"}
            ]}
            """;
        try
        {
            Editor.C22ValidateProfile(fresh: true);
            int height = System.Environment.GetEnvironmentVariable("ORS_WORLDLAB_HEIGHT") == "1080" ? 1080 : 720;
            string evidence = System.Environment.GetEnvironmentVariable("ORS_WORLDLAB_EVIDENCE")!;
            string systemPath = GameFlow.SystemPath;
            C22RequireReopen(!File.Exists(systemPath) && !File.Exists(GameFlow.SavePath) &&
                !File.Exists(GameFlow.CareerPath), "perfil no limpio");
            // Ordinary world control is valid game data, not the lab paste.
            Directory.CreateDirectory(Path.GetDirectoryName(systemPath)!);
            string ordinary = SolarSystemLoader.ToJson(DefaultSolarSystem.Create());
            File.WriteAllText(systemPath, ordinary);
            tree.Root.ContentScaleSize = new Vector2I(height * 16 / 9, height);
            tree.Root.Size = tree.Root.ContentScaleSize;
            await Wait();
            C22ClickMenuButton("menu.worldLab");
            await Wait();
            var lab = FindChild("WorldLaboratory", true, false) as WorldLaboratory;
            C22RequireReopen(lab is not null && tree.CurrentScene == this, "el menú no abrió el laboratorio aislado");
            var input = Find<TextEdit>("WorldLabJson");
            var message = Find<Label>("WorldLabMessage");
            var scope = Find<Label>("WorldLabScope");
            C22RequireReopen(scope.IsVisibleInTree() && scope.Text.Contains("No es el sistema de carrera"),
                "la vista local no distingue carrera");
            input.Text = json.Replace("\"Name\":", "\"Path\":\"ignored-example.png\",\"Name\":");
            Click("WorldLabValidate");
            await Wait();
            C22RequireReopen(lab!.World is null && message.Text.Contains("No se aceptó"),
                "se aceptó una ruta externa o se dibujó un mapa inválido");
            Capture("rechazado");
            input.Text = json;
            Click("WorldLabValidate");
            await Wait();
            var model = lab.World;
            C22RequireReopen(model is not null && model.Find(customCode) is { } &&
                lab.Map.SystemView && lab.Map.LastBodyMarkers.Count == 2 &&
                lab.Map.LastBodyMarkers.Any(m => m.Body.CodeName == customCode && m.Radius > 0),
                "el renderizador real no dibujó el cuerpo local");
            Click("WorldLabBody1");
            await Wait();
            C22RequireReopen(lab.Selected?.CodeName == customCode && lab.Map.Target == lab.Selected &&
                Find<Label>("WorldLabSelected").Text.Contains("Escama CI"), "el mapa no seleccionó el cuerpo visible");
            Capture("seleccionado");
            input.Text = json.Replace("\"Parent\":\"lab_brasa\"", "\"Parent\":\"lab_ausente\"");
            Click("WorldLabValidate");
            await Wait();
            C22RequireReopen(ReferenceEquals(model, lab.World) && lab.Selected?.CodeName == customCode &&
                message.Text.Contains("mapa anterior") && File.ReadAllText(systemPath) == ordinary &&
                !File.Exists(GameFlow.SavePath) && !File.Exists(GameFlow.CareerPath),
                "un padre inválido sustituyó el mapa o tocó los archivos del juego");
            Click("WorldLabClose");
            await Wait();
            C22RequireReopen(FindChild("WorldLaboratory", true, false) is null && tree.CurrentScene == this,
                "el mapa local no devolvió el menú");
            C22ClickMenuButton("menu.quick");
            for (int frames = 0; frames < 180 && tree.CurrentScene is not Main; frames++)
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            C22RequireReopen(tree.CurrentScene is Main main && main.WorldLabOrdinaryUnaffected(customCode) &&
                File.ReadAllText(systemPath) == ordinary && !File.Exists(GameFlow.SavePath) && !File.Exists(GameFlow.CareerPath),
                "el arranque normal heredó el sistema local, escribió partida o cambió carrera");
            GD.Print($"WORLDLABTEST rendered=True custom_selected=True bad_rejected=True previous_kept=True normal_intact=True height={height}");
            tree.Quit();

            T Find<T>(string name) where T : Node => lab!.FindChild(name, true, false) as T
                ?? throw new InvalidOperationException("sin control " + name);
            void Click(string name)
            {
                var control = Find<Button>(name);
                C22RequireReopen(control.IsVisibleInTree() && !control.Disabled
                    && GetTree().Root.GetVisibleRect().Encloses(control.GetGlobalRect()), "control no visible: " + name);
                Vector2 pos = tree.Root.GetFinalTransform() * control.GetGlobalRect().GetCenter();
                foreach (bool pressed in new[] { true, false })
                    Input.ParseInputEvent(new InputEventMouseButton
                    {
                        Position = pos, GlobalPosition = pos, ButtonIndex = MouseButton.Left, Pressed = pressed,
                    });
                Input.FlushBufferedEvents();
            }
            async Task Wait()
            {
                for (int i = 0; i < 6; i++)
                    await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            }
            void Capture(string name)
            {
                var frame = tree.Root.GetTexture().GetImage();
                C22RequireReopen(frame is not null && frame.GetHeight() == height &&
                    frame.SavePng(Path.Combine(evidence, $"{height}p-{name}.png")) == Error.Ok, "captura incompleta");
            }
        }
        catch (Exception error)
        {
            GD.Print($"WORLDLABTEST FAILED {error.GetType().Name}: {error.Message}");
            tree.Quit(1);
        }
    }
}

public partial class Main
{
    internal bool WorldLabOrdinaryUnaffected(string customCode)
        => _system.Find("Earth") is not null && _system.Find(customCode) is null;
}
