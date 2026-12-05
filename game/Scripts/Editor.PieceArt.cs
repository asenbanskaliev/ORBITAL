using Godot;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Editor
{
    private bool _editorPieceArtPreview = true;
    private static Texture2D? _editorStrutArt;
    private static Texture2D? _editorSeparatorArt;
    private static Texture2D? _editorShieldArt;
    private static Texture2D? _editorChuteArt;
    private static Texture2D? _editorCapsuleArt;
    private static Texture2D? _editorProbeArt;
    private static Texture2D? _editorLongStrutArt;
    private static Texture2D? _editorFuelPipeArt;
    private static Texture2D? _editorGravityRingArt;
    private static Texture2D? _editorFairingArt;
    private static Texture2D? _editorNoseConeArt;
    private static Texture2D? _editorFinArt;
    private static readonly System.Collections.Generic.Dictionary<string, Texture2D> TankArtCache = new();
    private static readonly System.Collections.Generic.Dictionary<string, Texture2D> PropulsionArtCache = new();
    private static readonly System.Collections.Generic.Dictionary<string, Texture2D> UtilityArtCache = new();
    private static readonly string[] UtilityArtIds = { "balloon_2x2", "wheel_1x1", "landing_leg", "docking_port_1x1", "battery_1x1", "base_core_2x2", "escape_tower_1x2" };
    private static readonly string[] PropulsionArtIds = { "engine_kolibri", "engine_hawk", "engine_valiant", "engine_frontier", "engine_titan", "rcs_thruster", "booster_solid_1x2" };

    private Texture2D? EditorPieceArt(string id)
    {
        if (!_editorPieceArtPreview)
            return null;
        if (AssemblyPieceArt(id) is Texture2D assembly)
            return assembly;
        if (System.Array.IndexOf(UtilityArtIds, id) >= 0)
        {
            if (!UtilityArtCache.TryGetValue(id, out var utility))
            {
                utility = GD.Load<Texture2D>($"res://Assets/Editor/Parts/{id.Replace('_', '-')}.svg");
                UtilityArtCache.Add(id, utility);
            }
            return utility;
        }
        if (System.Array.IndexOf(PropulsionArtIds, id) >= 0)
        {
            if (!PropulsionArtCache.TryGetValue(id, out var propulsion))
            {
                propulsion = GD.Load<Texture2D>($"res://Assets/Editor/Parts/{id.Replace('_', '-')}.svg");
                PropulsionArtCache.Add(id, propulsion);
            }
            return propulsion;
        }
        if (TankRegion(id).HasValue)
        {
            if (!TankArtCache.TryGetValue(id, out var tank))
            {
                tank = GD.Load<Texture2D>($"res://Assets/Editor/Parts/{id.Replace('_', '-')}.svg");
                TankArtCache.Add(id, tank);
            }
            return tank;
        }
        return id switch
        {
            "strut_1x1" => _editorStrutArt ??= GD.Load<Texture2D>("res://Assets/Editor/Parts/strut-1x1.svg"),
            "decoupler_2x1" => _editorSeparatorArt ??= GD.Load<Texture2D>("res://Assets/Editor/Parts/decoupler-2x1.svg"),
            "heat_shield_2x1" => _editorShieldArt ??= GD.Load<Texture2D>("res://Assets/Editor/Parts/heat-shield-2x1.svg"),
            "parachute_2x1" => _editorChuteArt ??= GD.Load<Texture2D>("res://Assets/Editor/Parts/parachute-2x1.svg"),
            "capsule_small" => _editorCapsuleArt ??= GD.Load<Texture2D>("res://Assets/Editor/Parts/capsule-small.svg"),
            "probe_core" => _editorProbeArt ??= GD.Load<Texture2D>("res://Assets/Editor/Parts/probe-core.svg"),
            "strut_1x4" => _editorLongStrutArt ??= GD.Load<Texture2D>("res://Assets/Editor/Parts/strut-1x4.svg"),
            "fuel_pipe_1x1" => _editorFuelPipeArt ??= GD.Load<Texture2D>("res://Assets/Editor/Parts/fuel-pipe-1x1.svg"),
            "gravity_ring_4x2" => _editorGravityRingArt ??= GD.Load<Texture2D>("res://Assets/Editor/Parts/gravity-ring-4x2.svg"),
            "fairing_2x2" => _editorFairingArt ??= GD.Load<Texture2D>("res://Assets/Editor/Parts/fairing-2x2.svg"),
            "nose_cone_2x2" => _editorNoseConeArt ??= GD.Load<Texture2D>("res://Assets/Editor/Parts/nose-cone-2x2.svg"),
            "fin_small" => _editorFinArt ??= GD.Load<Texture2D>("res://Assets/Editor/Parts/fin-small.svg"),
            _ => null,
        };
    }

    private void ApplyEditorPieceIcon(Button button, string id)
    {
        button.Icon = EditorPieceArt(id);
        // El tanque conserva su perfil alto al montarse. En el catálogo usa
        // el mismo perfil con encuadre cuadrado para no estirar la fila.
        if ((id is "tank_2x4" or "tank_1x2") && UsesAssemblyProfile(id))
            button.Icon = CivilAssemblyTankIcon(id) ?? AssemblyTankCatalogArt(id) ?? button.Icon;
        if (button.Icon is not null)
            button.AddThemeConstantOverride("icon_max_width", 16);
    }

    private bool DrawEditorPieceArt(PartInstance part, Vector2 topLeft, Vector2 bottomRight, bool disconnected)
    {
        // Los avisos y los colores elegidos por el jugador conservan el dibujo anterior.
        if (disconnected || part.CustomColor is not null || EditorPieceArt(part.Definition.Id) is not Texture2D art)
            return false;

        var size = bottomRight - topLeft;
        var center = topLeft + size * .5f;
        if ((part.Rotation & 1) != 0)
            size = new Vector2(size.Y, size.X);
        // Giramos la ilustración dentro de la misma huella que usa la cuadrícula.
        DrawSetTransform(center, -Mathf.Pi * .5f * part.Rotation);
        var target = new Rect2(-size * .5f, size);
        // Los perfiles ortográficos ya exportan exactamente la relación de su huella.
        Rect2? sourceRegion = UsesAssemblyProfile(part.Definition.Id) ? null : part.Definition.Id switch
        {
            "strut_1x4" => new Rect2(48, 0, 32, 128),
            "fin_small" or "booster_solid_1x2" or "landing_leg" or "escape_tower_1x2" => new Rect2(32, 0, 64, 128),
            "engine_frontier" => new Rect2(21, 0, 86, 128),
            "gravity_ring_4x2" => new Rect2(0, 32, 128, 64),
            _ => TankRegion(part.Definition.Id),
        };
        if (sourceRegion is Rect2 artRegion)
            DrawTextureRectRegion(art, target, artRegion);
        else
            DrawTextureRect(art, target, false);
        DrawSetTransform(Vector2.Zero);
        if (UsesAssemblyProfile(part.Definition.Id))
            DrawAssemblySaddles(part);
        return true;
    }

    private static Rect2? TankRegion(string id) => id switch
    {
        "tank_1x2" or "tank_2x4" or "tank_4x8" => new Rect2(32, 0, 64, 128),
        "tank_2x8" => new Rect2(48, 0, 32, 128),
        _ => null,
    };

    private async void RunEditorPieceArtTest()
    {
        try
        {
            string? path = System.Environment.GetEnvironmentVariable("ORS_EDITOR_VISUAL_EVIDENCE");
            if (string.IsNullOrWhiteSpace(path))
                throw new System.InvalidOperationException("Indica la carpeta de capturas nativas.");
            if (System.Environment.GetEnvironmentVariable("ORS_EDITOR_ART_ASSEMBLY_CIVIL") == "1")
            {
                await RunCivilAssemblyGeometryAudit();
                GetTree().Quit();
                return;
            }

            if (System.Environment.GetEnvironmentVariable("ORS_EDITOR_ART_ASSEMBLY_LATERAL") == "1")
            {
                await RunLateralAssemblyGeometryAudit();
                GetTree().Quit();
                return;
            }

            if (System.Environment.GetEnvironmentVariable("ORS_EDITOR_ART_ASSEMBLY") == "1")
            {
                await RunAssemblyGeometryAudit();
                GetTree().Quit();
                return;
            }

            if (System.Environment.GetEnvironmentVariable("ORS_EDITOR_ART_TANKS") == "1")
            {
                await RunEditorTankArtCase();
                GetTree().Quit();
                return;
            }

            if (System.Environment.GetEnvironmentVariable("ORS_EDITOR_ART_PROPULSION") == "1")
            {
                await RunEditorPropulsionArtCase();
                GetTree().Quit();
                return;
            }

            if (System.Environment.GetEnvironmentVariable("ORS_EDITOR_ART_SERVICE") == "1")
            {
                await RunEditorUtilityArtCase();
                GetTree().Quit();
                return;
            }

            bool english = System.Environment.GetEnvironmentVariable("ORS_EDITOR_ART_ENGLISH") == "1";
            var size = english ? new Vector2I(1920, 1080) : new Vector2I(1280, 720);
            GetWindow().ContentScaleSize = size;
            GetWindow().Size = size;
            Localization.SetLanguage(english ? Language.English : Language.Spanish);
            _vessel = new Vessel(DeckText("Muestra de montaje", "Assembly sample"));
            bool recovery = System.Environment.GetEnvironmentVariable("ORS_EDITOR_ART_RECOVERY") == "1";
            bool command = System.Environment.GetEnvironmentVariable("ORS_EDITOR_ART_COMMAND") == "1";
            bool utility = System.Environment.GetEnvironmentVariable("ORS_EDITOR_ART_STRUCTURE") == "1";
            bool aero = System.Environment.GetEnvironmentVariable("ORS_EDITOR_ART_AERO") == "1";
            string? thirdId = aero ? "nose_cone_2x2" : utility ? "gravity_ring_4x2" : null;
            string firstId = aero ? "fin_small" : utility ? "strut_1x4" : command ? "capsule_small" : recovery ? "heat_shield_2x1" : "decoupler_2x1";
            string secondId = aero ? "fairing_2x2" : utility ? "fuel_pipe_1x1" : command ? "probe_core" : recovery ? "parachute_2x1" : "strut_1x1";
            PartInstance horizontal;
            PartInstance vertical;
            PartInstance alternate;
            PartInstance? third = null;
            if (aero)
            {
                Add("tank_4x8", -1, 0);
                Add("capsule_small", 0, 8);
                horizontal = Add(firstId, 3, 4);
                alternate = Add(secondId, 2, 8);
                vertical = Add(firstId, -3, 6, 1);
                third = Add(thirdId!, 0, 10);
            }
            else if (utility)
            {
                Add("tank_4x8", -1, 0);
                Add("capsule_small", 0, 10);
                horizontal = Add(firstId, -2, 4);
                alternate = Add(secondId, 3, 5);
                vertical = Add(firstId, -5, 3, 1);
                // Huella de cuatro por dos sobre el depósito ancho.
                third = Add(thirdId!, -1, 8);
            }
            else if (command)
            {
                Add("tank_4x8", -1, 0);
                horizontal = Add(firstId, 0, 8);
                alternate = Add(secondId, 2, 8);
                vertical = Add(firstId, 3, 5, 1);
            }
            else if (recovery)
            {
                horizontal = Add(firstId, 0, 5);
                Add("capsule_small", 0, 6);
                alternate = Add(secondId, 0, 8);
                vertical = Add(firstId, 2, 6, 1);
            }
            else
            {
                Add("engine_hawk", 0, 0);
                Add("tank_2x4", 0, 2);
                horizontal = Add(firstId, 0, 6);
                Add("tank_2x4", 0, 7);
                Add("capsule_small", 0, 11);
                vertical = Add(firstId, 2, 4, 1);
                alternate = Add(secondId, -1, 5);
                Add(secondId, -1, 6, 1);
            }
            UpdateStatus();
            for (int i = 0; i < 10; i++)
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (GetWindow().Size != size || GetViewportRect().Size != (Vector2)size || !_vessel.Validate().IsValid)
                throw new System.InvalidOperationException("No se pudo preparar la muestra o el tamaño exacto.");

            Button? firstButton = null;
            Button? secondButton = null;
            Button? thirdButton = null;
            foreach (var pair in _editorPartLabels)
            {
                if (pair.Value.Id == firstId) firstButton = pair.Key;
                if (pair.Value.Id == secondId) secondButton = pair.Key;
                if (pair.Value.Id == thirdId) thirdButton = pair.Key;
            }
            if (secondButton is null || firstButton is null)
                throw new System.InvalidOperationException("Faltan las dos entradas del catálogo.");

            string design = VesselDesignStore.ToJson(_vessel);
            int stages = _vessel.Stages.Count;
            double funds = _career.Funds;
            double mass = _vessel.TotalMass;
            MoveMouse(new Vector2(size.X - 12, size.Y - 12));
            _paletteScroll.EnsureControlVisible(aero ? firstButton : utility ? secondButton : firstButton);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            Rect2 beforeFirst = firstButton.GetGlobalRect();
            Rect2 beforeSecond = secondButton.GetGlobalRect();
            Rect2 beforeRing = thirdButton?.GetGlobalRect() ?? default;
            _editorPieceArtPreview = false;
            ApplyEditorPieceIcon(firstButton, firstId);
            ApplyEditorPieceIcon(secondButton, secondId);
            if (thirdButton is not null)
                ApplyEditorPieceIcon(thirdButton, thirdId!);
            using Image before = await CaptureEditorPieceArt("antes");
            _editorPieceArtPreview = true;
            ApplyEditorPieceIcon(firstButton, firstId);
            ApplyEditorPieceIcon(secondButton, secondId);
            if (thirdButton is not null)
                ApplyEditorPieceIcon(thirdButton, thirdId!);
            using Image after = await CaptureEditorPieceArt("despues");
            if (firstButton.Icon is null || secondButton.Icon is null || ReferenceEquals(firstButton.Icon, secondButton.Icon)
                || beforeFirst != firstButton.GetGlobalRect() || beforeSecond != secondButton.GetGlobalRect()
                || !_paletteScroll.GetGlobalRect().Intersects(beforeFirst) || !_paletteScroll.GetGlobalRect().Intersects(beforeSecond)
                || Changed(before, after, beforeFirst) < 20 || Changed(before, after, beforeSecond) < 20
                || Changed(before, after, Area(horizontal)) < 100 || Changed(before, after, Area(vertical)) < 100
                || Changed(before, after, Area(alternate)) < 100
                || (thirdId is not null && (thirdButton is null || thirdButton.Icon is null || third is null
                    || !_paletteScroll.GetGlobalRect().Intersects(beforeRing) || beforeRing != thirdButton.GetGlobalRect()
                    || Changed(before, after, beforeRing) < 20 || Changed(before, after, Area(third)) < 100))
                || design != VesselDesignStore.ToJson(_vessel) || stages != _vessel.Stages.Count
                || funds != _career.Funds || mass != _vessel.TotalMass)
                throw new System.InvalidOperationException("El arte, catálogo, giro o aislamiento no pasó.");

            string subjects = aero ? "carenado=True cono=True aleta=True" : utility ? "estructuraLarga=True tuberia=True anillo=True" : command ? "capsula=True sonda=True" : recovery ? "escudo=True paracaidas=True" : "soporte=True separador=True";
            GD.Print($"EDITORARTE OK size={size.X}x{size.Y} {subjects} giro=True catalogo=True sinCambios=True");
            GetTree().Quit();
        }
        catch (System.Exception error)
        {
            GD.Print($"EDITORARTE FALLO: {error}");
            GetTree().Quit(1);
        }

        PartInstance Add(string id, int x, int y, int rotation = 0) => _vessel.AddPart(PartCatalog.Require(id), x, y, rotation);
    }

    private async System.Threading.Tasks.Task RunEditorTankArtCase()
    {
        bool english = System.Environment.GetEnvironmentVariable("ORS_EDITOR_ART_ENGLISH") == "1";
        var size = english ? new Vector2I(1920, 1080) : new Vector2I(1280, 720);
        GetWindow().ContentScaleSize = size;
        GetWindow().Size = size;
        Localization.SetLanguage(english ? Language.English : Language.Spanish);
        _vessel = new Vessel(DeckText("Muestra de depósitos", "Tank assembly sample"));
        var shortTank = Add("tank_1x2", 2, 9);
        var midTank = Add("tank_2x4", 0, 8);
        var longTank = Add("tank_2x8", -4, 14, 1);
        var wideTank = Add("tank_4x8", -1, 0);
        var turned = Add("tank_1x2", -3, 6, 1);
        Add("capsule_small", 0, 12);
        var parts = new[] { shortTank, midTank, longTank, wideTank, turned };
        UpdateStatus();
        for (int i = 0; i < 10; i++)
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        if (GetWindow().Size != size || GetViewportRect().Size != (Vector2)size || !_vessel.Validate().IsValid)
            throw new System.InvalidOperationException("No se pudo preparar la muestra de depósitos o su tamaño exacto.");

        var buttons = new System.Collections.Generic.List<(Button Button, string Id, Rect2 Bounds)>();
        foreach (var pair in _editorPartLabels)
            if (TankRegion(pair.Value.Id).HasValue)
                buttons.Add((pair.Key, pair.Value.Id, pair.Key.GetGlobalRect()));
        if (buttons.Count != 4)
            throw new System.InvalidOperationException("Faltan entradas de depósitos en el catálogo.");
        _paletteScroll.EnsureControlVisible(buttons[3].Button);
        MoveMouse(new Vector2(size.X - 12, size.Y - 12));
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        for (int i = 0; i < buttons.Count; i++)
        {
            var entry = buttons[i];
            buttons[i] = (entry.Button, entry.Id, entry.Button.GetGlobalRect());
        }
        string design = VesselDesignStore.ToJson(_vessel);
        double funds = _career.Funds, mass = _vessel.TotalMass;
        _editorPieceArtPreview = false;
        foreach (var entry in buttons)
            ApplyEditorPieceIcon(entry.Button, entry.Id);
        using Image antes = await CaptureEditorPieceArt("antes");
        _editorPieceArtPreview = true;
        foreach (var entry in buttons)
            ApplyEditorPieceIcon(entry.Button, entry.Id);
        using Image despues = await CaptureEditorPieceArt("despues");
        foreach (var entry in buttons)
            if (entry.Button.Icon is null || entry.Bounds != entry.Button.GetGlobalRect()
                || !_paletteScroll.GetGlobalRect().Intersects(entry.Bounds) || Changed(antes, despues, entry.Bounds) < 30)
                throw new System.InvalidOperationException($"Miniatura no visible o cambió el catálogo: {entry.Id}.");
        foreach (var part in parts)
            if (Changed(antes, despues, Area(part)) < 100)
                throw new System.InvalidOperationException($"El montaje no muestra {part.Definition.Id} con giro {part.Rotation}.");
        if (design != VesselDesignStore.ToJson(_vessel) || funds != _career.Funds || mass != _vessel.TotalMass)
            throw new System.InvalidOperationException("Cambió el plano, la economía o la masa.");
        GD.Print($"EDITORARTE OK size={size.X}x{size.Y} tanques=4 giro=True catalogo=True sinCambios=True");

        PartInstance Add(string id, int x, int y, int rotation = 0) => _vessel.AddPart(PartCatalog.Require(id), x, y, rotation);
    }

    private async System.Threading.Tasks.Task RunEditorPropulsionArtCase()
    {
        bool english = System.Environment.GetEnvironmentVariable("ORS_EDITOR_ART_ENGLISH") == "1";
        var size = english ? new Vector2I(1920, 1080) : new Vector2I(1280, 720);
        GetWindow().ContentScaleSize = size;
        GetWindow().Size = size;
        Localization.SetLanguage(english ? Language.English : Language.Spanish);
        _vessel = new Vessel(DeckText("Muestra de propulsión", "Propulsion assembly sample"));
        Add("tank_4x8", -2, 5);
        Add("capsule_small", -1, 13);
        var parts = new[]
        {
            Add("engine_titan", -2, 0), Add("engine_hawk", -4, 7),
            Add("engine_valiant", 2, 7), Add("engine_frontier", 2, 10),
            Add("engine_kolibri", -3, 10), Add("rcs_thruster", -3, 11),
            Add("booster_solid_1x2", 2, 5), Add("engine_frontier", -5, 12, 1),
        };
        UpdateStatus();
        for (int i = 0; i < 10; i++)
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        if (GetWindow().Size != size || GetViewportRect().Size != (Vector2)size || !_vessel.Validate().IsValid)
            throw new System.InvalidOperationException("No se pudo preparar la muestra de propulsión o su tamaño exacto.");

        var buttons = new System.Collections.Generic.List<(Button Button, string Id)>();
        Button? rcs = null;
        foreach (var pair in _editorPartLabels)
        {
            if (pair.Value.Id == "rcs_thruster") rcs = pair.Key;
            else if (System.Array.IndexOf(PropulsionArtIds, pair.Value.Id) >= 0) buttons.Add((pair.Key, pair.Value.Id));
        }
        if (buttons.Count != 6 || rcs is null)
            throw new System.InvalidOperationException("Faltan entradas de propulsión en el catálogo.");
        _paletteScroll.EnsureControlVisible(buttons[5].Button);
        MoveMouse(new Vector2(size.X - 12, size.Y - 12));
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

        string design = VesselDesignStore.ToJson(_vessel);
        double funds = _career.Funds, mass = _vessel.TotalMass;
        var bounds = buttons.ConvertAll(entry => entry.Button.GetGlobalRect());
        _editorPieceArtPreview = false;
        foreach (var entry in buttons) ApplyEditorPieceIcon(entry.Button, entry.Id);
        using Image antes = await CaptureEditorPieceArt("antes");
        _editorPieceArtPreview = true;
        foreach (var entry in buttons) ApplyEditorPieceIcon(entry.Button, entry.Id);
        using Image despues = await CaptureEditorPieceArt("despues");
        for (int i = 0; i < buttons.Count; i++)
        {
            var entry = buttons[i];
            if (entry.Button.Icon is null || bounds[i] != entry.Button.GetGlobalRect()
                || !_paletteScroll.GetGlobalRect().Intersects(bounds[i]) || Changed(antes, despues, bounds[i]) < 20)
                throw new System.InvalidOperationException($"Miniatura no visible o cambió el catálogo: {entry.Id}.");
        }
        foreach (var part in parts)
            if (Changed(antes, despues, Area(part)) < 100)
                throw new System.InvalidOperationException($"El montaje no muestra {part.Definition.Id} con giro {part.Rotation}.");

        _paletteScroll.EnsureControlVisible(rcs);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        Rect2 beforeRcs = rcs.GetGlobalRect();
        _editorPieceArtPreview = false;
        ApplyEditorPieceIcon(rcs, "rcs_thruster");
        using Image antesRcs = await CaptureEditorPieceArt("antes-rcs");
        _editorPieceArtPreview = true;
        ApplyEditorPieceIcon(rcs, "rcs_thruster");
        using Image despuesRcs = await CaptureEditorPieceArt("despues-rcs");
        if (rcs.Icon is null || !_paletteScroll.GetGlobalRect().Intersects(beforeRcs)
            || beforeRcs != rcs.GetGlobalRect() || Changed(antesRcs, despuesRcs, beforeRcs) < 20)
            throw new System.InvalidOperationException("No se muestra la miniatura RCS.");
        if (design != VesselDesignStore.ToJson(_vessel) || funds != _career.Funds || mass != _vessel.TotalMass)
            throw new System.InvalidOperationException("Cambió el plano, la economía o la masa.");
        GD.Print($"EDITORARTE OK size={size.X}x{size.Y} propulsion=7 giro=True catalogo=True sinCambios=True");

        PartInstance Add(string id, int x, int y, int rotation = 0) => _vessel.AddPart(PartCatalog.Require(id), x, y, rotation);
    }

    private async System.Threading.Tasks.Task RunEditorUtilityArtCase()
    {
        bool english = System.Environment.GetEnvironmentVariable("ORS_EDITOR_ART_ENGLISH") == "1";
        var size = english ? new Vector2I(1920, 1080) : new Vector2I(1280, 720);
        GetWindow().ContentScaleSize = size;
        GetWindow().Size = size;
        Localization.SetLanguage(english ? Language.English : Language.Spanish);
        _vessel = new Vessel(DeckText("Muestra de apoyo y servicio", "Support and service assembly sample"));
        Add("tank_4x8", -2, 3);
        Add("capsule_small", -1, 11);
        var parts = new[]
        {
            Add("base_core_2x2", -1, 1), Add("wheel_1x1", -2, 1),
            Add("landing_leg", 1, 1), Add("landing_leg", -4, 4, 1),
            Add("balloon_2x2", 2, 8), Add("battery_1x1", -3, 7),
            Add("docking_port_1x1", 2, 6), Add("escape_tower_1x2", 0, 13),
        };
        UpdateStatus();
        for (int i = 0; i < 10; i++)
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        if (GetWindow().Size != size || GetViewportRect().Size != (Vector2)size || !_vessel.Validate().IsValid)
            throw new System.InvalidOperationException("No se pudo preparar la muestra de servicio o su tamaño exacto.");

        var groups = new System.Collections.Generic.List<(Button Button, string Id)>[]
        {
            new(), new(), new(),
        };
        foreach (var pair in _editorPartLabels)
        {
            if (System.Array.IndexOf(UtilityArtIds, pair.Value.Id) < 0)
                continue;
            int index = pair.Value.Category switch
            {
                PartCategory.Utility => 0,
                PartCategory.Structural => 1,
                PartCategory.Docking => 2,
                _ => throw new System.InvalidOperationException($"Categoría no prevista: {pair.Value.Id}."),
            };
            groups[index].Add((pair.Key, pair.Value.Id));
        }
        if (groups[0].Count != 4 || groups[1].Count != 2 || groups[2].Count != 1)
            throw new System.InvalidOperationException("Faltan entradas de apoyo y servicio en el catálogo.");

        string design = VesselDesignStore.ToJson(_vessel);
        double funds = _career.Funds, mass = _vessel.TotalMass;
        MoveMouse(new Vector2(size.X - 12, size.Y - 12));
        for (int group = 0; group < groups.Length; group++)
        {
            var buttons = groups[group];
            _paletteScroll.EnsureControlVisible(buttons[^1].Button);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            var bounds = buttons.ConvertAll(entry => entry.Button.GetGlobalRect());
            string suffix = group == 0 ? "" : $"-{group}";
            _editorPieceArtPreview = false;
            foreach (var entry in buttons) ApplyEditorPieceIcon(entry.Button, entry.Id);
            using Image antes = await CaptureEditorPieceArt("antes" + suffix);
            _editorPieceArtPreview = true;
            foreach (var entry in buttons) ApplyEditorPieceIcon(entry.Button, entry.Id);
            using Image despues = await CaptureEditorPieceArt("despues" + suffix);
            for (int i = 0; i < buttons.Count; i++)
            {
                var entry = buttons[i];
                if (entry.Button.Icon is null || bounds[i] != entry.Button.GetGlobalRect()
                    || !_paletteScroll.GetGlobalRect().Intersects(bounds[i]) || Changed(antes, despues, bounds[i]) < 20)
                    throw new System.InvalidOperationException($"Miniatura no visible o cambió el catálogo: {entry.Id}.");
            }
            if (group == 0)
                foreach (var part in parts)
                    if (Changed(antes, despues, Area(part)) < 100)
                        throw new System.InvalidOperationException($"El montaje no muestra {part.Definition.Id} con giro {part.Rotation}.");
        }
        if (design != VesselDesignStore.ToJson(_vessel) || funds != _career.Funds || mass != _vessel.TotalMass)
            throw new System.InvalidOperationException("Cambió el plano, la economía o la masa.");
        GD.Print($"EDITORARTE OK size={size.X}x{size.Y} servicio=7 giro=True catalogo=True sinCambios=True");

        PartInstance Add(string id, int x, int y, int rotation = 0) => _vessel.AddPart(PartCatalog.Require(id), x, y, rotation);
    }

    private async System.Threading.Tasks.Task<Image> CaptureEditorPieceArt(string label)
    {
        QueueRedraw();
        for (int i = 0; i < 3; i++)
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        Image shot = GetViewport().GetTexture().GetImage();
        string path = System.Environment.GetEnvironmentVariable("ORS_EDITOR_VISUAL_EVIDENCE")!;
        if (shot.IsEmpty() || shot.SavePng(System.IO.Path.Combine(path, label + ".png")) != Error.Ok)
        {
            shot.Dispose();
            throw new System.InvalidOperationException("Falló la captura " + label);
        }
        return shot;
    }

    private Rect2 Area(PartInstance part)
    {
        GridRect rect = GridRect.Of(part);
        Vector2 top = ToScreen(rect.MinX, rect.MaxY);
        return new Rect2(top, ToScreen(rect.MaxX, rect.MinY) - top).Grow(-2f);
    }

    private static int Changed(Image before, Image after, Rect2 region)
    {
        int count = 0;
        int left = (int)System.Math.Max(0f, region.Position.X);
        int right = (int)System.Math.Min(before.GetWidth(), region.End.X);
        int top = (int)System.Math.Max(0f, region.Position.Y);
        int bottom = (int)System.Math.Min(before.GetHeight(), region.End.Y);
        for (int y = top; y < bottom; y++)
        for (int x = left; x < right; x++)
            if (!before.GetPixel(x, y).IsEqualApprox(after.GetPixel(x, y)))
                count++;
        return count;
    }
}
