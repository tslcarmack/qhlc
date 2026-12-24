using System.Text.Json;
using System.Text.Json.Serialization;
using Qhlc.Core.Nts.Tables;
using Qhlc.Core.Public;

namespace Qhlc.Player.Public;

/// <summary>剧情开放的一招。坐标来自布局，属性、点数、上限和前置取自 Skill.Dat。</summary>
public sealed record SkillNode(int Id, HeroElement Element, int Column, int Row, IReadOnlyList<int> Requires,
    bool AnyParent, int LearnPoints, int RankUpPoints, int MaxRank)
{
    /// <summary>客户端 0x56AE4F 仅将跨系初学点数加倍；进阶始终使用 +41。</summary>
    public int Cost(HeroElement native, int currentRank) =>
        currentRank > 0 ? RankUpPoints : LearnPoints * (native == Element ? 1 : 2);

    /// <summary>普通前置必须全部已学；元气允许两条路线任选其一。</summary>
    public bool Ready(IReadOnlyDictionary<int, int> ranks) =>
        AnyParent ? Requires.Any(ranks.ContainsKey) : Requires.All(ranks.ContainsKey);
}

/// <summary>将章节的开放编号和布局绑定到原始研习规则，供技能窗口、角色和存档共享。</summary>
public sealed class SkillTree
{
    private sealed record Layout(int Id, int Column, int Row);
    private sealed record Config(int Slots, Layout[] Nodes);

    public static SkillTree Default { get; } = LoadDefault();
    public IReadOnlyDictionary<int, SkillNode> Nodes { get; }
    public int Slots { get; }

    private static SkillTree LoadDefault()
    {
        using var data = typeof(SkillTree).Assembly.GetManifestResourceStream("Qhlc.Player.skills.json")
            ?? throw new InvalidDataException("缺少技能图谱");
        return Load(data);
    }

    /// <summary>只允许配置槽数和节点位置，防止章节重新覆盖原始前置、消耗或属性。</summary>
    public static SkillTree Load(Stream input, IEnumerable<SkillRecord>? skills = null)
    {
        var json = new JsonSerializerOptions { UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow };
        var layout = JsonSerializer.Deserialize<Config>(input, json) ?? throw new InvalidDataException("技能图谱为空");
        return new(layout, (skills ?? NtsTemplates.Default.Skills).ToDictionary(r => r.Id));
    }

    private SkillTree(Config layout, IReadOnlyDictionary<int, SkillRecord> skills)
    {
        if (layout.Slots is < 1 or > 5 || layout.Nodes == null)
            throw new InvalidDataException("技能槽或布局无效");
        Slots = layout.Slots;
        var nodes = new Dictionary<int, SkillNode>();
        foreach (var n in layout.Nodes)
        {
            if (n == null || !skills.TryGetValue(n.Id, out var row) || row.AttributeCode is < 1 or > 4 ||
                row.MaxLevel < 1 || row.LearnPoints < 1 || (row.MaxLevel > 1 && row.RankUpPoints < 1) ||
                n.Column is < 0 or > 8 || n.Row is < 0 or > 5 || nodes.ContainsKey(n.Id))
                throw new InvalidDataException("技能模板或布局无效");
            var element = (HeroElement)row.AttributeCode;
            if (nodes.Values.Any(v => v.Element == element && v.Row == n.Row && Math.Abs(n.Column - v.Column) < 2))
                throw new InvalidDataException($"技能位置重叠：{n.Id}");

            // 0x5696F6：元气可经放大术或缩小术学习；不是两项同时要求。
            var alternative = row.Id == 13014 && row.PrerequisiteSkillId == 13011 && row.SecondPrerequisiteSkillId == 0;
            var parents = new[] { row.PrerequisiteSkillId, alternative ? 13012 : row.SecondPrerequisiteSkillId }
                .Where(id => id != 0).ToArray();
            nodes.Add(n.Id, new(n.Id, element, n.Column, n.Row, Array.AsReadOnly(parents), alternative,
                row.LearnPoints, row.RankUpPoints, row.MaxLevel));
        }
        foreach (var element in Enum.GetValues<HeroElement>())
        {
            int root = GrowthRules.Default.StarterSkills[element.ToString()];
            if (!nodes.TryGetValue(root, out var first) || first.Element != element || first.Row != 0)
                throw new InvalidDataException($"缺少本命技能 {root}");
            // 按原表连边，配置只能改变位置；拒绝孤立、跨系、循环或重叠的路线。
            foreach (var n in nodes.Values.Where(v => v.Element == element))
                if ((n.Id == root) != (n.Requires.Count == 0) || n.Requires.Distinct().Count() != n.Requires.Count ||
                    n.Requires.Any(id => !nodes.TryGetValue(id, out var parent) ||
                        parent.Element != element || parent.Row + 1 != n.Row))
                    throw new InvalidDataException($"技能前置无效：{n.Id}");
        }
        Nodes = nodes.AsReadOnly();
    }
}
