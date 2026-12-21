using Godot;

namespace Qhlc.Game;

/// <summary>退敵（20046）：敌方单体，束缚目标，限制行动。</summary>
/// <remarks>
/// 仅确认 0x67bc4d 的等待时间，按此安排动作结算，未确认独立特效图。
/// 对照 TOutEnemy。
/// </remarks>
internal sealed class Skill20046(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        return 1.0;
    }
}
