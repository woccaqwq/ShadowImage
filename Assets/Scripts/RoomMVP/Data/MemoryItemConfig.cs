using UnityEngine;

[CreateAssetMenu(menuName = "Room MVP/Memory item")]
public sealed class MemoryItemConfig : ScriptableObject
{
    public string id;
    public string title;
    public PieceGroup group;
    public PuzzlePiece prefab;
    [Min(.01f)] public float scale = 1;
    [TextArea] public string description;
    public bool initiallyUnlocked;

    public PuzzlePiece Spawn(Transform parent)
    {
        var piece = Instantiate(prefab, parent, false);
        piece.name = title;
        piece.group = group;
        piece.transform.localScale = Vector3.one * scale;
        piece.RefreshGeometry();
        piece.Capture();
        return piece;
    }
}
