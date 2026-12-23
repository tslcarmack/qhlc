using Qhlc.Inventory.Public;

namespace Qhlc.Player.Public;

/// <summary>由角色工厂创建的非玩家角色，供队伍或地图会话引用。是否画整图只看 <see cref="Character.NpcBlockId"/>。</summary>
public sealed class NpcCharacter : Character
{
    /// <summary>创建非玩家角色。地图敌人和剧情武将写入 001 整图块，其余默认分层。</summary>
    public NpcCharacter(
        int id, string name, int bodyBlockId, CharacterStats baseStats, IEquipCatalog catalog,
        int npcBlockId = 0)
        : base(id, name, bodyBlockId, baseStats, catalog, npcBlockId) { }
}
