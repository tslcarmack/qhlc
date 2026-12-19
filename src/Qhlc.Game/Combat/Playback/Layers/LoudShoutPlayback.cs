using Godot;

namespace Qhlc.Game;

/// <summary>从起点向多个目标传播，最后一道飞行图层到达时命中。</summary>
internal class LoudShoutPlayback(SkillContext cast) : SkillPlayback(cast)
{
    protected override double Schedule()
    {
        var seal = Emit(Cast.Strip(10079), Cast.Caster, 0);
        var left = Cast.Team == 0;
        var wave = Cast.Strip(left ? 10074 : 10075);
        var from = Cast.Caster + Vector2.Right * (left ? -20 : 20) * Cast.Scale;
        Emit(wave, from, seal);
        // 0x630bd8: the last cell travels only after seven frame advances.
        var launch = seal + 7 * wave.Interval / 1000.0;
        ReleaseSound = launch;
        var flight = wave with { First = 8, Last = 8, Mode = 3, PixelsPerMs = 0.66 };
        return Cast.Targets.Max(target => Fly(flight, from, target, launch));
    }
}
