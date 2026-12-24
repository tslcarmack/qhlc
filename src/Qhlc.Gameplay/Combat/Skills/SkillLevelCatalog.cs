using System.Text.Json;
using System.Text.Json.Serialization;
using Qhlc.Combat.Public;

namespace Qhlc.Combat.Skills;

/// <summary>启动时检查等级曲线并展开成只读参数，战斗中不解析资源，不向共享技能写入角色数据。</summary>
internal static class SkillLevelCatalog
{
    private sealed record Stage(int From, int Targets, int Turns);
    private sealed record Curve(int[] Ids, string Source, int[]? Targets, int[]? Turns, int[]? Charges,
        int[]? Tick, double[]? Chance, double[]? DefenseLoss, double[]? Reduction, double[]? Revive,
        double[]? Dodge, double[]? AttackChange);
    private sealed record Catalog(double PowerPerLevel, int[][] Summons, Stage[] Stages, Curve[] Rules);

    private static readonly Dictionary<int, SkillLevelProfile[]> Profiles = new();
    private static readonly SkillLevelProfile[] Defaults;

    static SkillLevelCatalog()
    {
        using var stream = typeof(SkillLevelCatalog).Assembly.GetManifestResourceStream("Qhlc.Combat.skill_levels.json")
            ?? throw new InvalidDataException("缺少技能等级表");
        var data = JsonSerializer.Deserialize<Catalog>(stream,
            new JsonSerializerOptions { UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow })
            ?? throw new InvalidDataException("无法加载技能等级表");
        if (data.PowerPerLevel is < 0 or > 1) throw new InvalidDataException("强度增幅越界");
        Defaults = Enumerable.Range(1, 10).Select(level => new SkillLevelProfile
        {
            Level = level,
            Power = 1 + (level - 1) * data.PowerPerLevel
        }).ToArray();

        foreach (var rule in data.Rules)
        {
            Array?[] columns = [rule.Targets, rule.Turns, rule.Charges, rule.Tick, rule.Chance, rule.DefenseLoss,
                rule.Reduction, rule.Revive, rule.Dodge, rule.AttackChange];
            var length = columns.OfType<Array>().Select(a => a.Length).Distinct().Single();
            if (length is < 1 or > 10 || rule.Ids.Length == 0 || string.IsNullOrWhiteSpace(rule.Source)
                || columns.OfType<double[]>().SelectMany(v => v).Any(p => p is < 0 or > 1)
                || columns.OfType<int[]>().SelectMany(v => v).Any(n => n <= 0)
                || rule.Targets?.Any(n => n > BattleFormation.Capacity) == true)
                throw new InvalidDataException("技能等级曲线无效");
            var levels = Enumerable.Range(0, length).Select(i => Defaults[i] with
            {
                Source = rule.Source,
                Targets = rule.Targets?[i],
                Turns = rule.Turns?[i],
                Charges = rule.Charges?[i],
                Tick = rule.Tick?[i],
                Chance = rule.Chance?[i],
                DefenseLoss = rule.DefenseLoss?[i],
                Reduction = rule.Reduction?[i],
                Revive = rule.Revive?[i],
                Dodge = rule.Dodge?[i],
                AttackChange = rule.AttackChange?[i]
            }).ToArray();
            foreach (var id in rule.Ids) Profiles.Add(id, levels);
        }

        var stages = data.Stages;
        if (stages.Length == 0 || stages[0].From != 1 || stages.Any(s => s.From > Defaults.Length ||
            s.Targets is not (3 or 4 or 6 or BattleFormation.Capacity) || s.Turns < 1)
            || stages.Zip(stages.Skip(1)).Any(pair => pair.First.From >= pair.Second.From))
            throw new InvalidDataException("召唤分段无效");
        foreach (var ids in data.Summons)
        {
            if (ids.Length != stages.Length) throw new InvalidDataException("召唤形态与分段数量不符");
            Profiles.Add(ids[0], Defaults.Select(profile =>
            {
                var index = Array.FindLastIndex(stages, s => s.From <= profile.Level);
                return profile with
                {
                    Source = "历史分段，本地阵位与形态映射",
                    SummonId = ids[index],
                    Targets = stages[index].Targets,
                    Turns = stages[index].Turns
                };
            }).ToArray());
        }
    }

    /// <summary>以指令技能编号查询；随机技能的表现编号不改变自身研习曲线。</summary>
    internal static SkillLevelProfile Resolve(int id, int level)
    {
        var levels = Profiles.GetValueOrDefault(id, Defaults);
        return levels[Math.Clamp(level, 1, levels.Length) - 1];
    }
}
