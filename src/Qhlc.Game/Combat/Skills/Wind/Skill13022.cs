using Godot;

namespace Qhlc.Game;

/// <summary>裂風彈（13022）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 风阵半秒后发射三路风弹，合击后穿过目标散开。
/// 对照 TWindPressureBall。声音调用：WA0059.WAV、WB0012.WAV。
/// </remarks>
internal sealed class Skill13022(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        Show(Cast.Caster, 0, 10077);
        ImpactSounds.Add(0.5);
        var orb = Layer(10270);
        var hit = 0.5 + Cast.Player.FlightTime(Cast.Caster, Cast.Primary, orb.PixelsPerMs);
        foreach (var target in Cast.Targets)
        {
            for (var lane = -1; lane <= 1; lane++)
            {
                var spread = Vector2.Up * (lane * 64 * Cast.Scale);
                Cast.Player.AddParticle(orb, target, 0.5, Cast.Caster + spread, hit - 0.5, scale: Cast.Scale);
                Fly(orb, target, target + Cast.Forward * 160 * Cast.Scale - spread, hit);
            }
        }
        Each(hit, 10000);
        FollowSound = hit;
        React(hit, 0.52, Cast.Forward * 35, 12);
        return hit;
    }
}
