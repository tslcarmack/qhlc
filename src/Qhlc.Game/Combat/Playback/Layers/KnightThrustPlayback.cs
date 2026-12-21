using Godot;

namespace Qhlc.Game;

/// <summary>骑将与三道残影按方向列阵，二百毫秒后起尘，再等六百毫秒突进，接触后穿过目标。</summary>
internal abstract class KnightThrustPlayback(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        var ice = Cast.Skill.PresentationId == 11033;
        var rider = ice ? Face(10532, 10533) : Face(10559, 10560);
        var trail = ice ? Face(10534, 10535) : Face(10561, 10562);
        var spear = ice ? rider : Face(10564, 10565);
        var rush = ice ? trail : Face(10567, 10568);
        ReleaseSound = 0;
        Show(Cast.Caster, 0, rider);
        if (!ice) Show(Cast.Caster, 0, spear);
        int[] intervals = [60, 70, 90];
        for (var i = 0; i < intervals.Length; i++)
            Emit(Layer(trail) with { Mode = i == 0 ? 1 : 2, Interval = intervals[i] }, Cast.Caster - Cast.Forward * i * 24 * Cast.Scale, 0);
        Show(Cast.Caster, 0.2, 10327);
        var hit = 0.8 + Cast.Player.FlightTime(Cast.Caster, Center, Layer(rush).PixelsPerMs);
        foreach (var id in new[] { spear, rush })
        {
            var part = Layer(id) with { Mode = 3, Interval = ice ? 30 : Layer(id).Interval };
            Cast.Player.AddParticle(part, Center, 0.8, Cast.Caster, hit - 0.8, scale: Cast.Scale);
            Fly(part, Center, Center + Cast.Forward * 160 * Cast.Scale, hit);
        }
        if (ice) Each(hit, Face(10432, 10433), 10123);
        React(hit, 0.55, Cast.Forward * 42, 27, true);
        return hit;
    }
}
