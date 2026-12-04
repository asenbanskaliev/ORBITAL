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
    internal async void RunMountedRotationTest()
    {
        SceneTree tree = GetTree();
        try
        {
            var profile = System.Environment.GetEnvironmentVariable("ORS_MOUNTED_ROTATION_PROFILE");
            var output = System.Environment.GetEnvironmentVariable("ORS_MOUNTED_ROTATION_EVIDENCE");
            bool es = System.Environment.GetEnvironmentVariable("ORS_MOUNTED_ROTATION_HEIGHT") == "720";
            var size = es ? new Vector2I(1280, 720) : new Vector2I(1920, 1080);
            CheckCornerTest(profile is not null && output is not null &&
                profile == System.Environment.GetEnvironmentVariable("APPDATA") &&
                profile == System.Environment.GetEnvironmentVariable("LOCALAPPDATA") &&
                Path.GetFileName(profile).StartsWith("ors-ci-editor-rotation-", StringComparison.Ordinal) &&
                Directory.Exists(profile) && !File.Exists(Path.Combine(profile, "diseno.json")) && !File.Exists(Path.Combine(profile, "carrera.json")) && !File.Exists(Path.Combine(profile, "partida.json")),
                "El perfil de la prueba no está aislado o vacío.");
            GameFlow.UseUserDataDir(profile!);
            _designPath = GameFlow.DesignPath;
            _career = CareerRules.NewCareer();
            CareerRules.Award(_career, 100_000.0);
            CheckCornerTest(UpgradeRules.Buy(_career, UpgradeTree.UpgradeForPart("strut_1x4")!),
                "No se pudo habilitar la pieza de prueba mediante el árbol.");
            _shop.Initialize(_career);
            _career.SaveFile(GameFlow.CareerPath);
            var careerBefore = File.ReadAllBytes(GameFlow.CareerPath);
            if (System.Environment.GetEnvironmentVariable("ORS_MOUNTED_CONTEXT_QA") == "1")
            {
                await VerifyMountedContext();
                tree.Quit();
                return;
            }

            if (System.Environment.GetEnvironmentVariable("ORS_MOUNTED_CONTEXT_QA") == "1")
            {
                tree.Root.ContentScaleSize = size;
                tree.Root.Size = size;
                GameFlow.Settings.UiLanguage = es ? Language.Spanish : Language.English;
                GameFlow.ApplyLanguage(GameFlow.Settings);
                await VerifyMountedContext();
                tree.Quit();
                return;
            }
            var fixture = new Vessel("Plan verificación visual");
            fixture.AddPart(PartCatalog.Require("capsule_small"), -2, 1);
            int id = fixture.AddPart(PartCatalog.Require("strut_1x4"), 0, 1).Id;
            fixture.AddPart(PartCatalog.Require("tank_1x2"), 2, 1);
            VesselDesignStore.Save(fixture, _designPath);
            var original = File.ReadAllBytes(_designPath);

            tree.Root.ContentScaleSize = size;
            tree.Root.Size = size;
            GameFlow.Settings.UiLanguage = es ? Language.Spanish : Language.English;
            GameFlow.ApplyLanguage(GameFlow.Settings);
            Press(Key.F9);
            await Wait();
            var viewport = GetViewportRect();
            CheckCornerTest(viewport.Size == new Vector2(size.X, size.Y), $"Lienza incorrecta: {viewport.Size}");
            var select = _mountedSelectButton;
            var rotate = _mountedRotateButton;
            var undo = _constructionUndoButton;
            var screen = ToScreen(0.5, 1.5);

            Click(select.GetGlobalRect().GetCenter());
            Click(screen);
            await Wait();
            CheckCornerTest(_mounted?.Id == id && _vessel.Parts.Count == 3 && !rotate.Disabled &&
                rotate.Text == (es ? "Girar pieza colocada" : "Rotate mounted part") &&
                viewport.Encloses(rotate.GetGlobalRect()) && viewport.Encloses(_mountedReadout.GetGlobalRect()) &&
                !_catalogScroll.GetGlobalRect().Intersects(select.GetGlobalRect()) &&
                !rotate.GetGlobalRect().Intersects(_mountedReadout.GetGlobalRect()) &&
                !rotate.GetGlobalRect().Intersects(_workshopOpen.GetGlobalRect()) &&
                !_mountedReadout.GetGlobalRect().Intersects(_workshopOpen.GetGlobalRect()), "El selector no está listo o tapa un control.");
            Press(Key.R);
            CheckCornerTest(_rotation == 1 && _mounted!.Rotation == 0, "R no quedó separado del giro montado.");
            Click(rotate.GetGlobalRect().GetCenter());
            await Wait();
            CheckCornerTest(_mounted!.Rotation == 0 && undo.Disabled &&
                _notice == Localization.Get("editor.mounted.overlap") &&
                File.ReadAllBytes(_designPath).SequenceEqual(original),
                $"Solape: giro={_mounted!.Rotation} deshacerDeshabilitado={undo.Disabled} aviso={_notice} planoIgual={File.ReadAllBytes(_designPath).SequenceEqual(original)} tallerAbierto={_workshopModal.Visible}");
            await Capture("blocked");

            Click(ToScreen(-1.5, 1.5));
            await Wait();
            CheckCornerTest(rotate.Disabled &&
                _mountedReadout.Text == Localization.Get("editor.mounted.unsupported"), "El giro se ofrece para un módulo fuera del corte.");
            Click(select.GetGlobalRect().GetCenter());
            MouseRight(ToScreen(2.5, 1.5)); // Remove the obstructing piece via existing editing gesture.
            await Wait();
            Click(select.GetGlobalRect().GetCenter());
            Click(screen);
            CheckCornerTest(_symmetry && _vessel.Parts.Count == 2, "Cambió la colocación simétrica o no salió el obstáculo.");
            Click(rotate.GetGlobalRect().GetCenter());
            await Wait();
            CheckCornerTest(_mounted!.Rotation == 1 && _vessel.Parts.Count == 2 &&
                _mountedReadout.Text.EndsWith("90°", StringComparison.Ordinal) &&
                File.ReadAllBytes(_designPath).SequenceEqual(original), "El giro no es solo local o no conserva la orientación.");
            await Capture("rotated");
            Click(undo.GetGlobalRect().GetCenter());
            await Wait();
            CheckCornerTest(_vessel.Parts.Single(p => p.Id == id).Rotation == 0 && undo.Disabled && _vessel.Parts.Count == 2,
                "Deshacer no recuperó el giro sin restaurar el obstáculo.");
            Click(screen);
            Click(rotate.GetGlobalRect().GetCenter());
            Press(Key.F5);
            Press(Key.Delete);
            Press(Key.F9);
            await Wait();
            var reopened = _vessel.Parts.Single(p => p.Definition.Id == "strut_1x4");
            CheckCornerTest(reopened.Rotation == 1 && GridRect.Of(reopened) == new GridRect(0, 1, 4, 2) &&
                _vessel.Validate().IsValid && File.ReadAllBytes(_designPath).Length != 0, "F9 no recuperó el ancho/alto esperado.");
            Click(ToScreen(2.5, 1.5));
            await Wait();
            CheckCornerTest(_mounted == reopened && _mountedReadout.Text.EndsWith("90°", StringComparison.Ordinal),
                "El editor no puede reseleccionar la pieza reabierta por el nuevo contorno.");
            await Capture("reopened");

            Press(Key.Enter);
            await Wait();
            CheckCornerTest(tree.CurrentScene is Main, "Enter no abrió el vuelo normal.");
            var renderer = tree.CurrentScene.GetChildren().OfType<WorldRenderer>().Single();
            // A new camera zoom isn't needed: use the exact normal frame's drawn quad.
            await Wait();
            var flown = renderer.Sim.Vessel.Parts.Single(p => p.Definition.Id == "strut_1x4");
            var corners = renderer.PartMarks.Single(m => m.PartId == flown.Id).Corners;
            float ratio = corners[0].DistanceTo(corners[1]) / corners[0].DistanceTo(corners[3]);
            CheckCornerTest(flown.Rotation == 1 && System.Math.Abs(ratio - 4f) < 0.03f &&
                File.ReadAllBytes(GameFlow.CareerPath).SequenceEqual(careerBefore) && !File.Exists(GameFlow.SavePath),
                $"El render de vuelo no conserva la huella o cambió la carrera: {ratio}");
            await Capture("flight");
            GD.Print($"MOUNTEDROTATION OK {size.X}x{size.Y} {(es ? "es" : "en")} mouse=1 overlap=1 undo=1 reopen=1 flight_width_ratio={ratio:F2} career_unchanged=1");
            tree.Quit();

            async System.Threading.Tasks.Task VerifyMountedContext()
            {
                var stageFixture = new Vessel("Banco de ficha y etapas");
                stageFixture.AddPart(PartCatalog.Require("engine_kolibri"), 0, 0);
                stageFixture.AddPart(PartCatalog.Require("tank_2x4"), 0, 1);
                stageFixture.AddPart(PartCatalog.Require("decoupler_2x1"), 0, 5);
                stageFixture.AddPart(PartCatalog.Require("engine_kolibri"), 0, 6);
                stageFixture.AddPart(PartCatalog.Require("tank_1x2"), 0, 7);
                int capsuleId = stageFixture.AddPart(PartCatalog.Require("capsule_small"), 0, 9).Id;
                int braceId = stageFixture.AddPart(PartCatalog.Require("strut_1x4"), 2, 1).Id;
                VesselDesignStore.Save(stageFixture, _designPath);
                byte[] originalContext = File.ReadAllBytes(_designPath);
                tree.Root.ContentScaleSize = size;
                tree.Root.Size = size;
                GameFlow.Settings.UiLanguage = es ? Language.Spanish : Language.English;
                GameFlow.ApplyLanguage(GameFlow.Settings);
                Press(Key.F9);
                await Wait();
                CheckCornerTest(_vessel.Validate().IsValid && _vessel.Stages.Count == 2 &&
                    _vessel.Parts.Count == 7 && Stowed() && !_mountedContext.IsVisibleInTree() &&
                    _drawnMountedOutline is null && !_buildStages.Disabled &&
                    _buildStages.AccessibilityName == (es ? "Etapas" : "Stages") &&
                    _buildMenu.AccessibilityName == (es ? "Menú del editor" : "Editor menu") &&
                    _buildStages.TooltipText.Contains("F3") && _buildMenu.TooltipText.Contains("F4"),
                    "El plano de dos etapas no abrió plegado, o faltan nombres y atajos.");
                await Capture("compact-stowed");
                Click(_atlasRows.Single(row => row.Part.Id == "capsule_small").Button.GetGlobalRect().GetCenter());
                await Wait();
                Click(_buildStages.GetGlobalRect().GetCenter());
                await Wait();
                CheckCornerTest(StageShelfFits(), $"La estantería de etapas no se abrió fuera de la rejilla: {StageLayoutTrace()}");
                var lower = _vessel.Stages[0].Parts.First(p => p.IsEngine);
                int initial = lower.StageIndex;
                Click(_sequencePartRows[lower.Id].GetGlobalRect().GetCenter());
                await Wait();
                CheckCornerTest(_stageDraftSelection?.Id == lower.Id &&
                    _sequencePartRows[lower.Id].Text.Contains(AtlasName(lower.Definition)) &&
                    (es || !_sequencePartRows[lower.Id].Text.Contains("Motor Kolibri")),
                    "La fila no selecciona el motor del lienzo o no coincide con el idioma del catálogo.");
                await Capture("compact-stages");
                Click(_stageDraftToggle.GetGlobalRect().GetCenter());
                await Wait();
                CheckCornerTest(StageDraftActive && _sequenceDash.Text.Contains(es ? "no se aplica" : "not applied"),
                    "Editar no distinguió el borrador del vuelo real.");
                Vector2 abortOrigin = _sequencePartRows[lower.Id].GetGlobalRect().GetCenter();
                Vector2 abortDrop = _sequenceTargets[1].GetGlobalRect().GetCenter();
                SubmitButton(abortOrigin, true);
                MoveMouse(abortDrop);
                await Wait();
                CheckCornerTest(_sequenceMoving && _sequenceDropIndex == 1, "Falta el destino durante el arrastre.");
                Press(Key.Escape);
                await Wait();
                SubmitButton(abortDrop, false);
                CheckCornerTest(_sequenceDragId is null && StageDraftActive && StageAssignment(lower) == initial,
                    "Esc debía cancelar solo el arrastre, sin mover ni cerrar.");
                await DragPart(lower.Id, ToScreen(-4.5, 6.5), expectMove: false);
                CheckCornerTest(StageAssignment(lower) == initial && _stageDraftPrevious is null,
                    "Soltar en el lienzo modificó el orden.");
                await DragPart(lower.Id, _sequenceTargets[1].GetGlobalRect().GetCenter(), expectMove: true);
                CheckCornerTest(StageAssignment(lower) == 1 && lower.StageIndex == initial &&
                    _vessel.Parts.Count == stageFixture.Parts.Count, "Arrastrar no cambió solo el borrador.");
                Click(_stageDraftUndo.GetGlobalRect().GetCenter());
                await Wait();
                CheckCornerTest(StageAssignment(lower) == initial && _stageDraftPrevious is null, "Deshacer no restauró el borrador.");
                Press(Key.Down);
                await Wait();
                CheckCornerTest(StageAssignment(lower) == 1, "Flecha abajo no movió el borrador.");
                Press(Key.Up);
                await Wait();
                CheckCornerTest(StageAssignment(lower) == initial, "Flecha arriba no restauró el orden.");
                var state = _vessel.Parts.Select(p => (p.Id, p.Attached, p.EngineOn, p.Fuel, p.StageIndex)).ToArray();
                string backupPath = _designPath + ".bak";
                byte[]? backupBefore = File.Exists(backupPath) ? File.ReadAllBytes(backupPath) : null;
                Click(_sequenceRehearse.GetGlobalRect().GetCenter());
                await Wait();
                CheckCornerTest(_sequenceStep == -1 && _sequenceReset.Disabled && StageShelfFits() &&
                    _stageDraftPanel.GetGlobalRect().Size.Y < size.Y * 0.65f,
                    "El ensayo no empieza en reposo o deja un panel desproporcionado.");
                Click(_sequenceNext.GetGlobalRect().GetCenter());
                await Wait();
                string firstStep = _sequenceStatus.Text;
                Click(_sequenceNext.GetGlobalRect().GetCenter());
                await Wait();
                CheckCornerTest(_sequenceStep == 1 && _sequenceStatus.Text.Contains(es ? "Se suelta" : "Drops") &&
                    _sequenceTargets[1].Text.Contains(es ? "Separar 1" : "Separate 1") &&
                    _sequenceTargets[1].Text.Contains(es ? "encender 2" : "start 2") &&
                    _sequencePicture[1].Released.Contains(lower.Id) && !_sequencePicture[1].Parts.Contains(lower.Id) &&
                    _sequencePicture[1].Lit.Length > 0,
                    "El ensayo no muestra separación y encendido combinado.");
                await Capture("compact-rehearsal");
                Click(_sequenceBack.GetGlobalRect().GetCenter());
                await Wait();
                CheckCornerTest(_sequenceStep == 0 && _sequenceStatus.Text == firstStep &&
                    state.SequenceEqual(_vessel.Parts.Select(p => (p.Id, p.Attached, p.EngineOn, p.Fuel, p.StageIndex))),
                    "Volver al paso anterior no es reversible o cambió el estado real.");
                Click(_sequenceReset.GetGlobalRect().GetCenter());
                await Wait();
                CheckCornerTest(_sequenceStep == -1 && _sequenceReset.Disabled &&
                    originalContext.SequenceEqual(File.ReadAllBytes(_designPath)) &&
                    (backupBefore is null ? !File.Exists(backupPath) : File.Exists(backupPath) && backupBefore.SequenceEqual(File.ReadAllBytes(backupPath))),
                    "Reiniciar escribió el plano/respaldo o no restauró el inicio.");

                async System.Threading.Tasks.Task DragPart(int id, Vector2 destination, bool expectMove)
                {
                    Vector2 origin = _sequencePartRows[id].GetGlobalRect().GetCenter();
                    MoveMouse(origin);
                    SubmitButton(origin, true);
                    MoveMouse(destination);
                    await Wait();
                    CheckCornerTest(_sequenceMoving && (_sequenceDropIndex is not null) == expectMove,
                        "Arrastre sin destino indicado, o se aceptó soltar fuera.");
                    if (expectMove)
                        await Capture("compact-drag");
                    SubmitButton(destination, false);
                    await Wait();
                    CheckCornerTest(_sequenceDragId is null && !_sequenceMoving, "El arrastre quedó activo.");
                }

                void SubmitButton(Vector2 where, bool down)
                {
                    Vector2 position = GetViewport().GetFinalTransform() * where;
                    Input.ParseInputEvent(new InputEventMouseButton
                    {
                        Position = position, GlobalPosition = position,
                        ButtonIndex = MouseButton.Left, Pressed = down,
                    });
                    Input.FlushBufferedEvents();
                }
                Press(Key.Escape);
                await Wait();
                CheckCornerTest(Stowed() && !StageDraftActive && tree.CurrentScene is Editor, "Escape no cerró el ensayo dentro del editor.");
                Press(Key.F3);
                await Wait();
                CheckCornerTest(StageShelfFits(), "F3 no abrió las etapas.");
                Click(ToScreen(-4.5, 6.5));
                await Wait();
                CheckCornerTest(Stowed() && _vessel.Parts.Count == stageFixture.Parts.Count, "Cerrar etapas en rejilla colocó pieza.");
                Press(Key.F4);
                await Wait();
                CheckCornerTest(_buildPopoverMode == BuildPopover.Menu && !_stageShelfOpen && !_mountedContext.Visible,
                    "F4 superpuso paneles o no abrió Menú.");
                await Capture("compact-menu");
                Click(_buildDetails.GetGlobalRect().GetCenter());
                await Wait();
                CheckCornerTest(_buildPopoverMode == BuildPopover.Details &&
                    _buildPopoverText.Text.Contains(es ? "Etapas: 2" : "Stages: 2"), "Detalles no mostró los datos reales del plano.");
                Click(_buildStages.GetGlobalRect().GetCenter());
                await Wait();
                CheckCornerTest(StageShelfFits(), "Etapas no sustituyó a Detalles.");
                Press(Key.Escape);
                await Wait();
                CheckCornerTest(originalContext.SequenceEqual(File.ReadAllBytes(_designPath)) &&
                    File.ReadAllBytes(GameFlow.CareerPath).SequenceEqual(careerBefore) && !File.Exists(GameFlow.SavePath),
                    "Los paneles cambiaron el plano, la carrera o el vuelo.");
                string fixturePath = _designPath;
                try
                {
                    _designPath = Path.Combine(profile!, $"sequence-draft-{size.Y}.json");
                    File.WriteAllBytes(_designPath, originalContext);
                    Press(Key.F3);
                    await Wait();
                    Click(_stageDraftToggle.GetGlobalRect().GetCenter());
                    await Wait();
                    await DragForSave(lower.Id);
                    CheckCornerTest(!_stageDraftKeep.Disabled && File.ReadAllBytes(_designPath).SequenceEqual(originalContext),
                        "Mover escribió antes de guardar el borrador.");
                    Click(_stageDraftKeep.GetGlobalRect().GetCenter());
                    await Wait();
                    CheckCornerTest(!StageDraftActive && _savedStageDraft is not null &&
                        _savedStageDraft.TargetByRuntimePart.TryGetValue(lower.Id, out int assigned) && assigned == 1 &&
                        !File.ReadAllBytes(_designPath).SequenceEqual(originalContext), "No guardó la propuesta v3.");
                    Press(Key.Escape);
                    Press(Key.F9);
                    await Wait();
                    var reloaded = _vessel.Stages[0].Parts.First(p => p.IsEngine);
                    CheckCornerTest(reloaded.StageIndex == 0 && StageAssignment(reloaded) == 1,
                        "Reabrir confundió borrador guardado y etapa física.");
                }
                finally
                {
                    _designPath = fixturePath;
                    // Esc sin panel vuelve al menú y relanza el mismo banco.
                    if (_stageShelfOpen)
                    {
                        Press(Key.Escape);
                        await Wait();
                    }
                    Press(Key.F9);
                    await Wait();
                }

                async System.Threading.Tasks.Task DragForSave(int id)
                {
                    Vector2 origin = _sequencePartRows[id].GetGlobalRect().GetCenter();
                    Vector2 destination = _sequenceTargets[1].GetGlobalRect().GetCenter();
                    MoveMouse(origin);
                    SubmitButton(origin, true);
                    MoveMouse(destination);
                    await Wait();
                    SubmitButton(destination, false);
                    await Wait();
                }

                var reduced = new Vector2I(960, 540);
                tree.Root.ContentScaleSize = reduced;
                tree.Root.Size = reduced;
                await Wait();
                CheckCornerTest(Stowed() && GetViewportRect().Size == new Vector2(960, 540), "La banda reducida tapa la rejilla.");
                var reducedImage = tree.Root.GetTexture().GetImage();
                CheckCornerTest(reducedImage.GetSize() == reduced &&
                    reducedImage.SavePng(Path.Combine(output!, $"{size.Y}-compact-reduced.png")) == Error.Ok,
                    "No se guardó la banda reducida.");
                Press(Key.F3);
                await Wait();
                CheckCornerTest(StageShelfFits(), "No caben los controles plegables de etapas a 960×540.");
                Press(Key.Escape);
                tree.Root.ContentScaleSize = size;
                tree.Root.Size = size;
                await Wait();

                bool Stowed()
                {
                    Rect2 box = _buildDeck.GetGlobalRect();
                    return !_stagePreviewPanel.Visible && !_stageDraftPanel.Visible && !_buildPopover.Visible &&
                        GetViewportRect().Encloses(box) && box.Size.X <= 150 && box.Size.Y <= 76 &&
                        box.Position.X >= Origin.X + GridHalfWidth * PixelsPerUnit &&
                        box.Encloses(_buildLaunch.GetGlobalRect());
                }

                string StageLayoutTrace() =>
                    $"open={_stageShelfOpen} stage_disabled={_buildStages.Disabled} deck={_buildDeck.GetGlobalRect()} " +
                    $"draft={_stageDraftPanel.Visible}:{_stageDraftPanel.GetGlobalRect()} " +
                    $"preview={_stagePreviewPanel.Visible}:{_stagePreviewPanel.GetGlobalRect()} " +
                    $"popover={_buildPopover.Visible} mounted={_mountedContext.Visible} view={GetViewportRect()}";

                bool StageShelfFits()
                {
                    Rect2 draft = _stageDraftPanel.GetGlobalRect();
                    float gridRight = Origin.X + (float)(GridHalfWidth * PixelsPerUnit);
                    return _stageShelfOpen && !_stagePreviewPanel.Visible && _stageDraftPanel.Visible &&
                        !_buildPopover.Visible && !_mountedContext.Visible &&
                        draft.Position.X >= gridRight && GetViewportRect().Encloses(draft) &&
                        draft.Encloses(_sequenceOrder.GetGlobalRect()) && draft.Encloses(_sequenceRehearse.GetGlobalRect());
                }

                GD.Print($"ATLASMINI OK {size.X}x{size.Y} {(es ? "es" : "en")} width={_buildDeck.Size.X:0} height={_buildDeck.Size.Y:0} two_stages=1 preview_and_rehearsal=1 drag=1 blocked_drop=1 reversible=1 draft_reopen=1 combined_menu=1 no_write=1 reduced=1");
                Click(_mountedSelectButton.GetGlobalRect().GetCenter());
                await Wait();
                CheckCornerTest(_selectMounted && !_mountedContext.IsVisibleInTree() && _drawnMountedOutline is null,
                    "La ficha aparece sin seleccionar una pieza.");

                Click(ToScreen(.5, 9.5));
                await Wait();
                CheckCornerTest(_mounted is { } capsule && capsule.Id == capsuleId && _drawnMountedOutline == capsuleId &&
                    _mountedContextName.Text == (es ? "Cápsula pequeña" : "Small capsule") &&
                    _mountedContextMetrics.Text.Contains(es ? "Masa 4 t" : "Mass 4 t", StringComparison.Ordinal) &&
                    _mountedContextCrew.IsVisibleInTree() && _mountedContextCrew.Text.EndsWith(capsule.Definition.CrewCapacity.ToString(), StringComparison.Ordinal) &&
                    !_mountedRotateButton.IsVisibleInTree() && !_reflectHorizontal.IsVisibleInTree() &&
                    !_reflectVertical.IsVisibleInTree() && _drawnPlacement is null && !_stagePreviewPanel.IsVisibleInTree(),
                    "La ficha de cápsula anunció datos/controles incorrectos o tapó etapas.");
                FitCard();
                CheckCornerTest(WhiteEdge(ToScreen(1, 11)) && !WhiteEdge(ToScreen(2.5, 5)),
                    "La selección no marca en blanco sólo el contorno observado.");
                await Capture("context-capsule");

                Click(ToScreen(2.5, 1.5));
                await Wait();
                CheckCornerTest(_mounted?.Id == braceId && _drawnMountedOutline == braceId &&
                    !_mountedContextCrew.IsVisibleInTree() && _mountedRotateButton.IsVisibleInTree()
                    && _reflectHorizontal.IsVisibleInTree() && _reflectVertical.IsVisibleInTree() &&
                    !_stagePreviewPanel.IsVisibleInTree(), "La ficha no siguió la pieza elegida.");
                FitCard();
                CheckCornerTest(!WhiteEdge(ToScreen(1, 11)) && WhiteEdge(ToScreen(2.5, 5)),
                    "El contorno de selección no dejó la cápsula al cambiar de pieza.");
                var card = _mountedContext.GetGlobalRect();
                CheckCornerTest(card.Encloses(_mountedRotateButton.GetGlobalRect())
                    && card.Encloses(_reflectHorizontal.GetGlobalRect()) && card.Encloses(_reflectVertical.GetGlobalRect())
                    && !_mountedRotateButton.GetGlobalRect().Intersects(_reflectHorizontal.GetGlobalRect()),
                    "Los mandos disponibles no caben dentro de la ficha.");
                await Capture("context-passive");
                Click(_reflectHorizontal.GetGlobalRect().GetCenter());
                await Wait();
                CheckCornerTest(_mounted!.Reflection == VisualReflection.Horizontal && _reflectHorizontal.ButtonPressed,
                    "El mando de la ficha no aplicó la reflexión existente.");
                Click(_mountedRotateButton.GetGlobalRect().GetCenter());
                await Wait();
                CheckCornerTest(_mounted!.Rotation == 1 && _mountedContextMetrics.Text.Contains("90°", StringComparison.Ordinal)
                    && _drawnMountedOutline == braceId && !_vessel.Validate().DisconnectedPartIds.Contains(braceId),
                    "El giro real de la ficha no se reflejó en la selección y en sus medidas.");

                Press(Key.Escape);
                await Wait();
                CheckCornerTest(tree.CurrentScene is Editor && !_selectMounted && !_mountedContext.IsVisibleInTree()
                    && _drawnMountedOutline is null, "Esc no dejó la ficha sin salir de Construir.");
                MoveMouse(ToScreen(-3.5, 8.5));
                await Wait();
                CheckCornerTest(_drawnPlacement == PlacementKind.Unattached && !_mountedContext.IsVisibleInTree(),
                    "No resurgió la previsualización normal al dejar la selección.");

                Click(_mountedSelectButton.GetGlobalRect().GetCenter());
                Click(ToScreen(.5, 9.5));
                await Wait();
                Press(Key.F7);
                await Wait();
                CheckCornerTest(_shop.IsOpen && !_selectMounted && !_mountedContext.IsVisibleInTree() &&
                    _drawnMountedOutline is null && _drawnPlacement is null, "La ficha o el fantasma quedaron encima de la tienda.");
                Press(Key.F7);
                await Wait();
                Click(_mountedSelectButton.GetGlobalRect().GetCenter());
                Click(ToScreen(.5, 9.5));
                await Wait();
                CheckCornerTest(_mountedContext.IsVisibleInTree() && !_shop.IsOpen, "No se volvió a abrir la ficha después de cerrar la tienda.");
                Click(_atlasRows.Single(row => row.Part.Id == "capsule_small").Button.GetGlobalRect().GetCenter());
                await Wait();
                CheckCornerTest(_selected.Id == "capsule_small" && !_selectMounted && !_mountedContext.IsVisibleInTree()
                    && _drawnMountedOutline is null && _vessel.Parts.Count == stageFixture.Parts.Count &&
                    File.ReadAllBytes(_designPath).SequenceEqual(originalContext) &&
                    File.ReadAllBytes(GameFlow.CareerPath).SequenceEqual(careerBefore) && !File.Exists(GameFlow.SavePath),
                    "Volver al catálogo salió del modo incorrecto, cambió la nave o escribió un archivo.");
                GD.Print($"ATLASCONTEXT OK {size.X}x{size.Y} {(es ? "es" : "en")} selected=1 stages=1 real_data=1 genuine_actions=1 shop=1 placement=1 no_write=1");

                bool WhiteEdge(Vector2 point)
                {
                    Image frame = tree.Root.GetTexture().GetImage();
                    int x = Mathf.RoundToInt(point.X), y = Mathf.RoundToInt(point.Y);
                    for (int dy = -2; dy <= 2; dy++)
                        for (int dx = -2; dx <= 2; dx++)
                        {
                            Color pixel = frame.GetPixel(x + dx, y + dy);
                            if (pixel.R > .93f && pixel.G > .93f && pixel.B > .93f)
                                return true;
                        }
                    return false;
                }

                void FitCard()
                {
                    Rect2 context = _mountedContext.GetGlobalRect();
                    CheckCornerTest(_mountedContext.IsVisibleInTree() && context.Size.X >= 204 &&
                        GetViewportRect().Encloses(context) &&
                        context.Position.X >= Origin.X + GridHalfWidth * PixelsPerUnit &&
                        !context.Intersects(_buildDeck.GetGlobalRect()) &&
                        !TouchesVisible(_stageDraftPanel) && !TouchesVisible(_stagePreviewPanel) &&
                        !TouchesVisible(_buildPopover) && !TouchesVisible(_constructionUndoButton),
                        $"Ficha fuera del lateral libre: {context}.");

                    // Los paneles plegados conservan su rectángulo, pero no ocupan la pantalla.
                    bool TouchesVisible(Control panel) =>
                        panel.IsVisibleInTree() && context.Intersects(panel.GetGlobalRect());
                }
            }

            async System.Threading.Tasks.Task Capture(string name)
            {
                Image image = tree.Root.GetTexture().GetImage();
                CheckCornerTest(image.GetSize() == size &&
                    image.SavePng(Path.Combine(output!, $"{size.Y}-{name}.png")) == Error.Ok, "No se pudo guardar captura.");
            }
            static void Press(Key key)
            {
                foreach (bool down in new[] { true, false })
                    Input.ParseInputEvent(new InputEventKey { Keycode = key, Pressed = down });
                Input.FlushBufferedEvents();
            }
            async System.Threading.Tasks.Task Wait()
            {
                for (int frame = 0; frame < 8; frame++)
                    await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            }
            void MouseRight(Vector2 canvas)
            {
                MoveMouse(canvas);
                Vector2 pos = GetViewport().GetFinalTransform() * canvas;
                foreach (bool down in new[] { true, false })
                    Input.ParseInputEvent(new InputEventMouseButton
                    {
                        Position = pos, GlobalPosition = pos, ButtonIndex = MouseButton.Right, Pressed = down,
                    });
                Input.FlushBufferedEvents();
            }
        }
        catch (Exception error)
        {
            GD.Print($"MOUNTEDROTATION FAIL {error}");
            tree.Quit(1);
        }
    }
}
