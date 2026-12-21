using Godot;

namespace Qhlc.Game;

/// <summary>風動痕（21016）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 九道风痕按阵营二选一，前六段等距，第七段和末段改变节奏。
/// 对照 TWindMove。
/// </remarks>
internal sealed class Skill21016(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        Show(Cast.Caster, 0.5, 10417);
        var at = 0.5;
        var first = Face(10644, 10653);
        for (var i = 0; i < 9; i++)
        {
            Emit(Layer(first + i), Center, at, i == 6 ? 0.2 : 0);
            at += i switch { 6 => 0.2, 7 => 0.05, 8 => 0.3, _ => 0.1 };
        }
        React(at, 0.8, Cast.Forward * 34, 20);
        return at;
    }
}
