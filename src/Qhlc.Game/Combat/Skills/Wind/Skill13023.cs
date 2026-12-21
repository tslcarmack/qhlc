using Godot;

namespace Qhlc.Game;

/// <summary>龍捲颶風（13023）：敌方最多 6 人，造成伤害。</summary>
/// <remarks>
/// 四股风汇合后卷起风柱，第二声风响与目标处的风暴同步。
/// 对照 TTWISTER。声音调用：WA0059.WAV。
/// </remarks>
internal sealed class Skill13023(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        Show(Cast.Caster, 0, 10077);
        var wind = Layer(10017);
        var converge = 0.5 + Cast.Player.FlightTime(Cast.Caster, Center, wind.PixelsPerMs);
        for (var i = 0; i < 4; i++)
        {
            var edge = Vector2.Up.Rotated(i * Mathf.Pi / 2) * 64 * Cast.Scale;
            Cast.Player.AddParticle(wind, Center + edge, 0.5, Cast.Caster + edge, converge - 0.5, scale: Cast.Scale);
            Show(Center + edge, converge, 10283);
        }
        ImpactSounds.Add(converge);
        foreach (var target in Cast.Targets)
            Cast.Player.AddParticle(wind, target, converge, Center, 1, scale: Cast.Scale);
        Each(converge + 1, 10016);
        React(converge + 1, 0.8, Cast.Forward * 36, 65, true);
        return converge + 1;
    }
}
