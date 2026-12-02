using System.IO;
using System.Linq;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Item 593 (C17-c), hallazgo A2 de la revisión C13: el HUD era el tercer lector
/// directo de la gravedad del cuerpo.
///
/// La revisión encontró tres lectores que esquivaban la puerta del simulador
/// (<c>FlightSimulator.GravityAt</c>): el propio paso de rodadura, el EVA y
/// <c>Hud.Telemetry.cs:347</c>. El HUD tiene además una segunda lectura en
/// <c>Hud.Marks.cs:254</c> (velocidad límite del paracaídas) que la revisión no
/// nombró. Lo que se fija acá es que la capa de juego no lea la gravedad del
/// cuerpo por su cuenta: el número sale de una sola puerta del simulador y el
/// HUD la consulta.
///
/// Se mira la fuente y no la pantalla porque <c>Ors.Core.Tests</c> no compila
/// <c>game/</c> (<c>Ors.Core.Tests.csproj:18</c>): una copia de la lectura dentro
/// del HUD sale igual en pantalla y ninguna medida del núcleo la distingue. El
/// mismo recurso usa <see cref="TextosConUnSoloDuenoTests"/>.
/// </summary>
public class GravedadDeContactoTests
{
    [Fact]
    public void ElJuego_NoLeeLaGravedadDelCuerpoPorSuCuenta()
    {
        string[] archivos = Directory
            .GetFiles(RutaDelRepositorio("game", "Scripts"), "*.cs")
            .OrderBy(ruta => ruta, System.StringComparer.Ordinal)
            .ToArray();

        Assert.NotEmpty(archivos);

        // Los autotests de escena quedan fuera: calculan la expectativa de lo que
        // mide el paso y necesitan la lectura directa para eso.
        string[] productivos = archivos
            .Where(ruta => !Path.GetFileName(ruta)
                .StartsWith("SelfTest", System.StringComparison.Ordinal))
            .ToArray();

        Assert.NotEmpty(productivos);

        string[] culpables = productivos
            .Where(ruta => File.ReadAllText(ruta).Contains(".GravityAt(", System.StringComparison.Ordinal))
            .Select(ruta => Path.GetFileName(ruta))
            .ToArray();

        Assert.True(
            culpables.Length == 0,
            "la capa de juego tiene que consultar la gravedad por el simulador y no por el cuerpo: " +
            string.Join(", ", culpables));
    }

    [Fact]
    public void ElHud_ConsultaLaMismaPuertaQueElPasoDeRodadura()
    {
        // Las dos lecturas del HUD: la carga por rueda de la telemetría y la
        // velocidad límite del paracaídas. Si una se cae, queda una línea del HUD
        // sin número, no una lectura paralela.
        string telemetria = File.ReadAllText(
            RutaDelRepositorio("game", "Scripts", "Hud.Telemetry.cs"));
        string marcas = File.ReadAllText(
            RutaDelRepositorio("game", "Scripts", "Hud.Marks.cs"));

        Assert.Contains("ContactGravityMagnitudeAt", telemetria);
        Assert.Contains("ContactGravityMagnitudeAt", marcas);

        // La cadena sola no basta: el comentario de cada archivo ya nombra la
        // puerta, así que una lectura distinta del cuerpo dejaba la prueba en
        // verde. La llamada, con el prefijo del simulador, sólo aparece en el
        // código que publica el número.
        Assert.Contains("Sim.ContactGravityMagnitudeAt(", telemetria);
        Assert.Contains("Sim.ContactGravityMagnitudeAt(", marcas);
    }

    /// <summary>
    /// La otra mitad del hallazgo: no alcanza con que el HUD consulte la puerta,
    /// el paso de rodadura tiene que cobrar la carga con ese mismo número.
    ///
    /// El cuerpo de prueba tiene gravedad 1,62 m/s², distinta de
    /// <see cref="MathUtil.G0"/>: una constante escrita en el paso no imita la
    /// lectura, y una mutación de <c>ContactGravityMagnitudeAt</c> o del paso
    /// mueve la aceleración medida.
    /// </summary>
    [Fact]
    public void LaCargaPorRueda_SaleDeLaGravedadDeContacto()
    {
        var system = new SolarSystem { Name = "Prueba" };
        CelestialBody body = system.Add("Suelo", 100_000.0, 1.62);
        system.Seal();

        Vessel vessel = WithWheel();
        double surface = system.SurfaceRadiusAt(body, 0.0);
        var simulator = new FlightSimulator(
            system,
            vessel,
            body,
            new OrbitalState(0, new Vec2d(surface, 0.0), Vec2d.Zero));

        simulator.AdvancePhysics(FlightSimulator.MaxPhysicsStep);
        Assert.Equal(FlightMode.Landed, simulator.Mode);

        double gravity = simulator.ContactGravityMagnitudeAt(simulator.RigidBody.Position);
        Assert.Equal(body.GravityAt(simulator.RigidBody.Position).Magnitude, gravity, 12);
        Assert.True(
            System.Math.Abs(gravity - MathUtil.G0) > 1.0,
            $"el cuerpo de prueba tiene que pesar distinto de g0; pesa {gravity}");

        double load = TractionRules.WheelLoad(simulator.RigidBody.Mass, gravity, 1);
        double acceleration = TractionRules.WheelThrust(
                                 PartCatalog.Require("wheel_1x1"), onGround: true, load)
                             * MathUtil.G0 / simulator.RigidBody.Mass;

        simulator.Drive = 1.0;
        simulator.AdvancePhysics(1.0);

        // La pendiente del terreno de prueba resta menos de 0,02 m/s en un
        // segundo a esta gravedad: la tolerancia cubre su componente.
        Assert.True(
            System.Math.Abs(simulator.HorizontalSpeed - acceleration) < 0.1,
            $"la rueda tiene que cobrar la carga de la gravedad de contacto: esperaba {acceleration} m/s y hay {simulator.HorizontalSpeed} m/s");

        // La puerta no aplica NoGravity: con la casilla encendida el contacto
        // sigue pesando y el HUD publica lo mismo que se aplica (fila R18). Sin
        // esta aserción, meter la casilla en la puerta deja la suite en verde.
        simulator.Sandbox = new SandboxOptions(NoGravity: true);
        Assert.Equal(
            body.GravityAt(simulator.RigidBody.Position).Magnitude,
            simulator.ContactGravityMagnitudeAt(simulator.RigidBody.Position),
            12);
    }

    /// <summary>
    /// Nave de una etapa con batería y una rueda: el mismo armado que usa
    /// <see cref="TractionTests"/>, porque la batería es la única fuente de
    /// energía del núcleo y sin ella la rueda no tracciona.
    /// </summary>
    private static Vessel WithWheel()
    {
        var vessel = TestVessels.SingleStage();
        vessel.AddPart(PartCatalog.Require("battery_1x1"), 2, 4);
        vessel.AddPart(PartCatalog.Require("wheel_1x1"), 2, 2);
        return vessel;
    }

    /// <summary>Sube desde el binario hasta la raíz del repositorio.</summary>
    private static string RutaDelRepositorio(params string[] partes)
    {
        DirectoryInfo? carpeta = new(System.AppContext.BaseDirectory);

        while (carpeta is not null)
        {
            string candidato = Path.Combine(new[] { carpeta.FullName }.Concat(partes).ToArray());

            // El destino puede ser un archivo o una carpeta: la guarda mira los
            // dos, porque una de las dos pruebas recorre game/Scripts entera.
            if (File.Exists(candidato) || Directory.Exists(candidato))
            {
                return candidato;
            }

            carpeta = carpeta.Parent;
        }

        throw new System.InvalidOperationException(
            $"no se encontro {Path.Combine(partes)} subiendo desde {System.AppContext.BaseDirectory}");
    }
}
