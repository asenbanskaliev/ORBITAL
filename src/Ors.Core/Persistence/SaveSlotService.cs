using Ors.Core.Physics;
using Ors.Core.Tutorials;

namespace Ors.Core.Persistence;

/// <summary>
/// Escribe la partida del jugador eligiendo el formato segun la flota.
///
/// El formato de <c>partida.json</c> lo decide una sola condicion: si la flota
/// tiene mas de una nave se escribe el sobre de <see cref="FleetSaveFile"/>, y si
/// no se escribe una partida individual. Perder una nave al cargar seria perder
/// progreso sin avisar, y guardar un sobre de una nave como si fuera una partida
/// dejaria dos formas donde el menu espera una.
///
/// La regla vive aca y no en la escena porque la escena no compila a
/// <c>tests/</c>: cuando la rama estaba en <c>Main.ApplySaveKey</c> ninguna capa
/// la ejercia (hallazgo C1 de la revision C13).
/// </summary>
public static class SaveSlotService
{
    /// <summary>
    /// Indica si la partida se escribe como sobre de flota. La frontera es
    /// "mas de una": una flota de una nave se guarda como partida individual,
    /// que es la forma que abre cualquier lector.
    /// </summary>
    public static bool WritesFleetEnvelope(VesselFleet? fleet)
        => fleet is not null && fleet.Vessels.Count > 1;

    /// <summary>
    /// Guarda la partida en <paramref name="path"/> con el formato que decide
    /// <see cref="WritesFleetEnvelope"/>.
    /// </summary>
    /// <param name="careerMissions">
    /// Misiones completadas de la carrera al guardar, que viajan en la partida
    /// para que la carga sepa si la economia avanzo despues del archivo (item
    /// 712). Es opcional: sin ella la partida no escribe el campo.
    /// </param>
    public static void Save(
        FlightSimulator simulator,
        VesselFleet? fleet,
        string path,
        TutorialProgress? tutorials = null,
        int? careerMissions = null,
        Ors.Core.Challenges.ChallengeProgress? challenges = null)
    {
        ArgumentNullException.ThrowIfNull(simulator);
        ArgumentNullException.ThrowIfNull(path);

        string content = CaptureJson(simulator, fleet, tutorials, careerMissions);

        if (challenges is not null)
        {
            // Validar el vuelo con su propio sistema antes de confirmar el diario.
            // La recuperación posterior comprueba integridad y esquema.
            _ = FleetSaveService.Restore(FleetSaveService.FromJson(content), simulator.World);
            ProgressTransaction.SaveFlight(path, content, challenges);
        }
        else
            PlayerFile.Write(path, content);
    }

    internal static string CaptureJson(FlightSimulator simulator, VesselFleet? fleet,
        TutorialProgress? tutorials, int? careerMissions)
    {
        if (WritesFleetEnvelope(fleet))
            return FleetSaveService.ToJson(FleetSaveService.Capture(fleet!, tutorials, careerMissions));
        var save = SaveGameService.Capture(simulator, tutorials, careerMissions);
        save.AlarmTime = fleet?.AlarmTime;
        return SaveGameService.ToJson(save);
    }
}
