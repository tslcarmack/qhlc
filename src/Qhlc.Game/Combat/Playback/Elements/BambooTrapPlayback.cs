using Godot;

namespace Qhlc.Game;

/// <summary>竹陷阱的目标图层和触发时刻。</summary>
internal class BambooTrapPlayback(SkillContext cast) : ElementPlayback(cast)
{
    protected override double Release(Vector2 target, double start)
    {
        var trap = Cast.Strip(10021);
        var dust = Cast.Strip(10016);
        var spark = Cast.Strip(10010);
        var tick = trap.Interval / 1000.0;
        Emit(trap with { X = -15 }, target, start);
        Emit(spark with { X = 5, Y = 10 }, target, start);
        Emit(dust with { X = 10, Y = 20 }, target, start + tick);
        Emit(dust with { X = -25, Y = 5 }, target, start + 4 * tick);
        Emit(spark with { X = -18, Y = 7 }, target, start + 4 * tick);
        var hit = start + 10 * tick;
        Emit(dust with { X = 40, Y = 30, Interval = 30 }, target, hit);
        Emit(spark with { X = -5, Y = 10, Interval = 30 }, target, hit);
        return hit;
    }
}
