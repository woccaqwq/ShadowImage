using System.Collections.Generic;
using UnityEngine;

public interface IRoomInteractable
{
    string Prompt(RoomFlowController flow);
    void Interact(RoomFlowController flow);
}

public sealed class RoomInteractor : MonoBehaviour
{
    public Camera view;
    public LayerMask worldMask = 1;
    public float reach = 3.4f;

    const float FacingHalfAngle = 36;
    readonly Dictionary<RoomInteractable, Collider[]> targets = new Dictionary<RoomInteractable, Collider[]>();

    void Awake()
    {
        foreach (var target in FindObjectsOfType<RoomInteractable>(true))
            if (target.gameObject.scene == gameObject.scene)
                targets.Add(target, target.GetComponentsInChildren<Collider>(true));
    }

    public RoomInteractable FindTarget()
    {
        Vector3 eye = view.transform.position;
        float minimumFacing = Mathf.Cos(FacingHalfAngle * Mathf.Deg2Rad);
        float best = float.NegativeInfinity;
        RoomInteractable selected = null;
        foreach (var pair in targets)
        {
            if (!pair.Key || !pair.Key.isActiveAndEnabled) continue;
            Bounds bounds = default;
            bool found = false;
            foreach (var collider in pair.Value)
            {
                if (!collider.enabled || !collider.gameObject.activeInHierarchy ||
                    (worldMask.value & (1 << collider.gameObject.layer)) == 0) continue;
                if (found) bounds.Encapsulate(collider.bounds);
                else bounds = collider.bounds;
                found = true;
            }
            if (!found) continue;
            Vector3 offset = bounds.center - eye;
            float distance = offset.magnitude;
            if (distance > reach || distance < .0001f) continue;
            float facing = Vector3.Dot(view.transform.forward, offset / distance);
            float score = facing - .035f * distance / reach;
            if (facing < minimumFacing || score <= best) continue;
            if (Physics.Linecast(eye, bounds.center, out var hit, worldMask, QueryTriggerInteraction.Ignore) &&
                hit.collider.GetComponentInParent<RoomInteractable>() != pair.Key) continue;
            selected = pair.Key;
            best = score;
        }
        return selected;
    }
}
