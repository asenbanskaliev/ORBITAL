using System.Text.Json.Nodes;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.Tutorials;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

public sealed class ReflectionPersistenceTests : IDisposable
{
    private readonly string _profile = Path.Combine(Path.GetTempPath(), "ors-reflection-schema-" + Guid.NewGuid().ToString("N"));

    public ReflectionPersistenceTests() => Directory.CreateDirectory(_profile);
    public void Dispose() => Directory.Delete(_profile, recursive: true);

    private const string FixtureDefinition = "strut_1x4";
    private static PartInstance FixturePart(Vessel vessel) => Assert.Single(vessel.Parts, p => p.Definition.Id == FixtureDefinition);

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void LegacyBlueprintReadsUnreflectedAndWritesUnchangedDefaultVersion(int legacy)
    {
        var model = Blueprint();
        var current = VesselDesignStore.Capture(model);
        Assert.Equal(2, current.Version);
        Assert.DoesNotContain("VisualReflection", VesselDesignStore.ToJson(current), StringComparison.Ordinal);
        current.Version = legacy;
        var loaded = VesselDesignStore.FromEditorJson(VesselDesignStore.ToJson(current));
        Assert.Null(loaded.StageDraft);
        Assert.Equal(VisualReflection.None, FixturePart(loaded.Model).Reflection);
        Assert.Equal(1, FixturePart(loaded.Model).Rotation);
        Assert.Equal(2, VesselDesignStore.Capture(loaded.Model).Version);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void OptInBlueprintKeepsBothLocalFlagsSeparateFromRotationAndPlacementSymmetry(int axes)
    {
        var model = Blueprint();
        var part = FixturePart(model);
        var existing = model.Clone(); // Matches the one-edit editor undo's independent clone path.
        int count = model.Parts.Count;
        GridRect rect = GridRect.Of(part);
        double inertia = model.Inertia;
        part.Reflection = (VisualReflection)axes;
        model.RecalculateMassProperties();
        Assert.Equal(rect, GridRect.Of(part));
        Assert.Equal(inertia, model.Inertia);
        Assert.Equal(count, model.Parts.Count);
        Assert.True(model.Validate().IsValid);
        Assert.Equal(VisualReflection.None, FixturePart(existing).Reflection);
        Assert.Equal((VisualReflection)axes, FixturePart(model.Clone()).Reflection);
        Assert.Equal(1, part.Rotation);

        string path = FilePath("blueprint.json");
        VesselDesignStore.Save(model, path);
        Assert.Equal(4, VersionAt(File.ReadAllText(path)));
        var loaded = VesselDesignStore.LoadEditorFile(path);
        Assert.Null(loaded.StageDraft);
        Assert.Equal(VisualReflection.None, FixturePart(existing).Reflection);
        Assert.Equal((VisualReflection)axes, FixturePart(loaded.Model).Reflection);
        Assert.Equal(1, FixturePart(loaded.Model).Rotation);
        Assert.Equal(rect, GridRect.Of(FixturePart(loaded.Model)));

        var mirror = new Vessel("Independent placement symmetry fixture");
        mirror.AddMirrored(PartCatalog.Require(FixtureDefinition), 1, 1, 1, axisX: 0);
        Assert.Equal(2, mirror.Parts.Count);
        Assert.All(mirror.Parts, p => Assert.Equal(VisualReflection.None, p.Reflection));
        Assert.Contains(mirror.Parts, p => p.Rotation == 3);
    }

    [Fact]
    public void LegacyStageDraftThenOptInPreservesIdentityAssignmentAndAutomaticConversion()
    {
        var model = Blueprint();
        string path = FilePath("stage.json");
        int engine = model.Parts.First(p => p.IsEngine).Id;
        var initial = VesselDesignStore.SaveStageDraft(model, path, new Dictionary<int, int> { [engine] = 1 });
        string legacy = File.ReadAllText(path);
        Assert.Equal(3, VersionAt(legacy));
        Assert.DoesNotContain("VisualReflection", legacy, StringComparison.Ordinal);
        var loadedLegacy = VesselDesignStore.LoadEditorFile(path);
        Assert.Equal(VisualReflection.None, FixturePart(loadedLegacy.Model).Reflection);
        AssertEquivalent(initial, loadedLegacy.StageDraft!);
        Assert.Equal(legacy, File.ReadAllText(path));

        FixturePart(loadedLegacy.Model).Reflection = VisualReflection.Horizontal | VisualReflection.Vertical;
        var combined = VesselDesignStore.SaveStageDraft(loadedLegacy.Model, path, loadedLegacy.StageDraft!.TargetByRuntimePart, loadedLegacy.StageDraft);
        Assert.Equal(4, VersionAt(File.ReadAllText(path)));
        var restored = VesselDesignStore.LoadEditorFile(path);
        AssertEquivalent(combined, restored.StageDraft!);
        Assert.Equal(initial.NextStableId, restored.StageDraft!.NextStableId);
        Assert.Equal(VisualReflection.Horizontal | VisualReflection.Vertical, FixturePart(restored.Model).Reflection);

        VesselDesignStore.Save(restored.Model, path); // The stock automatic-stage action takes this route.
        var automatic = VesselDesignStore.LoadEditorFile(path);
        Assert.Equal(4, VersionAt(File.ReadAllText(path)));
        Assert.Null(automatic.StageDraft);
        Assert.Equal(VisualReflection.Horizontal | VisualReflection.Vertical, FixturePart(automatic.Model).Reflection);
    }

    [Theory]
    [InlineData(2, 1, FixtureDefinition)]
    [InlineData(3, 2, FixtureDefinition)]
    [InlineData(4, 0, FixtureDefinition)]
    [InlineData(4, -1, FixtureDefinition)]
    [InlineData(4, 4, FixtureDefinition)]
    [InlineData(4, 1, "capsule_small")]
    public void InvalidBlueprintIsRejectedAndFallbackDoesNotModifyLiveOrBackup(int version, int axes, string id)
    {
        string path = FilePath("backup.json");
        var model = Blueprint();
        VesselDesignStore.Save(model, path);
        VesselDesignStore.Save(model, path);
        var node = JsonNode.Parse(File.ReadAllText(path))!;
        node["Version"] = version;
        var parts = node["Parts"]!.AsArray();
        Assert.Single(parts, p => (string?)p!["DefinitionId"] == id)!["VisualReflection"] = axes;
        string invalid = node.ToJsonString();
        File.WriteAllText(path, invalid);
        byte[] backup = File.ReadAllBytes(path + ".bak");
        Assert.Throws<DesignException>(() => VesselDesignStore.FromEditorJson(invalid));
        Assert.Equal(VisualReflection.None, FixturePart(VesselDesignStore.LoadFile(path, out bool fromBackup)).Reflection);
        Assert.True(fromBackup);
        Assert.Equal(invalid, File.ReadAllText(path));
        Assert.Equal(backup, File.ReadAllBytes(path + ".bak"));
    }

    [Fact]
    public void InvalidWriteDoesNotRotateEitherBlueprintOrFlightBackup()
    {
        var fleet = Fleet();
        var sim = fleet.Active!;
        var part = FixturePart(sim.Vessel);
        string blueprint = FilePath("blueprint.json"), save = FilePath("flight.json");
        for (int i = 0; i < 2; i++)
        {
            VesselDesignStore.Save(sim.Vessel, blueprint);
            SaveGameService.Save(sim, save);
        }
        string[] paths = [blueprint, blueprint + ".bak", save, save + ".bak"];
        byte[][] before = paths.Select(File.ReadAllBytes).ToArray();
        part.Reflection = (VisualReflection)64;
        Assert.Throws<DesignException>(() => VesselDesignStore.Save(sim.Vessel, blueprint));
        Assert.Throws<SaveGameException>(() => SaveGameService.Save(sim, save));
        for (int i = 0; i < paths.Length; i++)
            Assert.Equal(before[i], File.ReadAllBytes(paths[i]));
    }

    [Theory]
    [InlineData(6, 1, FixtureDefinition)]
    [InlineData(7, -1, FixtureDefinition)]
    [InlineData(7, 4, FixtureDefinition)]
    [InlineData(7, 2, "capsule_small")]
    public void FlightRejectsWrongVersionUnknownFlagsAndUnsupportedParts(int version, int axes, string id)
    {
        var fleet = Fleet();
        var node = JsonNode.Parse(SaveGameService.ToJson(SaveGameService.Capture(fleet.Active!)))!;
        node["Version"] = version;
        Assert.Single(node["Vessel"]!["Parts"]!.AsArray(), p => (string?)p!["DefinitionId"] == id)!["VisualReflection"] = axes;
        Assert.Throws<SaveGameException>(() => SaveGameService.Load(node.ToJsonString(), fleet.Active!.World));
    }

    [Fact]
    public void LegacyV6CheckpointReopensAfterV7OptInAndMixedFleetRestoresSilently()
    {
        var fleet = Fleet();
        var active = fleet.Active!;
        var store = new FlightCheckpointStore(_profile);
        var tutorial = new TutorialProgress();
        string regular = FilePath("partida.json"), career = FilePath("carrera.json");
        File.WriteAllText(regular, "ordinary flight protected");
        File.WriteAllText(career, "ordinary career protected");
        var legacy = FleetSaveService.Capture(fleet, tutorial, 2);
        Assert.All(legacy.Vessels, save => Assert.Equal(6, save.Version));
        Assert.DoesNotContain("VisualReflection", FleetSaveService.ToJson(legacy), StringComparison.Ordinal);
        store.Capture("Legacy v6", fleet, tutorial, 2);
        string path = FilePath(FlightCheckpointStore.HistoryFileName);
        string historyBefore = File.ReadAllText(path);

        FixturePart(active.Vessel).Reflection = VisualReflection.Vertical;
        var optIn = FleetSaveService.Capture(fleet, tutorial, 2, active);
        Assert.Equal(new[] { 6, 7 }, optIn.Vessels.Select(s => s.Version));
        var copied = FleetSaveService.Restore(FleetSaveService.FromJson(FleetSaveService.ToJson(optIn)), active.World);
        Assert.Equal(VisualReflection.None, FixturePart(copied[0].Vessel).Reflection);
        Assert.Equal(VisualReflection.Vertical, FixturePart(copied[1].Vessel).Reflection);
        Assert.Equal(1, FixturePart(copied[1].Vessel).Rotation);
        store.Capture("Guardian v7", fleet, tutorial, 2);
        string historyAfter = File.ReadAllText(path);
        Assert.Contains(JsonNode.Parse(historyBefore)!["Entries"]!.AsArray()[0]!["Sha256"]!.GetValue<string>(), historyAfter, StringComparison.Ordinal);
        Assert.Equal(new[] { "Legacy v6", "Guardian v7" }, store.ListNames());
        var old = store.Restore("Legacy v6", 2);
        var latest = store.Restore("Guardian v7", 2);
        Assert.Equal(VisualReflection.None, FixturePart(old.Fleet.Active!.Vessel).Reflection);
        Assert.Equal(VisualReflection.Vertical, FixturePart(latest.Fleet.Active!.Vessel).Reflection);
        Assert.Equal(active.Time, latest.Fleet.Active.Time);
        Assert.Equal(active.RigidBody.Position, latest.Fleet.Active.RigidBody.Position);
        Assert.Equal(historyAfter, File.ReadAllText(path));
        Assert.Equal("ordinary flight protected", File.ReadAllText(regular));
        Assert.Equal("ordinary career protected", File.ReadAllText(career));
    }

    private static Vessel Blueprint()
    {
        var vessel = SampleVessel.TwoStage();
        vessel.AddPart(PartCatalog.Require(FixtureDefinition), 2, 10, 1);
        Assert.True(vessel.Validate().IsValid);
        return vessel;
    }

    private static VesselFleet Fleet()
    {
        var world = DefaultSolarSystem.Create();
        var fleet = new VesselFleet(world);
        var earth = world.Require("Earth");
        for (int i = 0; i < 2; i++)
            fleet.Add(Blueprint(), earth, new OrbitalState(30, new Vec2d(earth.Radius + 1000, 0), Vec2d.Zero));
        fleet.SetActive(1);
        return fleet;
    }

    private static void AssertEquivalent(BlueprintStageDraft expected, BlueprintStageDraft actual)
    {
        Assert.Equal(expected.NextStableId, actual.NextStableId);
        Assert.Equal(expected.StableIdByRuntimePart.OrderBy(p => p.Key), actual.StableIdByRuntimePart.OrderBy(p => p.Key));
        Assert.Equal(expected.TargetByRuntimePart.OrderBy(p => p.Key), actual.TargetByRuntimePart.OrderBy(p => p.Key));
    }

    private string FilePath(string name) => Path.Combine(_profile, name);
    private static int VersionAt(string json) => JsonNode.Parse(json)!["Version"]!.GetValue<int>();
}
