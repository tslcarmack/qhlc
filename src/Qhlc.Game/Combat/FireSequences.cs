using Godot;
using static Qhlc.Game.FxCatalog;

namespace Qhlc.Game;

// 战场播放器的火系分段动画，使用同一场战斗的纹理和时钟。
public partial class BattleFxPlayer
{
    // Three wheels occupy slots 2..4, with their flame overlays in slots 5..7.
    private double PlayFireWheel(Spawn[] stages, Vector2 caster, Vector2 target, int team)
    {
        var wheel = stages.Single(s => s.Sprite == 10087);
        var flame = stages.Single(s => s.Sprite == (team == 0 ? 10088 : 10089));
        var burst = stages.Single(s => s.Sprite == 10104);
        var scale = 1f / ActorScale;
        var ignite = AddParticle(stages.Single(s => s.Sprite == 10078), caster, 0, scale: scale);
        Vector2[] offsets = [new(40, -40), new(-40, 40), new(30, 20)];
        var impact = 0.0;
        for (var i = 0; i < 3; i++)
        {
            var origin = caster + offsets[i] * scale;
            var landing = target + new Vector2(Random.Shared.Next(-20, 20), Random.Shared.Next(40)) * scale;
            var launch = ignite + 0.2 + i * 0.1;
            var duration = FlightTime(origin, landing, 0.76);
            foreach (var layer in new[] { wheel, flame })
            {
                var appear = layer == wheel ? 0 : ignite;
                AddParticle(layer, origin, appear, hold: launch - appear, scale: scale);
                AddParticle(layer with { Mode = 3, Interval = 50 }, landing, launch, origin, duration, scale: scale);
            }
            AddParticle(burst, landing, launch + duration, scale: scale);
            if (i == 0) impact = launch + duration;
            else impact = Math.Min(impact, launch + duration);
        }
        return impact;
    }

    // TBeacon uses absolute coordinates in the 800x600 field, not one emitter per victim.
    private double PlayBeacon(Spawn[] stages, Vector2 caster, int team)
    {
        Spawn StripFor(int sprite) => stages.Single(s => s.Sprite == sprite);
        var scale = 1f / ActorScale;
        var landing = ((team == 0 ? new Vector2(236, 260) : new Vector2(570, 440)) - BattleLayout.Origin) * scale;
        AddParticle(StripFor(10078), caster, 0);
        // 0x633c33/0x633c87: vertical travel of 150px at 1px/ms.
        AddParticle(StripFor(10056), landing, 0.8, landing + Vector2.Up * 150 * scale, 0.15, scale: scale);
        AddParticle(StripFor(10140), landing, 0.95, scale: scale);
        return 0.95;
    }

}
