using Godot;

namespace Qhlc.Game;

/// <summary>同心（14012）：友方单体，为目标施加护盾。</summary>
/// <remarks>
/// 施法者起阵，六百毫秒内同心光环在受益者展开，随后切换至尾帧。
/// 对照 TSameHeart。本地反馈声：WB0016.WAV。
/// </remarks>
internal sealed class Skill14012(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        Show(Cast.Caster, 0, 10079);
        Show(Cast.Caster, 0.8, 10146);
        Each(0.8, 10006, 10144, 10022);
        Each(1.4, 10147);
        return 0.8;
    }
}
