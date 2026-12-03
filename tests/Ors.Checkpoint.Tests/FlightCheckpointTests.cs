using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Ors.Core.Career;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.Tutorials;
using Ors.Core.World;
using Ors.Game;
using Xunit;

namespace Ors.Checkpoint.Tests;

public sealed class FlightCheckpointTests : IDisposable
{
    private readonly string _profile = Path.Combine(Path.GetTempPath(), $"ors-checkpoint-{Guid.NewGuid():N}");

    public void Dispose()
    {
        if (Directory.Exists(_profile))
        {
            Directory.Delete(_profile, recursive: true);
        }
    }

    [Fact]
    public void RoundTripIsDetachedAndKeepsWorldClockSelectedFleetAndResources()
    {
        var settings = new WorldSettings
        {
            Difficulty = Difficulty.Hard, TerrainSeed = 4242,
            Sandbox = SandboxOptions.None with { NoHeatDamage = true },
        };
        var fleet = Fixture(settings);
        fleet.Difficulty = new FlightDifficulty(1.2, 1.3, 1.5);
        var active = fleet.Active!;
        active.LandingPaid = true;
        var tutorials = new TutorialProgress();
        tutorials.Complete(FlightTutorial.TutorialId);
        string regular = Write("partida.json", "ordinary save bytes");
        string career = Write("carrera.json", "ordinary career bytes");
        var store = new FlightCheckpointStore(_profile);
        store.Capture("Antes de órbita", fleet, tutorials, 3);

        byte[] historyBefore = File.ReadAllBytes(History);
        var restored = store.Restore("ANTES DE O\u0301RBITA", 3);
        Assert.Equal("Antes de órbita", Assert.Single(store.ListNames()));
        Assert.Equal(settings, restored.World);
        Assert.Equal(settings.TerrainSeed, restored.System.Settings.TerrainSeed);
        Assert.Equal(settings.Difficulty, restored.System.Settings.Difficulty);
        Assert.Equal(fleet.Difficulty, restored.Fleet.Difficulty);
        Assert.Equal(fleet.Sandbox, restored.Fleet.Sandbox);
        Assert.Equal(fleet.Warp.Index, restored.Fleet.Warp.Index);
        Assert.Equal(fleet.Warp.MaxPhysicsIndex, restored.Fleet.Warp.MaxPhysicsIndex);
        Assert.Equal(3, restored.CareerMissionsAtCapture);
        Assert.True(restored.Tutorials.IsCompleted(FlightTutorial.TutorialId));
        Assert.NotSame(active.World, restored.System);
        Assert.Equal(2, restored.Fleet.Vessels.Count);
        Assert.Same(restored.Fleet.Vessels[1], restored.Fleet.Active);
        for (int i = 0; i < 2; i++)
        {
            var old = fleet.Vessels[i];
            var copy = restored.Fleet.Vessels[i];
            Assert.NotSame(old, copy);
            Assert.NotSame(old.Vessel, copy.Vessel);
            Assert.Same(restored.System, copy.World);
            Assert.Equal(old.Time, copy.Time);
            Assert.Equal(old.CurrentBody.CodeName, copy.CurrentBody.CodeName);
            Assert.Equal(old.RigidBody.Position, copy.RigidBody.Position);
            Assert.Equal(old.RigidBody.Velocity, copy.RigidBody.Velocity);
            Assert.Equal(old.LandingPaid, copy.LandingPaid);
            Assert.Equal(old.Vessel.Parts.Single(p => p.Definition.Id == "tank_2x4").Fuel,
                copy.Vessel.Parts.Single(p => p.Definition.Id == "tank_2x4").Fuel);
            Assert.Equal(old.Vessel.Parts.Single(p => p.Definition.Id == "battery_1x1").Power,
                copy.Vessel.Parts.Single(p => p.Definition.Id == "battery_1x1").Power);
        }

        restored.Fleet.Active!.Vessel.Parts.Single(p => p.Definition.Id == "tank_2x4").Fuel = 0;
        Assert.Equal(13.0, active.Vessel.Parts.Single(p => p.Definition.Id == "tank_2x4").Fuel);
        Assert.Equal(historyBefore, File.ReadAllBytes(History));
        Assert.Equal("ordinary save bytes", File.ReadAllText(regular));
        Assert.Equal("ordinary career bytes", File.ReadAllText(career));
    }

    [Fact]
    public void ReplayAfterDurableAwardDoesNotPayEitherRestoredShip()
    {
        var store = new FlightCheckpointStore(_profile);
        store.Capture("descenso", Fixture(), new TutorialProgress(), 0);
        string file = Write("carrera.json", CareerRules.NewCareer().ToJson());

        // Reusar la clase FlightIncome del juego, sin imitar ni mockear el pago.
        var first = store.Restore("descenso", 0);
        var career = CareerState.FromJson(File.ReadAllText(file));
        double expected = career.Funds + CareerRules.MissionReward;
        var paid = new FlightIncome(career);
        Assert.Equal(CareerRules.MissionReward, Land(first.Fleet.Active!, paid));
        career.SaveFile(file);

        string persisted = File.ReadAllText(file);
        for (int attempt = 0; attempt < 2; attempt++)
        {
            var current = CareerState.FromJson(File.ReadAllText(file));
            var replay = store.Restore("descenso", current.CompletedMissions);
            var income = new FlightIncome(current);
            Assert.All(replay.Fleet.Vessels, ship => Assert.True(ship.LandingPaid));
            foreach (var ship in replay.Fleet.Vessels)
            {
                Assert.Equal(0.0, Land(ship, income));
            }

            Assert.Equal(expected, current.Funds);
            Assert.Equal(1, current.CompletedMissions);
            Assert.Equal(persisted, File.ReadAllText(file));
        }
    }

    [Fact]
    public void CorruptOrIncompleteHistoryRejectsReadAndWriteWithoutHealingOrChangingFiles()
    {
        var store = new FlightCheckpointStore(_profile);
        var fleet = Fixture();
        var tutorials = new TutorialProgress();
        store.Capture("valido", fleet, tutorials, 0);
        string original = File.ReadAllText(History);
        string regular = Write("partida.json", "unchanged");
        string career = Write("carrera.json", "unchanged");

        // Un corte a mitad de JSON, una alteración con huella vieja y una nave
        // incompleta aun si se calculó otra huella para la carga del contenedor.
        var changed = JsonNode.Parse(original)!.AsObject();
        var record = changed["Entries"]![0]!.AsObject();
        record["Payload"] = record["Payload"]!.GetValue<string>() + " ";
        string badHash = changed.ToJsonString();
        changed = JsonNode.Parse(original)!.AsObject();
        record = changed["Entries"]![0]!.AsObject();
        var payload = JsonNode.Parse(record["Payload"]!.GetValue<string>())!.AsObject();
        var snapshot = JsonNode.Parse(payload["FleetJson"]!.GetValue<string>())!.AsObject();
        snapshot["Vessels"]![0]!.AsObject().Remove("Time");
        payload["FleetJson"] = snapshot.ToJsonString();
        string badPayload = payload.ToJsonString();
        record["Payload"] = badPayload;
        record["Sha256"] = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(badPayload)));
        string incomplete = changed.ToJsonString();

        foreach (string bad in new[] { original[..(original.Length / 2)], badHash, incomplete })
        {
            File.WriteAllText(History, bad);
            Assert.Throws<FlightCheckpointException>(() => store.Restore("valido", 0));
            Assert.Throws<FlightCheckpointException>(() => store.Capture("nuevo", fleet, tutorials, 0));
            Assert.Equal(bad, File.ReadAllText(History));
            Assert.Equal("unchanged", File.ReadAllText(regular));
            Assert.Equal("unchanged", File.ReadAllText(career));
        }
    }

    [Fact]
    public void InterruptedWriterLeavesOldGenerationAndCannotBeOverwritten()
    {
        var store = new FlightCheckpointStore(_profile);
        var fleet = Fixture();
        var tutorials = new TutorialProgress();
        store.Capture("original", fleet, tutorials, 2);
        string previous = File.ReadAllText(History);
        File.WriteAllText(History + ".pending", "interrupted");
        Assert.Equal("original", store.Restore("original", 2).Name);
        Assert.Throws<IOException>(() => store.Capture("next", fleet, tutorials, 2));
        Assert.Throws<FlightCheckpointException>(() => store.Restore("original", 1));
        Assert.Equal(previous, File.ReadAllText(History));
        Assert.Equal("interrupted", File.ReadAllText(History + ".pending"));
    }

    [Fact]
    public void NameDepthAndByteLimitsNeverEvictAnExistingCheckpoint()
    {
        var store = new FlightCheckpointStore(_profile);
        var fleet = Fixture();
        var tutorials = new TutorialProgress();
        Assert.Throws<FlightCheckpointException>(() => store.Capture("../partida", fleet, tutorials, 0));
        Assert.Empty(store.ListNames());
        for (int i = 0; i < FlightCheckpointStore.MaxEntries; i++)
        {
            store.Capture($"Punto {i}", fleet, tutorials, 0);
        }

        string previous = File.ReadAllText(History);
        Assert.Throws<FlightCheckpointException>(() => store.Capture("PUNTO 0", fleet, tutorials, 0));
        Assert.Throws<FlightCheckpointException>(() => store.Capture("Desborde", fleet, tutorials, 0));
        Assert.Equal(previous, File.ReadAllText(History));
        File.WriteAllBytes(History, new byte[FlightCheckpointStore.MaxHistoryBytes + 1]);
        Assert.Throws<FlightCheckpointException>(() => store.ListNames());
        Assert.Equal(FlightCheckpointStore.MaxHistoryBytes + 1L, new FileInfo(History).Length);
    }

    [Fact]
    public void AggregateLimitRejectsAppendBeforeDepthLimit()
    {
        var fleet = Fixture();
        fleet.Active!.Vessel.Name = new string('x', 600_000);
        var tutorials = new TutorialProgress();
        var store = new FlightCheckpointStore(_profile);
        for (int i = 0; i < 6; i++)
        {
            store.Capture($"Grande {i}", fleet, tutorials, 0);
        }

        string previous = File.ReadAllText(History);
        Assert.Throws<FlightCheckpointException>(() => store.Capture("Grande 6", fleet, tutorials, 0));
        Assert.Equal(previous, File.ReadAllText(History));
        Assert.Equal(6, store.ListNames().Count);
        Assert.False(File.Exists(History + ".pending"));
    }

    [Fact]
    public void OversizeEntryRejectedBeforeCreatingHistory()
    {
        var fleet = Fixture();
        fleet.Active!.Vessel.Name = new string('x', FlightCheckpointStore.MaxCheckpointBytes);
        var store = new FlightCheckpointStore(_profile);
        Assert.Throws<FlightCheckpointException>(() => store.Capture("too large", fleet, new TutorialProgress(), 0));
        Assert.False(File.Exists(History));
    }

    [Fact]
    public void CustomWorldRejectedRatherThanRestoringFactoryBodies()
    {
        var preset = DefaultSolarSystem.Create();
        var custom = SolarSystemLoader.FromJson(SolarSystemLoader.ToJson(preset));
        var fleet = Fixture(systemOverride: custom);
        var store = new FlightCheckpointStore(_profile);
        Assert.Throws<FlightCheckpointException>(() => store.Capture("custom", fleet, new TutorialProgress(), 0));
        Assert.False(File.Exists(History));
    }

    private string History => Path.Combine(_profile, FlightCheckpointStore.HistoryFileName);

    private string Write(string name, string content)
    {
        Directory.CreateDirectory(_profile);
        string path = Path.Combine(_profile, name);
        File.WriteAllText(path, content);
        return path;
    }

    private static VesselFleet Fixture(WorldSettings? settings = null, SolarSystem? systemOverride = null)
    {
        var system = systemOverride ?? DefaultSolarSystem.Create(settings ?? WorldSettings.Default);
        var body = system.Require("Moon");
        var fleet = new VesselFleet(system) { Sandbox = settings?.Sandbox ?? system.Settings.Sandbox };
        for (int i = 0; i < 2; i++)
        {
            var vessel = new Vessel($"Checkpoint {i}");
            vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
            vessel.AddPart(PartCatalog.Require("tank_2x4"), 0, -2);
            vessel.AddPart(PartCatalog.Require("engine_hawk"), 0, -6);
            vessel.AddPart(PartCatalog.Require("battery_1x1"), 0, 2);
            vessel.Parts.Single(p => p.Definition.Id == "tank_2x4").Fuel = 12.0 + i;
            vessel.Parts.Single(p => p.Definition.Id == "battery_1x1").Power = 36.0 + i;
            vessel.SetEngines(true);
            double angle = i * 0.1;
            double radius = system.SurfaceRadiusAt(body, angle);
            var simulator = fleet.Add(vessel, body, new OrbitalState(742.5,
                Vec2d.FromAngle(angle, radius + 1_100), Vec2d.Zero));
            simulator.RigidBody.Angle = angle - Math.PI / 2.0;
        }

        fleet.SetActive(1);
        fleet.Warp.SetMaxPhysicsIndex(2);
        fleet.Warp.SetIndex(2);
        return fleet;
    }

    // Same braking sequence as the C22 test, evolving actual simulator physics
    // and delivering each contact to the real career observer.
    private static double Land(FlightSimulator simulator, FlightIncome income)
    {
        double award = income.Observe(simulator);
        for (int i = 0; i < 60_000 && simulator.Mode == FlightMode.Physics; i++)
        {
            double descent = -simulator.VerticalSpeed;
            double target = simulator.Altitude <= 30.0 ? 1.0 : 4.0;
            bool braking = simulator.Altitude <= descent * descent / 40.0 + 10.0;
            double thrust = simulator.Vessel.ActiveThrust * 9_806.65;
            double hover = thrust > 0.0
                ? Math.Clamp(simulator.Vessel.TotalMass * 1_000.0 * simulator.CurrentBody.SurfaceGravity / thrust, 0.0, 1.0)
                : 0.0;
            simulator.RigidBody.Angle = simulator.RigidBody.Position.AngleRadians - Math.PI / 2.0;
            simulator.Throttle = braking ? Math.Clamp(hover + (descent - target) * 0.5, 0.0, 1.0) : 0.0;
            simulator.AdvancePhysics(0.02);
            award += income.Observe(simulator);
        }

        Assert.Equal(FlightMode.Landed, simulator.Mode);
        return award;
    }
}
