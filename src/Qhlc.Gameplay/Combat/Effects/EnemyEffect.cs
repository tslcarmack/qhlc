using Qhlc.Combat.Public;

namespace Qhlc.Combat.Effects;

/// <summary>为目录中简单的敌方效果统一检查阵营与存活条件。</summary>
internal sealed class EnemyEffect(SkillEffect kind, Action<EffectContext> apply) : ISkillEffect
{
    public SkillEffect Kind => kind;
    public bool CanTarget(BattleUnit actor, BattleUnit target) => actor.Team != target.Team && target.IsAlive;
    public void Apply(EffectContext context) => apply(context);
}
