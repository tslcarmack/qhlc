using Godot;

namespace Qhlc.Game;

/// <summary>分身術（13008）：友方单体，生成分身，抵消一次攻击。</summary>
/// <remarks>
/// 风阵八百毫秒后分身，显影阶段持续一千五百毫秒，后续由角色状态驱动。
/// 对照 TDividebody。本地反馈声：WB0016.WAV。
/// </remarks>
internal sealed class Skill13008(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        Show(Cast.Caster, 0, 10077);
        FinishAt = 2.3;
        return 0.8;
    }
}
