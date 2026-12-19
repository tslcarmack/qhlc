using Qhlc.Combat.Public;

namespace Qhlc.Combat.Effects;

/// <summary>按状态的增益或减益性质选择目标，处理反射和护主关系。</summary>
internal sealed class ApplyStatusEffect(int status, double chance = 1) : ISkillEffect
{
    /// <summary>为技能目录生成独立的概率配置，未指定的状态仍必定生效。</summary>
    internal ApplyStatusEffect WithChance(double probability) => new(status, probability);

    public int? StatusId => status;
    public SkillEffect Kind => status switch
    {
        BattleStatus.Frozen => SkillEffect.Freeze,
        BattleStatus.Weaken or BattleStatus.Slow => SkillEffect.Debuff,
        _ => BattleStatus.Beneficial(status) ? SkillEffect.Buff : SkillEffect.Status,
    };

    public bool CanTarget(BattleUnit actor, BattleUnit target) => target.IsAlive
        && (actor.Team == target.Team) == BattleStatus.Beneficial(status)
        && (status != BattleStatus.Protect || actor != target);

    public void Apply(EffectContext c)
    {
        // 仅在实际结算时逐目标判定；必定生效的状态不消耗战斗随机数。
        if (chance < 1 && c.Random.NextDouble() >= chance) return;
        var target = !BattleStatus.Beneficial(status) && c.Target.Statuses.ContainsKey(BattleStatus.ReflectStatus)
            ? c.Actor : c.Target;
        target.ApplyStatus(status, c.Row.Id, BattleStatus.Duration(status));
        if (status == BattleStatus.Protect) target.Protector = c.Actor.Uid;
        c.Hits.Add(new(target.Uid, 0, Status: target.StatusName(status), Kind: HitKind.Applied, StatusId: status));
    }
}
