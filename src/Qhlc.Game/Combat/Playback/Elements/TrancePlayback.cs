using Godot;

namespace Qhlc.Game;

/// <summary>法阵释放后的目标动画与命中时点。</summary>
internal class TrancePlayback(SkillContext cast) : ElementPlayback(cast)
{
    protected override double Release(Vector2 target, double start)
    {
        var sleep = Cast.Strip(Cast.Team == 0 ? 10059 : 10060);
        Emit(sleep, target, start);
        var hit = start + 12 * sleep.Interval / 1000.0;
        Emit(Cast.Strip(10016) with { Y = -15 }, target, hit);
        return hit;
    }
}
