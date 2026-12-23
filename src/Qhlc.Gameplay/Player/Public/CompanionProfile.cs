using System.Text.Json;
using System.Text.Json.Serialization;
using Qhlc.Core.Public;
using Qhlc.Inventory.Public;

namespace Qhlc.Player.Public;

/// <summary>剧情武将原型。Id 对应 Npc.Dat，战斗属性和配招来自本作配置，不取原表高等级数值。</summary>
public sealed record CompanionProfile(int Id, string Name, HeroElement Element, RecruitRoute Route, int Level,
    int Hp, int Sp, int Attack, int Defense, int Intellect, int Agility, IReadOnlyList<int> Skills, string Story)
{
    public static IReadOnlyDictionary<int, CompanionProfile> All { get; } = Load();

    private static IReadOnlyDictionary<int, CompanionProfile> Load()
    {
        using var data = typeof(CompanionProfile).Assembly.GetManifestResourceStream("Qhlc.Player.companions.json")
            ?? throw new InvalidDataException("缺少武将表");
        var options = new JsonSerializerOptions { Converters = { new JsonStringEnumConverter() } };
        var rows = JsonSerializer.Deserialize<CompanionProfile[]>(data, options);
        if (rows == null || rows.Length == 0) throw new InvalidDataException("武将表为空");
        var result = new Dictionary<int, CompanionProfile>();
        foreach (var p in rows)
        {
            if (p == null || p.Id <= 0 || result.ContainsKey(p.Id) || string.IsNullOrWhiteSpace(p.Name) ||
                !Enum.IsDefined(p.Element) || !Enum.IsDefined(p.Route) || p.Level < 1 || p.Level > GrowthRules.Default.LevelCap ||
                p.Hp < 2 || p.Sp < 0 || p.Attack < 1 || p.Defense < 0 || p.Intellect < 1 || p.Agility < 1 ||
                p.Skills == null || p.Skills.Count == 0 || p.Skills.Distinct().Count() != p.Skills.Count ||
                p.Skills.Any(id => !SkillTree.Default.Nodes.TryGetValue(id, out var node) || node.Element != p.Element))
                throw new InvalidDataException("武将编号、入队条件、能力或配招无效");
            result.Add(p.Id, p with { Skills = Array.AsReadOnly(p.Skills.ToArray()) });
        }
        return result.AsReadOnly();
    }

    /// <summary>从匹配的整图模型建立独立的单场角色，单挑与同行不共享血气。</summary>
    public NpcCharacter Create(NpcRecord row, IEquipCatalog catalog)
    {
        if (row.Id != Id || row.ModelId <= 0) throw new InvalidDataException($"缺少武将模型 {Id}");
        return new(Id, Name, 0, new(Hp, Hp, Sp, Sp, Attack, Defense, Intellect, Agility, (int)Element), catalog, row.ModelId);
    }
}

/// <summary>邀约来自地图；单挑只有成功招降才入册。</summary>
public enum RecruitRoute { Invite, Duel }
