using Godot;

namespace Qhlc.Game;

/// <summary>两次九百毫秒蓄势，按阵营选择两层弓影与三层箭雨，末格留在落点。</summary>
internal abstract class ArrowDancePlayback(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        var layers = Cast.Program.Spawns;
        Emit(layers[0] with { Frames = 10, First = 1, Last = 2, Interval = 100 }, Cast.Caster, 0, 0.9);
        var bow = Face(1, 3);
        for (var i = bow; i < bow + 2; i++)
            Emit(layers[i] with { Frames = 10, Last = 10, Interval = 100 }, Cast.Caster, 0.9);
        var shot = Face(5, 8);
        foreach (var target in Cast.Targets)
        {
            Emit(layers[shot] with { Frames = 5, Last = 5, Interval = 100 }, target, 1.8);
            Emit(layers[shot + 1] with { Frames = 5, Last = 5, Interval = 100 }, target, 1.8);
            Emit(layers[shot + 2] with { Frames = 6, First = 6, Last = 6, Interval = 100 }, target, 1.8, 0.8);
        }
        React(1.8, 0.46, Cast.Forward * 21, 8);
        return 1.8;
    }
}
