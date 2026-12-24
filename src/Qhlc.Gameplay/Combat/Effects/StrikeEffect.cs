using Qhlc.Combat.Public;

namespace Qhlc.Combat.Effects;

/// <summary>处理直接攻击，依次判断护主、金钟罩、闪避、减伤和镜面反弹，再结算伤害与吸血。</summary>
internal sealed class StrikeEffect(bool drain = false) : ISkillEffect
{
    public SkillEffect Kind => SkillEffect.Damage;
    public bool CanTarget(BattleUnit actor, BattleUnit target) => target.Team != actor.Team && target.IsAlive;

    public void Apply(EffectContext c)
    {
        var (actor, target, row, units, random, hits) = c;
        if (target.Protector is int uid && units.FirstOrDefault(u => u.Uid == uid && u.IsAlive) is { } guard)
        {
            target = guard;
            c.Intercepted = true;
        }
        // 在伤害公式的最低 1 点伤害之前拦截，并中止本目标后续的连击、吸血及附加状态。
        if (target.HasGoldShield)
        {
            c.Intercepted = true;
            hits.Add(new(target.Uid, 0, Status: target.StatusName(BattleStatus.Guard) + "格擋",
                Kind: HitKind.Block, StatusId: BattleStatus.Guard));
            return;
        }
        var dodge = target.Passives.Any(p => p.Blocks(c, target))
            || target.Statuses.ContainsKey(BattleStatus.Hidden) || target.Statuses.ContainsKey(BattleStatus.Clone)
            || target.Statuses.ContainsKey(BattleStatus.Dodge) &&
                random.NextDouble() < (target.StatusProfile(BattleStatus.Dodge).Dodge ?? 0.5);
        if (dodge)
        {
            c.Intercepted = true;
            target.RemoveStatus(BattleStatus.Clone);
            hits.Add(new(target.Uid, 0, Status: "閃避", Kind: HitKind.Block));
            return;
        }

        var magic = row.Kind is 1 or 2 or 3 or 4 or 18 or 19 && actor.Intel >= actor.Atk;
        var (damage, crit) = magic ? ReferenceFormula.Magical(actor, target, row.P32, random.NextDouble)
            : ReferenceFormula.Physical(actor, target, row.P32, random.NextDouble);
        damage = (int)Math.Round(damage * c.Profile.Power);
        foreach (var passive in target.Passives) damage = passive.Incoming(damage, magic);
        if (target.Statuses.ContainsKey(BattleStatus.Mirror))
        {
            // 结算一次反弹即截断后续段，最后一次反弹也不能再次反射。
            target.ConsumeCharge(BattleStatus.Mirror);
            c.Intercepted = true;
            c.Deal(actor, damage, crit, HitKind.Reflect, "反彈", target.Uid);
            return;
        }
        var lost = Math.Min(damage, target.Hp);
        c.Deal(target, damage, crit);
        if (drain) c.Heal(actor, lost);
        if (target.IsAlive)
            foreach (var passive in target.Passives) passive.AfterStrike(c, target, lost);
    }
}
