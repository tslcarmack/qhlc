using System.Text.RegularExpressions;
using Qhlc.Core.Public;

namespace Qhlc.Combat.Public;

/// <summary>效果类别，供目标选择、自动决策和表现层识别。</summary>
public enum SkillEffect { Damage, Heal, RestoreSp, Freeze, Status, Cleanse, Revive, Buff, Debuff, Dispel, Inspect, BurnSp }

/// <summary>可执行的技能定义。保留指令所用的表记录，同时支持独立的播放编号与多项效果。</summary>
public sealed class BattleSkill
{
    public SkillRecord Row { get; }
    /// <summary>实际播放编号；随机技能保留原指令消耗，但使用抽中技能的表现。</summary>
    public int PresentationId { get; }
    /// <summary>按声明顺序执行。目标只需满足其中一个效果，就能被选中。</summary>
    public IReadOnlyList<ISkillEffect> Effects { get; }
    public SkillEffect Effect => Effects[0].Kind;
    public int? StatusId => Effects[0].StatusId;
    public int TargetCount { get; }

    public BattleSkill(SkillRecord row, IReadOnlyList<ISkillEffect> effects, int? targets = null, int? presentationId = null)
    {
        if (effects.Count == 0) throw new ArgumentException("Empty skill", nameof(effects));
        Row = row;
        PresentationId = presentationId ?? row.Id;
        Effects = Array.AsReadOnly(effects.ToArray());
        TargetCount = Math.Clamp(targets ?? ReadCount(row), 1, BattleFormation.Capacity);
    }

    public bool CanTarget(BattleUnit actor, BattleUnit target) => Effects.Any(e => e.CanTarget(actor, target));

    public static IEnumerable<BattleSkill> Supported(IEnumerable<SkillRecord> rows) =>
        SkillCatalog.Default.ActiveSkills(rows);

    /// <summary>没有显式人数时，先读取技能描述中的人数，再按表内范围码推断。</summary>
    private static int ReadCount(SkillRecord row)
    {
        const string numbers = "一二三四五六七八九十";
        var match = Regex.Match(row.Description, @"([一二三四五六七八九十]|[0-9]{1,2})\s*[位人]");
        if (match.Success)
        {
            var token = match.Groups[1].Value;
            return int.TryParse(token, out var n) ? Math.Max(n, 1) : numbers.IndexOf(token[0]) + 1;
        }
        return row.TargetParam switch { 8 => BattleFormation.Capacity, >= 1 and <= 6 => row.TargetParam, _ => 1 };
    }
}
