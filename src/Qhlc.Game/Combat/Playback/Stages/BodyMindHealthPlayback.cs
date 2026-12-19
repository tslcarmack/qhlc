namespace Qhlc.Game;

/// <summary>先在施法者处蓄力，再依次播放各目标的恢复图层。</summary>
internal class BodyMindHealthPlayback(SkillContext cast) : SkillPlayback(cast)
{
    protected override double Schedule()
    {
        Emit(Cast.Strip(10070) with { X = 6 }, Cast.Caster, 0);
        Emit(Cast.Strip(10246), Cast.Caster, 0);
        const double start = 0.8;
        foreach (var target in Cast.Targets)
        {
            var next = start + Emit(Cast.Strip(10022), target, start);
            Emit(Cast.Strip(10025) with { Y = -30 }, target, next);
            Emit(Cast.Strip(10033) with { Y = -30 }, target, next);
        }
        return start;
    }
}
