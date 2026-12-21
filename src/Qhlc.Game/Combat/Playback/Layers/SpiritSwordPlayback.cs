using Godot;

namespace Qhlc.Game;

/// <summary>法阵起手后剑光分三段推进，第二段前停顿四百毫秒，最终在各目标处爆开。</summary>
internal abstract class SpiritSwordPlayback(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        var water = Cast.Skill.PresentationId == 21029;
        Show(Cast.Caster, 0, water ? 10344 : 10343);
        ReleaseSound = 0.2;
        Show(Cast.Caster, 0.2, water ? 10742 : Face(10740, 10741));
        var at = 0.2 + 7 * Layer(10301).Interval / 1000.0;
        var start = Cast.Caster;
        foreach (var id in new[] { 10301, 10302, 10303 })
        {
            var end = Cast.Caster.Lerp(Center, (id - 10300) / 3f);
            at = Fly(Layer(id) with { Mode = 3 }, start, end, at);
            if (id == 10301) at += 0.4;
            start = end;
        }
        Each(at, 10303);
        React(at, 0.65, Cast.Forward * 26, 23, true);
        return at;
    }
}
