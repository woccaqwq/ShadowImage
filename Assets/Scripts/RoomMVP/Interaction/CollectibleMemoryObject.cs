using UnityEngine;

public sealed class CollectibleMemoryObject : RoomInteractable
{
    public MemoryItemConfig item;
    public Renderer[] outlines;
    public override string Prompt(RoomFlowController flow) => item.title + "  [F] 收录";
    public override void Interact(RoomFlowController flow) => flow.Collect(item);
}
