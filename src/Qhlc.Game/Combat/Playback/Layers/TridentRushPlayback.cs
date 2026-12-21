using Godot;

namespace Qhlc.Game;

/// <summary>双向冲锋先聚集三道残影，再分出两束侧刃，接触时同时展开三层击打。</summary>
internal abstract class TridentRushPlayback(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        var layers = Cast.Program.Spawns;
        var body = layers[Face(0, 2)];
        var trail = layers[Face(1, 3)];
        var edge = layers[Face(4, 5)];
        var split = Cast.Caster.Lerp(Center, 0.5f);
        var turn = Cast.Player.FlightTime(Cast.Caster, split, body.PixelsPerMs);
        var hit = turn + Cast.Player.FlightTime(split, Center, body.PixelsPerMs);
        Cast.Player.AddParticle(body, split, 0, Cast.Caster, turn, scale: Cast.Scale);
        Cast.Player.AddParticle(body, Center, turn, split, hit - turn, scale: Cast.Scale);
        for (var lane = -1; lane <= 1; lane++)
        {
            var spread = Vector2.Up * lane * 38 * Cast.Scale;
            Cast.Player.AddParticle(trail, split + spread, 0, Cast.Caster, turn, scale: Cast.Scale);
            if (lane == 0) continue;
            Cast.Player.AddParticle(trail, Center, turn, split + spread, hit - turn, scale: Cast.Scale);
            Cast.Player.AddParticle(edge, Center + spread, turn, split, hit - turn, scale: Cast.Scale);
        }
        Each(hit, layers[6].Sprite, layers[7].Sprite, layers[8].Sprite);
        React(hit, 0.7, Cast.Forward * 40, 23, true);
        return hit;
    }
}
