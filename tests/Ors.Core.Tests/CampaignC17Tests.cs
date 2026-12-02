using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// C-17 (R22): la foto de reversión es idéntica byte a byte después de revertir
/// al lanzamiento, y la foto sobrevive a una segunda reversión.
///
/// <para>
/// El oráculo es el texto de la foto tomado <b>antes</b> de
/// <see cref="RevertStack.BeginFlight"/>:
/// <c>foto = ToJson(Capture(sim))</c>. Es una copia del estado que no comparte
/// memoria con el simulador, así que comparar contra ella no es comparar el
/// simulador consigo mismo. <c>RevertTests</c> compara tiempo a 6 decimales,
/// posición a 3 y combustible a 6, y no revierte dos veces;
/// <c>SaveAllPartsTests</c> compara campo por campo sobre el objeto ya
/// deserializado, así que dos textos distintos que deserializan igual pasan esa
/// prueba y fallan esta.
/// </para>
///
/// <para>
/// <b>Tolerancia: 0 exacto.</b> Se argumenta por qué es alcanzable:
/// <c>SaveGame.Options</c> es fijo y no ignora campos; <c>Capture</c> no lee
/// ningún reloj —versión, tiempo, cuerpo, posición, velocidad, ángulo, modo,
/// warp, mundo, nave, tripulación, anillo y tutoriales—; <c>System.Text.Json</c>
/// escribe cada <c>double</c> con la representación más corta que lo recupera,
/// de modo que <c>Parse(Format(d))</c> devuelve <c>d</c> bit a bit; el orden de
/// las propiedades es el de declaración y el mapa de recursos se arma recorriendo
/// <c>Enum.GetValues&lt;ResourceId&gt;</c>. La igualdad es de cadenas: un rojo
/// es pérdida de datos o una diferencia de formato, no una tolerancia corta.
/// </para>
///
/// <para>
/// Fixture: <c>TestVessels.TwoStage</c> a <c>R + 1 000 000</c> sobre la Tierra,
/// como <c>RevertTests.InFlight</c>, con el estado enriquecido antes de la foto:
/// 5 s de empuje a tope, <c>RestoreState(…, 0.375, Physics, 2)</c> para fijar un
/// ángulo y un índice de warp distintos de cero, y una pieza con
/// <c>Temperature</c> e <c>Integrity</c> distintas del valor de fábrica.
/// </para>
/// </summary>
public class CampaignC17Tests
{
    /// <summary>Ángulo que la foto tiene que conservar, en radianes.</summary>
    private const double LaunchAngle = 0.375;

    /// <summary>Índice de warp distinto de cero que la foto tiene que conservar.</summary>
    private const int LaunchWarpIndex = 2;

    /// <summary>Temperatura de la pieza enriquecida, en grados sobre el ambiente.</summary>
    private const double PartTemperature = 250.0;

    /// <summary>Integridad de la pieza enriquecida, de 0 a 1.</summary>
    private const double PartIntegrity = 0.6;

    [Fact]
    public void RevertirAlLanzamiento_DevuelveExactamenteLaFotoYLaFotoSobreviveAOtraReversion()
    {
        SolarSystem system = DefaultSolarSystem.Create();
        CelestialBody earth = system.Require("Earth");
        Vessel vessel = TestVessels.TwoStage();

        var simulator = new FlightSimulator(
            system,
            vessel,
            earth,
            new OrbitalState(0.0, new Vec2d(earth.Radius + 1_000_000.0, 0.0), Vec2d.Zero));

        // Enriquecer el estado antes de la foto: 5 s de empuje a tope.
        simulator.Vessel.SetEngines(true);
        simulator.Throttle = 1.0;
        simulator.AdvancePhysics(5.0);
        Assert.True(simulator.Time > 4.9, $"el vuelo de enriquecimiento no avanzó: Time={simulator.Time:R}");

        // Una pieza con temperatura e integridad distintas del valor de fábrica.
        PartInstance part = simulator.Vessel.Parts[1];

        // Ángulo y warp distintos de cero, con la misma interfaz que usa la carga.
        simulator.RestoreState(
            simulator.Time,
            simulator.RigidBody.Position,
            simulator.RigidBody.Velocity,
            LaunchAngle,
            FlightMode.Physics,
            LaunchWarpIndex);

        part.Temperature = PartTemperature;
        part.Integrity = PartIntegrity;

        // Guardas del fixture enriquecido: si el estado no es el que la tarjeta
        // declara, la foto no prueba lo que dice probar.
        Assert.Equal(LaunchAngle, simulator.RigidBody.Angle);
        Assert.Equal(LaunchWarpIndex, simulator.Warp.Index);
        Assert.Equal(PartTemperature, part.Temperature);
        Assert.Equal(PartIntegrity, part.Integrity);

        string foto = SaveGameService.ToJson(SaveGameService.Capture(simulator));

        var stack = new RevertStack();
        stack.BeginFlight(simulator);
        Assert.True(stack.CanRevertToLaunch, "recién fotografiado el lanzamiento, revertir tiene que estar disponible");

        // Volar de nuevo: el estado abandona la foto.
        simulator.AdvancePhysics(3.0);
        Assert.True(simulator.Time > 7.0, $"el vuelo posterior a la foto no avanzó: Time={simulator.Time:R}");

        // Primera reversión. La afirmación 1: el texto es idéntico.
        FlightSimulator restored = stack.RevertToLaunch(system);
        string primera = SaveGameService.ToJson(SaveGameService.Capture(restored));
        AssertSameText(foto, primera, "primera reversión");

        // Afirmación 3: la foto sigue disponible después de revertir.
        Assert.True(stack.CanRevertToLaunch, "después de revertir, la foto tiene que seguir disponible");

        // Segunda reversión. La afirmación 2: la foto se puede volver a usar.
        restored.AdvancePhysics(3.0);
        Assert.True(restored.Time > 7.0, $"el segundo vuelo no avanzó: Time={restored.Time:R}");

        FlightSimulator restoredAgain = stack.RevertToLaunch(system);
        string segunda = SaveGameService.ToJson(SaveGameService.Capture(restoredAgain));
        AssertSameText(foto, segunda, "segunda reversión");

        Assert.True(stack.CanRevertToLaunch, "después de la segunda reversión, la foto tiene que seguir disponible");
    }

    /// <summary>
    /// Igualdad ordinal de los dos textos. En rojo informa la primera línea que
    /// difiere con su número, que es lo que la tarjeta pide para no tener que
    /// buscar la diferencia a ojo en una partida entera.
    /// </summary>
    private static void AssertSameText(string expected, string actual, string which)
    {
        if (string.Equals(expected, actual, System.StringComparison.Ordinal))
        {
            return;
        }

        string[] expectedLines = expected.Split('\n');
        string[] actualLines = actual.Split('\n');
        int shared = System.Math.Min(expectedLines.Length, actualLines.Length);

        for (int i = 0; i < shared; i++)
        {
            if (!string.Equals(expectedLines[i], actualLines[i], System.StringComparison.Ordinal))
            {
                Assert.Fail(
                    $"{which}: la foto restaurada difiere en la línea {i + 1} de {expectedLines.Length}: "
                    + $"esperada '{expectedLines[i]}' medida '{actualLines[i]}'");
            }
        }

        Assert.Fail(
            $"{which}: la foto restaurada difiere en la cantidad de líneas: {expectedLines.Length} contra {actualLines.Length}");
    }
}
