using System;
using System.IO;
using System.Linq;
using Godot;
using Ors.Core.Persistence;

namespace Ors.Game;

public partial class Main
{
    private CheckpointPanel? _checkpointPanel;

    private void InstallCheckpointPanel()
    {
        var panel = new CheckpointPanel { Name = "FlightCheckpoints" };
        _checkpointPanel = panel;
        AddChild(panel);
        _pause.AddCheckpointAction(CheckpointPanel.Text("Puntos de vuelo", "Flight checkpoints"), OpenCheckpoints);
        panel.CaptureRequested += CaptureCheckpoint;
        panel.RestoreConfirmed += RestoreCheckpoint;
        panel.Closed += () =>
        {
            if (_paused)
            {
                _pause.Open(DescribeStatus());
            }
        };
    }

    private void OpenCheckpoints()
    {
        if (!_paused || !_pause.IsOpen || _checkpointPanel is not { IsOpen: false } panel)
        {
            return;
        }

        _pause.Close();
        panel.Open();
        try
        {
            panel.ListNames(new FlightCheckpointStore(GameFlow.UserDataDir).ListNames());
        }
        catch (Exception error) when (IsCheckpointError(error))
        {
            panel.Report(CheckpointError(error));
        }
    }

    private void CaptureCheckpoint(string name)
    {
        if (!_paused || _checkpointPanel is not { IsOpen: true } panel || _fleet is null || _income is null)
        {
            return;
        }

        try
        {
            var store = new FlightCheckpointStore(GameFlow.UserDataDir);
            store.Capture(name, _fleet, GameFlow.Tutorials, _income.Career.CompletedMissions, _sim);
            panel.ListNames(store.ListNames());
            panel.Report(CheckpointPanel.Text("Punto de vuelo creado. La partida normal no cambió.",
                "Checkpoint created. Your regular save is unchanged."));
        }
        catch (Exception error) when (IsCheckpointError(error))
        {
            panel.Report(CheckpointError(error));
        }
    }

    private void RestoreCheckpoint(string name)
    {
        if (!_paused || _checkpointPanel is not { IsOpen: true } panel || _income is null)
        {
            return;
        }

        // La validación y la reconstrucción ocurren primero, sin cambiar el
        // vuelo, la economía ni los slots. Sólo instalamos un candidato completo.
        RestoredFlightCheckpoint candidate;
        try
        {
            candidate = new FlightCheckpointStore(GameFlow.UserDataDir).Restore(name, _income.Career.CompletedMissions);
        }
        catch (Exception error) when (IsCheckpointError(error))
        {
            panel.Report(CheckpointError(error));
            return;
        }

        var vessels = candidate.Fleet.Vessels.ToList();
        int activeIndex = vessels.IndexOf(candidate.Fleet.Active!);
        var loaded = new LoadedSave(vessels, candidate.System, candidate.World,
            candidate.CareerMissionsAtCapture, activeIndex, candidate.Tutorials);
        ApplyLoadedFlight(loaded);
        GameFlow.BeginTutorials(candidate.Tutorials);

        // A diferencia de F9, el punto captura también el perfil y escala
        // de tiempo; se reponen después del perfil normal del vuelo cargado.
        _fleet!.SetActive(activeIndex);
        _fleet.Difficulty = candidate.Fleet.Difficulty;
        _fleet.Warp.SetMaxPhysicsIndex(candidate.Fleet.Warp.MaxPhysicsIndex);
        _fleet.Warp.SetIndex(candidate.Fleet.Warp.Index);
        string notice = CheckpointPanel.Text("Punto restaurado. El vuelo sigue en pausa.",
            "Checkpoint restored. Flight remains paused.");
        panel.Report(notice);
        _hud.ShowMessage(notice);
    }

    private static bool IsCheckpointError(Exception exception)
        => exception is FlightCheckpointException or IOException or UnauthorizedAccessException;

    private static string CheckpointError(Exception exception)
        => exception is FlightCheckpointException && Ors.Core.Text.Localization.Current != Ors.Core.Text.Language.English
            ? exception.Message
            : CheckpointPanel.Text("No se pudo acceder al historial. Comprueba los permisos y que no esté bloqueado.",
                "Could not use the checkpoint history. Check the name, capacity, format or file permissions.");
}
