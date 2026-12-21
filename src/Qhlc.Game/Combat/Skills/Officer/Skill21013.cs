using Godot;

namespace Qhlc.Game;

/// <summary>化獸獅噬（21013）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 变身第六帧发声，第十四帧扑出，接触后定帧咬合再松开。
/// 对照 TLionSnap。声音调用：WA0065.WAV、WB0005.WAV。
/// </remarks>
internal sealed class Skill21013(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        Show(Cast.Caster, 0, 10548);
        ReleaseSound = 0.48;
        var lion = Layer(Face(10589, 10590));
        const double leap = 14 * 0.08;
        const double hit = leap + 4 * 0.2;
        foreach (var target in Cast.Targets)
        {
            Cast.Player.AddParticle(lion, target, leap, Cast.Caster, hit - leap, scale: Cast.Scale);
            Emit(lion with { Mode = 1, First = 5, Last = 5, Interval = 100 }, target, hit, 0.5);
            for (var i = -1; i <= 1; i++)
                Emit(Layer(Face(10586, 10587)), target + Vector2.Up * i * 18 * Cast.Scale, hit, 0.5);
            Emit(lion with { Mode = 1, First = 5, Last = 6 }, target, hit + 0.5);
        }
        Each(hit, 10000);
        Each(hit + 0.5, 10588);
        React(hit, 0.52, Cast.Forward * 14, 8);
        React(hit + 0.5, 0.7, Cast.Forward * 32, 26, true);
        return hit;
    }
}
