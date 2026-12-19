namespace Qhlc.Inventory.Public;

/// <summary>角色和背包查询装备定义的入口，可由物品表或测试目录提供。</summary>
public interface IEquipCatalog
{
    IReadOnlyList<EquipmentItem> All { get; }
    bool TryGet(int itemId, out EquipmentItem item);
    EquipmentItem? DefaultWeaponForNpc(int npcId);
}
