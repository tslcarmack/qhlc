using Godot;

namespace Qhlc.Game;

/// <summary>先出剑再推进，抵达后两次叠加刀光与爆裂，第二次使用尾段帧。</summary>
internal abstract class RendingSlashPlayback(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        var layers = Cast.Program.Spawns;
        var blade = layers[0] with { Frames = 8, First = 1, Last = 8, Interval = 20 };
        Emit(blade, Cast.Caster, 0);
        var travel = Cast.Targets.Max(t => Cast.Player.FlightTime(Cast.Caster, t, 0.66));
        var hit = 0.1 + travel;
        foreach (var target in Cast.Targets)
        {
            Cast.Player.AddParticle(blade with { Mode = 4, Interval = 60 }, target, 0.1, Cast.Caster, travel, scale: Cast.Scale);
            Emit(layers[1] with { Frames = 11, Last = 11, Interval = 40 }, target, hit);
            Emit(layers[2] with { Frames = 12, Last = 12, Interval = 40 }, target, hit);
            Emit(layers[3] with { Frames = 10, Last = 10, Interval = 30 }, target, hit + 0.3);
            Emit(layers[4] with { Frames = 15, First = 5, Last = 15, Interval = 50 }, target, hit + 0.3);
        }
        ImpactSounds.Add(hit + 0.3);
        React(hit, 0.3, Cast.Forward * 12, 5);
        React(hit + 0.3, 0.55, Cast.Forward * 32, 21, true);
        return hit;
    }
}
