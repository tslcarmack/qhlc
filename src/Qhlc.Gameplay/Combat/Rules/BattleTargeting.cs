using Qhlc.Combat.Public;

namespace Qhlc.Combat.Rules;

/// <summary>统一菜单、预览和实际结算的目标选择，包括阵位相关的范围攻击。</summary>
internal sealed class BattleTargeting(IReadOnlyList<BattleUnit> units)
{
    public List<BattleUnit> Candidates(BattleUnit actor, BattleSkill? skill) =>
        units.Where(u => skill?.CanTarget(actor, u) ?? (u.Team != actor.Team && u.IsAlive)).ToList();

    public BattleUnit? MeleeTarget(BattleUnit actor, BattleAction action) =>
        RequestedTargets(action, Candidates(actor, null), 1).FirstOrDefault();

    /// <summary>先确定主目标，再按技能的阵位规则扩展其余目标。</summary>
    public List<BattleUnit> SkillTargets(BattleUnit actor, BattleAction action, BattleSkill skill)
    {
        var pool = Candidates(actor, skill);
        if (skill.PresentationId is not (10005 or 10007 or 10024)) return RequestedTargets(action, pool, skill.TargetCount);

        // Area skills keep the chosen unit first, including when targeting the back row.
        var selected = RequestedTargets(action, pool, 1);
        if (selected.Count == 0) return selected;
        var primary = selected[0];
        var (row, column) = BattleFormation.Cell(primary.Slot);
        if (skill.PresentationId is 10007 or 10024)
        {
            // 滚石穿同列，横扫千军只扫同排；空位不从其他排或列补人。
            selected.AddRange(pool.Where(u => u.Team == primary.Team && u.Slot != primary.Slot &&
                (skill.PresentationId == 10007 ? BattleFormation.Cell(u.Slot).Column == column :
                    BattleFormation.Cell(u.Slot).Row == row)));
            return selected;
        }
        foreach (var neighbour in new[] { column - 1, column + 1 })
        {
            if (neighbour < 0 || neighbour >= BattleFormation.Columns) continue;
            var unit = pool.FirstOrDefault(u => u.Team == primary.Team && BattleFormation.Cell(u.Slot) == (row, neighbour));
            if (unit != null) selected.Add(unit);
        }
        return selected;
    }

    /// <summary>优先保留有效的指定目标；指定目标全部失效时不擅自改选。</summary>
    private static List<BattleUnit> RequestedTargets(BattleAction action, IReadOnlyList<BattleUnit> pool, int limit)
    {
        var selected = new List<BattleUnit>();
        foreach (var uid in action.Targets ?? Array.Empty<int>())
        {
            var target = pool.FirstOrDefault(u => u.Uid == uid);
            if (target is not null && !selected.Contains(target))
                selected.Add(target);
            if (selected.Count >= limit) break;
        }
        if (action.Targets is { Count: > 0 } && selected.Count == 0) return [];
        return selected.Concat(pool).Distinct().Take(limit).ToList();
    }
}
