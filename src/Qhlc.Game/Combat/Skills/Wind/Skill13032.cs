using Godot;

namespace Qhlc.Game;

/// <summary>隱分身術（13032）：友方单体，同时赋予隐身与分身状态。</summary>
/// <remarks>
/// 风阵八百毫秒后分身，显影阶段持续一千五百毫秒，后续由角色状态驱动。
/// 对照 TDividebody。本地反馈声：WB0016.WAV。
/// </remarks>
internal sealed class Skill13032(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        Show(Cast.Caster, 0, 10077);
        FinishAt = 2.3;
        return 0.8;
    }
}
