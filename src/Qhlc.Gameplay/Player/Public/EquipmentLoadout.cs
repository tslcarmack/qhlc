using Qhlc.Inventory.Public;

namespace Qhlc.Player.Public;

/// <summary>角色已经穿戴的物品，按装备槽记录编号。</summary>
public sealed class EquipmentLoadout
{
    private readonly Dictionary<EquipmentSlot, int> _equipped = new();
    public IReadOnlyDictionary<EquipmentSlot, int> Equipped => _equipped;
    public void Set(EquipmentSlot slot, int itemId) => _equipped[slot] = itemId;
    public bool TryGet(EquipmentSlot slot, out int itemId) => _equipped.TryGetValue(slot, out itemId);
}
