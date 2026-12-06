using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Running;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;

if (args is ["--check-fixtures"])
{
    var suite = new DesignBenchmarks();
    suite.Setup();
    suite.ResetFlight();
    suite.CheckFixtures();
    return 0;
}

var summaries = BenchmarkSwitcher.FromAssembly(typeof(DesignBenchmarks).Assembly).Run(args).ToArray();
if (args.Any(a => a is "--help" or "-h" or "--list")) return 0;
bool complete = summaries.Length > 0 && summaries.All(s => s.Reports.Length > 0
    && s.Reports.All(r => r.ResultStatistics is not null));
if (!complete) Console.Error.WriteLine("No hay mediciones completas; la ejecución no acredita rendimiento.");
return complete ? 0 : 1;

[MemoryDiagnoser]
public class DesignBenchmarks
{
    private const int StepsPerInvocation = 16_384;
    private const double StepSeconds = FlightSimulator.MaxPhysicsStep;
    private string _catalogJson = null!;
    private Vessel _vessel = null!;
    private SolarSystem _solarSystem = null!;
    private CelestialBody _moon = null!;
    private FlightSimulator _flight = null!;

    [GlobalSetup]
    public void Setup()
    {
        _catalogJson = PartLibraryLoader.ToJson(PartCatalog.Default);
        _vessel = ExampleVessels.BuildServiceShip();
        _solarSystem = DefaultSolarSystem.Create();
        _moon = _solarSystem.Require("Moon");
    }

    [IterationSetup(Target = nameof(AdvancePhysicsSingleSubstep))]
    public void ResetFlight()
    {
        // La configuración queda fuera del cronómetro. No se toca el reloj ni el entorno entre pasos.
        double radius = _moon.Radius + 200_000d;
        double speed = System.Math.Sqrt(_moon.GravityAtRadius(radius) * radius);
        _flight = new FlightSimulator(_solarSystem, ExampleVessels.BuildServiceShip(), _moon,
            new OrbitalState(0d, new Vec2d(radius, 0d), new Vec2d(0d, speed)));
    }

    [Benchmark]
    public PartLibrary LoadCatalogJson() => PartLibraryLoader.FromJson(_catalogJson);

    [Benchmark]
    public double RecalculateVesselMass()
    {
        _vessel.RecalculateMassProperties();
        return _vessel.Inertia;
    }

    [Benchmark(OperationsPerInvoke = StepsPerInvocation)]
    public double AdvancePhysicsSingleSubstep()
    {
        // La API pública llama a StepOnce una vez por llamada en el modo Physics y con este dt.
        for (int step = 0; step < StepsPerInvocation; step++)
            _flight.AdvancePhysics(StepSeconds);
        return _flight.Time;
    }

    public void CheckFixtures()
    {
        if (!_vessel.Validate().IsValid || _vessel.Parts.Count != 13
            || !PartCatalog.All.SequenceEqual(LoadCatalogJson().All)
            || !double.IsFinite(RecalculateVesselMass()) || _vessel.Inertia <= 0d)
            throw new InvalidOperationException("No se cumple el contrato del catálogo o de la nave.");

        double before = _flight.Time;
        if (_flight.Mode != FlightMode.Physics)
            throw new InvalidOperationException("La nave no comienza en el modo de física.");
        double elapsed = AdvancePhysicsSingleSubstep() - before;
        if (_flight.Mode != FlightMode.Physics || !ReferenceEquals(_flight.CurrentBody, _moon) || !double.IsFinite(elapsed)
            || System.Math.Abs(elapsed - StepsPerInvocation * StepSeconds) > 1e-8)
            throw new InvalidOperationException("El lote no completó la duración esperada en modo de física.");

        Console.WriteLine(FormattableString.Invariant(
            $"FIXTURES OK catalogo={PartCatalog.All.Count} piezas={_vessel.Parts.Count} pasos={StepsPerInvocation} dt={StepSeconds:R} modo={_flight.Mode}"));
    }
}
