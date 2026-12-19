namespace Qhlc.Combat.Public;

/// <summary>玩家菜单和自动决策共同使用的指令类别。</summary>
public enum BattleActionKind
{
    Attack,
    Skill,
    Defend,
    Flee,
}

/// <summary>待执行的指令。Actor 和 Targets 使用本场战斗的单位 UID，SkillId 是所选技能编号。</summary>
public sealed record BattleAction(
    int Actor,
    BattleActionKind Kind = BattleActionKind.Attack,
    int? SkillId = null,
    IReadOnlyList<int>? Targets = null);
