using Qhlc.Combat.Public;

namespace Qhlc.Combat.Effects;

/// <summary>按效果类型选择可治疗、可补充 SP 或可复活的友方。</summary>
internal sealed class RestoreEffect(SkillEffect kind) : ISkillEffect
{
    public SkillEffect Kind => kind;
    public bool CanTarget(BattleUnit actor, BattleUnit target) => actor.Team == target.Team && (kind switch
    {
        SkillEffect.Revive => !target.IsAlive,
        SkillEffect.RestoreSp => target.IsAlive && target.Sp < target.MaxSp,
        _ => target.IsAlive && target.Hp < target.MaxHp,
    });

    public void Apply(EffectContext c)
    {
        if (kind == SkillEffect.Revive) c.Revive(c.Target, c.Profile.Revive);
        else if (kind == SkillEffect.RestoreSp) c.ChangeSp(c.Target, c.Power());
        else c.Heal(c.Target, c.Power(1.4));
    }
}
