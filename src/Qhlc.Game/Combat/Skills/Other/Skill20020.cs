using Godot;

namespace Qhlc.Game;

/// <summary>三龜必殺（20020）：敌方最多 3 人，使目标眩晕，暂时无法行动。</summary>
/// <remarks>
/// 仅确认 0x64ac31 的等待时间，按此安排动作结算，未确认独立特效图。
/// 对照 TTurtleCast。
/// </remarks>
internal sealed class Skill20020(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        return 0.5;
    }
}
