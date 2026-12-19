namespace Qhlc.Combat.Public;

/// <summary>战斗结束时的结果。BattleEncounter 根据阵营和单位编号将剩余 HP、SP 回写给队伍。</summary>
public sealed record BattleOutcome(
    int? WinnerTeam,
    int Rounds,
    string? EndReason,
    IReadOnlyList<string> ActionLog,
    IReadOnlyList<BattleUnit> Units);
