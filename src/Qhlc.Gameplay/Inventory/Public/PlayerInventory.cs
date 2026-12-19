namespace Qhlc.Inventory.Public;

/// <summary>当前玩家的背包，记录物品编号并为装备窗口筛选候选项。</summary>
public sealed class PlayerInventory
{
    private readonly List<(int ItemId, int Count)> _entries = new();

    public PlayerInventory(IEnumerable<int>? seedItemIds = null)
    {
        if (seedItemIds is null) return;
        foreach (var id in seedItemIds)
            TryAdd(id, 1);
    }

    public IReadOnlyList<(int ItemId, int Count)> Entries => _entries;

    public bool TryAdd(int itemId, int count = 1)
    {
        if (itemId <= 0 || count <= 0) return false;
        for (var i = 0; i < _entries.Count; i++)
        {
            if (_entries[i].ItemId == itemId)
            {
                _entries[i] = (itemId, _entries[i].Count + count);
                return true;
            }
        }

        _entries.Add((itemId, count));
        return true;
    }

    public bool TryRemove(int itemId, int count = 1)
    {
        for (var i = 0; i < _entries.Count; i++)
        {
            if (_entries[i].ItemId != itemId) continue;
            if (_entries[i].Count < count) return false;
            var left = _entries[i].Count - count;
            if (left == 0) _entries.RemoveAt(i);
            else _entries[i] = (itemId, left);
            return true;
        }

        return false;
    }

    public IEnumerable<int> ItemIdsForSlot(IEquipCatalog catalog, EquipmentSlot slot)
    {
        foreach (var (id, _) in _entries)
        {
            if (catalog.TryGet(id, out var it) && it.Slot == slot)
                yield return id;
        }
    }
}
