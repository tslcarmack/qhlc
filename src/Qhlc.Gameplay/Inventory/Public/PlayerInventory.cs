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

    /// <summary>按物品表编号查当前堆叠数量，未持有时为零。</summary>
    public int CountOf(int itemId) => _entries.FirstOrDefault(e => e.ItemId == itemId).Count;

    /// <summary>按物品表编号合并堆叠，非法数量或超出整型容量时不修改背包。</summary>
    public bool TryAdd(int itemId, int count = 1)
    {
        if (itemId <= 0 || count <= 0) return false;
        for (var i = 0; i < _entries.Count; i++)
        {
            if (_entries[i].ItemId == itemId)
            {
                if (count > int.MaxValue - _entries[i].Count) return false;
                _entries[i] = (itemId, _entries[i].Count + count);
                return true;
            }
        }

        _entries.Add((itemId, count));
        return true;
    }

    /// <summary>仅扣除正数且库存足够的物品；最后一件移出时同步删除条目。</summary>
    public bool TryRemove(int itemId, int count = 1)
    {
        if (count <= 0) return false;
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
