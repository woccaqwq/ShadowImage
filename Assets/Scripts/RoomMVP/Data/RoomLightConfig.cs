using System;
using UnityEngine;

[CreateAssetMenu(menuName = "Room MVP/Room light")]
public sealed class RoomLightConfig : ScriptableObject
{
    public string id;
    public string title;
    public bool initiallyOn;
    public bool canTurnOff;
    public string[] prerequisites = Array.Empty<string>();
    [TextArea] public string lockedHint;
    [TextArea] public string turnOnNotice;
}
