using Godot;

namespace Qhlc.Game;

/// <summary>殞星落（21009）：敌方最多 5 人，造成伤害。</summary>
/// <remarks>
/// 地阵起手，两轮陨石按阵营斜落，接地时叠加爆裂和逆序尘烟。落差为战场适配值。
/// 对照 TMeteor。声音调用：WB0023.WAV。
/// </remarks>
internal sealed class Skill21009(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        Show(Cast.Caster, 0, 10080);
        ReleaseSound = 0;
        var rock = Layer(Face(10338, 10339));
        var offset = new Vector2(Face(160, -160), -280) * Cast.Scale;
        var hit = 0.8 + Cast.Player.FlightTime(offset, Vector2.Zero, rock.PixelsPerMs);
        foreach (var delay in new[] { 0.0, 0.2 })
        {
            foreach (var target in Cast.Targets)
                Fly(rock, target + offset, target, 0.8 + delay);
            Each(hit + delay, 10250, 10090);
        }
        ImpactSounds.Add(hit + 0.2);
        React(hit, 0.55, Cast.Forward * 28, 22, true);
        return hit;
    }
}
