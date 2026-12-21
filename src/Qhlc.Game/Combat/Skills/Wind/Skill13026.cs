using Godot;

namespace Qhlc.Game;

/// <summary>崩雷（13026）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 按阵营选择雷光，三枚电弧并进，抵达后主雷与地面冲击同时出现。
/// 对照 TLightningDestroy。声音调用：WB0015.WAV。
/// </remarks>
internal sealed class Skill13026(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        var bolt = Face(10356, 10355);
        var hit = Volley(0, bolt, 10593);
        foreach (var target in Cast.Targets)
        {
            foreach (var side in new[] { -1, 1 })
            {
                var offset = Vector2.Right * side * 34 * Cast.Scale;
                Cast.Player.AddParticle(Layer(10593), target + offset, 0, Cast.Caster + offset, hit, scale: Cast.Scale);
                Show(target + offset, hit, 10593);
            }
        }
        Each(hit, bolt, 10010, 10283);
        React(hit, 0.4, Cast.Forward * 24, 12);
        return hit;
    }
}
