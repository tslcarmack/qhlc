using Godot;

namespace Qhlc.Game;

/// <summary>福神（20005）：友方单体，为目标施加强化状态。</summary>
/// <remarks>
/// 施法者处起阵，八百毫秒后飞向各目标，飞抵时生效。
/// 对照 TGod。本地反馈声：WB0016.WAV。
/// </remarks>
internal sealed class Skill20005(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        Show(Cast.Caster, 0, 10082);
        return Volley(0.8, 10155);
    }
}
