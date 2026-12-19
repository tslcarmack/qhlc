using Godot;

namespace Qhlc.Game;

/// <summary>法阵与后续图层共用同一释放时刻，子类实现释放阶段。</summary>
internal abstract class SealPlayback(SkillContext cast) : SkillPlayback(cast)
{
    protected override double Schedule()
    {
        // The shared seal callback arms a timer for the full length of the strip.
        var release = Emit(Cast.Program.Spawns[0], Cast.Caster, 0);
        foreach (var target in Cast.Targets) OnRelease(target, release);
        return release;
    }

    protected abstract void OnRelease(Vector2 target, double at);
}
