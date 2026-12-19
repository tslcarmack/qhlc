using Godot;

namespace Qhlc.Game;

/// <summary>以火焰到达目标的时间作为命中点。</summary>
internal class AblazePlayback(SkillContext cast) : ElementPlayback(cast)
{
    protected override double Release(Vector2 target, double start)
    {
        // Both facing branches write slot 6; only its arrival releases the burst.
        var arrival = Fly(Cast.Strip(Cast.Team == 0 ? 10134 : 10135), Cast.Caster, target, start);
        Emit(Cast.Strip(10133), target, arrival);
        return arrival;
    }
}
