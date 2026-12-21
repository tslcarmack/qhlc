using Godot;

namespace Qhlc.Game;

/// <summary>寒冰貫（21002）：敌方最多 5 人，造成伤害。</summary>
/// <remarks>
/// 水阵后分两次聚冰，三道冰刃每隔半秒穿过目标。
/// 对照 TColdAdularia。
/// </remarks>
internal sealed class Skill21002(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        Show(Cast.Caster, 0, 10070);
        Show(Cast.Caster, 0.5, 10083);
        Show(Cast.Caster, 0.9, 10019);
        foreach (var target in Cast.Targets)
        {
            for (var i = 0; i < 3; i++)
            {
                var start = Cast.Caster + Vector2.Up * (i - 1) * 36 * Cast.Scale;
                Cast.Player.AddParticle(Layer(10337), target, 1.3 + i * 0.5, start, 0.5, scale: Cast.Scale);
            }
        }
        Each(1.8, 10273, 10009);
        Each(2.3, 10009);
        React(1.8, 0.42, Cast.Forward * 18, 8);
        React(2.8, 0.6, Cast.Forward * 30, 20);
        return 1.8;
    }
}
