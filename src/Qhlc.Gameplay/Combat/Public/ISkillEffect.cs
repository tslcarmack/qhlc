namespace Qhlc.Combat.Public;

/// <summary>技能规则的最小执行单元。目录可共享同一实例，单次命中的可变数据放在 EffectContext。</summary>
public interface ISkillEffect
{
    SkillEffect Kind { get; }
    int? StatusId => null;
    /// <summary>只检查目标资格，菜单和结算都会调用，不能产生副作用。</summary>
    bool CanTarget(BattleUnit actor, BattleUnit target);
    /// <summary>仅在命中时执行，读写本次目标的上下文。</summary>
    void Apply(EffectContext context);
}
