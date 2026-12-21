using Godot;

namespace Qhlc.Game;

/// <summary>第四帧放出两道主光和两道侧光，抵达时加持，八百毫秒后收声。</summary>
internal abstract class FocusVolleyPlayback(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        var layers = Cast.Program.Spawns;
        Emit(layers[0], Cast.Caster, 0);
        ImpactSounds.Add(0);
        var launch = 4 * layers[0].Interval / 1000.0;
        var hit = Volley(launch, layers[1].Sprite, layers[2].Sprite, layers[3].Sprite);
        foreach (var target in Cast.Targets)
        {
            Cast.Player.AddParticle(layers[1], target, launch, Cast.Caster + Vector2.Up * 32 * Cast.Scale, hit - launch, scale: Cast.Scale);
            Emit(layers[0] with { Interval = 60 }, target, hit);
            Emit(layers[4], target, hit);
        }
        ImpactSounds.Add(hit + 0.8);
        FinishAt = hit + 0.8;
        return hit;
    }
}
