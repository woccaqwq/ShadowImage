using UnityEngine;

[CreateAssetMenu(menuName = "Room MVP/Clue")]
public sealed class ClueConfig : ScriptableObject
{
    public string id;
    public string title;
    [TextArea] public string body;
    [TextArea] public string relatedHint;
}
