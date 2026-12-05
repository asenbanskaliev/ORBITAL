using System;
using System.IO;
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
        if (!_autoSaveClock.Advance(delta, GameFlow.Settings.AutoSaveIntervalSeconds)) return;
        try
        {
            FlightArchiveStore.SaveAutomatic(GameFlow.ArchiveDirectory, _sim, _fleet,
                GameFlow.Tutorials, _income?.Career.CompletedMissions);
            _hud.ShowMessage(Localization.Current == Language.English ? "Autosaved." : "Autoguardado completado.");
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or SaveGameException
            or FleetSaveException or ArgumentException)
        {
            _hud.ShowMessage((Localization.Current == Language.English
                ? "Autosave failed: " : "No se pudo autoguardar: ") + error.Message);
        }
    }
}
