using Godot;

namespace Qhlc.Game;

/// <summary>六迴天冰舞与集束光弹：首列起飞，第二列相隔 200 毫秒，末段弧线回落。</summary>
internal abstract class ConvergingVolleyPlayback(SkillContext cast, int seal, int first, int second, int third, int last, int flash, int burst) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        Show(Cast.Caster, 0, seal);
        ImpactSounds.Add(0.8);
        FollowSound = 1;
        var apex = Center + Vector2.Up * 115 * Cast.Scale;
        var travel = Cast.Player.FlightTime(Cast.Caster, apex, Layer(first).PixelsPerMs);
        var side = new Vector2(50, -25) * Cast.Scale;
        foreach (var (id, lane, start) in new[] { (first, -2, 0.8), (second, 2, 0.8), (third, -1, 1.0), (last, 1, 1.0), (last, 0, 1.0) })
            Cast.Player.AddParticle(Layer(id) with { Mode = lane == 0 ? 4 : 3 }, apex + side * lane, start, Cast.Caster, travel, scale: Cast.Scale);
        var turn = 1 + travel;
        var fall = Cast.Targets.Max(t => Cast.Player.FlightTime(apex, t, Layer(last).PixelsPerMs));
        foreach (var target in Cast.Targets)
            Cast.Player.AddParticle(Layer(last) with { First = 7, Interval = 80, Mode = 4 }, target, turn, apex, fall, scale: Cast.Scale);
        var hit = turn + fall;
        Each(hit, flash, burst);
        React(hit, 0.62, Cast.Forward * 34, 32, true);
        return hit;
    }
}
