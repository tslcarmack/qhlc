using Godot;

namespace Qhlc.Game;

/// <summary>蓄势八百毫秒，主冲击和地裂同时出现，三百毫秒后地裂再现，两声间隔八百毫秒。</summary>
internal abstract class DoubleBurstPlayback(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        var layers = Cast.Program.Spawns;
        Emit(layers[0], Cast.Caster, 0);
        foreach (var target in Cast.Targets)
        {
            Emit(layers[1], target, 0.8);
            Emit(layers[2], target, 0.8);
            Emit(layers[2] with { Interval = 80 }, target, 1.1);
        }
        ImpactSounds.Add(1.6);
        React(0.8, 0.3, Cast.Forward * 14, 8);
        React(1.1, 0.6, Cast.Forward * 35, 27, true);
        return 0.8;
    }
}
