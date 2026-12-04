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
    internal async void RunAtlasCatalogTest()
    {
        SceneTree tree = GetTree();
        try
        {
            string? profile = System.Environment.GetEnvironmentVariable("ORS_ATLAS_PROFILE");
            string? evidence = System.Environment.GetEnvironmentVariable("ORS_ATLAS_EVIDENCE");
            bool es = System.Environment.GetEnvironmentVariable("ORS_ATLAS_HEIGHT") == "720";
            var size = es ? new Vector2I(1280, 720) : new Vector2I(1920, 1080);
            CheckCornerTest(profile is not null && evidence is not null &&
                profile == System.Environment.GetEnvironmentVariable("APPDATA") &&
                profile == System.Environment.GetEnvironmentVariable("LOCALAPPDATA") &&
                Path.GetFileName(profile).StartsWith("ors-ci-editor-atlas-", StringComparison.Ordinal) &&
                Directory.Exists(profile) && !File.Exists(Path.Combine(profile, "carrera.json")) &&
                !File.Exists(Path.Combine(profile, "diseno.json")) && !File.Exists(Path.Combine(profile, "partida.json")),
                "Perfil de prueba no aislado.");
            GameFlow.UseUserDataDir(profile!);
            _careerPath = GameFlow.CareerPath;
            _designPath = GameFlow.DesignPath;
            _career = CareerRules.NewCareer();
            _shop.Initialize(_career);
            _career.SaveFile(_careerPath);
            byte[] before = File.ReadAllBytes(_careerPath);
            double balance = _career.Funds;
            var blueprint = new Vessel("Atlas QA");
            blueprint.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
            VesselDesignStore.Save(blueprint, _designPath);
            byte[] savedDesign = File.ReadAllBytes(_designPath);

            tree.Root.ContentScaleSize = size;
            tree.Root.Size = size;
            GameFlow.Settings.UiLanguage = es ? Language.Spanish : Language.English;
            GameFlow.ApplyLanguage(GameFlow.Settings);
            Press(Key.F9);
            await Wait();
            var view = GetViewportRect();
            CheckCornerTest(view.Size == new Vector2(size.X, size.Y) &&
                 _atlasRows.Count == PartCatalog.All.Count && Rows() == PartCatalog.All.Count &&
                 _paletteTitle.Text == (es ? "Atlas de piezas" : "Parts atlas") &&
                 new Control[] { _atlasSearch, _atlasCategory, _atlasClear, _catalogScroll, _atlasInspection }
                    .All(c => view.Encloses(c.GetGlobalRect())) &&
                 !_catalogScroll.GetGlobalRect().Intersects(_atlasInspection.GetGlobalRect()) &&
                 !_atlasInspection.GetGlobalRect().Intersects(_mountedSelectButton.GetGlobalRect()),
                "Atlas incompleto o con controles solapados.");

            bool clearDeckQa = System.Environment.GetEnvironmentVariable("ORS_EDITOR_CLEAR_DECK_QA") == "1";
            if (clearDeckQa)
                await VerifyClearDeck();

            bool widthQa = System.Environment.GetEnvironmentVariable("ORS_EDITOR_WIDTH_QA") == "1";
            if (widthQa)
                await VerifyWidths();

            // A real edit submits Enter over a valid design: the launch handler must not see it.
            Click(_atlasSearch.GetGlobalRect().GetCenter());
            foreach (char ch in es ? "BIa" : "rY") Press((Key)char.ToUpperInvariant(ch), ch);
            await Wait();
            CheckCornerTest(_atlasSearch.HasFocus() && _atlasSearch.Text.Length == (es ? 3 : 2), "No hubo entrada de texto real.");
            Press(Key.Enter);
            Press(Key.F5);
            Press(Key.R);
            await Wait();
            CheckCornerTest(tree.CurrentScene is Editor && _rotation == 0 && _vessel.Parts.Count == 1 &&
                savedDesign.SequenceEqual(File.ReadAllBytes(_designPath)) && !File.Exists(GameFlow.SavePath),
                "Una tecla de edición cayó fuera del buscador.");
            Click(_atlasClear.GetGlobalRect().GetCenter());

            await Query("zzsinresultadoszz");
            CheckCornerTest(Rows() == 0 && _atlasEmpty.Visible &&
                _atlasEmpty.Text == (es ? "No hay piezas que coincidan." : "No matching parts."), "No hay estado vacío traducido.");
            await Capture("empty");
            Click(_atlasClear.GetGlobalRect().GetCenter());
            await Wait();
            CheckCornerTest(Rows() == PartCatalog.All.Count, "Limpiar no restauró el catálogo.");

            await Query(es ? "escudo termico" : "heat shield");
            var upgrade = Row("heat_shield_2x1");
            CheckCornerTest(Rows() == 1 && upgrade.Text == (es ? "Escudo térmico 2×1" : "Heat shield 2×1"),
                "No localizó el escudo sin acentos.");
            Click(upgrade.GetGlobalRect().GetCenter());
            await Wait();
            CheckCornerTest(_atlasInspected?.Id == "heat_shield_2x1" && !_atlasBuy.Visible &&
                _atlasInspection.Text.Contains(UpgradeText.Name(UpgradeTree.UpgradeForPart("heat_shield_2x1")!)) &&
                File.ReadAllBytes(_careerPath).SequenceEqual(before), "La inspección no respetó el bloqueo por mejora.");
            Click(_atlasClear.GetGlobalRect().GetCenter());
            await Query(es ? "globo" : "balloon");
            if (widthQa)
                await Pick(_atlasWidth, Array.IndexOf(AtlasWidths, 2d) + 1);
            var purchasable = Row("balloon_2x2");
            CheckCornerTest(Rows() == 1 && purchasable.Text == (es ? "Globo 2×2" : "Balloon 2×2"), "No localizó el globo.");
            Click(purchasable.GetGlobalRect().GetCenter());
            await Wait();
            CheckCornerTest(_atlasInspected?.Id == "balloon_2x2" && _selected.Id != "balloon_2x2" &&
                _atlasBuy.Visible && _career.Funds == balance && File.ReadAllBytes(_careerPath).SequenceEqual(before) &&
                File.ReadAllBytes(_designPath).SequenceEqual(savedDesign), "Inspeccionar compró, seleccionó o escribió el plano.");
            await Capture("locked");
            Click(_atlasBuy.GetGlobalRect().GetCenter());
            await Wait();
            CheckCornerTest(_selected.Id == "balloon_2x2" && CareerRules.IsUnlocked(_career, "balloon_2x2") &&
                _career.Funds == balance - CareerRules.PriceOf("balloon_2x2") &&
                File.ReadAllBytes(_designPath).SequenceEqual(savedDesign), "La compra explícita no siguió la regla de carrera.");
            if (widthQa)
                CheckCornerTest(ChosenAtlasWidth == 2 && _atlasInspection.Text.Contains("2 × 2 m", StringComparison.Ordinal),
                    "El filtro cambió la compra explícita o mintió sobre la huella.");
            byte[] after = File.ReadAllBytes(_careerPath);
            Click(purchasable.GetGlobalRect().GetCenter());
            await Wait();
            CheckCornerTest(!_atlasBuy.Visible && File.ReadAllBytes(_careerPath).SequenceEqual(after), "La relectura recompró.");

            Click(_atlasClear.GetGlobalRect().GetCenter());
            await Pick(_atlasCategory, 1);
            CheckCornerTest(tree.CurrentScene is Editor && _atlasCategory.GetSelectedId() > 0 &&
                Rows() > 0 && Rows() < PartCatalog.All.Count && _atlasRows.Where(r => r.Button.Visible)
                .All(r => _atlasCategory.GetSelectedId() == 1 + (int)r.Part.Category), $"La categoría no filtró o lanzó el vuelo: id={_atlasCategory.GetSelectedId()} filas={Rows()} escena={tree.CurrentScene?.Name}.");
            await Capture("category");
            Click(_atlasClear.GetGlobalRect().GetCenter());
            await Query(es ? "tanque 1x2" : "tank 1x2");
            Click(Row("tank_1x2").GetGlobalRect().GetCenter());
            await Wait();
            CheckCornerTest(_selected.Id == "tank_1x2" && _vessel.Parts.Count == 1 && !_atlasBuy.Visible, "No seleccionó una pieza disponible.");
            Press(Key.X);
            Click(ToScreen(0.5, 2.5));
            await Wait();
            CheckCornerTest(_vessel.Parts.Count == 2 && _vessel.Parts.Last().Definition.Id == "tank_1x2" &&
                File.ReadAllBytes(_careerPath).SequenceEqual(after) && File.ReadAllBytes(_designPath).SequenceEqual(savedDesign) &&
                !File.Exists(GameFlow.SavePath), "No colocó normalmente o hizo una escritura no solicitada.");
            await Capture("placed");
            if (System.Environment.GetEnvironmentVariable("ORS_EDITOR_PLACEMENT_QA") == "1")
                await VerifyPlacement();
            GD.Print($"ATLASCATALOG OK {size.X}x{size.Y} {(es ? "es" : "en")} keyboard_focus=1 category=1 empty=1 inspect_no_write=1 explicit_purchase=1 placed=1");
            tree.Quit();

            async System.Threading.Tasks.Task VerifyClearDeck()
            {
                var stage = tree.CurrentScene;
                byte[] original = File.ReadAllBytes(_designPath);
                byte[] career = File.ReadAllBytes(_careerPath);
                CheckCornerTest(!_status.Visible && !_buildPopover.Visible && _buildLaunch.Visible &&
                    _buildLaunch.Text == (es ? "Lanzar" : "Launch") &&
                    _buildHelp.Text == (es ? "Ayuda" : "Help") &&
                    _buildDetails.Text == (es ? "Detalles" : "Details") &&
                    _buildStatusButton.TooltipText.Contains(LaunchNotice(), StringComparison.Ordinal) && Fits(), "El estado resumido es falso, queda fuera o tapa el lienzo.");
                await Capture("atlas-clean");
                _status.Show();
                _buildDeck.Hide();
                await Wait();
                await Capture("atlas-before");
                _status.Hide();
                _buildDeck.Show();
                await Wait();

                Click(_buildMenu.GetGlobalRect().GetCenter());
                await Wait();
                CheckCornerTest(_buildPopoverMode == BuildPopover.Menu && _buildHelp.IsVisibleInTree(), "El menú no mostró Ayuda.");
                Click(_buildHelp.GetGlobalRect().GetCenter());
                await Wait();
                CheckCornerTest(_buildPopoverMode == BuildPopover.Help &&
                    _buildPopoverText.Text.Contains(Localization.Get("editor.keys.strip")) &&
                    GetViewportRect().Encloses(_buildPopover.GetGlobalRect()) &&
                    !_buildPopover.GetGlobalRect().Intersects(_buildDeck.GetGlobalRect()), "Ayuda sin los atajos, recortada o superpuesta.");
                await Capture("atlas-help");
                Press(Key.Escape);
                await Wait();
                CheckCornerTest(!_buildPopover.Visible && tree.CurrentScene == stage, "Escape abandonó el editor con la ayuda abierta.");
                Press(Key.F2);
                await Wait();
                CheckCornerTest(_buildPopoverMode == BuildPopover.Details &&
                    _buildPopoverText.Text.Contains(Localization.Get("editor.state.valid")), "F2 no mostró el estado en la ficha.");
                PointOutside();
                await Wait();
                CheckCornerTest(!_buildPopover.Visible && _vessel.Parts.Count == 1, "Cerrar sobre la rejilla colocó una pieza.");
                Press(Key.F1);
                await Wait();
                CheckCornerTest(_buildPopoverMode == BuildPopover.Help, "F1 no abrió la ayuda.");
                Click(_buildPopoverClose.GetGlobalRect().GetCenter());
                await Wait();
                CheckCornerTest(!_buildPopover.Visible, "El botón Cerrar no cerró la ayuda.");

                // Un clic en Lanzar no salta la validación ni guarda un plano vacío.
                Press(Key.Delete);
                await Wait();
                CheckCornerTest(_buildStatusButton.Text == (es ? "Revisar nave ›" : "Check ship ›") &&
                    _buildStatusButton.TooltipText.Contains(Localization.Get("editor.state.invalid")) && _buildLaunch.Visible,
                    "Falta un motivo visible para el plano inválido.");
                Click(_buildStatusButton.GetGlobalRect().GetCenter());
                await Wait();
                CheckCornerTest(_buildPopoverMode == BuildPopover.Details &&
                    _buildPopoverText.Text.Contains(_vessel.Validate().Errors.First()), "El motivo real no se abrió al pulsar el estado.");
                Press(Key.Escape);
                await Wait();
                Click(_buildLaunch.GetGlobalRect().GetCenter());
                await Wait();
                CheckCornerTest(tree.CurrentScene == stage && _vessel.Parts.Count == 0 &&
                    original.SequenceEqual(File.ReadAllBytes(_designPath)) && !File.Exists(GameFlow.SavePath),
                    "Lanzar con el ratón ignoró la validación o escribió datos.");
                await Capture("atlas-invalid");
                Press(Key.F9);
                await Wait();
                CheckCornerTest(_vessel.Parts.Count == 1 && career.SequenceEqual(File.ReadAllBytes(_careerPath)),
                    "Los paneles cambiaron el plano o la carrera.");

                var reduced = new Vector2I(960, 540);
                tree.Root.ContentScaleSize = reduced;
                tree.Root.Size = reduced;
                await Wait();
                CheckCornerTest(GetViewportRect().Size == new Vector2(960, 540) && Fits() &&
                    !UseEditorHangar(GetViewportRect().Size), "El estado reducido tapa la rejilla o no conservó el fondo plano.");
                var reducedImage = tree.Root.GetTexture().GetImage();
                CheckCornerTest(reducedImage.GetSize() == reduced &&
                    reducedImage.SavePng(Path.Combine(evidence!, $"{size.Y}-atlas-reduced.png")) == Error.Ok,
                    "No se guardó una captura de 960×540.");
                tree.Root.ContentScaleSize = size;
                tree.Root.Size = size;
                await Wait();
                CheckCornerTest(Fits() && !_buildPopover.Visible && !_status.Visible,
                    "El estado perdió su encuadre al restaurar la ventana.");
                GD.Print($"ATLASDECK OK {size.X}x{size.Y} {(es ? "es" : "en")} launch_guard=1 keyboard=1 outside_no_write=1 reduced=1");
                bool Fits()
                {
                    var box = _buildDeck.GetGlobalRect();
                    return GetViewportRect().Encloses(box) && box.Size.X <= 150 && box.Encloses(_buildLaunch.GetGlobalRect()) &&
                        box.Position.X >= Origin.X + GridHalfWidth * PixelsPerUnit;
                }
                void PointOutside() => Click(ToScreen(.5, 2.5));
            }

            async System.Threading.Tasks.Task VerifyPlacement()
            {
                // Toda la interacción usa el lienzo real de Construir: guardar
                // sólo se hace explícitamente después de una unión aceptada.
                var current = _vessel.Parts.Select(p => (p.Id, p.GridX, p.GridY, p.Rotation)).ToArray();
                var undoBefore = _constructionUndo;
                Press(Key.R);
                await Wait();
                CheckCornerTest(_rotation == 1 && !_symmetry, "Falta la huella girada para comprobar el borde.");
                Vector2 overlap = ToScreen(.5, .5);
                await See(overlap, PlacementKind.Overlap, "preview-overlap");
                await Reject(overlap);
                Vector2 edge = ToScreen(5.5, 6.5);
                await See(edge, PlacementKind.Outside, "preview-outside");
                await Reject(edge);
                Vector2 loose = ToScreen(3.5, 1.5);
                await See(loose, PlacementKind.Unattached, "preview-loose");

                Press(Key.X);
                await Wait();
                Vector2 mirrorCollision = ToScreen(-1.5, .5);
                await See(mirrorCollision, PlacementKind.Overlap, "preview-mirror-rejected");
                await Reject(mirrorCollision);
                Press(Key.X);
                await Wait();

                Click(_atlasSearch.GetGlobalRect().GetCenter());
                await Wait();
                CheckCornerTest(_drawnPlacement is null, "Fantasma detrás del catálogo.");
                Vector2 good = ToScreen(.5, 4.5);
                await See(good, PlacementKind.Attached, "preview-fit");
                Click(good);
                await Wait();
                var built = _vessel.Parts.Last();
                CheckCornerTest(_vessel.Parts.Count == current.Length + 1 && built.Rotation == 1 &&
                    built.GridX == 0 && built.GridY == 4 && _vessel.Validate().IsValid &&
                    !ReferenceEquals(_constructionUndo, undoBefore), "La unión anunciada no coincide con la pieza colocada.");
                CheckStillUnwritten();
                Press(Key.F5);
                await Wait();
                byte[] savedAfter = File.ReadAllBytes(_designPath);
                CheckCornerTest(!savedAfter.SequenceEqual(savedDesign), "La escritura explícita no guardó la pieza.");
                Press(Key.F9);
                await Wait();
                CheckCornerTest(_vessel.Parts.Count == current.Length + 1 &&
                    _vessel.Parts.Any(p => p.Definition.Id == "tank_1x2" && p.GridX == 0 && p.GridY == 4 && p.Rotation == 1) &&
                    File.ReadAllBytes(_designPath).SequenceEqual(savedAfter) &&
                    File.ReadAllBytes(_careerPath).SequenceEqual(after) && !File.Exists(GameFlow.SavePath),
                    "El guardado previo y la rotación no sobrevivieron F5/F9.");
                GD.Print($"ATLASPLACEMENT OK {size.X}x{size.Y} {(es ? "es" : "en")} fit=1 outside=1 overlap=1 mirror_atomic=1 writes_guarded=1 loose_advised=1 rotated_reopen=1");

                async System.Threading.Tasks.Task See(Vector2 point, PlacementKind kind, string capture)
                {
                    MoveMouse(point);
                    await Wait();
                    CheckCornerTest(_drawnPlacement == kind && _drawnPlacementCard.Size.X >= 200 &&
                        GetViewportRect().Encloses(_drawnPlacementCard) &&
                        (!_stageDraftPanel.IsVisibleInTree() || !_drawnPlacementCard.Intersects(_stageDraftPanel.GetGlobalRect())) &&
                        (!_stagePreviewPanel.IsVisibleInTree() || !_drawnPlacementCard.Intersects(_stagePreviewPanel.GetGlobalRect())),
                        $"Vista de colocación: esperado {kind}, real {_drawnPlacement}, tarjeta {_drawnPlacementCard}.");
                    await Capture(capture);
                }

                async System.Threading.Tasks.Task Reject(Vector2 point)
                {
                    Click(point);
                    await Wait();
                    CheckCornerTest(_vessel.Parts.Select(p => (p.Id, p.GridX, p.GridY, p.Rotation)).SequenceEqual(current) &&
                        ReferenceEquals(_constructionUndo, undoBefore), "El rechazo cambió piezas o Deshacer.");
                    CheckStillUnwritten();
                }

                void CheckStillUnwritten() => CheckCornerTest(File.ReadAllBytes(_designPath).SequenceEqual(savedDesign) &&
                    File.ReadAllBytes(_careerPath).SequenceEqual(after) && !File.Exists(GameFlow.SavePath),
                    "Se escribieron datos antes de guardar voluntariamente.");
            }

            async System.Threading.Tasks.Task VerifyWidths()
            {
                double[] canonical = PartCatalog.All.Select(p => p.Width).Distinct().Order().ToArray();
                var categoryRect = _atlasCategory.GetGlobalRect();
                var widthRect = _atlasWidth.GetGlobalRect();
                CheckCornerTest(canonical.SequenceEqual(AtlasWidths) && _atlasWidth.ItemCount == canonical.Length + 1 &&
                    ChosenAtlasWidth is null && GetViewportRect().Encloses(widthRect) &&
                    !widthRect.Intersects(categoryRect) && !widthRect.Intersects(_atlasSearch.GetGlobalRect()) &&
                    _atlasWidthGroups.All(group => group.Header.IsVisibleInTree() &&
                        _atlasRows.Any(row => row.WidthGroup == group.Header) &&
                        _atlasRows.Where(row => row.WidthGroup == group.Header)
                            .All(row => row.Part.Width == group.Width && row.Part.Category == group.Category)) &&
                    _atlasWidthGroups.GroupBy(group => group.Category)
                        .All(groups => groups.Select(group => group.Width).SequenceEqual(
                            groups.Select(group => group.Width).Order())),
                    "La jerarquía o el filtro no reflejan los anchos canónicos.");
                await Capture("width-grouped");

                int presetId = Array.IndexOf(canonical, 2d) + 1;
                PartDefinition initial = _selected;
                await Pick(_atlasWidth, presetId);
                CheckCornerTest(ChosenAtlasWidth == 2 && _atlasRows.Where(row => row.Button.Visible)
                    .Select(row => row.Part.Category).Distinct().Count() >= 2 &&
                    _atlasRows.Where(row => row.Button.Visible).All(row => row.Part.Width == 2) &&
                    _atlasWidthGroups.All(group => group.Header.Visible == (group.Width == 2)),
                    "El ancho no filtró transversalmente, o dejó visibles cabeceras vacías.");

                await Pick(_atlasCategory, _atlasCategory.GetItemIndex(1 + (int)PartCategory.FuelTank));
                await Query(es ? "tanque" : "tank");
                CheckCornerTest(_atlasRows.Where(row => row.Button.Visible).Select(row => row.Part.Id)
                    .SequenceEqual(new[] { "tank_2x4", "tank_2x8" }) && _atlasSearch.HasFocus() &&
                    ChosenAtlasWidth == 2 && _atlasCategory.GetSelectedId() == 1 + (int)PartCategory.FuelTank,
                    "No se combinaron categoría, ancho y texto con orden de alto.");
                await Capture("width-combined");
                // No hay coincidencia: la altura 2 no se confunde con el
                // ancho 2 de una pieza distinta.
                Click(_atlasClear.GetGlobalRect().GetCenter());
                await Pick(_atlasWidth, presetId);
                await Query(es ? "tanque 1x2" : "tank 1x2");
                CheckCornerTest(_atlasEmpty.IsVisibleInTree() && Rows() == 0 && !_atlasBuy.Visible,
                    "El filtro tomó el alto por el ancho o dejó habilitada una compra oculta.");
                Click(_atlasClear.GetGlobalRect().GetCenter());
                await Wait();
                CheckCornerTest(Rows() == PartCatalog.All.Count && ChosenAtlasWidth is null &&
                    _atlasCategory.GetSelectedId() == 0 && _atlasSearch.Text == string.Empty &&
                    ReferenceEquals(_selected, initial) && _vessel.Parts.Count == 1 &&
                    File.ReadAllBytes(_careerPath).SequenceEqual(before) &&
                    File.ReadAllBytes(_designPath).SequenceEqual(savedDesign),
                    "Limpiar no restableció los filtros o los filtros modificaron carrera/diseño.");
                GD.Print($"ATLASWIDTH OK {size.X}x{size.Y} {(es ? "es" : "en")} sizes={canonical.Length} native=1 groups=1 combined=1 excludes_height=1 reset=1 no_write=1");
            }

            async System.Threading.Tasks.Task Pick(OptionButton option, int desired)
            {
                CheckCornerTest(desired >= 0 && desired < option.ItemCount, "Opción de filtro inexistente.");
                Click(option.GetGlobalRect().GetCenter());
                await Wait();
                PopupMenu popup = option.GetPopup();
                CheckCornerTest(popup.Visible && popup.Size.X > 10 && popup.Size.Y > 10, "No se abrió el filtro.");
                bool embedded = popup.IsEmbedded();
                int windowId = embedded ? tree.Root.GetWindowId() : popup.GetWindowId();
                Vector2? target = null;
                for (int y = 2; y < popup.Size.Y - 2 && target is null; y += 2)
                {
                    Vector2 local = new(popup.Size.X / 2f, y);
                    Vector2 point = embedded ? tree.Root.GetFinalTransform() * ((Vector2)popup.Position + local) : local;
                    Input.ParseInputEvent(new InputEventMouseMotion { WindowId = windowId, Position = point,
                        GlobalPosition = point, Relative = new Vector2(0, 2), Velocity = new Vector2(0, 120) });
                    Input.FlushBufferedEvents();
                    if (popup.GetFocusedItem() == desired) target = point;
                }
                CheckCornerTest(target is not null, $"El puntero no alcanzó la opción {desired} del filtro {option.Name}.");
                foreach (bool pressed in new[] { true, false })
                    Input.ParseInputEvent(new InputEventMouseButton { WindowId = windowId, Position = target!.Value,
                        GlobalPosition = target.Value, ButtonIndex = MouseButton.Left, Pressed = pressed });
                Input.FlushBufferedEvents();
                await Wait();
                CheckCornerTest(option.Selected == desired && !popup.Visible, $"No se aplicó la opción {desired} de {option.Name}.");
            }

            int Rows() => _atlasRows.Count(row => row.Button.Visible);
            Button Row(string id) => _atlasRows.Single(row => row.Part.Id == id).Button;
            async System.Threading.Tasks.Task Query(string value)
            {
                Click(_atlasSearch.GetGlobalRect().GetCenter());
                foreach (char ch in value) Press((Key)char.ToUpperInvariant(ch), ch);
                await Wait();
            }
            async System.Threading.Tasks.Task Capture(string state)
            {
                var image = tree.Root.GetTexture().GetImage();
                CheckCornerTest(image.GetSize() == size &&
                    image.SavePng(Path.Combine(evidence!, $"{size.Y}-{state}.png")) == Error.Ok, "Captura no válida.");
            }
            static void Press(Key key, char unicode = '\0')
            {
                foreach (bool down in new[] { true, false })
                    Input.ParseInputEvent(new InputEventKey { Keycode = key, Unicode = unicode, Pressed = down });
                Input.FlushBufferedEvents();
            }
            async System.Threading.Tasks.Task Wait()
            {
                for (int frame = 0; frame < 8; frame++)
                    await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            }
        }
        catch (Exception error)
        {
            GD.Print($"ATLASCATALOG FAIL {error}");
            tree.Quit(1);
        }
    }
}
