namespace Qhlc.Combat.Public;

/// <summary>命中事件的反馈类型，用于区分伤害、恢复、状态和格挡等表现。</summary>
public enum HitKind { Damage, Heal, Sp, Applied, Removed, Revive, Reflect, Block, Periodic, Inspect }

/// <summary>单个目标的一条结算记录。Amount 为损失的生命，负值表示治疗；SpDelta 为带符号的实际变化。</summary>
public sealed record BattleHit(int Target, int Amount, bool Critical = false, string? Status = null,
    HitKind Kind = HitKind.Damage, int SpDelta = 0, int? StatusId = null)
{
    /// <summary>镜反弹的防守者战斗编号。Target 仍是实际扣血者，其他反伤不带此值。</summary>
    public int? MirrorOwnerId { get; init; }

    public string Text => string.Join(" ", new[] { Status, Critical ? "暴擊" : null,
        Amount == 0 ? null : (-Amount).ToString("+0;-0"), SpDelta == 0 ? null : $"SP {SpDelta:+0;-0}" }
        .Where(s => !string.IsNullOrEmpty(s)));
}
