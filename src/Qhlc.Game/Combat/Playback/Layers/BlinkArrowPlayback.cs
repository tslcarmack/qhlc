using Godot;

namespace Qhlc.Game;

/// <summary>蓄势七百毫秒，按朝向选出击图，八百毫秒后留箭，最后回收。</summary>
internal abstract class BlinkArrowPlayback(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        var layers = Cast.Program.Spawns;
        if (Cast.Skill.PresentationId == 14033) ReleaseSound = 0;
        foreach (var target in Cast.Targets)
        {
            Emit(layers[Face(0, 1)], target, 0.7, 0.8);
            Emit(layers[Face(2, 3)], target, 1.5, 0.8);
        }
        React(0.7, 0.42, Cast.Forward * 28, 10);
        return 0.7;
    }
}
