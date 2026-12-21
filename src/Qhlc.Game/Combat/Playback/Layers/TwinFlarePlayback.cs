using Godot;

namespace Qhlc.Game;

/// <summary>主光束两侧各带一颗光球，蓄势八百毫秒后齐射，落点分四处爆开。</summary>
internal abstract class TwinFlarePlayback(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        var layers = Cast.Program.Spawns;
        var beam = layers[Face(0, 2)];
        Emit(beam, Cast.Caster, 0.3, 0.8);
        var travel = Cast.Targets.Max(t => Cast.Player.FlightTime(Cast.Caster, t, beam.PixelsPerMs));
        var hit = 1.1 + travel;
        foreach (var side in new[] { -1, 1 })
        {
            var offset = Vector2.Up * side * 32 * Cast.Scale;
            Emit(layers[1], Cast.Caster + offset, 0.3, 0.8);
            foreach (var target in Cast.Targets)
            {
                Cast.Player.AddParticle(layers[1] with { Mode = 3, Interval = 60 }, target + offset, 1.1, Cast.Caster + offset, travel, scale: Cast.Scale);
                Emit(layers[1], target + offset, hit, 0.5);
                foreach (var dx in new[] { -1, 1 })
                    Emit(layers[3], target + offset + Vector2.Right * dx * 24 * Cast.Scale, hit + 0.6);
            }
        }
        foreach (var target in Cast.Targets)
            Cast.Player.AddParticle(beam with { Mode = 3 }, target, 1.1, Cast.Caster, travel, scale: Cast.Scale);
        if (Cast.Skill.PresentationId == 12031)
        {
            ImpactSounds.Add(0.3);
            FollowSound = hit + 0.5;
        }
        React(hit, 0.78, Cast.Forward * 32, 23);
        return hit;
    }
}
