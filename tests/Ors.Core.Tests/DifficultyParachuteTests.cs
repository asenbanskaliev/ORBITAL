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
/// Verifica que la dificultad del preset llegue al area efectiva del paracaidas.
///
/// El selector de dificultad imprime el multiplicador del preset
/// (<c>DifficultySelector.cs:192</c>), pero el vuelo solo recibia el factor de la
/// atmosfera del cuerpo (<c>FlightSimulator.cs:539</c>). Aca se comprueba que dos
/// dificultades frenan en la proporcion que fija
/// <see cref="DifficultyPreset.ParachuteMultiplier"/>, y que el ajuste del
/// jugador se multiplica con el preset en vez de reemplazarlo, igual que el
/// calor del item 436.
/// </summary>
public class DifficultyParachuteTests
{
    /// <summary>
    /// Altura de partida dentro de la atmosfera y por debajo de la apertura total
    /// de la Tierra (2500 * 0,2 * 1,0 = 500 m), en metros.
    /// </summary>
    private const double StartAltitude = 450.0;

    private const double Seconds = 5.0;

    /// <summary>Capsula con el paracaidas del catalogo encima, sin motores.</summary>
    private static Vessel DescentVessel()
    {
        var vessel = new Vessel("Descenso");
        vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
        vessel.AddPart(PartCatalog.Require("parachute_2x1"), 0, 2);
        vessel.SetEngines(false);
        return vessel;
    }

    /// <summary>
    /// Desciende la misma nave con el paracaidas desplegado, en el mismo cuerpo y
    /// la misma altura, con el multiplicador que el vuelo recibe para esa
    /// dificultad y ese ajuste del jugador. Devuelve la velocidad de descenso
    /// alcanzada, positiva hacia abajo.
    /// </summary>
    private static double DescentAfter(Difficulty difficulty, double playerParachute = 1.0)
    {
        var world = DefaultSolarSystem.Create();
        var earth = world.Require("Earth");

        // El simulador mide la altura contra el terreno, no contra el radio
        // nominal: se compensa para que la fase sea la misma en las dos corridas.
        double altitudeAboveRadius = world.SurfaceRadiusAt(earth, 0.0) - earth.Radius + StartAltitude;
        var position = new Vec2d(earth.Radius + altitudeAboveRadius, 0);

        // La atmosfera gira con el cuerpo: se le descuenta el viento para que la
        // velocidad relativa al aire sea exactamente 8 m/s hacia abajo y el
        // descenso termine donde debe, no dominado por la componente horizontal.
        double angular = System.Math.Tau / earth.RotationPeriod;
        var wind = new Vec2d(-angular * position.Y, angular * position.X);

        var sim = new FlightSimulator(
            world,
            DescentVessel(),
            earth,
            new OrbitalState(0, position, new Vec2d(0, wind.Y - 8)));

        Assert.True(sim.Vessel.TryDeployParachutes(sim, out string reason), reason);

        var settings = new GameSettings
        {
            Difficulty = difficulty,
            ParachuteDifficulty = playerParachute,
        };

        // La misma puerta que usa la produccion (Main.ApplyFlightSettings), no
        // una lectura aparte de la preferencia (item 486).
        sim.ParachuteMultiplier = settings.ParachuteMultiplierFor(difficulty);
        sim.AdvancePhysics(Seconds);

        return -sim.VerticalSpeed;
    }

    [Fact]
    public void DosDificultades_ElDescensoTerminalCambiaEnLaProporcionDelPreset()
    {
        double normal = DescentAfter(Difficulty.Normal);
        double hard = DescentAfter(Difficulty.Hard);

        // El esperado sale del preset, no de una constante escrita aca: Difícil
        // trae 0,85 y Normal 1,0, asi que el area del paracaidas de Difícil es
        // 0,85 veces la de Normal y su velocidad terminal crece como la inversa
        // de la raiz de ese factor.
        double areaRatio = DifficultyPresets.For(Difficulty.Hard).ParachuteMultiplier
            / DifficultyPresets.For(Difficulty.Normal).ParachuteMultiplier;
        double esperado = normal / System.Math.Sqrt(areaRatio);

        Assert.True(normal > 0.5, $"la prueba necesita descenso: normal={normal:0.###} m/s");
        Assert.True(
            System.Math.Abs(hard - esperado) <= esperado * 0.02,
            $"dificil={hard:0.######} esperado={esperado:0.######} normal={normal:0.######}");
    }

    [Fact]
    public void ElAjusteDelJugador_SeMultiplicaConElPreset()
    {
        // El preset y el ajuste del jugador son dos ejes distintos: se
        // multiplican. Difícil (0,85) con el jugador a la mitad (0,5) deja 0,425.
        Assert.Equal(
            DifficultyPresets.For(Difficulty.Hard).ParachuteMultiplier * 0.5,
            new GameSettings { Difficulty = Difficulty.Hard, ParachuteDifficulty = 0.5 }
                .ParachuteMultiplierFor(Difficulty.Hard),
            9);

        double normal = DescentAfter(Difficulty.Normal);
        double hardALaMitad = DescentAfter(Difficulty.Hard, playerParachute: 0.5);

        double areaRatio = DifficultyPresets.For(Difficulty.Hard).ParachuteMultiplier
            * 0.5
            / DifficultyPresets.For(Difficulty.Normal).ParachuteMultiplier;
        double esperado = normal / System.Math.Sqrt(areaRatio);

        Assert.True(
            System.Math.Abs(hardALaMitad - esperado) <= esperado * 0.03,
            $"ajustado={hardALaMitad:0.######} esperado={esperado:0.######}");
    }

    [Fact]
    public void EnNormal_ElAjusteDelJugador_LlegaSolo()
    {
        // Conservacion: la dificultad neutra no cambia lo que el jugador ya
        // eligio, y el valor de fabrica llega intacto al vuelo.
        Assert.Equal(1.0, GameSettings.Default.ParachuteMultiplierFor(GameSettings.Default.Difficulty), 9);
        Assert.Equal(
            0.5,
            new GameSettings { ParachuteDifficulty = 0.5 }.ParachuteMultiplierFor(Difficulty.Normal),
            9);
    }

    [Fact]
    public void UnAjusteDeParacaidasFueraDeRango_SeRecorta()
    {
        // El ajuste del jugador se guarda dentro de la banda 0,25-3,0, igual
        // que el del calor: un ajustes.json editado a mano no puede salir de
        // ella y el vuelo recibe un valor acotado.
        Assert.Equal(
            3.0, new GameSettings { ParachuteDifficulty = 5.0 }.Clamped().ParachuteDifficulty, 9);
        Assert.Equal(
            0.25, new GameSettings { ParachuteDifficulty = -1.0 }.Clamped().ParachuteDifficulty, 9);
    }

    [Fact]
    public void UnaDificultadFueraDelEnum_CaeEnNormalSinRomperElVuelo()
    {
        // Un ajustes.json editado a mano puede traer un nivel sin preset: cae en
        // Normal, igual que en Clamped, en vez de lanzar al aplicar el paracaidas.
        var settings = new GameSettings
        {
            Difficulty = (Difficulty)99,
            ParachuteDifficulty = 0.5,
        };

        Assert.Equal(0.5, settings.ParachuteMultiplierFor(settings.Difficulty), 9);
    }

    [Fact]
    public void ElArchivoGuardaElAjusteCrudo_LaComposicionSeHaceAlLeer()
    {
        // El archivo guarda la perilla del jugador y no el producto con el
        // preset: la composicion se hace al leer, con la dificultad de la
        // partida (item 486). Si se guardara compuesto, el mismo archivo no
        // podria abrirse con una partida de otra dificultad y cambiar el nivel
        // despues de guardar no tendria efecto.
        string json = GameSettingsStore.ToJson(
            new GameSettings { Difficulty = Difficulty.Hard, ParachuteDifficulty = 0.5 });
        var loaded = GameSettingsStore.FromJson(json);

        Assert.Contains("\"ParachuteDifficulty\"", json);
        Assert.Equal(0.5, loaded.ParachuteDifficulty, 9);
        Assert.Equal(
            0.5 * DifficultyPresets.For(Difficulty.Hard).ParachuteMultiplier,
            loaded.ParachuteMultiplierFor(Difficulty.Hard),
            9);
    }

    [Fact]
    public void ElFactorDeLaAtmosfera_SeMultiplicaNoSeReemplaza()
    {
        // El factor del cuerpo ya llegaba al vuelo; el preset no lo reemplaza,
        // lo multiplica. Con el mismo preset y ajuste, un cuerpo que frena 1,8
        // veces baja la terminal por la raiz de 1,8.
        double effective = new GameSettings { Difficulty = Difficulty.Hard }
            .ParachuteMultiplierFor(Difficulty.Hard);

        double sinCuerpo = DragModel.TerminalVelocity(
            massTonnes: 4.0, gravity: 9.8, density: 0.005, area: 0, parachuteArea: 6.0,
            parachuteMultiplier: effective);
        double conCuerpo = DragModel.TerminalVelocity(
            massTonnes: 4.0, gravity: 9.8, density: 0.005, area: 0, parachuteArea: 6.0,
            parachuteMultiplier: 1.8 * effective);

        Assert.Equal(sinCuerpo / System.Math.Sqrt(1.8), conCuerpo, 9);

        // El vuelo aplica el mismo producto: una nave con el paracaidas abierto
        // en Marte (factor del cuerpo 1,8) baja a la terminal que predice el
        // modelo con ese factor. Si el vuelo lo reemplazara por el del jugador,
        // la terminal subiria un 34 % y quedaria fuera de la tolerancia.
        var world = DefaultSolarSystem.Create();
        var mars = world.Require("Mars");
        double altitudeAboveRadius = world.SurfaceRadiusAt(mars, 0.0) - mars.Radius + StartAltitude;
        var position = new Vec2d(mars.Radius + altitudeAboveRadius, 0);
        double angular = System.Math.Tau / mars.RotationPeriod;
        var wind = new Vec2d(-angular * position.Y, angular * position.X);

        var sim = new FlightSimulator(
            world,
            DescentVessel(),
            mars,
            new OrbitalState(0, position, new Vec2d(0, wind.Y - 8)));

        Assert.True(sim.Vessel.TryDeployParachutes(sim, out string motivo), motivo);
        sim.ParachuteMultiplier = 1.0;
        sim.AdvancePhysics(Seconds);

        double medido = -sim.VerticalSpeed;
        double terminal = DragModel.TerminalVelocity(
            sim.Vessel.TotalMass,
            mars.GravityAt(position).Magnitude,
            sim.AirDensity,
            sim.Vessel.FrontalArea(new Vec2d(0, -1)),
            ParachuteRules.EffectiveDeployedArea(sim),
            (mars.Atmosphere?.ParachuteMultiplier ?? 1.0) * sim.ParachuteMultiplier);

        Assert.True(
            System.Math.Abs(medido - terminal) <= terminal * 0.08,
            $"medido={medido:0.######} terminal={terminal:0.######}");
    }
}
