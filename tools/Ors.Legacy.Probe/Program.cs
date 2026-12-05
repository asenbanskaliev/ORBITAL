using System.Text.Json;
using System.Security.Cryptography;
using Ors.Core.Career;
using Ors.Core.Crew;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.Tutorials;
using Ors.Core.World;

if (args.Length != 2 || args[0] is not ("write" or "read")) throw new ArgumentException("Uso: write|read directorio");
string root = Path.GetFullPath(args[1]);
string single = Path.Combine(root, "individual.json"), multiple = Path.Combine(root, "flota.json");
var settings = new WorldSettings { Difficulty = Difficulty.Hard, TerrainSeed = 123456 };
var world = DefaultSolarSystem.Create(settings);
var earth = world.Require("Earth");
var progress = new TutorialProgress();
progress.Complete(BuildTutorial.TutorialId);
FlightSimulator Build(string name, double time)
{
    var vessel = new Vessel(name);
    vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
    vessel.AddPart(PartCatalog.Require("tank_1x2"), 0, 2);
    CrewRoster.Of(vessel).Add(new CrewMember("Tripulante"));
    var sim = new FlightSimulator(world, vessel, earth, new OrbitalState(time,
        new Vec2d(earth.Radius + 100_000, 0), Vec2d.Zero));
    sim.SetOrbit(100_000);
    sim.AdvancePhysics(1);
    return sim;
}
if (args[0] == "write")
{
    Require(SaveGameService.CurrentVersion == 6, "El escritor no es el histórico v6.");
    Directory.CreateDirectory(root);
    var first = Build("Histórica A", 12);
    SaveGameService.Save(first, single, progress, 3);
    var fleet = new VesselFleet(world);
    fleet.Adopt(first);
    fleet.Adopt(Build("Histórica B", 12));
    FleetSaveService.Save(fleet, multiple, progress, 3);
    Console.WriteLine("ESCRITOR_HISTORICO OK version=6 archivos=2");
}
else
{
    Require(SaveGameService.CurrentVersion >= 7, "El lector no es actual.");
    foreach (var (path, count) in new[] { (single, 1), (multiple, 2) })
    {
        byte[] before = File.ReadAllBytes(path);
        string json = File.ReadAllText(path);
        var file = FleetSaveService.FromJson(json);
        Require(file.Vessels.All(v => v.Version == 6), "El archivo no procede del escritor v6.");
        Require(SaveGameService.ReadWorld(json) == settings, "Mundo perdido.");
        Require(SaveGameService.ReadTutorials(json).IsCompleted(BuildTutorial.TutorialId), "Tutorial perdido.");
        var loaded = FleetSaveService.LoadFile(path, world, out bool backup, out int? missions);
        Require(!backup && missions == 3 && loaded.Count == count, "Flota o carrera incorrecta.");
        for (int i = 0; i < count; i++)
        {
            var sim = loaded[i];
            Require(sim.Vessel.Name == (i == 0 ? "Histórica A" : "Histórica B"), "Nombre perdido.");
            Require(sim.Vessel.Parts.Count == 2 && CrewRoster.Of(sim.Vessel).Count == 1, "Piezas o tripulación perdidas.");
            Require(double.IsFinite(sim.Time) && sim.Time >= 1 && sim.CurrentBody == earth, "Estado inválido.");
        }
        Require(before.SequenceEqual(File.ReadAllBytes(path)), "La lectura modificó el archivo histórico.");
        Console.WriteLine($"LECTOR_HISTORICO OK naves={count} sha256={Convert.ToHexString(SHA256.HashData(before))}");
    }
}
static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
