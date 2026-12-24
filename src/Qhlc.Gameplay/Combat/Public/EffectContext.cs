using Qhlc.Combat.Skills;
using Qhlc.Core.Public;

namespace Qhlc.Combat.Public;

/// <summary>一次施法中一个目标的结算上下文。效果按序修改单位，并向同一命中列表追加结果。</summary>
public sealed record EffectContext(BattleUnit Actor, BattleUnit Target, SkillRecord Row,
    IReadOnlyList<BattleUnit> Units, Random Random, List<BattleHit> Hits)
{
    internal SkillLevelProfile Profile { get; init; } = SkillLevelProfile.Base;

    /// <summary>被护主、闪避或反弹截断时，跳过原目标的后续效果。</summary>
    public bool Intercepted { get; internal set; }
    public int Power(double scale = 1) => Math.Max(1, (int)Math.Round(Actor.Intel * ReferenceFormula.SkillCoef(Row.P32) * scale * Profile.Power));

    /// <summary>将恢复量限制到生命上限，并按负伤害记录实际变化。</summary>
    public void Heal(BattleUnit recipient, int amount)
    {
        if (!recipient.IsAlive) return;
        var actual = Math.Min(recipient.MaxHp - recipient.Hp, amount);
        if (actual <= 0) return;
        recipient.Hp += actual;
        Hits.Add(new(recipient.Uid, -actual, Kind: HitKind.Heal));
    }

    /// <summary>将 SP 限制在合法范围，仅为实际变化生成反馈。</summary>
    public void ChangeSp(BattleUnit recipient, int delta)
    {
        var actual = Math.Clamp(recipient.Sp + delta, 0, recipient.MaxSp) - recipient.Sp;
        if (actual == 0) return;
        recipient.Sp += actual;
        Hits.Add(new(recipient.Uid, 0, Kind: HitKind.Sp, SpDelta: actual));
    }

    /// <summary>按实际剩余生命记录伤害；致死时清理状态和护主关系，再通知死亡被动。</summary>
    public void Deal(BattleUnit recipient, int amount, bool critical = false, HitKind kind = HitKind.Damage,
        string? label = null, int? mirrorOwnerId = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(amount);
        if (!recipient.IsAlive) return;
        var actual = Math.Min(recipient.Hp, amount);
        recipient.Hp -= actual;
        Hits.Add(new(recipient.Uid, actual, critical, label, kind) { MirrorOwnerId = mirrorOwnerId });
        if (recipient.IsAlive) return;
        recipient.ClearStatuses();
        recipient.Defending = false;
        foreach (var ally in Units.Where(u => u.Protector == recipient.Uid)) ally.RemoveStatus(BattleStatus.Protect);
        foreach (var passive in recipient.Passives) passive.OnDefeat(this, recipient);
    }

    /// <summary>主动复活使用本次技能的比例；死亡被动独立恢复三分之一。</summary>
    public void Revive(BattleUnit recipient, double? fraction = null)
    {
        if (recipient.IsAlive) return;
        recipient.Hp = Math.Max(1, fraction.HasValue ? (int)(recipient.MaxHp * fraction.Value) : recipient.MaxHp / 3);
        Hits.Add(new(recipient.Uid, -recipient.Hp, Status: "復活", Kind: HitKind.Revive));
    }
}
