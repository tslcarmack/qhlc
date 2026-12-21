using Godot;

namespace Qhlc.Game;

/// <summary>龍王震兮（12034）：敌方最多 10 人，造成伤害。</summary>
/// <remarks>
/// 阵前并列三组龙影，蓄势、推进和落点各用独立帧段，抵达后展开冲击层。
/// 对照 TDargonKingStrike。声音调用：51.WAV、WA0081.WAV。
/// </remarks>
internal sealed class Skill12034(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        Show(Cast.Caster, 0, 10078, 10281);
        var body = Layer(Face(10541, 10542));
        var aura = Layer(Face(10543, 10544));
        var spark = Layer(10443);
        var travel = Cast.Player.FlightTime(Cast.Caster, Center, body.PixelsPerMs);
        var hit = 1.4 + travel;
        for (var lane = -1; lane <= 1; lane++)
        {
            var offset = new Vector2(86, -43) * lane * Cast.Scale;
            var start = Cast.Caster + offset;
            var end = Center + offset;
            Show(start, 0.8, spark.Sprite, body.Sprite, aura.Sprite);
            foreach (var part in new[] { spark, body with { First = 11, Last = 13, Interval = 100 }, aura with { First = 11, Last = 11, Interval = 100 } })
                Cast.Player.AddParticle(part with { Mode = 3 }, end, 1.4, start, travel, scale: Cast.Scale);
            Emit(body with { First = 13, Last = 21, Interval = 30 }, end, hit);
            Emit(aura with { First = 11, Last = 18, Interval = 30, Mode = 1 }, end, hit);
        }
        ImpactSounds.Add(0);
        FollowSound = 1.4;
        Show(Center, hit, 10121);
        React(hit, 0.8, Cast.Forward * 46, 44, true);
        return hit;
    }
}
