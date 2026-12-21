using Godot;

namespace Qhlc.Game;

/// <summary>桃園結義（21027）：友方最多 10 人，为目标施加强化状态。</summary>
/// <remarks>
/// 两段开场后显现三人，正放与倒放各配一声，最后按朝向合阵，增益只结算一次。
/// 对照 TPeachJust。声音调用：WA0079.WAV、WB0017.WAV、WA0069.WAV、WA0080.WAV。
/// </remarks>
internal sealed class Skill21027(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        ReleaseSound = 0;
        Show(Center, 0, 10710);
        Show(Center, 41 * 0.03, 10711);
        const double opening = (41 + 26) * 0.03;
        Show(Center, opening, 10778);
        ImpactSounds.Add(opening);
        const double gather = opening + 4 * 0.05;
        Show(Center, gather, 10343);
        const double reverse = gather + 7 * 0.08;
        ImpactSounds.Add(reverse);
        const double flash = reverse + 8 * 0.08;
        Sound(flash, "WA0069.wav");
        const double unite = flash + 7 * 0.08;
        int[] brothers = [10780, 10779, 10781];
        int[] finale = [Face(10784, 10785), Face(10782, 10783), Face(10786, 10787)];
        for (var i = 0; i < brothers.Length; i++)
        {
            var anchor = Center + new Vector2(76, -38) * (i - 1) * Cast.Scale;
            var person = Layer(brothers[i]);
            Emit(person, anchor, gather);
            Emit(person with { First = 8, Last = 1 }, anchor, reverse);
            Emit(person with { First = 1, Last = 1, Interval = 560 }, anchor, flash);
            Emit(Layer(10174) with { First = i + 1, Last = i + 7 }, anchor, flash);
            Show(anchor, unite, finale[i]);
        }
        const double hit = unite + 17 * 0.08;
        PlayImpactSound = false;
        Sound(hit, "WA0080.wav");
        Each(hit, 10104, 10292);
        return hit;
    }
}
