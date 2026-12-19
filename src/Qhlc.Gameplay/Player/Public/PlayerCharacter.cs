using Qhlc.Inventory.Public;

namespace Qhlc.Player.Public;

/// <summary>玩家控制的地图角色，供移动和队伍逻辑使用。</summary>
public sealed class PlayerCharacter : Character
{
    public PlayerCharacter(int id, string name, int bodyBlockId, CharacterStats baseStats, IEquipCatalog catalog)
        : base(id, name, bodyBlockId, baseStats, catalog) { }
}
