namespace Ors.Core.Physics;

/// <summary>
/// Dificultad de vuelo de una flota: los tres factores que hasta el item 458 se
/// escribian solo en el simulador activo.
///
/// Son el ajuste del jugador ya compuesto con el preset de dificultad -el factor
/// termico y el del area del paracaidas, que
/// <see cref="Settings.GameSettings.HeatMultiplierFor"/> y
/// <see cref="Settings.GameSettings.ParachuteMultiplierFor"/> entregan
/// multiplicados con la dificultad de la partida- mas la tolerancia de
/// aterrizaje de la carrera. El vuelo los suma a su vez al factor del cuerpo,
/// asi que el perfil no reemplaza nada: solo elige el valor base que comparten
/// las naves.
///
/// Existe como valor unico porque es un dato de la partida y no de una nave: con
/// la flota, escribir el ajuste en el simulador activo dejaba a las demas en los
/// valores de fabrica (1,0) y al pasar el mando con <c>C</c> la fisica y el HUD
/// volvian a Normal sin aviso.
/// </summary>
public readonly record struct FlightDifficulty(
    double HeatMultiplier,
    double ParachuteMultiplier,
    double LandingToleranceMultiplier)
{
    /// <summary>
    /// Valores de fabrica: la dificultad neutra, la que ya trae todo
    /// <see cref="FlightSimulator"/> recien construido.
    /// </summary>
    public static FlightDifficulty Default { get; } = new(1.0, 1.0, 1.0);

    /// <summary>Escribe el perfil en el simulador indicado.</summary>
    public void ApplyTo(FlightSimulator simulator)
    {
        ArgumentNullException.ThrowIfNull(simulator);

        simulator.HeatMultiplier = HeatMultiplier;
        simulator.ParachuteMultiplier = ParachuteMultiplier;
        simulator.LandingToleranceMultiplier = LandingToleranceMultiplier;
    }
}
