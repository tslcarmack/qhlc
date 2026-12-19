using Qhlc.Core.Public;
using Qhlc.Inventory.Public;

namespace Qhlc.Player.Public;

/// <summary>把 NPC 表映射为角色名称和属性，组织己方队伍和地图敌人的创建。</summary>
public sealed class CharacterRoster(ResolvedContent content, IEquipCatalog equipment, IEnumerable<NpcRecord> records)
{
    private readonly Dictionary<int, NpcRecord> _records = records.ToDictionary(row => row.Id);

    public Party CreateParty() => CharacterFactory.CreateParty(content, equipment, Stats, Name);

    public List<NpcCharacter> CreateEnemies(IReadOnlyList<(int X, int Y)> positions) =>
        CharacterFactory.CreateMapNpcs(content, equipment, positions, Stats, Name);

    private string Name(int id) => _records[id].Name;

    private CharacterStats? Stats(int id)
    {
        var row = _records[id];
        return new CharacterStats(row.Hp, row.Hp, row.Sp, row.Sp, row.Atk, row.Def, row.Int, row.Agi, 0);
    }
}
