using Godot;

namespace Qhlc.Game;

/// <summary>殛陽劍（12021）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 原位蓄光，四轮剑光逐次聚齐，随施法者升空后从目标上方落下。四次爆炎中前三次伴随剑光与剑声，伤害结算一次。
/// 原表现类：TSunlightSword。音效：WB0002.WAV，三次。
/// </remarks>
internal sealed class Skill12021(SkillContext cast) : SkillPlayback(cast)
{
    private double _rise, _drop, _land;
    private Vector2 _aboveCaster, _aboveTarget, _near;
    private bool _airborne, _striking;

    protected override double Schedule()
    {
        var glow = Cast.Strip(10092);
        var light = Cast.Strip(10277);
        var beam = Cast.Strip(10278);
        var blade = Cast.Strip(Cast.Team == 0 ? 10114 : 10113);
        var burst = Cast.Strip(10096);
        var origin = Cast.Caster;
        var target = Cast.Primary;
        var scale = Cast.Scale;
        Vector2[] ring = [new(-80, 0), new(0, -30), new(80, 0), new(0, 30)];
        var at = 0.5;
        // Each stage restarts the previous slots and adds one more moving light.
        for (var count = 1; count <= ring.Length; count++)
        {
            var next = at;
            for (var i = 0; i < count; i++)
            {
                var strip = count == 2 && i == 1 ? light with { Interval = 900 } : light;
                next = Fly(strip, origin + ring[i] * scale, origin + ring[(i + 1) % ring.Length] * scale, at);
            }
            at = next;
        }
        _rise = at;
        Emit(glow, origin, 0, _rise);
        var top = Cast.Field(0, 0).Y;
        _aboveCaster = new Vector2(origin.X, top);
        _aboveTarget = new Vector2(target.X, top);
        _near = target - (Cast.Forward * 50).Round() * scale;
        var movingGlow = glow with { Mode = 3, PixelsPerMs = beam.PixelsPerMs };
        _drop = Fly(movingGlow, origin, _aboveCaster, _rise);
        Vector2[] launchOffsets = [new(-60, 30), Vector2.Zero, new(60, 30), Vector2.Zero];
        foreach (var offset in launchOffsets)
        {
            var from = origin + offset * scale;
            Fly(light with { PixelsPerMs = beam.PixelsPerMs }, from, new Vector2(from.X, top), _rise);
        }
        _land = Fly(movingGlow, _aboveTarget, _near, _drop);
        var landing = target + Vector2.Down * 30 * scale;
        var hit = Fly(beam, _aboveTarget, landing, _drop);
        var tip = target + (Cast.Team == 0 ? new Vector2(-30, -30) : new Vector2(30, 0)) * scale;
        PlayImpactSound = false;
        at = hit;
        for (var i = 0; i < 4; i++)
        {
            var x = Random.Shared.Next(50) * (i % 2 == 0 ? 1 : -1);
            Emit(burst with { X = x, Y = Random.Shared.Next(50) }, target, at);
            if (i == 3) break;
            RepeatedSounds.Add(at);
            Fly(blade, _near, tip, at);
            at = Fly(beam with { Bottom = 0 }, _aboveTarget, landing, at);
        }
        FinishAt = at + 0.6;
        Emit(glow, _near, _land, FinishAt - _land);
        return hit;
    }

    protected override void Update()
    {
        if (Cast.Actor is not { } actor || Elapsed < _rise) return;
        if (!_airborne)
        {
            actor.PlayAction(BattlePose.Airborne, _land - Elapsed);
            _airborne = true;
        }
        if (Elapsed < _drop)
            actor.Position = Cast.Caster.Lerp(_aboveCaster, (float)((Elapsed - _rise) / (_drop - _rise)));
        else if (Elapsed < _land)
            actor.Position = _aboveTarget.Lerp(_near, (float)((Elapsed - _drop) / (_land - _drop)));
        else
        {
            actor.Position = _near;
            if (!_striking && Elapsed >= HitAt)
            {
                actor.RestartStrike(false, FinishAt - Elapsed);
                _striking = true;
            }
        }
    }
}
