using Godot;

namespace Qhlc.Game;

/// <summary>冰旋斩与金币攻击：蓄力后分出四个侧刃，五路同时收束，落点再产生十枚碎片。</summary>
internal abstract class SplitDiscPlayback(SkillContext cast, int seal, int left, int right, int burst) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        Show(Cast.Caster, 0, seal);
        var disc = Layer(Face(left, right));
        var origin = Cast.Caster + (Cast.Team == 0 ? new Vector2(-90, -20) : new Vector2(80, 50)) * Cast.Scale;
        Emit(disc, origin, 0.5, 0.5);
        ImpactSounds.Add(1);
        PlayImpactSound = false;
        Vector2[] offsets = [Vector2.Zero, new(-60, 30), new(-110, 50), new(60, -20), new(110, -50)];
        var split = 1 + Cast.Player.FlightTime(Vector2.Zero, offsets[1] * Cast.Scale, 0.1);
        var flight = Cast.Player.FlightTime(origin, Cast.Primary, 0.77);
        for (var i = 0; i < offsets.Length; i++)
        {
            var point = origin + offsets[i] * Cast.Scale;
            if (i == 0) Emit(disc, point, 1, split - 1);
            else Cast.Player.AddParticle(disc with { Mode = 3 }, point, 1, origin, split - 1, scale: Cast.Scale);
            Cast.Player.AddParticle(disc with { Mode = 3 }, Cast.Primary, split, point, flight, scale: Cast.Scale);
        }
        var hit = split + flight;
        FollowSounds.AddRange([split, hit]);
        for (var i = 0; i < 10; i++)
            Emit(Layer(burst) with
            {
                X = Random.Shared.Next(-30, 30),
                Y = Random.Shared.Next(-30, 30),
                Interval = Random.Shared.Next(40, 100)
            }, Cast.Primary, hit);
        React(hit, 0.5, Cast.Forward * 26, 14);
        return hit;
    }
}
