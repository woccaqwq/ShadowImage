using UnityEngine;

public sealed class WhiteboxAnchor : RoomInteractable
{
    public ProjectionGroupConfig group;
    public Transform dashed;
    public GameObject lockIcon;
    public Transform manifestation;
    public Collider interactionCollider;
    public Light manifestationLight;

    MaterialPropertyBlock properties;
    bool unlocked;
    bool completed;

    public void Refresh(StageProgressionManager stages)
    {
        completed = stages.IsComplete(group.id);
        unlocked = stages.CanOpen(group);
        ShowMarker(true);
        interactionCollider.enabled = !completed;
        manifestation.gameObject.SetActive(completed);
        manifestation.localScale = Vector3.one;
        manifestationLight.enabled = completed;
        Update();
    }

    public void ShowMarker(bool visible)
    {
        dashed.gameObject.SetActive(visible && !completed);
        lockIcon.SetActive(visible && !completed && !unlocked);
    }

    void Update()
    {
        if (completed || !dashed) return;
        properties ??= new MaterialPropertyBlock();
        Color color = unlocked
            ? Color.white * Mathf.Lerp(.68f, 1, .5f + .5f * Mathf.Sin(Time.unscaledTime * 3))
            : new Color(.38f, .40f, .43f);
        color.a = 1;
        properties.SetColor("_Color", color);
        foreach (Transform segment in dashed)
            segment.GetComponent<LineRenderer>().SetPropertyBlock(properties);
    }

    public override string Prompt(RoomFlowController flow) => flow.Stages.GetBlockReason(group) switch
    {
        ProjectionBlockReason.None => group.positiveHint + "\n[F] 进入光影拼合",
        ProjectionBlockReason.Prerequisites => group.positiveHint + "\n[F] 查看锁定条件",
        ProjectionBlockReason.LightRequired => group.positiveHint + "\n[F] 查看照明条件",
        _ => null
    };

    public override void Interact(RoomFlowController flow) => flow.OpenGroup(group);
}
