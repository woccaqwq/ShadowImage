public sealed class ClueInteractable : RoomInteractable
{
    public ClueConfig clue;
    public override string Prompt(RoomFlowController flow) => clue.title + "  [F] 调查";
    public override void Interact(RoomFlowController flow) => flow.Read(clue);
}
