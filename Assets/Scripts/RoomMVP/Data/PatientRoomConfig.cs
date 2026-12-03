using System;
using UnityEngine;

[CreateAssetMenu(menuName = "Room MVP/Patient room")]
public sealed class PatientRoomConfig : ScriptableObject
{
    public string id;
    public string patient;
    public MemoryItemConfig[] items;
    public ClueConfig[] clues;
    public ProjectionGroupConfig[] groups;
    public RoomLightConfig[] lights = Array.Empty<RoomLightConfig>();
    [TextArea] public string[] dialogue;
    public CarryableObjectiveConfig[] carryObjectives;
}
