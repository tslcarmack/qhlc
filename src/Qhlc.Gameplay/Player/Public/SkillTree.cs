using System.Text.Json;
using System.Text.Json.Serialization;

namespace Qhlc.Player.Public;

/// <summary>剧情路线中的一招。列为半格，前置列表中的技能必须全部达到指定阶数。</summary>
public sealed record SkillNode(int Id, HeroElement Element, int Column, int Row, IReadOnlyList<int> Requires, int RequiredRank);

/// <summary>四系共享的只读研习规则。构建时验证层次与本命入口，界面和存档共用同一张表。</summary>
public sealed class SkillTree
{
    private sealed record Config(int MaxRank, int NativeCost, int OtherCost, int Slots, int SpSaving, SkillNode[] Nodes);
    private readonly Config _rules;
    public static SkillTree Default { get; } = LoadDefault();

    private static SkillTree LoadDefault()
    {
        using var data = typeof(SkillTree).Assembly.GetManifestResourceStream("Qhlc.Player.skills.json")
            ?? throw new InvalidDataException("缺少技能图谱");
        return Load(data);
    }

    public IReadOnlyDictionary<int, SkillNode> Nodes { get; }
    public int Slots => _rules.Slots;
    public int MaxRank => _rules.MaxRank;

    private SkillTree(Config rules)
    {
        _rules = rules;
        if (rules.MaxRank is < 1 or > 9 || rules.Slots is < 1 or > 5 || rules.SpSaving is < 1 or > 100 ||
            rules.NativeCost is < 1 or > 100 || rules.OtherCost is < 1 or > 100 || rules.Nodes == null)
            throw new InvalidDataException("技能成长参数无效");
        var nodes = new Dictionary<int, SkillNode>();
        foreach (var n in rules.Nodes)
        {
            if (n == null || n.Id <= 0 || !Enum.IsDefined(n.Element) || n.Column is < 0 or > 6 || n.Row is < 0 or > 5 ||
                n.Requires == null || n.Requires.Distinct().Count() != n.Requires.Count ||
                n.RequiredRank < 1 || n.RequiredRank > MaxRank || nodes.ContainsKey(n.Id) ||
                nodes.Values.Any(v => v.Element == n.Element && v.Row == n.Row && Math.Abs(n.Column - v.Column) < 2))
                throw new InvalidDataException("技能编号、位置或前置阶数无效");
            nodes.Add(n.Id, n with { Requires = Array.AsReadOnly(n.Requires.ToArray()) });
        }
        foreach (var element in Enum.GetValues<HeroElement>())
        {
            int root = GrowthRules.Default.StarterSkills[element.ToString()];
            if (!nodes.TryGetValue(root, out var first) || first.Element != element || first.Row != 0)
                throw new InvalidDataException($"缺少本命技能 {root}");
            // 每条边都严格跨入下一层，因此环、孤立分支和跨系依赖均不合法。
            foreach (var n in nodes.Values.Where(v => v.Element == element))
                if ((n.Id == root) != (n.Requires.Count == 0) || n.Requires.Any(id =>
                    !nodes.TryGetValue(id, out var parent) || parent.Element != element || parent.Row + 1 != n.Row))
                    throw new InvalidDataException($"技能前置无效：{n.Id}");
        }
        Nodes = nodes.AsReadOnly();
    }

    /// <summary>从制作配置解析并校验图谱，流由调用方管理。</summary>
    public static SkillTree Load(Stream input)
    {
        var json = new JsonSerializerOptions { Converters = { new JsonStringEnumConverter<HeroElement>() } };
        return new(JsonSerializer.Deserialize<Config>(input, json) ?? throw new InvalidDataException("技能图谱为空"));
    }

    /// <summary>每阶消耗的技能点，本命入门第一阶由角色免费获得。</summary>
    public int Cost(HeroElement native, int id) => Nodes[id].Element == native ? _rules.NativeCost : _rules.OtherCost;

    /// <summary>只减少个人施法消耗，不改共享技能记录。未研习与演练采用表值。</summary>
    public int SpCost(int baseSp, int rank) => baseSp <= 0 ? 0 : Math.Max(1, baseSp - Math.Max(0, rank - 1) * _rules.SpSaving);
}
