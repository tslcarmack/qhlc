using Qhlc.Combat.Public;

namespace Qhlc.Combat.Effects;

/// <summary>驱散指定增益或净化异常状态，空列表表示清理全部负面状态。</summary>
internal sealed class RemoveStatusEffect(params int[] statuses) : ISkillEffect
{
    public int? StatusId => statuses.Length == 1 ? statuses[0] : null;
    public SkillEffect Kind => statuses.Any(BattleStatus.Beneficial) ? SkillEffect.Dispel : SkillEffect.Cleanse;
    private bool Removes(int id) => statuses.Length == 0 ? !BattleStatus.Beneficial(id) : statuses.Contains(id);
    public bool CanTarget(BattleUnit actor, BattleUnit target) => target.IsAlive && (actor.Team == target.Team) == (Kind == SkillEffect.Cleanse)
        && target.Statuses.Keys.Any(Removes);

    public void Apply(EffectContext c)
    {
        foreach (var id in c.Target.Statuses.Keys.Where(Removes).ToArray()) c.Target.RemoveStatus(id);
        c.Hits.Add(new(c.Target.Uid, 0, Status: c.Row.Name, Kind: HitKind.Removed, StatusId: StatusId));
    }
}
