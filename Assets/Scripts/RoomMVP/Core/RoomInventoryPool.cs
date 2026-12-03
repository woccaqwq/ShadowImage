using System.Collections.Generic;
using System.Linq;

public enum MemoryItemState { Locked, WorldCollectible, AvailableInPool, Consumed }
public sealed class RoomInventoryPool
{
    readonly MemoryItemConfig[] items;
    readonly Dictionary<string, MemoryItemState> states = new Dictionary<string, MemoryItemState>();
    readonly List<ClueConfig> archive = new List<ClueConfig>();

    public IEnumerable<MemoryItemConfig> Available => items.Where(item => State(item.id) == MemoryItemState.AvailableInPool);
    public IReadOnlyList<ClueConfig> Archive => archive;
    public bool Unread { get; set; }

    public RoomInventoryPool(MemoryItemConfig[] items)
    {
        this.items = items;
        Reset();
    }

    public void Reset()
    {
        states.Clear();
        foreach (var item in items)
            states.Add(item.id, item.initiallyUnlocked ? MemoryItemState.WorldCollectible : MemoryItemState.Locked);
        archive.Clear();
        Unread = false;
    }

    public MemoryItemState State(string id) => states[id];
    public bool Unlock(string id) => Move(id, MemoryItemState.Locked, MemoryItemState.WorldCollectible);
    public bool Collect(string id) => Move(id, MemoryItemState.WorldCollectible, MemoryItemState.AvailableInPool);

    public bool Consume(IReadOnlyCollection<string> ids)
    {
        if (ids.Count == 0 || ids.Distinct().Count() != ids.Count ||
            ids.Any(id => !states.TryGetValue(id, out var state) || state != MemoryItemState.AvailableInPool))
            return false;
        foreach (string id in ids) states[id] = MemoryItemState.Consumed;
        return true;
    }

    bool Move(string id, MemoryItemState from, MemoryItemState to)
    {
        if (!states.TryGetValue(id, out var state) || state != from) return false;
        states[id] = to;
        return true;
    }

    public void Record(ClueConfig entry)
    {
        if (archive.Any(existing => existing.id == entry.id)) return;
        archive.Add(entry);
        Unread = true;
    }
}
