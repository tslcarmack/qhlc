namespace Qhlc.Combat.Public;

// Direct strikes can trigger reactions. Periodic and reflected damage only trigger defeat hooks.
/// <summary>战斗被动效果钩子，供直接攻击和死亡结算调用。</summary>
internal abstract class BattlePassive
{
    private static readonly Dictionary<int, BattlePassive> Registry = new()
    {
        [14052] = new ManaConversion(),
        [14057] = new PhysicalResistance(),
        [14058] = new LastStand(),
        [14059] = new ThornArmor(),
        [14061] = new ThunderWard(),
        [22008] = new SecondWind(),
    };

    internal static BattlePassive[] Resolve(IReadOnlyList<int> ids) =>
        ids.Distinct().Where(Registry.ContainsKey).Select(id => Registry[id]).ToArray();

    public virtual bool Blocks(EffectContext c, BattleUnit target) => false;
    public virtual int Incoming(int damage, bool magical) => damage;
    public virtual void AfterStrike(EffectContext c, BattleUnit target, int lost) { }
    public virtual void OnDefeat(EffectContext c, BattleUnit target) { }

    private sealed class ManaConversion : BattlePassive
    {
        public override void AfterStrike(EffectContext c, BattleUnit target, int lost) => c.ChangeSp(target, lost);
    }

    private sealed class PhysicalResistance : BattlePassive
    {
        public override int Incoming(int damage, bool magical) => magical ? damage : Math.Max(1, damage / 2);
    }

    private sealed class LastStand : BattlePassive
    {
        public override bool Blocks(EffectContext c, BattleUnit target) => target.Hp <= target.MaxHp / 4 && c.Random.NextDouble() < 0.3;
    }

    private sealed class ThunderWard : BattlePassive
    {
        public override bool Blocks(EffectContext c, BattleUnit target) => c.Row.Id is 14054 or 14060;
    }

    private sealed class ThornArmor : BattlePassive
    {
        public override void AfterStrike(EffectContext c, BattleUnit target, int lost)
        {
            if (target.Hp <= target.MaxHp / 4 && c.Actor.IsAlive)
                c.Deal(c.Actor, lost, kind: HitKind.Reflect, label: "反彈");
        }
    }

    private sealed class SecondWind : BattlePassive
    {
        public override void OnDefeat(EffectContext c, BattleUnit target)
        {
            if (target.AutoRevived) return;
            target.AutoRevived = true;
            c.Revive(target);
        }
    }
}
