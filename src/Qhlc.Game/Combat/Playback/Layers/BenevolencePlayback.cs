using Godot;

namespace Qhlc.Game;

/// <summary>倒放光幕，四张字图逐字出现，倒数光柱接分支终击。</summary>
internal abstract class BenevolencePlayback(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        Show(Center, 0, 10410);
        int[] glyphs = [10649, 10650, 10654, 10648];
        for (var i = 0; i < glyphs.Length; i++) Show(Center, 0.1 * (i + 1), glyphs[i]);
        ReleaseSound = 0.4;
        Show(Center, 0.4, 10772);
        const double hit = 0.4 + 6 * 0.3;
        if (Cast.Skill.PresentationId == 21026) Each(hit, 10773);
        else
        {
            Each(hit, 10103);
            SecondSound = hit + 6 * 0.08;
            Each(SecondSound.Value, 10249);
        }
        React(hit, 0.75, Cast.Forward * 30, 20);
        return hit;
    }
}
