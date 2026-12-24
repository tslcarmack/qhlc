using Qhlc.Combat.Public;

namespace Qhlc.Combat.Rules;

/// <summary>根据可用技能和战场状态生成自动指令，实际消耗和伤害由 Battle 执行。</summary>
internal sealed class BattlePlanner(IReadOnlyList<BattleUnit> units, IReadOnlyDictionary<int, BattleSkill> skills)
{
    public BattleAction PlanFor(BattleUnit actor)
    {
        var foes = units.Where(u => u.Team != actor.Team && u.IsAlive).OrderBy(u => u.Def).ThenBy(u => u.Hp);
        var hurt = units.Where(u => u.Team == actor.Team && u.IsAlive && u.Hp < u.MaxHp * 0.4)
            .MinBy(u => (double)u.Hp / u.MaxHp);
        var usable = actor.Skills.Where(skills.ContainsKey).Select(id => skills[id].For(actor))
            .Where(s => actor.SpCost(s) <= actor.Sp).ToArray();
        if (units.FirstOrDefault(u => u.Team == actor.Team && !u.IsAlive) is { } fallen
            && usable.FirstOrDefault(s => s.Effect == SkillEffect.Revive) is { } revive)
            return new(actor.Uid, BattleActionKind.Skill, revive.Row.Id, [fallen.Uid]);
        if (hurt != null && usable.FirstOrDefault(s => s.Effect == SkillEffect.Heal) is { } heal)
            return new(actor.Uid, BattleActionKind.Skill, heal.Row.Id, [hurt.Uid]);
        foreach (var cleanse in usable.Where(s => s.Effect == SkillEffect.Cleanse))
        {
            var afflicted = units.Where(u => cleanse.CanTarget(actor, u)).OrderByDescending(u => u.CannotAct).FirstOrDefault();
            if (afflicted != null)
                return new(actor.Uid, BattleActionKind.Skill, cleanse.Row.Id, [afflicted.Uid]);
        }
        var target = foes.FirstOrDefault();
        if (target is null)
            return new(actor.Uid, BattleActionKind.Defend);
        var damage = usable.Where(s => s.Effect == SkillEffect.Damage).OrderByDescending(s => s.TargetCount).FirstOrDefault();
        return damage == null ? new(actor.Uid, Targets: [target.Uid])
            : new(actor.Uid, BattleActionKind.Skill, damage.Row.Id, [target.Uid]);
    }
}
