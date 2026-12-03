using System;
using System.Collections.Generic;
using System.Linq;

public enum ProjectionBlockReason { None, Completed, Prerequisites, LightRequired }

public sealed class StageProgressionManager
{
    readonly PatientRoomConfig config;
    readonly RoomInventoryPool pool;
    readonly HashSet<string> completed = new HashSet<string>();
    readonly HashSet<string> litLights = new HashSet<string>();

    public StageProgressionManager(PatientRoomConfig config, RoomInventoryPool pool)
    {
        this.config = config;
        this.pool = pool;
        Reset();
    }

    public bool Complete => config.groups.Length > 0 && config.groups.All(group => IsComplete(group.id));
    public bool IsComplete(string id) => completed.Contains(id);
    public bool IsLit(string id) => litLights.Contains(id);
    public bool ArePrerequisitesMet(ProjectionGroupConfig group) => group.prerequisites?.All(IsComplete) ?? true;
    public bool AreLightsLit(ProjectionGroupConfig group) => group.requiredLights?.All(IsLit) ?? true;

    public ProjectionBlockReason GetBlockReason(ProjectionGroupConfig group)
    {
        if (IsComplete(group.id)) return ProjectionBlockReason.Completed;
        if (!ArePrerequisitesMet(group)) return ProjectionBlockReason.Prerequisites;
        return AreLightsLit(group) ? ProjectionBlockReason.None : ProjectionBlockReason.LightRequired;
    }

    public bool CanOpen(ProjectionGroupConfig group) => GetBlockReason(group) == ProjectionBlockReason.None;

    public bool CanToggleLight(RoomLightConfig light) => light &&
        (light.canTurnOff || !IsLit(light.id)) && (light.prerequisites?.All(IsComplete) ?? true);

    public bool SetLight(RoomLightConfig light, bool on)
    {
        if (!CanToggleLight(light)) return false;
        return on ? litLights.Add(light.id) : litLights.Remove(light.id);
    }

    public bool Manifest(ProjectionGroupConfig group, IReadOnlyCollection<string> ids)
    {
        if (!CanOpen(group) || !pool.Consume(ids)) return false;
        completed.Add(group.id);
        foreach (var id in group.unlockItems) pool.Unlock(id);
        return true;
    }

    public void Reset()
    {
        completed.Clear();
        litLights.Clear();
        foreach (var light in config.lights ?? Array.Empty<RoomLightConfig>())
            if (light && light.initiallyOn) litLights.Add(light.id);
    }
}
