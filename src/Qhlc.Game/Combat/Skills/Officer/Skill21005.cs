using Godot;

namespace Qhlc.Game;

/// <summary>猛牛襲（21005）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 按方向起势，烟尘随冲击推进，落点连续三击。
/// 对照 TViolentCattle。
/// </remarks>
internal sealed class Skill21005(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        var bull = Layer(Face(10388, 10389));
        Show(Cast.Caster, 0, 10010, bull.Sprite);
        var hit = Volley(0.38, 10024, 10016);
        foreach (var target in Cast.Targets) Emit(bull with { Interval = 70 }, target, hit);
        for (var i = 0; i < 3; i++) Each(hit + i * 0.1, 10000);
        React(hit, 0.65, Cast.Forward * 46, 24, true);
        return hit;
    }
}
