using Ors.Core.Career;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.Settings;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica que la dificultad termica del preset llegue al vuelo.
///
/// El selector de dificultad imprime el multiplicador termico del preset
/// (<c>DifficultySelector.cs:191</c>), pero el simulador solo recibia el ajuste
/// del jugador (<c>Main.cs:285</c>). Aca se comprueba que dos dificultades, en el
/// mismo regimen y con el mismo tiempo, calientan distinto en la proporcion que
/// fija <see cref="DifficultyPreset.HeatVelocityMultiplier"/>, y que el ajuste
/// del jugador se multiplica con el preset en vez de reemplazarlo.
/// </summary>
public class DifficultyHeatTests
{
    private const double Altitude = 10_000.0;
    private const double Seconds = 3.0;

    /// <summary>
    /// Nave de reingreso: escudo adelante, tanque y capsula detras. El escudo es
    /// la cara que ve el aire, asi que es la pieza que se calienta.
    /// </summary>
    private static Vessel ReentryVessel()
    {
        var vessel = new Vessel("Reingreso");
        vessel.AddPart(PartCatalog.Require("heat_shield_2x1"), 0, 0);
        vessel.AddPart(PartCatalog.Require("tank_2x4"), 0, 1);
        vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 5);
        vessel.SetEngines(false);
        return vessel;
    }

    /// <summary>
    /// Calienta la misma nave, en el mismo estado y durante el mismo tiempo, con
    /// el multiplicador que el vuelo recibe para esa dificultad y ese ajuste del
    /// jugador. Devuelve la temperatura mas alta alcanzada.
    /// </summary>
    private static double HeatAfter(Difficulty difficulty, double playerHeat = 1.0)
    {
        var world = DefaultSolarSystem.Create();
        var earth = world.Require("Earth");

        var sim = new FlightSimulator(
            world,
            ReentryVessel(),
            earth,
            new OrbitalState(0, new Vec2d(earth.Radius + Altitude, 0), new Vec2d(0, -400)));

        sim.RigidBody.Angle = 0;

        var settings = new GameSettings
        {
            Difficulty = difficulty,
            HeatDifficulty = playerHeat,
        };

        // La misma puerta que usa la produccion (Main.ApplyFlightSettings): el
        // ajuste del jugador compuesto con la dificultad del vuelo, no una
        // lectura aparte de la preferencia (item 486).
        sim.HeatMultiplier = settings.HeatMultiplierFor(difficulty);
        sim.AdvancePhysics(Seconds);

        return sim.PeakTemperature;
    }

    [Fact]
    public void DosDificultades_CalientanEnLaProporcionDelPreset()
    {
        double normal = HeatAfter(Difficulty.Normal);
        double hard = HeatAfter(Difficulty.Hard);

        // El esperado sale del preset, no de una constante escrita aca: Difícil
        // trae 0,8 y Normal 1,0, asi que en el mismo regimen Difícil calienta
        // 0,8 veces lo que Normal.
        double esperado = normal
            * DifficultyPresets.For(Difficulty.Hard).HeatVelocityMultiplier
            / DifficultyPresets.For(Difficulty.Normal).HeatVelocityMultiplier;

        Assert.True(normal > 1.0, $"la prueba necesita calentamiento: pico={normal:0.##}");
        Assert.True(
            System.Math.Abs(hard - esperado) <= esperado * 1e-6,
            $"dificil={hard:0.######} esperado={esperado:0.######} normal={normal:0.######}");
    }

    [Fact]
    public void ElAjusteDelJugador_SeMultiplicaConElPreset()
    {
        // El preset y el ajuste del jugador son dos ejes distintos: se
        // multiplican. Difícil (0,8) con el jugador a la mitad (0,5) deja 0,4.
        Assert.Equal(
            DifficultyPresets.For(Difficulty.Hard).HeatVelocityMultiplier * 0.5,
            new GameSettings { Difficulty = Difficulty.Hard, HeatDifficulty = 0.5 }
                .HeatMultiplierFor(Difficulty.Hard),
            9);

        double normal = HeatAfter(Difficulty.Normal);
        double hardALaMitad = HeatAfter(Difficulty.Hard, playerHeat: 0.5);

        double esperado = normal
            * DifficultyPresets.For(Difficulty.Hard).HeatVelocityMultiplier
            * 0.5
            / DifficultyPresets.For(Difficulty.Normal).HeatVelocityMultiplier;

        Assert.True(
            System.Math.Abs(hardALaMitad - esperado) <= esperado * 1e-6,
            $"ajustado={hardALaMitad:0.######} esperado={esperado:0.######}");
    }

    [Fact]
    public void EnNormal_ElAjusteDelJugador_LlegaSolo()
    {
        // Conservacion: la dificultad neutra no cambia lo que el jugador ya
        // eligio, y el valor de fabrica llega intacto al vuelo.
        Assert.Equal(1.0, GameSettings.Default.HeatMultiplierFor(GameSettings.Default.Difficulty), 9);
        Assert.Equal(
            0.5,
            new GameSettings { HeatDifficulty = 0.5 }.HeatMultiplierFor(Difficulty.Normal),
            9);
    }

    [Fact]
    public void UnaDificultadFueraDelEnum_CaeEnNormalSinRomperElVuelo()
    {
        // Un ajustes.json editado a mano puede traer un nivel sin preset: cae en
        // Normal, igual que en Clamped, en vez de lanzar al aplicar el calor.
        var settings = new GameSettings
        {
            Difficulty = (Difficulty)99,
            HeatDifficulty = 0.5,
        };

        Assert.Equal(0.5, settings.HeatMultiplierFor(settings.Difficulty), 9);
    }
}
