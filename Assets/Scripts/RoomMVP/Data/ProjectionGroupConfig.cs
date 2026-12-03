using UnityEngine;

[CreateAssetMenu(menuName = "Room MVP/Projection group")]
public sealed class ProjectionGroupConfig : ScriptableObject
{
    public string id;
    public string title;
    [TextArea] public string positiveHint;
    [TextArea] public string negativeHint;
    [TextArea] public string lockedHint;
    public string[] prerequisites;
    public string[] requiredLights;
    [TextArea] public string unlitHint;
    public string[] unlockItems;
    public Vector3 lightEuler;
    public Color lightColor = Color.white;
    [Min(0)] public float lightIntensity = 1;
    [Range(1,180)] public float rotationStep = 90;
    public Texture2D targetSilhouette;
    public Texture2D completedImage;
    [TextArea] public string memory;
}
