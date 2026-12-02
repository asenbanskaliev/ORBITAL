using Ors.Core.Career;
using Ors.Core.Settings;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// El perfil de vuelo se compone con la dificultad de la partida (item 472).
///
/// <see cref="GameSettings.Difficulty"/> es la preferencia que la pantalla de
/// partida nueva escribe al pulsar; la dificultad de una partida jugada es la de
/// su archivo. Antes habia una segunda lectura que componia con la preferencia y
/// las dos solo coincidian mientras el jugador no tocara la pantalla. Esa lectura
/// se retiro (item 486): <see cref="GameSettings.HeatMultiplierFor"/> y
/// <see cref="GameSettings.ParachuteMultiplierFor"/> son la unica puerta, y el
/// nivel del argumento es el que manda.
/// </summary>
public class GameDifficultyTests
{
    [Fact]
    public void PerfilDeVuelo_SeComponeConLaDificultadDeLaPartida()
    {
        var preferences = new GameSettings
        {
            // La dificultad de los ajustes queda en Normal a proposito: es la
            // preferencia para la proxima partida nueva y el perfil de vuelo de
            // una partida guardada no la lee.
            Difficulty = Difficulty.Normal,
            HeatDifficulty = 0.5,
            ParachuteDifficulty = 0.75,
        };

        // La partida manda: el mismo ajuste del jugador con el nivel del archivo.
        Assert.Equal(
            0.5 * DifficultyPresets.For(Difficulty.Hard).HeatVelocityMultiplier,
            preferences.HeatMultiplierFor(Difficulty.Hard),
            9);
        Assert.Equal(
            0.75 * DifficultyPresets.For(Difficulty.Hard).ParachuteMultiplier,
            preferences.ParachuteMultiplierFor(Difficulty.Hard),
            9);

        // Dificil y Normal tienen que diferir para que la regla se vea: con el
        // preset neutro la prueba pasaria midiendo lo mismo.
        Assert.NotEqual(
            preferences.HeatMultiplierFor(Difficulty.Hard),
            preferences.HeatMultiplierFor(preferences.Difficulty));
        Assert.NotEqual(
            preferences.ParachuteMultiplierFor(Difficulty.Hard),
            preferences.ParachuteMultiplierFor(preferences.Difficulty));

        // Un nivel fuera del enum cae en Normal, igual que en Clamped y en la
        // lectura de la partida: un ajuste editado a mano no rompe el vuelo.
        Assert.Equal(
            preferences.HeatMultiplierFor(Difficulty.Normal),
            preferences.HeatMultiplierFor((Difficulty)99),
            9);
        Assert.Equal(
            preferences.ParachuteMultiplierFor(Difficulty.Normal),
            preferences.ParachuteMultiplierFor((Difficulty)99),
            9);
    }
}
