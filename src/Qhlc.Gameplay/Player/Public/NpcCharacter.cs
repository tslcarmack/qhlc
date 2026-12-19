using Qhlc.Inventory.Public;

namespace Qhlc.Player.Public;

/// <summary>由角色工厂创建的非玩家角色，供队伍或地图会话引用。</summary>
public sealed class NpcCharacter : Character
{
    public NpcCharacter(int id, string name, int bodyBlockId, CharacterStats baseStats, IEquipCatalog catalog)
        : base(id, name, bodyBlockId, baseStats, catalog) { }
}
