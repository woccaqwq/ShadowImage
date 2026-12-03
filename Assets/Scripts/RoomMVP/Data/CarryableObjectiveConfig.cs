using UnityEngine;

[CreateAssetMenu(menuName = "Room MVP/Carry objective")]
public sealed class CarryableObjectiveConfig : ScriptableObject
{
    public string manifestationId;
    public string destinationId;
}

public interface ICarryableManifestation
{
    string ManifestationId { get; }
    bool TryPickUp(Transform carrier);
    bool TryPlace(string destinationId, Transform destination);
}
