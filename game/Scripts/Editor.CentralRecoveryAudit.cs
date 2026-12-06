using System;
using System.IO;
using System.Linq;
using Godot;
using Ors.Core.Career;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Editor
{
    private async void RunCentralRecoveryCatalogAudit()
    {
        try
        {
            string outDir = System.Environment.GetEnvironmentVariable("ORS_FX_EVIDENCE")
                ?? throw new InvalidOperationException("Falta la carpeta de evidencias del catálogo.");
            bool en = OS.GetEnvironment("ORS_FX_LARGE") == "1";
            Localization.SetLanguage(en ? Language.English : Language.Spanish);
            var view = en ? new Vector2I(1920, 1080) : new Vector2I(1280, 720);
            GetWindow().ContentScaleSize = GetWindow().Size = view;
            bool session = SelfTest.HasFlag("--recuperacion-sesion-test");
            if (session)
            {
                string profile = Path.Combine(outDir, "perfil-sesion");
                Check(Path.IsPathFullyQualified(outDir) && !Directory.Exists(profile),
                    "Hace falta una carpeta nueva y separada para el perfil del banco.");
                Directory.CreateDirectory(profile);
                GameFlow.UseUserDataDir(profile);
            }
            _careerPath = session ? GameFlow.CareerPath : Path.Combine(outDir, "carrera-aislada.json");
            _designPath = session ? GameFlow.DesignPath : Path.Combine(outDir, "borrador-control.json");
            _namedPlansDirectoryOverride = Path.Combine(outDir, "planos");
            _career = CareerRules.NewCareer();
            // El escudo es parte de la preparación del banco, no una compra acreditada.
            if (session && !CareerRules.IsUnlocked(_career, "heat_shield_2x1"))
                _career.UnlockedParts.Add("heat_shield_2x1");
            _vessel = new Vessel("Banco civil");
            _vessel.AddPart(PartCatalog.Require("capsule_small"), -1, 0);
            _vessel.AddPart(PartCatalog.Require("heat_shield_2x1"), -1, -1);
            double funds = _career.Funds;
            Button catalog = _editorPartLabels.Single(x => x.Value.Id == CentralRecoveryModule.Id).Key;
            for (int i = 0; i < 4; i++)
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            UpdateStatus();
            _paletteScroll.EnsureControlVisible(catalog);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            Check(_paletteScroll.GetGlobalRect().HasPoint(catalog.GetGlobalRect().GetCenter())
                && !CareerRules.IsUnlocked(_career, CentralRecoveryModule.Id), "Falta la entrada de catálogo bloqueada inicialmente.");
            Click(catalog.GetGlobalRect().GetCenter());
            int price = CareerRules.PriceOf(CentralRecoveryModule.Id);
            Check(_selected.Id == CentralRecoveryModule.Id && CareerRules.IsUnlocked(_career, CentralRecoveryModule.Id)
                && _career.Funds == funds - price && File.Exists(_careerPath), "La compra de catálogo no fue real o cobró otra cifra.");
            Click(catalog.GetGlobalRect().GetCenter());
            Check(_career.Funds == funds - price, "Volver a seleccionar cobró por segunda vez.");
            Click(ToScreen(.25, 2.25));
            Check(_vessel.Parts.Count == 2 && _notice.Contains(Localization.Get("editor.structure.centralRecovery"), StringComparison.Ordinal),
                "El editor aceptó un módulo lateral o no explicó el rechazo.");
            Click(ToScreen(-.75, 2.25));
            Check(_vessel.Validate().IsValid && _vessel.Parts.Count == 3
                && _vessel.Parts.Count(p => p.Definition.Id == CentralRecoveryModule.Id) == 1, "No se colocó una sola unidad sobre el morro.");
            // Aleja el puntero de la rejilla para fotografiar solo las piezas colocadas.
            GetViewport().WarpMouse(new Vector2(32, 24));
            MoveMouse(new Vector2(32, 24));
            QueueRedraw();
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            await Capture("catalogo-colocado");

            Click(_editorMenu.GetGlobalRect().GetCenter());
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            Click(_utilityPlans.GetGlobalRect().GetCenter());
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            Check(_namedPlansOverlay.Visible, "No abrió Mis planos con ratón.");
            _namedPlanName.Text = "Cápsula de recuperación";
            UpdateNamedPlanButtons();
            Click(_namedPlanSave.GetGlobalRect().GetCenter());
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            Check(_namedPlanEntries.Count == 1, "No se guardó una copia con nombre.");
            var saved = _namedPlanEntries[0];
            Click(_namedPlanOpen.GetGlobalRect().GetCenter());
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            Check(_namedPlanPending == saved.Id, "Abrir copia eludió la confirmación.");
            Click(_namedPlanOpen.GetGlobalRect().GetCenter());
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            Check(!_namedPlansOverlay.Visible && _vessel.Validate().IsValid && _vessel.Parts.Count == 3
                && _vessel.Parts.Single(p => p.Definition.Id == CentralRecoveryModule.Id).Definition.ParachuteArea == 18d
                && !File.Exists(_designPath) && _career.Funds == funds - price, "Cambió la geometría, los fondos o el borrador al reabrir.");
            string savedFile = Path.Combine(_namedPlansDirectoryOverride!, $"{saved.Id:N}.json");
            File.Copy(savedFile, Path.Combine(outDir, "central-diseno.json"));
            GD.Print($"CENTRALCATALOGO OK compra=True montaje=True copia=True unaPieza=True tresVelas=True  huella=2x1 precioFixture={price}");
            if (session)
            {
                SceneTree tree = GetTree();
                Vessel reopened = _vessel;
                string canonical = VesselDesignStore.ToJson(VesselDesignStore.LoadFile(savedFile));
                Check(VesselDesignStore.ToJson(reopened) == canonical && CareerLaunchRejection().Length == 0,
                    "No coincide el plano reabierto o no está autorizado el lanzamiento.");
                Main.StartRecoverySessionAudit(tree, outDir, reopened, canonical, view, en);
                Click(_editorLaunch.GetGlobalRect().GetCenter());
                return;
            }
            GetTree().Quit();
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            GetTree().Quit(1);
        }

        static void Check(bool value, string message)
        {
            if (!value) throw new InvalidOperationException(message);
        }
        async System.Threading.Tasks.Task Capture(string name)
        {
            string folder = OS.GetEnvironment("ORS_FX_EVIDENCE");
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            using Image image = GetViewport().GetTexture().GetImage();
            if (image.SavePng(Path.Combine(folder, name + ".png")) != Error.Ok)
                GD.PushError("No se pudo guardar " + name);
        }
    }
}
