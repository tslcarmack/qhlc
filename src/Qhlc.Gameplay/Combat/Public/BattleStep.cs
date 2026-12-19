namespace Qhlc.Combat.Public;

/// <summary>一次指令的结果。回合末的持续效果单列，便于界面区分发生时机。</summary>
public sealed record BattleStep(BattleAction Action, string Message, IReadOnlyList<BattleHit> Hits)
{
    public IReadOnlyList<BattleHit> RoundEndHits { get; init; } = [];
}
