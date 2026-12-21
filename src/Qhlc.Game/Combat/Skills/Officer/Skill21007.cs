using Godot;

namespace Qhlc.Game;

/// <summary>炙燄怒（21007）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 炎核分五段推进，火焰数量依次为一、二、三、四、四，末两段夹带弧线火球。
/// 对照 TRoastFlame。声音调用：WB0011.WAV。
/// </remarks>
internal sealed class Skill21007(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        Show(Cast.Caster, 0, 10352);
        Show(Cast.Caster, 0.6, 10028);
        var at = 0.6;
        var start = Cast.Caster;
        for (var step = 1; step <= 5; step++)
        {
            var end = Cast.Caster.Lerp(Center, step / 6f);
            var ember = Layer(10353);
            var duration = Cast.Player.FlightTime(start, end, ember.PixelsPerMs);
            var count = Math.Min(step, 4);
            for (var i = 0; i < count; i++)
            {
                var offset = Vector2.Up * (i - (count - 1) / 2f) * 22 * Cast.Scale;
                var mode = step >= 4 && i == 0 ? 4 : 3;
                Cast.Player.AddParticle(ember with { Mode = mode }, end + offset, at, start + offset, duration, scale: Cast.Scale);
            }
            at += duration;
            start = end;
        }
        var hit = Fly(Layer(10110), start, Center, at);
        React(hit, 1, Cast.Forward * 39, 34, true);
        return hit;
    }
}
