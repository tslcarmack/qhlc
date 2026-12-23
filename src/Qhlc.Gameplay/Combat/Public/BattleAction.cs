namespace Qhlc.Combat.Public;

/// <summary>玩家菜单和自动决策共同使用的指令类别。</summary>
public enum BattleActionKind
{
    Attack,
    Skill,
    Defend,
    Flee,
    Medicine,
    Restrain,
    Capture,
}

/// <summary>Actor 和 Targets 是单位 UID；SkillId 和 ItemId 分别为技能、物品表编号。药品仅供自己服用。</summary>
public sealed record BattleAction(
    int Actor,
    BattleActionKind Kind = BattleActionKind.Attack,
    int? SkillId = null,
    IReadOnlyList<int>? Targets = null,
    int? ItemId = null);
