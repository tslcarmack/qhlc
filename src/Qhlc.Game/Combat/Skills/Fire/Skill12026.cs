using Godot;

namespace Qhlc.Game;

/// <summary>五雷轟頂（12026）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 一秒起阵后两列雷火从上方同时劈下，三层共享落点时刻。
/// 对照 TLightningStroke。声音调用：WB0011.WAV。
/// </remarks>
internal sealed class Skill12026(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        Show(Cast.Caster, 0, 10078);
        foreach (var target in Cast.Targets)
        {
            foreach (var side in new[] { -1, 1 })
            {
                var from = target + new Vector2(60 * side, -240) * Cast.Scale;
                foreach (var id in new[] { 10069, 10008, 10133 })
                    Cast.Player.AddParticle(Layer(id), target, 1, from, 0.4, scale: Cast.Scale);
            }
        }
        React(1.4, 0.8, Cast.Forward * 18, 23);
        return 1.4;
    }
}
