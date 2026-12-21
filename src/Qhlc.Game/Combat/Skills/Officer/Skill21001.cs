using Godot;

namespace Qhlc.Game;

/// <summary>震地槌（21001）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 地阵后双层槌影从第六帧落下，命中倒放收槌并震起碎石。
/// 对照 TShakeMallet。
/// </remarks>
internal sealed class Skill21001(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        Show(Cast.Caster, 0, 10080);
        var head = Layer(Face(10378, 10379));
        var shaft = Layer(Face(10382, 10383));
        Each(0.8, head.Sprite, shaft.Sprite);
        const double hit = 0.8 + 6 * 0.02;
        Each(hit, 10000, 10010);
        foreach (var target in Cast.Targets)
            foreach (var layer in new[] { head, shaft })
                Emit(layer with { First = 11, Last = 1 }, target, hit);
        Each(hit + 0.22, 10249);
        React(hit, 0.65, Cast.Forward * 26, 35, true);
        return hit;
    }
}
