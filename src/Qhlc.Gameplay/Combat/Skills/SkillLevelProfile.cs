namespace Qhlc.Combat.Skills;

/// <summary>一次施法的只读参数。空参数沿用技能定义，比例用 0 到 1 表示，不以百分数存储。</summary>
internal sealed record SkillLevelProfile
{
    internal static readonly SkillLevelProfile Base = new();
    internal string? Source { get; init; }
    internal int Level { get; init; } = 1;
    /// <summary>伤害、治疗、气力变化共用的本地强度倍率。</summary>
    internal double Power { get; init; } = 1;
    internal int? Targets { get; init; }
    internal int? SummonId { get; init; }
    internal int? Turns { get; init; }
    internal int? Charges { get; init; }
    /// <summary>状态每次回合末扣除的固定生命值，空值走原有比例。</summary>
    internal int? Tick { get; init; }
    internal double? Chance { get; init; }
    internal double? DefenseLoss { get; init; }
    internal double? Reduction { get; init; }
    internal double? Dodge { get; init; }
    internal double? AttackChange { get; init; }
    internal double? Revive { get; init; }
}
