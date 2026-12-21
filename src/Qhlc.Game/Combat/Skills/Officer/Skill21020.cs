using Godot;

namespace Qhlc.Game;

/// <summary>天誅太平咒（21020）：敌方最多 3 人，造成伤害。</summary>
/// <remarks>
/// 符咒第七帧后短暂停顿，主符和光团一起移动，落点只播放符咒尾段。
/// 对照 TDarkIncantation。
/// </remarks>
internal sealed class Skill21020(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        Show(Cast.Caster, 0, 10731);
        var charm = Face(10738, 10739);
        var hit = Volley(7 * 0.08 + 0.15, charm, 10020);
        foreach (var target in Cast.Targets)
            Emit(Layer(charm) with { First = 12, Last = 17, Interval = 30, Mode = 1 }, target, hit);
        Each(hit, 10020);
        React(hit, 0.9, Cast.Forward * 25, 18);
        return hit;
    }
}
