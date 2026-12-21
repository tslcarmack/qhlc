using Godot;

namespace Qhlc.Game;

/// <summary>炎刃斬（21018）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 横斩分为起手两帧、飞行两帧和收刀三帧。连续三道火光分别触发三个声音槽。
/// 对照 TKurningSword。声音调用：WB0023.WAV、WB0002.WAV、WB0003.WAV。
/// </remarks>
internal sealed class Skill21018(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        var blade = Layer(Face(10678, 10679));
        Emit(blade, Cast.Caster, 0);
        var hit = Fly(blade with { Mode = 4, First = 3, Last = 4, Interval = 100 }, Cast.Caster, Center, 0.4);
        Emit(blade with { First = 5, Last = 7, Interval = 150 }, Center, hit);
        Each(hit, 10588, 10439);
        Each(hit + 0.06, 10439);
        Each(hit + 0.18, 10439);
        SecondSound = hit + 0.06;
        Sound(hit + 0.18, "WB0003.WAV");
        React(hit, 0.65, Cast.Forward * 36, 12);
        return hit;
    }
}
