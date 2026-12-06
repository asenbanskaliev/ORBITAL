using System;
using System.IO;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Persistence;
using Ors.Core.Text;
using Ors.Core.Tutorials;
using Ors.Core.World;

namespace Ors.Game;

public partial class Main
{
    internal sealed record PreparedArchive(LoadedSave Loaded, TutorialProgress Tutorials, bool FromBackup);
    private readonly AutoSaveClock _autoSaveClock = new();
    private Task<FlightArchiveSummary>? _pendingAutoSave;

    internal static SolarSystem ArchiveWorld(WorldSettings settings)
    {
        SolarSystem world = LoadSolarSystem(GameFlow.SystemPath, settings, out string? error);
        // No se importa una nave en un sistema de sustitución silencioso.
        if (error is not null) throw new IOException(error);
        return world;
    }

    internal static PreparedArchive PrepareArchive(Guid id)
    {
        var archive = FlightArchiveStore.Open(GameFlow.ArchiveDirectory, id);
        var settings = SaveGameService.ReadWorld(archive.FlightJson);
        var world = ArchiveWorld(settings);
        var file = FleetSaveService.FromJson(archive.FlightJson);
        var vessels = FleetSaveService.Restore(file, world);
        var tutorials = SaveGameService.ReadTutorials(archive.FlightJson);
        return new(new LoadedSave(vessels, world, settings, file.Vessels[file.ActiveIndex].CareerMissions,
            file.ActiveIndex, file.AlarmTime), tutorials, archive.FromBackup);
    }

    private void OpenFlightArchives()
    {
        FlightArchivePanel.ShowFor(this, id =>
        {
            var archive = PrepareArchive(id);
            ApplyLoadedFlight(archive.Loaded);
            if (_income is not null)
                _income.MarkLandingPaidIfCareerAdvanced(_sim, archive.Loaded.CareerMissions);
            GameFlow.BeginTutorials(archive.Tutorials);
            ResetFlightTutorialAfterLoad();
            _revert.BeginFlight(_sim);
            _autoSaveClock.Reset();
            ResumeGame();
            _hud.ShowMessage(archive.FromBackup
                ? (Localization.Current == Language.English ? "Backup loaded." : "Copia de respaldo cargada.")
                : (Localization.Current == Language.English ? "Flight loaded." : "Vuelo cargado."));
        }, ArchiveWorld, name => FlightArchiveStore.SaveManual(GameFlow.ArchiveDirectory, name,
            _sim, _fleet, GameFlow.Tutorials, _income?.Career.CompletedMissions));
    }

    private void TickAutoSave(double delta)
    {
        CompleteAutoSave(wait: false);
        if (!_autoSaveClock.Advance(delta, GameFlow.Settings.AutoSaveIntervalSeconds)) return;
        // No se acumulan tareas ni se escriben dos generaciones a la vez.
        if (_pendingAutoSave is not null) return;
        try
        {
            _pendingAutoSave = FlightArchiveStore.SaveAutomaticAsync(GameFlow.ArchiveDirectory, _sim, _fleet,
                GameFlow.Tutorials, _income?.Career.CompletedMissions);
        }
        catch (Exception error) when (IsAutoSaveError(error))
        {
            ShowAutoSaveError(error);
        }
    }

    private void CompleteAutoSave(bool wait)
    {
        var pending = _pendingAutoSave;
        if (pending is null || (!wait && !pending.IsCompleted)) return;
        _pendingAutoSave = null;
        try
        {
            pending.GetAwaiter().GetResult();
            if (!wait)
                _hud.ShowMessage(Localization.Current == Language.English ? "Autosaved." : "Autoguardado completado.");
        }
        catch (Exception error) when (IsAutoSaveError(error))
        {
            if (wait) GD.PushWarning("No se pudo completar el autoguardado: " + error.Message);
            else ShowAutoSaveError(error);
        }
    }

    private static bool IsAutoSaveError(Exception error)
        => error is IOException or UnauthorizedAccessException or SaveGameException
            or FleetSaveException or ArgumentException;

    private void ShowAutoSaveError(Exception error)
        => _hud.ShowMessage((Localization.Current == Language.English
            ? "Autosave failed: " : "No se pudo autoguardar: ") + error.Message);
}
