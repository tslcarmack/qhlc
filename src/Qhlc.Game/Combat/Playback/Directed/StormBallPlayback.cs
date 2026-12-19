using Godot;

namespace Qhlc.Game;

/// <summary>追踪球形投射物的飞行和命中时刻。</summary>
internal class StormBallPlayback(SkillContext cast) : SkillPlayback(cast)
{
    protected override double Schedule()
    {
        Emit(Cast.Strip(10077) with { X = 5 }, Cast.Caster, 0);
        Emit(Cast.Strip(10137), Cast.Caster, 0);
        const double launch = 0.6;
        ReleaseSound = launch;
        var ball = Cast.Strip(10049);
        var hit = Fly(ball, Cast.Caster + Vector2.Left * 30 * Cast.Scale, Cast.Primary, launch);
        // The second timer is armed on arrival, not when the cast begins.
        foreach (var target in Cast.Targets)
        {
            Emit(Cast.Strip(10346) with { X = 10 }, target, hit);
            Emit(Cast.Strip(10417) with { X = 5 }, target, hit);
            Emit(Cast.Strip(10019) with { X = -5 }, target, hit + 0.5, 0.8);
            Emit(Cast.Strip(10414) with { X = 25 }, target, hit + 0.5);
        }
        FinishAt = hit + 0.5 + 0.8;
        return hit;
    }
}
