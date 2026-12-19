using Qhlc.Inventory.Public;

namespace Qhlc.Player.Public;

/// <summary>协调角色穿戴与背包物品交换，供装备窗口调用。</summary>
public static class EquipSwap
{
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
        if (character.Loadout.TryGet(item.Slot, out prev) && prev > 0)
            inventory.TryAdd(prev);
        if (!character.TryEquip(itemId, out error))
        {
            inventory.TryAdd(itemId);
            if (prev > 0) inventory.TryRemove(prev);
            return false;
        }

        return true;
    }
}
