namespace Qhlc.Inventory.Public;

/// <summary>在启动阶段从可用装备中选取初始物品，避免背包引用不存在的记录。</summary>
public static class StarterInventory
{
    private static readonly EquipmentSlot[] Slots = [EquipmentSlot.Head, EquipmentSlot.Body, EquipmentSlot.Weapon,
        EquipmentSlot.Wrist, EquipmentSlot.Shoes, EquipmentSlot.Accessory];

    public static PlayerInventory Create(IEquipCatalog catalog)
    {
        var ids = new List<int>();
        foreach (var id in new[] { 10002, 10003 })
            if (catalog.TryGet(id, out _)) ids.Add(id);
        foreach (var slot in Slots)
        {
            var item = catalog.All.FirstOrDefault(item => item.Slot == slot && !ids.Contains(item.Id));
            if (item != null) ids.Add(item.Id);
        }
        return new PlayerInventory(ids);
    }
}
