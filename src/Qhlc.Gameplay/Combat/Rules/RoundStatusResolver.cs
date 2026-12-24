using Qhlc.Combat.Public;

namespace Qhlc.Combat.Rules;

/// <summary>在本轮行动队列耗尽后处理持续状态和剩余回合，返回额外命中记录。</summary>
internal sealed class RoundStatusResolver(IReadOnlyList<BattleUnit> units)
{
    /// <summary>Applies end-of-round damage and expires temporary statuses.</summary>
    public IReadOnlyList<BattleHit> Resolve(Random rng)
    {
        var hits = new List<BattleHit>();
        foreach (var unit in units.Where(u => u.IsAlive).ToArray())
        {
            foreach (var status in unit.Statuses.ToArray())
            {
                var damageRate = BattleStatus.DamageRate(status.Key);
                if (damageRate <= 0) continue;
                var damage = unit.StatusProfile(status.Key).Tick ?? Math.Max(1, (int)Math.Round(unit.MaxHp * damageRate));
                var context = new EffectContext(unit, unit, default, units, rng, hits);
                context.Deal(unit, damage, kind: HitKind.Periodic, label: BattleStatus.Name(status.Key));
                if (!unit.IsAlive || unit.Statuses.Count == 0) break;
            }

            foreach (var status in unit.Statuses.Keys.ToArray())
            {
                if (unit.Statuses[status] <= 1) unit.RemoveStatus(status);
                else unit.Statuses[status]--;
            }
        }
        return hits;
    }
}
