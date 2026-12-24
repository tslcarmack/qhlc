using System.Text.Json;
using System.Text.Json.Serialization;
using Qhlc.Core.Nts.Tables;
using Qhlc.Core.Public;
using Qhlc.Inventory.Public;

namespace Qhlc.Player.Public;

/// <summary>剧情武将的招募信息和原表模板。能力、等级、元素与配招均取自 Npc.Dat。</summary>
public sealed record CompanionProfile(int Id, string Name, HeroElement Element, RecruitRoute Route, int Level,
    int Hp, int Sp, int Attack, int Defense, int Intellect, int Agility, IReadOnlyList<int> Skills, string Story,
    NpcRecord Template)
{
    private sealed record Entry(int Id, string? DisplayName, RecruitRoute? Route, string Story);

    public static IReadOnlyDictionary<int, CompanionProfile> All { get; } = LoadDefault();

    private static IReadOnlyDictionary<int, CompanionProfile> LoadDefault()
    {
        using var stream = typeof(CompanionProfile).Assembly.GetManifestResourceStream("Qhlc.chapter.json")
            ?? throw new InvalidDataException("缺少章节配置");
        using var chapter = JsonDocument.Parse(stream);
        if (!chapter.RootElement.TryGetProperty("Companions", out var entries))
            throw new InvalidDataException("章节配置缺少 Companions");
        return Load(entries, NtsTemplates.Default.Npcs);
    }

    /// <summary>只开放章节列出的武将。使用原表属性、系别和三格基础特技，再校验剧情约束。</summary>
    public static IReadOnlyDictionary<int, CompanionProfile> Load(Stream data, IEnumerable<NpcRecord> templates)
    {
        using var entries = JsonDocument.Parse(data);
        return Load(entries.RootElement, templates);
    }

    // 只解析本模块的数组；内嵌章节和独立清单使用相同的字段校验。
    private static IReadOnlyDictionary<int, CompanionProfile> Load(JsonElement entries, IEnumerable<NpcRecord> templates)
    {
        var options = new JsonSerializerOptions
        {
            Converters = { new JsonStringEnumConverter(allowIntegerValues: false) },
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
        };
        var rows = entries.Deserialize<Entry[]>(options);
        if (rows is not { Length: > 0 } || rows.Any(r => r == null || r.Id <= 0) ||
            rows.DistinctBy(r => r.Id).Count() != rows.Length)
            throw new InvalidDataException("武将清单为空或编号无效");

        var ids = rows.Select(r => r.Id).ToHashSet();
        var source = templates.Where(t => ids.Contains(t.Id)).ToDictionary(t => t.Id);
        var result = new Dictionary<int, CompanionProfile>();
        foreach (var row in rows)
        {
            if (!source.TryGetValue(row.Id, out var npc) || npc.ModelId <= 0)
                throw new InvalidDataException($"Npc.Dat 缺少武将或模型 {row.Id}");
            if (row.Route is not { } route || !Enum.IsDefined(route) || string.IsNullOrWhiteSpace(row.Story)
                || (route == RecruitRoute.Duel && npc.NoCapture))
                throw new InvalidDataException($"武将 {row.Id} 的招募路线或小传无效");

            // 扩展槽不等同于主动技能。不支持原配招时拒绝开放该武将，不重新分配招式。
            var skills = new[] { npc.Skill1, npc.Skill2, npc.Skill3 }.Where(id => id != 0).ToArray();
            var p = new CompanionProfile(npc.Id, row.DisplayName ?? npc.Name, (HeroElement)npc.Element,
                route, npc.Level, npc.Hp, npc.Sp,
                npc.Atk, npc.Def, npc.Int,
                npc.Agi, Array.AsReadOnly(skills), row.Story, npc);
            if (string.IsNullOrWhiteSpace(p.Name) || !Enum.IsDefined(p.Element) ||
                p.Level < 1 || p.Level > GrowthRules.Default.LevelCap || p.Hp < 2 || p.Sp < 0 ||
                p.Attack < 1 || p.Defense < 0 || p.Intellect < 1 || p.Agility < 1 ||
                skills.Length == 0 || skills.Length > SkillTree.Default.Slots || skills.Distinct().Count() != skills.Length ||
                skills.Any(id => !SkillTree.Default.Nodes.TryGetValue(id, out var node) || node.Element != p.Element))
                throw new InvalidDataException($"武将 {row.Id} 名称、系别、能力或配招无效");
            result.Add(p.Id, p);
        }
        return result.AsReadOnly();
    }

    /// <summary>单挑和同行使用同一模板的整图模型，每次生成独立血气副本。</summary>
    public NpcCharacter Create(IEquipCatalog catalog) =>
        new(Id, Name, 0, new(Hp, Hp, Sp, Sp, Attack, Defense, Intellect, Agility, (int)Element), catalog, Template.ModelId);
}

/// <summary>邀约来自地图；单挑只有成功招降才入册。</summary>
public enum RecruitRoute { Invite, Duel }
