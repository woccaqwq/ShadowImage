using UnityEngine;

public abstract class RoomInteractable : MonoBehaviour, IRoomInteractable
{
    public Vector3 bubbleOffset = Vector3.up * .5f;
    public Vector3 BubblePosition => transform.TransformPoint(bubbleOffset);
    public abstract string Prompt(RoomFlowController flow);
    public abstract void Interact(RoomFlowController flow);
}
