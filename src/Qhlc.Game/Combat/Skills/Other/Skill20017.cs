using Godot;

namespace Qhlc.Game;

/// <summary>右龍爪（20017）：敌方最多 6 人，造成伤害。</summary>
/// <remarks>
/// 右爪带出风团，起飞与落点各响一次。
/// 对照 TSweepClaw。声音调用：WB0011.WAV。
/// </remarks>
internal sealed class Skill20017(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        ImpactSounds.Add(0);
        var hit = Volley(0, 10017);
        Each(hit, 10016);
        React(hit, 0.5, Cast.Forward * 27, 18);
        return hit;
    }
}
