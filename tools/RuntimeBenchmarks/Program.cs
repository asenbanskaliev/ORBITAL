using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;

if (args.Length != 1 || !int.TryParse(args[0], out int expectedMajor)
    || Environment.Version.Major != expectedMajor)
    throw new InvalidOperationException("Falta la versión de runtime esperada o no coincide.");

const int warmups = 8, samples = 24, steps = 16_384;
const double dt = FlightSimulator.MaxPhysicsStep;
var catalog = PartLibraryLoader.ToJson(PartCatalog.Default);
var vessel = ExampleVessels.BuildServiceShip();
var world = DefaultSolarSystem.Create();
var moon = world.Require("Moon");
var radius = moon.Radius + 200_000d;
var speed = Math.Sqrt(moon.GravityAtRadius(radius) * radius);
FlightSimulator BuildFlight() => new(world, ExampleVessels.BuildServiceShip(), moon,
    new OrbitalState(0d, new Vec2d(radius, 0d), new Vec2d(0d, speed)));

if (!vessel.Validate().IsValid || vessel.Parts.Count != 13 || PartCatalog.All.Count != 31
    || !PartCatalog.All.SequenceEqual(PartLibraryLoader.FromJson(catalog).All))
    throw new InvalidOperationException("No se cumple el contrato del banco de catálogo y nave.");

double sink = 0d;
var results = new List<Sample>(3 * samples);
for (int i = -warmups; i < samples; i++)
{
    Measure("catalog", i, 1024, () =>
    {
        for (int j = 0; j < 1024; j++) sink += PartLibraryLoader.FromJson(catalog).All.Count;
    });
    Measure("vessel_mass", i, 200_000, () =>
    {
        for (int j = 0; j < 200_000; j++)
        {
            vessel.RecalculateMassProperties();
            sink += vessel.Inertia;
        }
    });
    var flight = BuildFlight();
    if (flight.Mode != FlightMode.Physics)
        throw new InvalidOperationException("El escenario no empieza en modo Physics.");
    var before = flight.Time;
    Measure("physics_step", i, steps, () =>
    {
        for (int j = 0; j < steps; j++) flight.AdvancePhysics(dt);
    });
    if (flight.Mode != FlightMode.Physics || !ReferenceEquals(flight.CurrentBody, moon)
        || Math.Abs((flight.Time - before) - steps * dt) > 1e-8)
        throw new InvalidOperationException("El lote no recorrió los pasos esperados.");
    sink += flight.Time;
}

if (!double.IsFinite(sink) || sink <= 0 || results.Count != 3 * samples)
    throw new InvalidOperationException("La ejecución no produjo todas las observaciones válidas.");

Console.WriteLine(JsonSerializer.Serialize(new
{
    runtime = RuntimeInformation.FrameworkDescription,
    version = Environment.Version.ToString(),
    framework = AppContext.TargetFrameworkName,
    clockHz = Stopwatch.Frequency,
    warmups,
    samples,
    results
}));

void Measure(string method, int index, int operations, Action execute)
{
    var before = GC.GetAllocatedBytesForCurrentThread();
    var start = Stopwatch.GetTimestamp();
    execute();
    var ticks = Stopwatch.GetTimestamp() - start;
    var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
    if (ticks <= 0 || allocated < 0)
        throw new InvalidOperationException("Medida de tiempo o asignación inválida.");
    if (index >= 0)
        results.Add(new Sample(method, index, operations, ticks * (1e9 / Stopwatch.Frequency) / operations,
            (double)allocated / operations));
}

internal sealed record Sample(string method, int iteration, int operations, double nsPerOp, double bytesPerOp);
