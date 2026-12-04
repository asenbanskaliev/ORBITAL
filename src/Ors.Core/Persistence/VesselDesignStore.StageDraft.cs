namespace Ors.Core.Persistence;

using Ors.Core.Parts;

/// <summary>A saved editor proposal. Runtime part IDs are keys only within one open editor.</summary>
public sealed record BlueprintStageDraft(
    IReadOnlyDictionary<int, int> StableIdByRuntimePart,
    IReadOnlyDictionary<int, int> TargetByRuntimePart,
    int NextStableId);

public sealed record EditorBlueprint(Vessel Model, BlueprintStageDraft? StageDraft);

public sealed class BlueprintStageAssignment
{
    public int? PartId { get; set; }
    public int? TargetStage { get; set; } // Zero based, the existing VesselStage index.
}

public static partial class VesselDesignStore
{
    /// <summary>Opt-in version. The ordinary automatic blueprint writer still uses CurrentVersion (2).</summary>
    public const int StageDraftVersion = 3;

    public static EditorBlueprint LoadEditorFile(string path)
        => PlayerFile.Read(path, FromEditorJson, out _);

    /// <summary>
    /// Save a proposal and the blueprint together. Validate the full document before
    /// writing the existing live file or rotating its backup. Returns metadata for the
    /// current editor model; it does not change Vessel or its stage grouping.
    /// </summary>
    public static BlueprintStageDraft SaveStageDraft(Vessel vessel, string path,
        IReadOnlyDictionary<int, int> targetByRuntimePart, BlueprintStageDraft? previous = null)
    {
        ArgumentNullException.ThrowIfNull(vessel);
        ArgumentNullException.ThrowIfNull(targetByRuntimePart);
        if (targetByRuntimePart.Count == 0)
            throw new DesignException("Una propuesta necesita al menos una asignación.");

        var design = Capture(vessel);
        if (design.Version != ReflectionVersion) design.Version = StageDraftVersion;
        int nextId = previous?.NextStableId ?? 1;
        if (nextId < 1)
            throw new DesignException("Secuencia de identidades de plano inválida.");

        var ids = new Dictionary<int, int>();
        for (int i = 0; i < vessel.Parts.Count; i++)
        {
            int runtimeId = vessel.Parts[i].Id;
            int id;
            if (previous is null || !previous.StableIdByRuntimePart.TryGetValue(runtimeId, out id))
            {
                if (nextId == int.MaxValue)
                    throw new DesignException("Se agotaron las identidades de este plano.");
                id = nextId++;
            }

            ids.Add(runtimeId, id);
            design.Parts[i].BlueprintPartId = id;
        }

        design.NextBlueprintPartId = nextId;
        design.StageDraft = new List<BlueprintStageAssignment>();
        foreach (var (runtimeId, target) in targetByRuntimePart)
        {
            if (!ids.TryGetValue(runtimeId, out int id))
                throw new DesignException("Una pieza de la propuesta ya no está en el plano.");
            design.StageDraft.Add(new BlueprintStageAssignment { PartId = id, TargetStage = target });
        }
        design.StageDraft.Sort((a, b) => Nullable.Compare(a.PartId, b.PartId));
        _ = RestoreEditorBlueprint(design); // Checks shape and requests before touching disk.
        PlayerFile.Write(path, ToJson(design));
        return new BlueprintStageDraft(ids, new Dictionary<int, int>(targetByRuntimePart), nextId);
    }

    private static BlueprintStageDraft? ReadStageDraft(VesselDesign design, Vessel vessel)
    {
        bool containsStageFields = design.NextBlueprintPartId is not null || design.StageDraft is not null ||
            design.Parts.Any(p => p.BlueprintPartId is not null);
        if (design.Version != StageDraftVersion && (design.Version != ReflectionVersion || !containsStageFields))
        {
            if (containsStageFields)
                throw new DesignException("Una propuesta requiere el formato de plano v3.");
            return null;
        }

        if (!containsStageFields)
            throw new DesignException($"Version de disenio {design.Version} no soportada sin una propuesta.");

        if (!vessel.Validate().IsValid || vessel.Stages.Count < 2)
            throw new DesignException("La propuesta necesita un plano válido con más de una etapa.");
        if (design.NextBlueprintPartId is not int next || next < 1 || design.StageDraft is not { Count: > 0 } rows)
            throw new DesignException("Falta la propuesta o su contador de identidades.");

        var stableToPart = new Dictionary<int, PartInstance>();
        var runtimeToStable = new Dictionary<int, int>();
        for (int i = 0; i < design.Parts.Count; i++)
        {
            if (design.Parts[i].BlueprintPartId is not int stable || stable < 1 || stable >= next ||
                !stableToPart.TryAdd(stable, vessel.Parts[i]))
                throw new DesignException("Identidad de pieza ausente, repetida o fuera de la secuencia del plano.");
            runtimeToStable.Add(vessel.Parts[i].Id, stable);
        }

        var targets = new Dictionary<int, int>();
        foreach (BlueprintStageAssignment? row in rows)
        {
            if (row?.PartId is not int stable || !stableToPart.TryGetValue(stable, out var part) ||
                !(part.IsEngine || part.Definition.IsDecoupler) || row.TargetStage is not int target ||
                target < 0 || target >= vessel.Stages.Count || !targets.TryAdd(part.Id, target))
                throw new DesignException("Asignación de etapa ausente, duplicada, incompatible, huérfana o fuera de rango.");
        }

        // Do not change StageIndex, ActiveStageIndex or any state consumed by flight.
        return new BlueprintStageDraft(runtimeToStable, targets, next);
    }
}
