using Qhlc.Inventory.Public;

namespace Qhlc.Player.Public;

/// <summary>协调角色穿戴与背包物品交换，供装备窗口调用。</summary>
public static class EquipSwap
{
    /// <summary>换装时将旧装备放回背包；堆叠失败或角色拒绝装备时回滚数量。</summary>
    public static bool TryEquipFromBag(
        Character character,
        PlayerInventory inventory,
        IEquipCatalog catalog,
        int itemId,
        out string error)
    {
        error = "";
        if (!catalog.TryGet(itemId, out var item))
        {
            error = $"unknown item {itemId}";
            return false;
        }

        if (!inventory.TryRemove(itemId))
        {
            error = "not in bag";
            return false;
        }

        var prev = 0;
        if (character.Loadout.TryGet(item.Slot, out prev) && prev > 0 && !inventory.TryAdd(prev))
        {
            inventory.TryAdd(itemId);
            error = "背包堆叠数量已达上限";
            return false;
        }
        if (!character.TryEquip(itemId, out error))
        {
            inventory.TryAdd(itemId);
            if (prev > 0) inventory.TryRemove(prev);
            return false;
        }

        return true;
    }
}
