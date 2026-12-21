using Godot;

namespace Qhlc.Game;

/// <summary>霜雷拳、佛光掌与瞳光之绊共用相同的五槽布局。寄存器指定的帧数不能靠宽高比猜测。</summary>
internal abstract class FrostPunchPlayback(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        var layers = Cast.Program.Spawns;
        foreach (var target in Cast.Targets)
        {
            Emit(layers[0] with { Frames = 9, Interval = 80, Bottom = 40, X = 30 }, target, 0);
            foreach (var bottom in new[] { 120, 80 })
                Emit(layers[1] with { Frames = 13, Interval = 80, Bottom = bottom, X = 10 }, target, 0);
            Emit(layers[2] with { Frames = 9, Interval = 80, Bottom = 70, X = 10 }, target, 0);
            Emit(layers[3] with { Frames = 13, Mode = 1, Interval = 60, Bottom = 80 }, target, 0.3);
            Emit(layers[4] with { Frames = 10, Mode = 1, Interval = 60, Bottom = 40 }, target, 0.3 + 12 * 0.06);
        }
        ImpactSounds.Add(0.3);
        var hit = 0.3 + 12 * 0.06;
        FollowSound = hit;
        React(hit, 0.6, Cast.Forward * 30, 24);
        return hit;
    }
}
