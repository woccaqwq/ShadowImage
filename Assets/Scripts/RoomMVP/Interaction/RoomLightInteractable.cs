using System;
using UnityEngine;

public sealed class RoomLightInteractable : RoomInteractable
{
    public RoomLightConfig lightConfig;
    public Light[] controlledLights = Array.Empty<Light>();
    public Renderer[] emissiveRenderers = Array.Empty<Renderer>();
    public Renderer[] outlines = Array.Empty<Renderer>();
    public Collider interactionCollider;

    public override string Prompt(RoomFlowController flow)
    {
        if (!lightConfig || !interactionCollider.enabled) return null;
        if (!flow.Stages.CanToggleLight(lightConfig)) return "[F] 查看" + lightConfig.title + "状态";
        return (flow.Stages.IsLit(lightConfig.id) ? "[F] 关闭" : "[F] 打开") + lightConfig.title;
    }

    public override void Interact(RoomFlowController flow) => flow.ToggleLight(lightConfig);

    public void Refresh(StageProgressionManager stages)
    {
        bool isLit = lightConfig && stages.IsLit(lightConfig.id);
        foreach (var light in controlledLights) light.enabled = isLit;
        RoomVisuals.SetEnabled(emissiveRenderers, isLit);
        interactionCollider.enabled = lightConfig && (lightConfig.canTurnOff || !isLit);
        ShowMarker(true);
    }

    public void ShowMarker(bool visible) => RoomVisuals.SetEnabled(outlines, visible && interactionCollider.enabled);
}
