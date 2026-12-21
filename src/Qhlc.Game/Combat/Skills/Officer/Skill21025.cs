using Godot;

namespace Qhlc.Game;

/// <summary>狂蛇奪首（21025）：敌方最多 2 人，造成伤害。</summary>
/// <remarks>
/// 第五帧双蛇扑出，抵达夹击后停顿，蛇首抬起并飞离，五个声音槽对应不同阶段。
/// 对照 TSnakeEight。声音调用：WA0064.WAV、WA0069.WAV、WB0005.WAV、WB0020.WAV、WA0090.WAV。
/// </remarks>
internal sealed class Skill21025(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        Show(Cast.Caster, 0, 10350, 10092);
        ReleaseSound = 0;
        const double launch = 5 * 0.15;
        PlayImpactSound = false;
        ImpactSounds.Add(launch);
        var near = Layer(Face(10767, 10769));
        var far = Layer(Face(10768, 10770));
        var hit = Volley(launch, near.Sprite, far.Sprite);
        SecondSound = hit;
        Each(hit, 10697);
        var rise = hit + 0.5;
        Sound(rise + 0.2, "WB0020.WAV");
        Sound(rise + 0.8, "WA0090.wav");
        foreach (var target in Cast.Targets)
        {
            foreach (var snake in new[] { near, far })
            {
                Emit(snake with { Mode = 1, First = 2, Last = 2, Interval = 200 }, target, hit, 0.5);
                Emit(snake with { Mode = 1, First = 2, Last = 6, Interval = 200 }, target, rise);
                Emit(snake with { Mode = 2, First = 6, Last = 7, Interval = Face(250, 150) }, target, rise + 0.8);
            }
            Fly(Layer(Face(10765, 10766)), target, target + Vector2.Up * 180 * Cast.Scale, rise + 0.8);
        }
        Each(rise + 0.8, 10697, 10020);
        React(hit, 0.45, Cast.Forward * 15, 8);
        React(rise + 0.8, 0.65, Cast.Forward * 28, 36, true);
        return hit;
    }
}
