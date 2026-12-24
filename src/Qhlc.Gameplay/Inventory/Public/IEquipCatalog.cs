namespace Qhlc.Inventory.Public;

/// <summary>角色和背包查询装备定义的入口，可由物品表或测试目录提供。</summary>
public interface IEquipCatalog
{
    IReadOnlyList<EquipmentItem> All { get; }
    bool TryGet(int itemId, out EquipmentItem item);
    /// <summary>NPC 的固有武器外观，不产生背包物品或数值加成；无原表的测试目录返回零。</summary>
    int NpcWeaponBlock(int npcId) => 0;
    EquipmentItem? DefaultWeaponForNpc(int npcId);
}
