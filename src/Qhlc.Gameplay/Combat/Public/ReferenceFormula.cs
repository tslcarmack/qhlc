namespace Qhlc.Combat.Public;

/// <summary>参考伤害公式（非游戏真公式），对齐 tsdocs referenceFormula。</summary>
public static class ReferenceFormula
{
    public const string Source = "reference";

    public static double SkillCoef(int p32) => 0.6 + Math.Min(p32, 120) / 120.0;

    // 降防只在直接命中时读取，不改角色基础防御，解除后自然复原。
    private static double Defense(BattleUnit target) =>
        target.Def * (1 - (target.StatusProfile(BattleStatus.Frozen).DefenseLoss ?? 0));

    private static double DirectHitMultiplier(BattleUnit actor, BattleUnit target) =>
        (target.Defending ? 0.5 : 1)
        * (target.Statuses.ContainsKey(BattleStatus.Guard) ? 1 - (target.StatusProfile(BattleStatus.Guard).Reduction ?? 0.3) : 1)
        * (actor.Statuses.ContainsKey(BattleStatus.Weaken) ? 1 - (actor.StatusProfile(BattleStatus.Weaken).AttackChange ?? 0.25) : 1)
        * (actor.Statuses.ContainsKey(BattleStatus.Empower) ? 1 + (actor.StatusProfile(BattleStatus.Empower).AttackChange ?? 0.25) : 1);

    public static (int Damage, bool Crit) Physical(
        BattleUnit actor,
        BattleUnit target,
        int skillP32,
        Func<double> rng,
        double elementMul = 1)
    {
        var power = SkillCoef(skillP32);
        var baseDmg = actor.Atk * power * 1.5 - Defense(target) * 0.5;
        var crit = actor.Statuses.ContainsKey(BattleStatus.Focus) || rng() < 0.05;
        var raw = Math.Max(1, baseDmg) * (crit ? 1.6 : 1) * DirectHitMultiplier(actor, target) * elementMul;
        return (Math.Max(1, (int)Math.Round(raw)), crit);
    }

    public static (int Damage, bool Crit) Magical(
        BattleUnit actor,
        BattleUnit target,
        int skillP32,
        Func<double> rng,
        double elementMul = 1)
    {
        var power = SkillCoef(skillP32);
        var baseDmg = actor.Intel * power * 1.3 - Defense(target) * 0.4;
        var crit = actor.Statuses.ContainsKey(BattleStatus.Focus) || rng() < 0.03;
        var raw = Math.Max(1, baseDmg) * (crit ? 1.6 : 1) * DirectHitMultiplier(actor, target) * elementMul;
        return (Math.Max(1, (int)Math.Round(raw)), crit);
    }
}
