using Qhlc.Combat.Skills;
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

    internal SkillLevelProfile Profile { get; } = SkillLevelProfile.Base;
    /// <summary>本次施法的实际阶数，供菜单与演练展示。</summary>
    public int Level => Profile.Level;

    /// <summary>菜单和回放只读本次施法可见的数值，不向伤害效果附加虚构的状态回合。</summary>
    public int? StatusTurns => Effects.Any(e => e.Kind is SkillEffect.Buff or SkillEffect.Debuff or SkillEffect.Status or SkillEffect.Freeze)
        ? Profile.Turns : null;
    public int? StatusCharges => Profile.Charges;
    public double? StatusProbability => Profile.Chance;
    public double? PowerMultiplier => Effects.Any(e => e.Kind is SkillEffect.Damage or SkillEffect.Heal or SkillEffect.RestoreSp or SkillEffect.BurnSp)
        ? Profile.Power : null;
    public string LevelSource => Row.MaxLevel <= 1 ? "无进阶"
        : Profile.Source ?? (PowerMultiplier.HasValue ? "本地强度" : "未确认，沿用基础效果");

    /// <summary>按施法者快照派生本次指令，不改动公共定义或随机池已选中的效果。</summary>
    public BattleSkill For(BattleUnit actor)
    {
        var learned = actor.SkillRanks?.GetValueOrDefault(Row.Id, 1) ?? 1;
        var level = Math.Clamp(learned, 1, Math.Max(1, Row.MaxLevel));
        var profile = SkillLevelCatalog.Resolve(Row.Id, level);
        return new BattleSkill(this, profile);
    }

    private BattleSkill(BattleSkill source, SkillLevelProfile profile)
    {
        Row = source.Row;
        Profile = profile;
        Effects = source.Effects;
        TargetCount = profile.Targets ?? source.TargetCount;
        PresentationId = profile.SummonId ?? source.PresentationId;
    }

    public BattleSkill(SkillRecord row, IReadOnlyList<ISkillEffect> effects, int? targets = null, int? presentationId = null)
    {
        if (effects.Count == 0) throw new ArgumentException("Empty skill", nameof(effects));
        Row = row;
        PresentationId = presentationId ?? row.Id;
        Effects = Array.AsReadOnly(effects.ToArray());
        TargetCount = Math.Clamp(targets ?? ReadCount(row), 1, BattleFormation.Capacity);
    }

    /// <summary>客户端 0x57EC3E 排除对自己回魔；其余目标仍按各项效果验证。</summary>
    public bool CanTarget(BattleUnit actor, BattleUnit target) =>
        (Row.EffectCode != 6 || actor.Uid != target.Uid) && Effects.Any(e => e.CanTarget(actor, target));

    public static IEnumerable<BattleSkill> Supported(IEnumerable<SkillRecord> rows) =>
        SkillCatalog.Default.ActiveSkills(rows);

    /// <summary>原表明确单体和全体；多人码只在缺少专用规则时参考说明和本地人数估算。</summary>
    private static int ReadCount(SkillRecord row)
    {
        if (row.TargetParam == 1) return 1;
        if (row.TargetParam == 8) return BattleFormation.Capacity;
        const string numbers = "一二三四五六七八九十";
        var match = Regex.Match(row.Description, @"([一二三四五六七八九十]|[0-9]{1,2})\s*[位人]");
        if (match.Success)
        {
            var token = match.Groups[1].Value;
            return int.TryParse(token, out var n) ? Math.Max(n, 1) : numbers.IndexOf(token[0]) + 1;
        }
        return row.TargetParam switch { >= 2 and <= 6 => row.TargetParam, _ => 1 };
    }
}
