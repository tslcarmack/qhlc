using Godot;

namespace Qhlc.Game;

/// <summary>风系多图层播放，允许具体技能调整起手延迟。</summary>
internal class GalePlayback(SkillContext cast, int? delayMs = null) : SkillPlayback(cast)
{
    protected override double Schedule()
    {
        var duration = Emit(Cast.Strip(10077) with { X = 5 }, Cast.Caster, 0);
        var launch = delayMs / 1000.0 ?? duration;
        ReleaseSound = launch;
        // 0x633fa2 starts at the target. The 10ms timer, not flight completion,
        // advances the hit phase. The next state waits another second.
        foreach (var target in Cast.Targets)
            Fly(Cast.Strip(10093), target, target + Vector2.Up * 100 * Cast.Scale, launch);
        var hit = launch + 0.010;
        FinishAt = hit + 1;
        return hit;
    }
}
