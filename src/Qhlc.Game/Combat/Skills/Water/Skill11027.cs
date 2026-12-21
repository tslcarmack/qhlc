using Godot;

namespace Qhlc.Game;

/// <summary>天迴冰舞（11027）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 四点蓄冰后两翼合击，后半段飞出，冰柱第十二帧接碎裂。
/// 对照 TSkyFreezeStrike。声音调用：WA0072.WAV、WB0002.WAV。
/// </remarks>
internal sealed class Skill11027(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        Show(Cast.Caster, 0, 10070);
        foreach (var offset in new[] { Vector2.Left, Vector2.Right, Vector2.Up, Vector2.Down })
            Show(Cast.Caster + offset * 48 * Cast.Scale, 0, 10019);
        var wing = Layer(Face(10518, 10519));
        ImpactSounds.Add(0.8);
        var hit = 0.8 + Cast.Player.FlightTime(Cast.Caster, Cast.Primary, wing.PixelsPerMs);
        foreach (var target in Cast.Targets)
        {
            foreach (var side in new[] { -1, 1 })
            {
                var offset = Vector2.Up * (side * 52 * Cast.Scale);
                Cast.Player.AddParticle(wing, target, 0.8, Cast.Caster + offset, hit - 0.8, scale: Cast.Scale);
                Fly(wing with { First = 6, Last = 12 }, target, target + offset * 2, hit);
            }
            Emit(Layer(10019) with { Interval = 60, Mode = 1 }, target, hit);
        }
        Each(hit, Face(10150, 10100), 10012);
        Each(hit + 0.72, 10395);
        FollowSound = hit;
        FollowSounds.Add(hit + 0.72);
        React(hit, 0.72, Cast.Forward * 24, 36, true);
        return hit;
    }
}
