using Godot;

namespace Qhlc.Game;

/// <summary>落木阶段按帧间隔计算命中时刻。</summary>
internal class FallWoodPlayback(SkillContext cast) : ElementPlayback(cast)
{
    protected override double Release(Vector2 target, double start)
    {
        var log = Cast.Strip(10024);
        var dust = Cast.Strip(10016);
        var tick = log.Interval / 1000.0;
        Emit(log, target, start);
        Emit(dust with { Y = 30 }, target, start + 4 * tick);
        Emit(dust with { X = -40, Y = -20, Interval = 20, Last = 6 }, target, start + 6 * tick);
        Emit(dust with { X = 60, Y = 20, Interval = 30 }, target, start + 10 * tick);
        return start + 4 * tick;
    }
}
